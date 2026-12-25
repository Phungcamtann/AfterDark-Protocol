using System;
using AfterDarkProtocol.Combat.Projectiles;
using AfterDarkProtocol.Combat.StatusEffects;
using AfterDarkProtocol.Core;
using AfterDarkProtocol.Player;
using AfterDarkProtocol.Towers;
using UnityEngine;
using UnityEngine.AI;

namespace AfterDarkProtocol.Enemies
{
    /// <summary>
    /// Modular AI controller for enemies using NavMeshAgent pathfinding and a clean
    /// Idle -> Chase -> Attack -> Dead state machine driven by <see cref="EnemyDataSO"/>.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    [RequireComponent(typeof(HealthComponent))]
    [RequireComponent(typeof(StatusEffectHandler))]
    public class EnemyController : MonoBehaviour
    {
        [Header("Configuration")]
        [SerializeField] private EnemyDataSO _data;
        [SerializeField] private Transform _attackOrigin;

        [Header("Navigation")]
        [SerializeField, Min(0.03f)] private float _repathInterval = 0.08f;
        [SerializeField, Range(1f, 1.5f)] private float _attackExitHysteresis = 1.15f;
        [SerializeField, Min(0.2f)] private float _flankStoppingDistance = 0.5f;

        [Header("Tower Breaching (Phase C)")]
        [SerializeField, Min(1.1f)] private float _detourRatioThreshold = 1.65f;
        [SerializeField, Min(4f)] private float _detourExtraMeters = 14f;
        [SerializeField, Min(1f)] private float _turretProvokeRange = 9f;

        private readonly RaycastHit[] _losHitBuffer = new RaycastHit[16];
        private NavMeshPath _reusablePath;

        private NavMeshAgent _agent;
        private HealthComponent _health;
        private StatusEffectHandler _statusEffects;
        private Collider[] _colliders;

        private Transform _target;
        private IDamageable _targetDamageable;
        private ITargetable _currentTargetable;
        private Transform _playerTarget;
        private IDamageable _playerDamageable;
        private BaseCore _baseCore;
        private TowerBase _towerTarget;
        private ProjectilePool _projectilePool;
        private TopDownCameraController _cameraController;

        private Action<EnemyController> _releaseToPool;
        private bool _isPooled;
        private bool _hasOverrideAggroMode;
        private EnemyAggroMode _overrideAggroMode;
        private bool _pendingPoolRelease;
        private float _deathReleaseTimer;

        private float _repathTimer;
        private float _losCheckTimer;
        private float _targetEvalTimer;
        private float _provokedByPlayerUntil;
        private float _nextAttackTime;
        private bool _hasLineOfSight = true;

        public EnemyDataSO Data => _data;
        public EnemyState CurrentState { get; private set; } = EnemyState.Idle;
        public Transform Target => _target;
        public HealthComponent Health => _health;
        public EnemyAggroMode EffectiveAggroMode =>
            _hasOverrideAggroMode
                ? _overrideAggroMode
                : (_data != null ? _data.AggroMode : EnemyAggroMode.DetectionRange);

        public event Action<EnemyController> OnEnemySpawned;
        public event Action<EnemyState> OnStateChanged;
        public event Action OnEnemyAttacked;
        public event Action<EnemyController> OnEnemyDied;

        private void Awake()
        {
            _agent = GetComponent<NavMeshAgent>();
            _health = GetComponent<HealthComponent>();
            _statusEffects = GetComponent<StatusEffectHandler>();
            _colliders = GetComponentsInChildren<Collider>();
            _reusablePath = new NavMeshPath();

            ApplyDataSettings();
        }

        private void OnEnable()
        {
            _health.OnDamaged += HandleDamaged;
            _health.OnDied += HandleDied;
        }

        private void OnDisable()
        {
            _health.OnDamaged -= HandleDamaged;
            _health.OnDied -= HandleDied;
        }

        private void Start()
        {
            if (_isPooled)
            {
                return;
            }

            ResolveSceneReferences();

            if (_data != null && EffectiveAggroMode == EnemyAggroMode.AlwaysChase && IsTargetValid())
            {
                TransitionTo(EnemyState.Chase);
            }
            else
            {
                TransitionTo(EnemyState.Idle);
            }
        }

