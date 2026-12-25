using System;
using AfterDarkProtocol.Core;
using AfterDarkProtocol.Enemies.Attacks;
using UnityEngine;
using UnityEngine.AI;

namespace AfterDarkProtocol.Towers
{
    /// <summary>
    /// Base runtime component for all player-built defensive structures (Turret, Light, Barricade).
    /// Handles HealthComponent team setup, ITargetable surface lookup, NavMeshObstacle carving,
    /// hit-flash feedback, repair, selling, and destruction cleanup.
    /// </summary>
    [RequireComponent(typeof(HealthComponent))]
    public class TowerBase : MonoBehaviour, ITargetable
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        [Header("Configuration")]
        [SerializeField] private TowerDataSO _data;

        [Header("Optional Components")]
        [SerializeField] private NavMeshObstacle _navMeshObstacle;
        [SerializeField] private Light _towerLight;

        private HealthComponent _health;
        private Collider[] _colliders;
        private Renderer[] _renderers;
        private Color[] _defaultColors;
        private MaterialPropertyBlock _propertyBlock;

        private float _hitFlashTimer;
        private bool _isSold;

        public TowerDataSO Data => _data;
        public HealthComponent Health => _health;
        public Transform Transform => transform;
        public bool IsAlive => _health != null && _health.IsAlive && !_isSold;
        public bool IsTargetAlive => IsAlive;
        public bool NeedsRepair => _health != null && _health.IsAlive && _health.CurrentHealth < _health.MaxHealth - 0.5f;
        public int CurrentRepairCost => _data != null && _health != null
            ? _data.CalculateRepairCost(_health.MaxHealth - _health.CurrentHealth)
            : 0;
        public int SellRefundAmount => _data != null ? _data.SellRefundAmount : 0;

        public event Action<TowerBase, DamageInfo> OnTowerDamaged;
        public event Action<TowerBase> OnTowerRepaired;
        public event Action<TowerBase> OnTowerSold;
        public event Action<TowerBase> OnTowerDestroyed;

        private void Awake()
        {
            _health = GetComponent<HealthComponent>();
            _colliders = GetComponentsInChildren<Collider>();
            _renderers = GetComponentsInChildren<Renderer>();
            _propertyBlock = new MaterialPropertyBlock();

            if (_navMeshObstacle == null)
            {
                _navMeshObstacle = GetComponent<NavMeshObstacle>();
            }

            if (_towerLight == null)
            {
                _towerLight = GetComponentInChildren<Light>(true);
            }

            CacheDefaultColors();
            ApplyDataConfiguration();
        }

        private void OnEnable()
        {
            if (_health != null)
            {
                _health.OnDamaged += HandleDamaged;
                _health.OnDied += HandleDied;
            }
        }

        private void OnDisable()
        {
            if (_health != null)
            {
                _health.OnDamaged -= HandleDamaged;
                _health.OnDied -= HandleDied;
            }
        }

        private void Update()
        {
            if (_hitFlashTimer > 0f)
            {
                _hitFlashTimer -= Time.deltaTime;
                if (_hitFlashTimer <= 0f)
                {
                    RestoreDefaultColors();
                }
            }
        }

        /// <summary>
        /// Called by <see cref="TowerPlacementSystem"/> immediately after spawning a placed tower.
        /// </summary>
        public void InitializePlaced(TowerDataSO data)
        {
            if (data != null)
            {
                _data = data;
                ApplyDataConfiguration();
            }

            if (_navMeshObstacle != null)
            {
                _navMeshObstacle.enabled = true;
                _navMeshObstacle.carving = true;
                _navMeshObstacle.carveOnlyStationary = true;
            }
        }

        public Vector3 GetClosestPoint(Vector3 fromPosition)
        {
            if (_colliders == null || _colliders.Length == 0)
            {
                return transform.position;
            }

            Vector3 bestPoint = transform.position;
            float bestSqrDist = float.MaxValue;

            for (int i = 0; i < _colliders.Length; i++)
            {
                Collider col = _colliders[i];
                if (col == null || !col.enabled)
                {
                    continue;
                }

                Vector3 candidate = col.ClosestPoint(fromPosition);
                float sqrDist = (candidate - fromPosition).sqrMagnitude;
                if (sqrDist < bestSqrDist)
                {
                    bestSqrDist = sqrDist;
                    bestPoint = candidate;
                }
            }

            return bestPoint;
        }

