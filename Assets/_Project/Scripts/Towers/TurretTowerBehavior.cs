using AfterDarkProtocol.Combat.Projectiles;
using AfterDarkProtocol.Core;
using UnityEngine;

namespace AfterDarkProtocol.Towers
{
    /// <summary>
    /// Autonomous DPS turret behavior: scans for hostile <see cref="IDamageable"/> targets
    /// with zero-GC Physics.OverlapSphereNonAlloc, verifies line-of-sight against cover walls,
    /// rotates its turret head smoothly, and fires pooled projectiles via <see cref="ProjectilePool"/>.
    /// </summary>
    [RequireComponent(typeof(TowerBase))]
    public class TurretTowerBehavior : MonoBehaviour
    {
        [Header("Turret References")]
        [SerializeField] private Transform _turretHead;
        [SerializeField] private Transform _muzzlePoint;
        [SerializeField] private ProjectilePool _projectilePool;

        [Header("Targeting Settings")]
        [SerializeField, Min(0.05f)] private float _scanInterval = 0.15f;
        [SerializeField] private LayerMask _enemyLayerMask = ~0;
        [SerializeField] private LayerMask _obstacleLayerMask = ~0;
        [SerializeField, Range(2f, 35f)] private float _fireAlignmentAngle = 14f;

        private readonly Collider[] _scanBuffer = new Collider[48];
        private TowerBase _towerBase;
        private Transform _currentTarget;
        private IDamageable _currentTargetDamageable;
        private float _scanTimer;
        private float _nextFireTime;

        private void Awake()
        {
            _towerBase = GetComponent<TowerBase>();
            if (_projectilePool == null)
            {
                _projectilePool = FindAnyObjectByType<ProjectilePool>();
            }

            if (_turretHead == null)
            {
                _turretHead = transform;
            }

            if (_muzzlePoint == null)
            {
                _muzzlePoint = _turretHead;
            }

            int enemyLayer = LayerMask.NameToLayer("Enemy");
            if (enemyLayer >= 0 && _enemyLayerMask.value == ~0)
            {
                _enemyLayerMask = 1 << enemyLayer;
            }

            int obstacleLayer = LayerMask.NameToLayer("Obstacle");
            if (obstacleLayer >= 0 && _obstacleLayerMask.value == ~0)
            {
                _obstacleLayerMask = 1 << obstacleLayer;
            }
        }

        private void Update()
        {
            if (_towerBase == null || !_towerBase.IsAlive || _towerBase.Data == null)
            {
                return;
            }

            _scanTimer -= Time.deltaTime;
            if (_scanTimer <= 0f || !IsCurrentTargetValid())
            {
                _scanTimer = _scanInterval;
                AcquireBestTarget();
            }

            if (_currentTarget == null)
            {
                return;
            }

            Vector3 aimDir = _currentTarget.position - _turretHead.position;
            aimDir.y = 0f;
            if (aimDir.sqrMagnitude < 0.0001f)
            {
                return;
            }

            Quaternion targetRot = Quaternion.LookRotation(aimDir.normalized, Vector3.up);
            _turretHead.rotation = Quaternion.RotateTowards(
                _turretHead.rotation,
                targetRot,
                _towerBase.Data.TurnSpeed * Time.deltaTime);

            float angle = Vector3.Angle(_turretHead.forward, aimDir.normalized);
            if (angle <= _fireAlignmentAngle && Time.time >= _nextFireTime)
            {
                FireAtTarget(aimDir.normalized);
            }
        }

        private void AcquireBestTarget()
        {
            float range = _towerBase.Data.AttackRange;
            int hitCount = Physics.OverlapSphereNonAlloc(
                transform.position,
                range,
                _scanBuffer,
                _enemyLayerMask,
                QueryTriggerInteraction.Ignore);

            // Fallback to all layers if enemy prefabs have not been assigned to the Enemy layer yet.
            if (hitCount == 0 && _enemyLayerMask.value != ~0)
            {
                hitCount = Physics.OverlapSphereNonAlloc(
                    transform.position,
                    range,
                    _scanBuffer,
                    ~0,
                    QueryTriggerInteraction.Ignore);
            }

            Transform bestTarget = null;
            IDamageable bestDamageable = null;
            float bestSqrDist = float.MaxValue;

            for (int i = 0; i < hitCount; i++)
            {
                Collider col = _scanBuffer[i];
                if (col == null || col.transform.IsChildOf(transform))
                {
                    continue;
                }

                IDamageable damageable = col.GetComponentInParent<IDamageable>();
                if (damageable == null || !damageable.IsAlive || damageable.Team != CombatTeam.Enemy)
                {
                    continue;
                }

                Transform candidate = col.transform.root != null && damageable is Component comp
                    ? comp.transform
                    : col.transform;

                float sqrDist = GetHorizontalSqrDistance(candidate.position);
                if (sqrDist >= bestSqrDist)
                {
                    continue;
                }

                if (!HasClearLineOfSight(candidate.position))
                {
                    continue;
                }

                bestSqrDist = sqrDist;
                bestTarget = candidate;
                bestDamageable = damageable;
            }

            _currentTarget = bestTarget;
            _currentTargetDamageable = bestDamageable;
        }

        private bool IsCurrentTargetValid()
        {
            if (_currentTarget == null || !_currentTarget.gameObject.activeInHierarchy)
            {
                return false;
            }

            if (_currentTargetDamageable == null || !_currentTargetDamageable.IsAlive)
            {
                return false;
            }

            float range = _towerBase.Data.AttackRange;
            if (GetHorizontalSqrDistance(_currentTarget.position) > range * range)
            {
                return false;
            }

            return HasClearLineOfSight(_currentTarget.position);
        }

        private bool HasClearLineOfSight(Vector3 targetPos)
        {
            Vector3 origin = _muzzlePoint.position;
            Vector3 dest = new Vector3(targetPos.x, Mathf.Max(origin.y, 1.0f), targetPos.z);
            Vector3 delta = dest - origin;
            float dist = delta.magnitude;
            if (dist < 0.1f)
            {
                return true;
            }

            return !Physics.Raycast(origin, delta / dist, dist, _obstacleLayerMask, QueryTriggerInteraction.Ignore);
        }

        private void FireAtTarget(Vector3 fireDir)
        {
            if (_projectilePool == null)
            {
                _projectilePool = FindAnyObjectByType<ProjectilePool>();
            }

            ProjectileDataSO projData = _towerBase.Data.ProjectileData;
            if (_projectilePool == null || projData == null)
            {
                return;
            }

            _projectilePool.Spawn(
                projData,
                _muzzlePoint.position,
                fireDir,
                _towerBase.Data.Damage,
                gameObject);

            float fireRate = Mathf.Max(0.1f, _towerBase.Data.FireRate);
            _nextFireTime = Time.time + (1f / fireRate);
        }

        private float GetHorizontalSqrDistance(Vector3 otherPos)
        {
            float dx = otherPos.x - transform.position.x;
            float dz = otherPos.z - transform.position.z;
            return dx * dx + dz * dz;
        }
    }
}