        /// <summary>
        /// Resets all runtime state and warps the NavMeshAgent cleanly when spawned from an <see cref="EnemyPool"/>.
        /// </summary>
        public void InitializeFromPool(
            Vector3 position,
            Quaternion rotation,
            Transform target,
            ProjectilePool projectilePool,
            TopDownCameraController cameraController,
            Action<EnemyController> releaseCallback,
            EnemyAggroMode? overrideAggroMode = null)
        {
            _isPooled = releaseCallback != null;
            _releaseToPool = releaseCallback;
            _pendingPoolRelease = false;
            _deathReleaseTimer = 0f;

            _hasOverrideAggroMode = overrideAggroMode.HasValue;
            if (overrideAggroMode.HasValue)
            {
                _overrideAggroMode = overrideAggroMode.Value;
            }

            if (target != null)
            {
                _playerTarget = target;
                _playerDamageable = target.GetComponentInParent<IDamageable>();
            }
            else
            {
                ResolveTarget();
            }

            if (_baseCore == null)
            {
                _baseCore = FindAnyObjectByType<BaseCore>();
            }

            _provokedByPlayerUntil = 0f;
            _towerTarget = null;
            _targetEvalTimer = 0f;
            SelectBestTarget();

            if (projectilePool != null)
            {
                _projectilePool = projectilePool;
            }
            else if (_projectilePool == null)
            {
                _projectilePool = FindAnyObjectByType<ProjectilePool>();
            }

            if (cameraController != null)
            {
                _cameraController = cameraController;
            }
            else if (_cameraController == null)
            {
                _cameraController = Camera.main != null
                    ? Camera.main.GetComponent<TopDownCameraController>()
                    : FindAnyObjectByType<TopDownCameraController>();
            }

            if (_statusEffects != null)
            {
                _statusEffects.ClearAllEffects();
            }

            _health.IsInvulnerable = false;
            ApplyDataSettings();

            for (int i = 0; i < _colliders.Length; i++)
            {
                if (_colliders[i] != null)
                {
                    _colliders[i].enabled = true;
                }
            }

            Vector3 spawnPos = position;
            if (NavMesh.SamplePosition(position, out NavMeshHit navHit, 4f, NavMesh.AllAreas))
            {
                spawnPos = navHit.position;
            }

            if (_agent != null)
            {
                _agent.enabled = false;
                transform.SetPositionAndRotation(spawnPos, rotation);
                _agent.enabled = true;
                if (_agent.isOnNavMesh)
                {
                    _agent.Warp(spawnPos);
                    _agent.ResetPath();
                    _agent.isStopped = false;
                }
            }
            else
            {
                transform.SetPositionAndRotation(spawnPos, rotation);
            }

            // Stagger repath timer so 30-50 horde enemies don't calculate NavMesh paths on the exact same frame.
            _repathTimer = UnityEngine.Random.Range(0f, _repathInterval);
            _losCheckTimer = 0f;
            _nextAttackTime = 0f;
            _hasLineOfSight = true;

            CurrentState = EnemyState.Idle;
            if (_data != null && EffectiveAggroMode == EnemyAggroMode.AlwaysChase && IsTargetValid())
            {
                TransitionTo(EnemyState.Chase);
            }
            else
            {
                TransitionTo(EnemyState.Idle);
            }

            OnEnemySpawned?.Invoke(this);
        }

        private void Update()
        {
            if (_data == null)
            {
                return;
            }

            if (CurrentState == EnemyState.Dead)
            {
                if (_pendingPoolRelease)
                {
                    _deathReleaseTimer -= Time.deltaTime;
                    if (_deathReleaseTimer <= 0f)
                    {
                        _pendingPoolRelease = false;
                        _releaseToPool?.Invoke(this);
                    }
                }

                return;
            }

            if (_target == null || !IsTargetValid())
            {
                ResolveTarget();
                SelectBestTarget();
            }
            else
            {
                _targetEvalTimer -= Time.deltaTime;
                if (_targetEvalTimer <= 0f)
                {
                    _targetEvalTimer = 0.25f;
                    SelectBestTarget();
                }
            }

            switch (CurrentState)
            {
                case EnemyState.Idle:
                    UpdateIdle();
                    break;
                case EnemyState.Chase:
                    UpdateChase();
                    break;
                case EnemyState.Attack:
                    UpdateAttack();
                    break;
            }
        }