        public void RepairFull()
        {
            if (!IsAlive)
            {
                return;
            }

            _health.ResetHealth();
            RestoreDefaultColors();
            OnTowerRepaired?.Invoke(this);
        }

        public void Sell()
        {
            if (_isSold)
            {
                return;
            }

            _isSold = true;
            OnTowerSold?.Invoke(this);
            Destroy(gameObject);
        }

        private void ApplyDataConfiguration()
        {
            if (_health != null)
            {
                _health.SetTeam(CombatTeam.Player);
                if (_data != null)
                {
                    _health.InitializeHealth(_data.MaxHealth);
                }
            }

            if (_towerLight != null && _data != null)
            {
                _towerLight.color = _data.LightColor;
                _towerLight.intensity = _data.LightIntensity;
                if (_data.VisionRadius > 0f)
                {
                    _towerLight.range = _data.VisionRadius;
                }
            }
        }

        private void HandleDamaged(DamageInfo damageInfo)
        {
            if (_data != null)
            {
                _hitFlashTimer = _data.HitFlashDuration;
                ApplyTintColor(_data.HitFlashColor);
            }

            OnTowerDamaged?.Invoke(this, damageInfo);
        }

        private void HandleDied()
        {
            if (_isSold)
            {
                return;
            }

            if (_towerLight != null)
            {
                _towerLight.enabled = false;
            }

            ExplosionVisualEffect.Spawn(transform.position + Vector3.up * 0.8f, 2.2f, new Color(1f, 0.45f, 0.15f, 1f), 0.3f);
            OnTowerDestroyed?.Invoke(this);
            Destroy(gameObject);
        }

        private void CacheDefaultColors()
        {
            _defaultColors = new Color[_renderers.Length];
            for (int i = 0; i < _renderers.Length; i++)
            {
                Color c = Color.white;
                Material mat = _renderers[i] != null ? _renderers[i].sharedMaterial : null;
                if (mat != null)
                {
                    if (mat.HasProperty(BaseColorId)) c = mat.GetColor(BaseColorId);
                    else if (mat.HasProperty(ColorId)) c = mat.GetColor(ColorId);
                }
                _defaultColors[i] = c;
            }
        }

        private void ApplyTintColor(Color color)
        {
            for (int i = 0; i < _renderers.Length; i++)
            {
                if (_renderers[i] == null) continue;
                _renderers[i].GetPropertyBlock(_propertyBlock);
                _propertyBlock.SetColor(BaseColorId, color);
                _propertyBlock.SetColor(ColorId, color);
                _renderers[i].SetPropertyBlock(_propertyBlock);
            }
        }

        private void RestoreDefaultColors()
        {
            for (int i = 0; i < _renderers.Length; i++)
            {
                if (_renderers[i] == null) continue;
                _renderers[i].GetPropertyBlock(_propertyBlock);
                _propertyBlock.SetColor(BaseColorId, _defaultColors[i]);
                _propertyBlock.SetColor(ColorId, _defaultColors[i]);
                _renderers[i].SetPropertyBlock(_propertyBlock);
            }
        }

        private void OnDrawGizmosSelected()
        {
            if (_data == null)
            {
                return;
            }

            Gizmos.color = new Color(0.25f, 0.9f, 0.5f, 0.4f);
            Gizmos.matrix = Matrix4x4.TRS(transform.position + Vector3.up * (_data.FootprintSize.y * 0.5f), transform.rotation, Vector3.one);
            Gizmos.DrawWireCube(Vector3.zero, _data.FootprintSize);
            Gizmos.matrix = Matrix4x4.identity;

            if (_data.PreviewRangeRadius > 0f)
            {
                Gizmos.color = _data.TowerType == TowerType.Turret
                    ? new Color(1f, 0.65f, 0.1f, 0.45f)
                    : new Color(0.3f, 0.85f, 1f, 0.45f);
                Gizmos.DrawWireSphere(transform.position, _data.PreviewRangeRadius);
            }
        }
    }
}
