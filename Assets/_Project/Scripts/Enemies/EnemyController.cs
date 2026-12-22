using System;
using AfterDarkProtocol.Combat.Projectiles;
using AfterDarkProtocol.Combat.StatusEffects;
using AfterDarkProtocol.Core;
using AfterDarkProtocol.Player;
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

        private readonly RaycastHit[] _losHitBuffer = new RaycastHit[16];

        private NavMeshAgent _agent;
        private HealthComponent _health;
        private Collider[] _colliders;

        private Transform _target;
        private IDamageable _targetDamageable;
        private ProjectilePool _projectilePool;
        private TopDownCameraController _cameraController;

        private float _repathTimer;
        private float _losCheckTimer;
        private float _nextAttackTime;
        private bool _hasLineOfSight = true;

        public EnemyDataSO Data => _data;
        public EnemyState CurrentState { get; private set; } = EnemyState.Idle;
        public Transform Target => _target;

        public event Action<EnemyState> OnStateChanged;
        public event Action OnEnemyAttacked;
        public event Action<EnemyController> OnEnemyDied;

        private void Awake()
        {
            _agent = GetComponent<NavMeshAgent>();
            _health = GetComponent<HealthComponent>();
            _colliders = GetComponentsInChildren<Collider>();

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
            ResolveSceneReferences();

            if (_data != null && _data.AggroMode == EnemyAggroMode.AlwaysChase && IsTargetValid())
            {
                TransitionTo(EnemyState.Chase);
            }
            else
            {
                TransitionTo(EnemyState.Idle);
            }
        }

        private void Update()
        {
            if (_data == null || CurrentState == EnemyState.Dead)
            {
                return;
            }

            if (_target == null)
            {
                ResolveTarget();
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
                _target = target;
                _targetDamageable = target.GetComponentInParent<IDamageable>();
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

            if (_data.AggroMode == EnemyAggroMode.AlwaysChase)
            {
                TransitionTo(EnemyState.Chase);
                return;
            }

            float sqrDist = GetHorizontalSqrDistance(_target.position);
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

            float sqrDist = GetHorizontalSqrDistance(_target.position);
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
                _agent.SetDestination(_target.position);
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
            float sqrDist = GetHorizontalSqrDistance(_target.position);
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

            if (_data.AggroOnDamaged && CurrentState == EnemyState.Idle)
            {
                Transform attacker = damageInfo.Source != null ? damageInfo.Source.transform : _target;
                ForceAggro(attacker);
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
            Destroy(gameObject, delay);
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
                cameraController: _cameraController);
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
            Vector3 targetPoint = _target.position + Vector3.up * 1f;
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
            PlayerInputHandler player = FindAnyObjectByType<PlayerInputHandler>();
            if (player != null)
            {
                _target = player.transform;
                _targetDamageable = player.GetComponent<IDamageable>();
            }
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
            Vector3 dir = _target.position - transform.position;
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