        public void ForceAggro(Transform target = null)
        {
            if (CurrentState == EnemyState.Dead)
            {
                return;
            }

            if (target != null)
            {
                SetActiveTarget(target);
            }

            if (IsTargetValid() && CurrentState == EnemyState.Idle)
            {
                TransitionTo(EnemyState.Chase);
            }
        }

        private void UpdateIdle()
        {
            if (!IsTargetValid())
            {
                return;
            }

            if (EffectiveAggroMode == EnemyAggroMode.AlwaysChase)
            {
                TransitionTo(EnemyState.Chase);
                return;
            }

            Vector3 targetPoint = GetTargetPoint();
            float sqrDist = GetHorizontalSqrDistance(targetPoint);
            if (sqrDist <= _data.DetectionRange * _data.DetectionRange)
            {
                TransitionTo(EnemyState.Chase);
            }
        }

        private void UpdateChase()
        {
            if (!IsTargetValid())
            {
                TransitionTo(EnemyState.Idle);
                return;
            }

            _losCheckTimer -= Time.deltaTime;
            if (_losCheckTimer <= 0f)
            {
                _losCheckTimer = _repathInterval;
                _hasLineOfSight = CheckLineOfSight();
            }

            // Dynamic stopping distance: keep preferred range when LoS is clear,
            // or tighten stoppingDistance so NavMeshAgent flanks around cover when blocked.
            if (_agent != null && _agent.enabled)
            {
                _agent.stoppingDistance = _hasLineOfSight ? _data.StoppingDistance : _flankStoppingDistance;
            }

            Vector3 targetPoint = GetTargetPoint();
            float sqrDist = GetHorizontalSqrDistance(targetPoint);
            if (sqrDist <= _data.AttackRange * _data.AttackRange && _hasLineOfSight)
            {
                TransitionTo(EnemyState.Attack);
                return;
            }

            _repathTimer -= Time.deltaTime;
            if (_repathTimer <= 0f && _agent.isOnNavMesh)
            {
                _repathTimer = _repathInterval;
                _agent.isStopped = false;
                _agent.SetDestination(ResolveNavMeshDestination(targetPoint));
            }
        }

        private void UpdateAttack()
        {
            if (!IsTargetValid())
            {
                TransitionTo(EnemyState.Idle);
                return;
            }

            _losCheckTimer -= Time.deltaTime;
            if (_losCheckTimer <= 0f)
            {
                _losCheckTimer = _repathInterval;
                _hasLineOfSight = CheckLineOfSight();
            }

            float exitRange = _data.AttackRange * _attackExitHysteresis;
            float sqrDist = GetHorizontalSqrDistance(GetTargetPoint());
            if (sqrDist > exitRange * exitRange || !_hasLineOfSight)
            {
                TransitionTo(EnemyState.Chase);
                return;
            }

            RotateTowardTarget();

            if (Time.time >= _nextAttackTime && _data.AttackBehavior != null)
            {
                if (!CheckLineOfSight())
                {
                    _hasLineOfSight = false;
                    TransitionTo(EnemyState.Chase);
                    return;
                }

                EnemyAttackContext context = BuildAttackContext();
                if (_data.AttackBehavior.ExecuteAttack(context))
                {
                    _nextAttackTime = Time.time + _data.AttackCooldown;
                    OnEnemyAttacked?.Invoke();
                }
            }
        }

        private void TransitionTo(EnemyState nextState)
        {
            CurrentState = nextState;

            if (_agent != null && _agent.enabled && _agent.isOnNavMesh)
            {
                switch (nextState)
                {
                    case EnemyState.Idle:
                    case EnemyState.Attack:
                    case EnemyState.Dead:
                        _agent.isStopped = true;
                        _agent.ResetPath();
                        break;
                    case EnemyState.Chase:
                        _agent.isStopped = false;
                        _repathTimer = 0f;
                        break;
                }
            }

            OnStateChanged?.Invoke(nextState);
        }

