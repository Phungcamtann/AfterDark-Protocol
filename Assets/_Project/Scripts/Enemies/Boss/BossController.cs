using System;
using System.Collections.Generic;
using AfterDarkProtocol.Combat.Projectiles;
using AfterDarkProtocol.Combat.StatusEffects;
using AfterDarkProtocol.Core;
using AfterDarkProtocol.Enemies.Attacks;
using AfterDarkProtocol.Player;
using AfterDarkProtocol.Towers;
using UnityEngine;
using UnityEngine.AI;

namespace AfterDarkProtocol.Enemies.Boss
{
    /// <summary>
    /// Modular 2-phase raid boss controller using NavMeshAgent and a telegraph-driven FSM
    /// (Chase -> Telegraph -> ExecutingSkill -> Recover -> Dead).
    /// Supports Slam AoE, Acid Barrage fan projectiles, and Phase 2 Summon Adds.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    [RequireComponent(typeof(HealthComponent))]
    [RequireComponent(typeof(StatusEffectHandler))]
    public class BossController : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        [Header("Configuration")]
        [SerializeField] private BossDataSO _data;
        [SerializeField] private Transform _attackOrigin;

        [Header("Navigation & Feedback")]
        [SerializeField, Min(0.05f)] private float _repathInterval = 0.12f;
        [SerializeField, Min(1.1f)] private float _detourRatioThreshold = 1.6f;
        [SerializeField, Min(4f)] private float _detourExtraMeters = 12f;
        [SerializeField] private Color _hitFlashColor = Color.white;
        [SerializeField, Min(0.01f)] private float _hitFlashDuration = 0.08f;
        [SerializeField] private Color _deadColor = new Color(0.15f, 0.15f, 0.15f, 1f);

        private readonly Collider[] _overlapBuffer = new Collider[24];
        private readonly HashSet<IDamageable> _damagedThisSlam = new HashSet<IDamageable>();
        private NavMeshPath _reusablePath;

        private NavMeshAgent _agent;
        private HealthComponent _health;
        private StatusEffectHandler _statusEffects;
        private Collider[] _colliders;
        private Renderer[] _renderers;
        private MaterialPropertyBlock _propertyBlock;

        private Transform _target;
        private IDamageable _targetDamageable;
        private ITargetable _currentTargetable;
        private Transform _playerTarget;
        private IDamageable _playerDamageable;
        private BaseCore _baseCore;
        private TowerBase _towerTarget;
        private ProjectilePool _projectilePool;
        private EnemyPool _enemyPool;
        private TopDownCameraController _cameraController;
        private Action<EnemyController> _onAddSummonedCallback;
        private Func<int> _getAliveEnemyCount;

        private BossTelegraphIndicator _activeTelegraph;
        private BossSkillType _currentSkill = BossSkillType.None;
        private Vector3 _lockedSkillPosition;
        private Vector3 _lockedSkillDirection;

        private float _repathTimer;
        private float _targetEvalTimer;
        private float _provokedByPlayerUntil;
        private float _stateTimer;
        private float _telegraphDuration;
        private float _nextSlamTime;
        private float _nextBarrageTime;
        private float _nextSummonTime;
        private float _hitFlashTimer;
        private bool _isInitializedExternally;

        public BossDataSO Data => _data;
        public HealthComponent Health => _health;
        public BossState CurrentState { get; private set; } = BossState.Idle;
        public int CurrentPhase { get; private set; } = 1;

        public event Action<BossState> OnStateChanged;
        public event Action<int> OnPhaseChanged;
        public event Action<BossSkillType> OnSkillTelegraphStarted;
        public event Action<BossSkillType> OnSkillExecuted;
        public event Action<BossController> OnBossDied;

        private void Awake()
        {
            _agent = GetComponent<NavMeshAgent>();
            _health = GetComponent<HealthComponent>();
            _statusEffects = GetComponent<StatusEffectHandler>();
            _colliders = GetComponentsInChildren<Collider>();
            _renderers = GetComponentsInChildren<Renderer>();
            _propertyBlock = new MaterialPropertyBlock();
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
            ClearActiveTelegraph();
        }