        private void HandleDamaged(DamageInfo damageInfo)
        {
            if (CurrentState == EnemyState.Dead || _data == null)
            {
                return;
            }

            if (_data.AggroOnDamaged)
            {
                Transform attacker = damageInfo.Source != null ? damageInfo.Source.transform : _playerTarget;
                if (attacker != null && _playerTarget != null && attacker.IsChildOf(_playerTarget))
                {
                    _provokedByPlayerUntil = Time.time + 5.0f;
                    _towerTarget = null;
                    SetActiveTarget(_playerTarget);
                }
                else if (attacker != null)
                {
                    TowerBase attackingTower = attacker.GetComponentInParent<TowerBase>();
                    if (attackingTower != null && attackingTower.IsAlive)
                    {
                        Vector3 closest = attackingTower.GetClosestPoint(transform.position);
                        if (GetHorizontalSqrDistance(closest) <= _turretProvokeRange * _turretProvokeRange)
                        {
                            _towerTarget = attackingTower;
                            SetActiveTarget(attackingTower.transform);
                        }
                    }
                }

                if (CurrentState == EnemyState.Idle)
                {
                    ForceAggro(attacker);
                }
            }
        }

        private void HandleDied()
        {
            if (CurrentState == EnemyState.Dead)
            {
                return;
            }

            TransitionTo(EnemyState.Dead);

            if (_agent != null)
            {
                _agent.enabled = false;
            }

            for (int i = 0; i < _colliders.Length; i++)
            {
                _colliders[i].enabled = false;
            }

            if (_data != null && _data.AttackBehavior != null)
            {
                _data.AttackBehavior.OnEnemyKilled(BuildAttackContext(), _health.LastDamageInfo);
            }

            OnEnemyDied?.Invoke(this);

            float delay = _data != null ? _data.DestroyDelayOnDeath : 1f;
            if (_isPooled && _releaseToPool != null)
            {
                if (delay <= 0f)
                {
                    _releaseToPool.Invoke(this);
                }
                else
                {
                    _deathReleaseTimer = delay;
                    _pendingPoolRelease = true;
                }
            }
            else
            {
                Destroy(gameObject, delay);
            }
        }

        private EnemyAttackContext BuildAttackContext()
        {
            return new EnemyAttackContext(
                enemyObject: gameObject,
                enemyTransform: transform,
                target: _target,
                attackOrigin: GetAttackOrigin(),
                data: _data,
                projectilePool: _projectilePool,
                cameraController: _cameraController,
                targetPoint: GetTargetPoint());
        }

        private Vector3 GetAttackOrigin()
        {
            return _attackOrigin != null
                ? _attackOrigin.position
                : transform.position + Vector3.up * 1f + transform.forward * 0.55f;
        }

        private bool CheckLineOfSight()
        {
            if (_data == null || !_data.RequiresLineOfSight || _target == null)
            {
                return true;
            }

            Vector3 origin = GetAttackOrigin();
            Vector3 rawTargetPoint = GetTargetPoint();
            Vector3 targetPoint = new Vector3(rawTargetPoint.x, Mathf.Max(rawTargetPoint.y, 1f), rawTargetPoint.z);
            Vector3 toTarget = targetPoint - origin;
            float distance = toTarget.magnitude;

            if (distance < 0.05f)
            {
                return true;
            }

            int hitCount = Physics.SphereCastNonAlloc(
                origin,
                _data.LineOfSightRadius,
                toTarget / distance,
                _losHitBuffer,
                distance,
                _data.LineOfSightMask,
                QueryTriggerInteraction.Ignore);

            if (hitCount <= 0)
            {
                return true;
            }

            SortHitsByDistance(hitCount);

            for (int i = 0; i < hitCount; i++)
            {
                Collider col = _losHitBuffer[i].collider;
                if (col == null || col.transform.IsChildOf(transform))
                {
                    continue;
                }

                if (col.transform.IsChildOf(_target))
                {
                    return true;
                }

                // Ignore allies standing in front (friendly projectiles pass through allies).
                IDamageable hitDamageable = col.GetComponentInParent<IDamageable>();
                if (hitDamageable != null && _health.Team != CombatTeam.Neutral && hitDamageable.Team == _health.Team)
                {
                    continue;
                }

                // Solid cover/obstacle blocks line of sight.
                return false;
            }

            return true;
        }

        private void SortHitsByDistance(int count)
        {
            for (int i = 1; i < count; i++)
            {
                RaycastHit key = _losHitBuffer[i];
                int j = i - 1;
                while (j >= 0 && _losHitBuffer[j].distance > key.distance)
                {
                    _losHitBuffer[j + 1] = _losHitBuffer[j];
                    j--;
                }
                _losHitBuffer[j + 1] = key;
            }
        }

        private void ApplyDataSettings()
        {
            if (_data == null)
            {
                return;
            }

            _health.InitializeHealth(_data.MaxHealth);

            if (_agent != null)
            {
                _agent.speed = _data.MoveSpeed;
                _agent.acceleration = _data.Acceleration;
                _agent.angularSpeed = _data.AngularSpeed;
                _agent.stoppingDistance = _data.StoppingDistance;
            }
        }

        private void ResolveSceneReferences()
        {
            ResolveTarget();

            if (_projectilePool == null)
            {
                _projectilePool = FindAnyObjectByType<ProjectilePool>();
            }

            if (_cameraController == null)
            {
                _cameraController = Camera.main != null
                    ? Camera.main.GetComponent<TopDownCameraController>()
                    : FindAnyObjectByType<TopDownCameraController>();
            }
        }

        private void ResolveTarget()
        {
            if (_playerTarget == null)
            {
                PlayerInputHandler player = FindAnyObjectByType<PlayerInputHandler>();
                if (player != null)
                {
                    _playerTarget = player.transform;
                    _playerDamageable = player.GetComponent<IDamageable>();
                }
            }

            if (_baseCore == null)
            {
                _baseCore = FindAnyObjectByType<BaseCore>();
            }

            SelectBestTarget();
        }

        private void SelectBestTarget()
        {
            bool playerAlive = _playerTarget != null
                && _playerTarget.gameObject.activeInHierarchy
                && (_playerDamageable == null || _playerDamageable.IsAlive);

            bool baseAlive = _baseCore != null
                && _baseCore.gameObject.activeInHierarchy
                && _baseCore.IsAlive;

            if (_towerTarget != null && (!_towerTarget.IsAlive || !_towerTarget.gameObject.activeInHierarchy))
            {
                _towerTarget = null;
            }

            // 1. Determine desired primary objective (Player when close/provoked, otherwise BaseCore).
            Transform primaryObjective = null;
            Vector3 primaryObjectivePoint = transform.position;

            if (baseAlive)
            {
                if (playerAlive)
                {
                    float aggroRange = _data != null ? _data.DetectionRange : 11f;
                    bool provoked = Time.time < _provokedByPlayerUntil;
                    float playerSqrDist = GetHorizontalSqrDistance(_playerTarget.position);

                    if (provoked || playerSqrDist <= aggroRange * aggroRange)
                    {
                        primaryObjective = _playerTarget;
                        primaryObjectivePoint = _playerTarget.position;
                    }
                }

                if (primaryObjective == null)
                {
                    primaryObjective = _baseCore.transform;
                    primaryObjectivePoint = _baseCore.GetClosestPoint(transform.position);
                }
            }
            else if (playerAlive)
            {
                primaryObjective = _playerTarget;
                primaryObjectivePoint = _playerTarget.position;
            }

            if (primaryObjective == null)
            {
                return;
            }

            // 2. If already retaliating against a close turret/barricade (and not provoked by player), keep attacking until destroyed.
            if (_towerTarget != null && Time.time >= _provokedByPlayerUntil)
            {
                // Still verify whether a breach opened up for the primary objective (only release if direct path is now clean & short).
                if (!ShouldBreachTowerForObjective(primaryObjectivePoint, out _))
                {
                    // Keep targeting a turret that is right next to us; release distant barricades once another breach opens.
                    float sqrToTower = GetHorizontalSqrDistance(_towerTarget.GetClosestPoint(transform.position));
                    if (sqrToTower > (_data.AttackRange + 1.5f) * (_data.AttackRange + 1.5f))
                    {
                        _towerTarget = null;
                    }
                    else
                    {
                        SetActiveTarget(_towerTarget.transform);
                        return;
                    }
                }
                else
                {
                    SetActiveTarget(_towerTarget.transform);
                    return;
                }
            }

            // 3. Evaluate NavMesh path to primary objective for PathPartial or excessive detour caused by player towers.
            if (TowerBase.ActiveTowers.Count > 0 && ShouldBreachTowerForObjective(primaryObjectivePoint, out TowerBase blockingTower))
            {
                _towerTarget = blockingTower;
                SetActiveTarget(blockingTower.transform);
                return;
            }

            _towerTarget = null;
            SetActiveTarget(primaryObjective);
        }