        private void Start()
        {
            if (!_isInitializedExternally)
            {
                ResolveSceneReferences();
                if (IsTargetValid())
                {
                    TransitionTo(BossState.Chase);
                }
            }
        }

        /// <summary>
        /// Initializes scene dependencies and places the boss cleanly on the NavMesh when spawned by WaveSpawner.
        /// </summary>
        public void Initialize(
            Vector3 position,
            Quaternion rotation,
            Transform target,
            ProjectilePool projectilePool,
            EnemyPool enemyPool,
            TopDownCameraController cameraController,
            Action<EnemyController> onAddSummonedCallback = null,
            Func<int> getAliveEnemyCount = null)
        {
            _isInitializedExternally = true;
            _playerTarget = target;
            _playerDamageable = target != null ? target.GetComponentInParent<IDamageable>() : null;
            _projectilePool = projectilePool;
            _enemyPool = enemyPool;
            _cameraController = cameraController;
            _onAddSummonedCallback = onAddSummonedCallback;
            _getAliveEnemyCount = getAliveEnemyCount;

            ResolveSceneReferences();
            SelectBestTarget();

            Vector3 spawnPos = position;
            if (NavMesh.SamplePosition(position, out NavMeshHit navHit, 5f, NavMesh.AllAreas))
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
                }
            }
            else
            {
                transform.SetPositionAndRotation(spawnPos, rotation);
            }

            CurrentPhase = 1;
            ApplyDataSettings();
            ApplyBaseVisualColor();

            // Small grace period on spawn before opening with heavy skills.
            _nextSlamTime = Time.time + 1.0f;
            _nextBarrageTime = Time.time + 2.0f;
            _nextSummonTime = Time.time + 2.5f;

            TransitionTo(IsTargetValid() ? BossState.Chase : BossState.Idle);
        }

        private void Update()
        {
            UpdateHitFlash();

            if (_data == null || CurrentState == BossState.Dead)
            {
                return;
            }

            if (_target == null || !IsTargetValid())
            {
                ResolveTarget();
                SelectBestTarget();
            }
            else if (CurrentState == BossState.Chase || CurrentState == BossState.Idle)
            {
                _targetEvalTimer -= Time.deltaTime;
                if (_targetEvalTimer <= 0f)
                {
                    _targetEvalTimer = 0.35f;
                    SelectBestTarget();
                }
            }

            switch (CurrentState)
            {
                case BossState.Idle:
                    if (IsTargetValid())
                    {
                        TransitionTo(BossState.Chase);
                    }
                    break;

                case BossState.Chase:
                    UpdateChase();
                    break;

                case BossState.Telegraph:
                    UpdateTelegraph();
                    break;

                case BossState.Recover:
                    UpdateRecover();
                    break;
            }
        }

        private void UpdateChase()
        {
            if (!IsTargetValid())
            {
                TransitionTo(BossState.Idle);
                return;
            }

            Vector3 targetPoint = GetTargetPoint();
            float distanceToTarget = Vector3.Distance(
                new Vector3(transform.position.x, 0f, transform.position.z),
                new Vector3(targetPoint.x, 0f, targetPoint.z));

            BossSkillType chosenSkill = SelectReadySkill(distanceToTarget);
            if (chosenSkill != BossSkillType.None)
            {
                BeginTelegraph(chosenSkill);
                return;
            }

            _repathTimer -= Time.deltaTime;
            if (_repathTimer <= 0f && _agent.enabled && _agent.isOnNavMesh)
            {
                _agent.SetDestination(ResolveNavMeshDestination(targetPoint));
                _repathTimer = _repathInterval;
            }

            RotateTowardTarget();
        }

        private BossSkillType SelectReadySkill(float distanceToTarget)
        {
            float now = Time.time;

            // Phase 2 priority: summon reinforcements when cooldown ready and horde cap allows.
            if (CurrentPhase >= 2
                && now >= _nextSummonTime
                && _enemyPool != null
                && _data.SummonPrefabs != null
                && _data.SummonPrefabs.Length > 0)
            {
                int currentAlive = _getAliveEnemyCount != null ? _getAliveEnemyCount.Invoke() : 0;
                if (currentAlive < _data.SummonMaxConcurrentEnemies)
                {
                    return BossSkillType.SummonAdds;
                }
            }

            // Close-range priority: Slam AoE.
            if (now >= _nextSlamTime && distanceToTarget <= _data.SlamRange)
            {
                return BossSkillType.SlamAoE;
            }

            // Mid/Long-range priority: Acid Barrage.
            if (now >= _nextBarrageTime
                && _projectilePool != null
                && _data.BarrageProjectileData != null
                && distanceToTarget >= _data.BarrageMinRange
                && distanceToTarget <= _data.BarrageMaxRange)
            {
                return BossSkillType.AcidBarrage;
            }

            return BossSkillType.None;
        }

        private void BeginTelegraph(BossSkillType skill)
        {
            _currentSkill = skill;
            ClearActiveTelegraph();

            Vector3 dirToTarget = GetHorizontalDirectionToTarget();
            _lockedSkillDirection = dirToTarget;
            _lockedSkillPosition = transform.position;

            switch (skill)
            {
                case BossSkillType.SlamAoE:
                    _telegraphDuration = _data.SlamTelegraphDuration;
                    _activeTelegraph = BossTelegraphIndicator.SpawnCircle(
                        _lockedSkillPosition,
                        _data.SlamRadius,
                        _data.SlamTelegraphColor);
                    break;

                case BossSkillType.AcidBarrage:
                    _telegraphDuration = _data.BarrageTelegraphDuration;
                    _activeTelegraph = BossTelegraphIndicator.SpawnDirectionalBar(
                        GetAttackOrigin(),
                        _lockedSkillDirection,
                        Mathf.Min(_data.BarrageMaxRange, 12f),
                        2.6f,
                        _data.BarrageTelegraphColor);
                    break;

                case BossSkillType.SummonAdds:
                    _telegraphDuration = _data.SummonTelegraphDuration;
                    _activeTelegraph = BossTelegraphIndicator.SpawnCircle(
                        transform.position,
                        _data.SummonRadius,
                        _data.SummonTelegraphColor);
                    break;
            }

            _stateTimer = 0f;
            TransitionTo(BossState.Telegraph);
            OnSkillTelegraphStarted?.Invoke(skill);
        }

        private void UpdateTelegraph()
        {
            _stateTimer += Time.deltaTime;
            float progress = _telegraphDuration > 0f ? Mathf.Clamp01(_stateTimer / _telegraphDuration) : 1f;

            // Allow Acid Barrage to track the player during the first 55% of windup, then lock aim so Dash dodges reliably.
            if (_currentSkill == BossSkillType.AcidBarrage && progress < 0.55f && IsTargetValid())
            {
                RotateTowardTarget();
                _lockedSkillDirection = GetHorizontalDirectionToTarget();
                if (_activeTelegraph != null)
                {
                    _activeTelegraph.UpdateDirection(GetAttackOrigin(), _lockedSkillDirection);
                }
            }

            if (_activeTelegraph != null)
            {
                _activeTelegraph.SetProgress(progress);
            }

            if (_stateTimer >= _telegraphDuration)
            {
                ClearActiveTelegraph();
                ExecuteCurrentSkill();
            }
        }

        private void ExecuteCurrentSkill()
        {
            TransitionTo(BossState.ExecutingSkill);

            float cdMultiplier = CurrentPhase >= 2 ? _data.Phase2CooldownMultiplier : 1f;
            float recoverDuration = 0.45f;

            switch (_currentSkill)
            {
                case BossSkillType.SlamAoE:
                    ExecuteSlamAoE();
                    _nextSlamTime = Time.time + _data.SlamCooldown * cdMultiplier;
                    recoverDuration = _data.SlamRecoverDuration;
                    break;

                case BossSkillType.AcidBarrage:
                    ExecuteAcidBarrage();
                    _nextBarrageTime = Time.time + _data.BarrageCooldown * cdMultiplier;
                    recoverDuration = _data.BarrageRecoverDuration;
                    break;

                case BossSkillType.SummonAdds:
                    ExecuteSummonAdds();
                    _nextSummonTime = Time.time + _data.SummonCooldown * cdMultiplier;
                    recoverDuration = _data.SummonRecoverDuration;
                    break;
            }

            OnSkillExecuted?.Invoke(_currentSkill);

            _stateTimer = recoverDuration;
            TransitionTo(BossState.Recover);
        }

        private void ExecuteSlamAoE()
        {
            _damagedThisSlam.Clear();

            int hitCount = Physics.OverlapSphereNonAlloc(
                _lockedSkillPosition,
                _data.SlamRadius,
                _overlapBuffer,
                ~0,
                QueryTriggerInteraction.Collide);

            for (int i = 0; i < hitCount; i++)
            {
                Collider col = _overlapBuffer[i];
                if (col == null || col.transform.IsChildOf(transform))
                {
                    continue;
                }

                IDamageable damageable = col.GetComponentInParent<IDamageable>();
                if (damageable == null || !damageable.IsAlive || !_damagedThisSlam.Add(damageable))
                {
                    continue;
                }

                if (_health.Team != CombatTeam.Neutral && damageable.Team == _health.Team)
                {
                    continue;
                }

                Vector3 hitPoint = col.ClosestPoint(_lockedSkillPosition);
                Vector3 hitNormal = (hitPoint - _lockedSkillPosition).normalized;
                if (hitNormal.sqrMagnitude < 0.001f)
                {
                    hitNormal = Vector3.up;
                }

                DamageInfo damageInfo = new DamageInfo(
                    amount: _data.SlamDamage,
                    damageType: _data.SlamDamageType,
                    hitPoint: hitPoint,
                    hitNormal: hitNormal,
                    source: gameObject);

                damageable.TakeDamage(damageInfo);
            }

            ExplosionVisualEffect.Spawn(_lockedSkillPosition + Vector3.up * 0.4f, _data.SlamRadius, _data.SlamTelegraphColor, 0.35f);

            if (_cameraController != null && _data.SlamCameraShake > 0f)
            {
                _cameraController.AddShake(_data.SlamCameraShake);
            }
        }

        private void ExecuteAcidBarrage()
        {
            if (_projectilePool == null || _data.BarrageProjectileData == null)
            {
                return;
            }

            int pelletCount = CurrentPhase >= 2 ? _data.BarragePelletCountPhase2 : _data.BarragePelletCountPhase1;
            float spread = _data.BarrageSpreadAngle;
            Vector3 origin = GetAttackOrigin();
            Vector3 forward = _lockedSkillDirection.sqrMagnitude > 0.001f ? _lockedSkillDirection.normalized : transform.forward;

            for (int i = 0; i < pelletCount; i++)
            {
                float t = pelletCount > 1 ? (float)i / (pelletCount - 1) : 0.5f;
                float angle = Mathf.Lerp(-spread * 0.5f, spread * 0.5f, t);
                Vector3 dir = (Quaternion.AngleAxis(angle, Vector3.up) * forward).normalized;

                _projectilePool.Spawn(
                    _data.BarrageProjectileData,
                    origin,
                    dir,
                    _data.BarrageDamage,
                    gameObject);
            }
        }

        private void ExecuteSummonAdds()
        {
            if (_enemyPool == null || _data.SummonPrefabs == null || _data.SummonPrefabs.Length == 0)
            {
                return;
            }

            int count = _data.SummonCount;
            float angleStep = 360f / Mathf.Max(1, count);

            for (int i = 0; i < count; i++)
            {
                EnemyController prefab = _data.SummonPrefabs[i % _data.SummonPrefabs.Length];
                if (prefab == null)
                {
                    continue;
                }

                float rad = (angleStep * i) * Mathf.Deg2Rad;
                Vector3 desiredPos = transform.position + new Vector3(Mathf.Cos(rad), 0f, Mathf.Sin(rad)) * _data.SummonRadius;
                Vector3 spawnPos = desiredPos;

                if (NavMesh.SamplePosition(desiredPos, out NavMeshHit hit, 3.5f, NavMesh.AllAreas))
                {
                    spawnPos = hit.position;
                }

                EnemyController summoned = _enemyPool.Spawn(
                    prefab,
                    spawnPos,
                    Quaternion.identity,
                    _target,
                    _projectilePool,
                    _cameraController,
                    EnemyAggroMode.AlwaysChase);

                if (summoned != null)
                {
                    _onAddSummonedCallback?.Invoke(summoned);
                }
            }

            ExplosionVisualEffect.Spawn(transform.position + Vector3.up * 0.5f, _data.SummonRadius * 0.7f, _data.SummonTelegraphColor, 0.35f);
        }

        private void UpdateRecover()
        {
            _stateTimer -= Time.deltaTime;
            if (_stateTimer <= 0f)
            {
                _currentSkill = BossSkillType.None;
                TransitionTo(IsTargetValid() ? BossState.Chase : BossState.Idle);
            }
        }

        private void TransitionTo(BossState nextState)
        {
            if (CurrentState == nextState)
            {
                return;
            }

            CurrentState = nextState;

            if (_agent != null && _agent.enabled && _agent.isOnNavMesh)
            {
                switch (nextState)
                {
                    case BossState.Chase:
                        _agent.isStopped = false;
                        _repathTimer = 0f;
                        break;

                    default:
                        _agent.isStopped = true;
                        _agent.ResetPath();
                        break;
                }
            }

            OnStateChanged?.Invoke(nextState);
        }

        private void HandleDamaged(DamageInfo damageInfo)
        {
            if (CurrentState == BossState.Dead || _data == null)
            {
                return;
            }

            if (damageInfo.Source != null && _playerTarget != null && damageInfo.Source.transform.IsChildOf(_playerTarget))
            {
                _provokedByPlayerUntil = Time.time + 5.0f;
            }

            _hitFlashTimer = _hitFlashDuration;
            ApplyColor(_hitFlashColor);

            if (CurrentPhase == 1 && _health.NormalizedHealth <= _data.Phase2HealthThreshold)
            {
                EnterPhase2();
            }
        }

        private void EnterPhase2()
        {
            CurrentPhase = 2;

            if (_agent != null)
            {
                _agent.speed = _data.MoveSpeed * _data.Phase2SpeedMultiplier;
            }

            // Allow Summon Adds shortly after enraging.
            _nextSummonTime = Mathf.Min(_nextSummonTime, Time.time + 0.8f);

            if (_cameraController != null)
            {
                _cameraController.AddShake(0.35f);
            }

            OnPhaseChanged?.Invoke(CurrentPhase);
        }

        private void HandleDied()
        {
            if (CurrentState == BossState.Dead)
            {
                return;
            }

            ClearActiveTelegraph();
            TransitionTo(BossState.Dead);

            if (_agent != null)
            {
                _agent.enabled = false;
            }

            for (int i = 0; i < _colliders.Length; i++)
            {
                if (_colliders[i] != null)
                {
                    _colliders[i].enabled = false;
                }
            }

            _hitFlashTimer = 0f;
            ApplyColor(_deadColor);

            OnBossDied?.Invoke(this);

            float delay = _data != null ? _data.DestroyDelayOnDeath : 2f;
            Destroy(gameObject, delay);
        }

        private void ApplyDataSettings()
        {
            if (_data == null)
            {
                return;
            }

            _health.SetTeam(CombatTeam.Enemy);
            _health.InitializeHealth(_data.MaxHealth);

            if (_agent != null)
            {
                _agent.speed = _data.MoveSpeed;
                _agent.acceleration = _data.Acceleration;
                _agent.angularSpeed = _data.AngularSpeed;
                _agent.stoppingDistance = _data.StoppingDistance;
            }

            ApplyBaseVisualColor();
        }

        private void UpdateHitFlash()
        {
            if (CurrentState == BossState.Dead || _hitFlashTimer <= 0f)
            {
                return;
            }

            _hitFlashTimer -= Time.deltaTime;
            if (_hitFlashTimer <= 0f)
            {
                ApplyBaseVisualColor();
            }
        }

        private void ApplyBaseVisualColor()
        {
            if (_data == null)
            {
                return;
            }

            Color targetColor = CurrentPhase >= 2 ? _data.Phase2EnrageColor : _data.Phase1Color;
            ApplyColor(targetColor);
        }

        private void ApplyColor(Color color)
        {
            if (_renderers == null || _propertyBlock == null)
            {
                return;
            }

            for (int i = 0; i < _renderers.Length; i++)
            {
                if (_renderers[i] == null)
                {
                    continue;
                }

                _renderers[i].GetPropertyBlock(_propertyBlock);
                _propertyBlock.SetColor(BaseColorId, color);
                _propertyBlock.SetColor(ColorId, color);
                _renderers[i].SetPropertyBlock(_propertyBlock);
            }
        }

        private void ClearActiveTelegraph()
        {
            if (_activeTelegraph != null)
            {
                _activeTelegraph.Release();
                _activeTelegraph = null;
            }
        }

        private void ResolveSceneReferences()
        {
            if (_target == null || !IsTargetValid())
            {
                ResolveTarget();
                SelectBestTarget();
            }
            else if (CurrentState == BossState.Chase || CurrentState == BossState.Idle)
            {
                _targetEvalTimer -= Time.deltaTime;
                if (_targetEvalTimer <= 0f)
                {
                    _targetEvalTimer = 0.35f;
                    SelectBestTarget();
                }
            }

            if (_projectilePool == null)
            {
                _projectilePool = FindAnyObjectByType<ProjectilePool>();
            }

            if (_enemyPool == null)
            {
                _enemyPool = FindAnyObjectByType<EnemyPool>();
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

            Transform primaryObjective = null;
            Vector3 primaryObjectivePoint = transform.position;

            if (baseAlive)
            {
                if (playerAlive)
                {
                    float sqrDistToPlayer = (new Vector3(_playerTarget.position.x - transform.position.x, 0f, _playerTarget.position.z - transform.position.z)).sqrMagnitude;
                    if (Time.time < _provokedByPlayerUntil || sqrDistToPlayer <= 16f * 16f)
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

            // Boss breaches any tower sealing its path (PathPartial or huge detour).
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

            float dx = objectivePoint.x - transform.position.x;
            float dz = objectivePoint.z - transform.position.z;
            float straightDist = Mathf.Sqrt(dx * dx + dz * dz);
            float pathLength = CalculatePathLength(_reusablePath);

            if (straightDist > 3f && pathLength > straightDist * _detourRatioThreshold && (pathLength - straightDist) > _detourExtraMeters)
            {
                blockingTower = TowerBase.FindBestBlockingTower(transform.position, objectivePoint, blockedCorner, isPathBlocked: false);
                return blockingTower != null;
            }

            return false;
        }

        private Vector3 ResolveNavMeshDestination(Vector3 desiredPoint)
        {
            if (NavMesh.SamplePosition(desiredPoint, out NavMeshHit hit, 3.0f, NavMesh.AllAreas))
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

        private Vector3 GetAttackOrigin()
        {
            return _attackOrigin != null
                ? _attackOrigin.position
                : transform.position + Vector3.up * 1.3f + transform.forward * 0.9f;
        }

        private Vector3 GetHorizontalDirectionToTarget()
        {
            if (_target == null)
            {
                return transform.forward;
            }

            Vector3 dir = GetTargetPoint() - transform.position;
            dir.y = 0f;
            return dir.sqrMagnitude > 0.0001f ? dir.normalized : transform.forward;
        }

        private void RotateTowardTarget()
        {
            Vector3 dir = GetHorizontalDirectionToTarget();
            Quaternion targetRot = Quaternion.LookRotation(dir, Vector3.up);
            float turnSpeed = _data != null ? _data.AngularSpeed : 240f;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRot, turnSpeed * Time.deltaTime);
        }

        private void OnDrawGizmosSelected()
        {
            if (_data == null)
            {
                return;
            }

            Gizmos.color = new Color(1f, 0.2f, 0.15f, 0.65f);
            Gizmos.DrawWireSphere(transform.position, _data.SlamRadius);

            Gizmos.color = new Color(0.25f, 0.95f, 0.3f, 0.4f);
            Gizmos.DrawWireSphere(transform.position, _data.BarrageMaxRange);
        }
    }
}