        private bool ShouldBreachTowerForObjective(Vector3 objectivePoint, out TowerBase blockingTower)
        {
            blockingTower = null;

            if (_agent == null || !_agent.enabled || !_agent.isOnNavMesh || _reusablePath == null)
            {
                return false;
            }

            Vector3 navDest = ResolveNavMeshDestination(objectivePoint);
            bool calculated = NavMesh.CalculatePath(transform.position, navDest, NavMesh.AllAreas, _reusablePath);

            Vector3 blockedCorner = transform.position;
            if (_reusablePath.corners != null && _reusablePath.corners.Length > 0)
            {
                blockedCorner = _reusablePath.corners[_reusablePath.corners.Length - 1];
            }

            if (!calculated || _reusablePath.status != NavMeshPathStatus.PathComplete)
            {
                blockingTower = TowerBase.FindBestBlockingTower(transform.position, objectivePoint, blockedCorner, isPathBlocked: true);
                return blockingTower != null;
            }

            // Type B hybrid rule: if player sealed a gate forcing a huge detour around the map, breach the blocking tower instead.
            float straightDist = Mathf.Sqrt(GetHorizontalSqrDistance(objectivePoint));
            float pathLength = CalculatePathLength(_reusablePath);
            float extraMeters = pathLength - straightDist;

            if (straightDist > 3f && pathLength > straightDist * _detourRatioThreshold && extraMeters > _detourExtraMeters)
            {
                blockingTower = TowerBase.FindBestBlockingTower(transform.position, objectivePoint, blockedCorner, isPathBlocked: false);
                return blockingTower != null;
            }

            return false;
        }

        private Vector3 ResolveNavMeshDestination(Vector3 desiredPoint)
        {
            if (NavMesh.SamplePosition(desiredPoint, out NavMeshHit hit, 2.8f, NavMesh.AllAreas))
            {
                return hit.position;
            }

            return desiredPoint;
        }

        private static float CalculatePathLength(NavMeshPath path)
        {
            Vector3[] corners = path.corners;
            if (corners == null || corners.Length < 2)
            {
                return 0f;
            }

            float length = 0f;
            for (int i = 1; i < corners.Length; i++)
            {
                length += Vector3.Distance(corners[i - 1], corners[i]);
            }

            return length;
        }

        private void SetActiveTarget(Transform newTarget)
        {
            if (_target == newTarget)
            {
                return;
            }

            _target = newTarget;
            _targetDamageable = newTarget != null ? newTarget.GetComponentInParent<IDamageable>() : null;
            _currentTargetable = newTarget != null ? newTarget.GetComponentInParent<ITargetable>() : null;
        }

        private Vector3 GetTargetPoint()
        {
            if (_currentTargetable != null)
            {
                return _currentTargetable.GetClosestPoint(transform.position);
            }

            return _target != null ? _target.position : transform.position;
        }

        private bool IsTargetValid()
        {
            if (_target == null || !_target.gameObject.activeInHierarchy)
            {
                return false;
            }

            return _targetDamageable == null || _targetDamageable.IsAlive;
        }

        private float GetHorizontalSqrDistance(Vector3 otherPosition)
        {
            Vector3 diff = otherPosition - transform.position;
            diff.y = 0f;
            return diff.sqrMagnitude;
        }

        private void RotateTowardTarget()
        {
            Vector3 dir = GetTargetPoint() - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.0001f)
            {
                return;
            }

            Quaternion targetRot = Quaternion.LookRotation(dir.normalized, Vector3.up);
            float turnSpeed = _data != null ? _data.AngularSpeed : 360f;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRot, turnSpeed * Time.deltaTime);
        }

        private void OnDrawGizmosSelected()
        {
            if (_data == null)
            {
                return;
            }

            Gizmos.color = new Color(1f, 0.9f, 0.2f, 0.5f);
            Gizmos.DrawWireSphere(transform.position, _data.DetectionRange);

            Gizmos.color = new Color(1f, 0.25f, 0.2f, 0.7f);
            Gizmos.DrawWireSphere(transform.position, _data.AttackRange);
        }
    }
}
