using System;
using AfterDarkProtocol.Core;
using AfterDarkProtocol.Enemies.Attacks;
using AfterDarkProtocol.Player;
using UnityEngine;

namespace AfterDarkProtocol.Towers
{
    /// <summary>
    /// Central fortified Command Core that the player and towers must defend.
    /// Provides central safe lighting, accurate surface targeting (<see cref="ITargetable"/>),
    /// player respawn anchoring, and critical/destruction visual feedback.
    /// </summary>
    [RequireComponent(typeof(HealthComponent))]
    public class BaseCore : MonoBehaviour, ITargetable
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        [Header("Configuration")]
        [SerializeField] private BaseCoreDataSO _data;

        [Header("References")]
        [SerializeField] private Light _baseLight;
        [SerializeField] private Transform _playerRespawnPoint;
        [SerializeField] private Renderer[] _coreRenderers;
        [SerializeField] private TopDownCameraController _cameraController;

        private HealthComponent _health;
        private Collider[] _colliders;
        private MaterialPropertyBlock _propertyBlock;

        private Color _defaultCoreColor = new Color(0.28f, 0.86f, 0.96f, 1f);
        private float _hitFlashTimer;
        private bool _isCritical;

        public BaseCoreDataSO Data => _data;
        public HealthComponent Health => _health;
        public Transform Transform => transform;
        public bool IsAlive => _health != null && _health.IsAlive;
        public bool IsTargetAlive => IsAlive;
        public bool IsCritical => _isCritical;
        public float VisionRadius => _data != null ? _data.VisionRadius : 18f;
        public float PlayerRespawnDuration => _data != null ? _data.PlayerRespawnDuration : 6.0f;
        public float RespawnInvulnerabilityDuration => _data != null ? _data.RespawnInvulnerabilityDuration : 1.5f;

        public event Action<DamageInfo> OnBaseDamaged;
        public event Action<bool> OnBaseCriticalStateChanged;
        public event Action OnBaseDestroyed;

        private void Awake()
        {
            _health = GetComponent<HealthComponent>();
            _colliders = GetComponentsInChildren<Collider>();
            _propertyBlock = new MaterialPropertyBlock();

            if (_coreRenderers == null || _coreRenderers.Length == 0)
            {
                _coreRenderers = GetComponentsInChildren<Renderer>();
            }

            if (_cameraController == null)
            {
                _cameraController = Camera.main != null
                    ? Camera.main.GetComponent<TopDownCameraController>()
                    : FindAnyObjectByType<TopDownCameraController>();
            }

            _health.SetTeam(CombatTeam.Player);
            if (_data != null)
            {
                _health.InitializeHealth(_data.MaxHealth);
                _defaultCoreColor = _data.NormalLightColor;
            }

            ConfigureLight();
            ApplyCoreColor(_defaultCoreColor, emissionIntensity: 1.4f);
        }

        private void OnEnable()
        {
            _health.OnDamaged += HandleDamaged;
            _health.OnHealthChanged += HandleHealthChanged;
            _health.OnDied += HandleDied;
        }

        private void OnDisable()
        {
            _health.OnDamaged -= HandleDamaged;
            _health.OnHealthChanged -= HandleHealthChanged;
            _health.OnDied -= HandleDied;
        }

        private void Update()
        {
            if (!IsAlive)
            {
                return;
            }

            if (_hitFlashTimer > 0f)
            {
                _hitFlashTimer -= Time.deltaTime;
                if (_hitFlashTimer <= 0f)
                {
                    Color resting = _isCritical && _data != null ? _data.CriticalLightColor : _defaultCoreColor;
                    ApplyCoreColor(resting, emissionIntensity: _isCritical ? 1.8f : 1.4f);
                }
            }

            if (_isCritical && _baseLight != null && _data != null)
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * _data.CriticalPulseSpeed);
                _baseLight.color = Color.Lerp(_data.CriticalLightColor * 0.65f, _data.CriticalLightColor, pulse);
                _baseLight.intensity = Mathf.Lerp(_data.CriticalLightIntensity * 0.65f, _data.CriticalLightIntensity, pulse);
            }
        }

        public Vector3 GetPlayerRespawnPosition()
        {
            if (_playerRespawnPoint != null)
            {
                return _playerRespawnPoint.position;
            }

            return transform.position + new Vector3(0f, 0.06f, -6f);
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

        private void ConfigureLight()
        {
            if (_baseLight == null || _data == null)
            {
                return;
            }

            _baseLight.enabled = true;
            _baseLight.color = _data.NormalLightColor;
            _baseLight.intensity = _data.NormalLightIntensity;
            _baseLight.range = _data.VisionRadius;
        }

        private void HandleDamaged(DamageInfo damageInfo)
        {
            if (_data != null)
            {
                _hitFlashTimer = _data.HitFlashDuration;
                ApplyCoreColor(_data.HitFlashColor, emissionIntensity: 2.2f);

                if (_cameraController != null && _data.DamagedCameraShake > 0f)
                {
                    _cameraController.AddShake(_data.DamagedCameraShake);
                }
            }

            OnBaseDamaged?.Invoke(damageInfo);
        }

        private void HandleHealthChanged(float current, float max)
        {
            if (_data == null || max <= 0f)
            {
                return;
            }

            bool nowCritical = current > 0f && (current / max) <= _data.CriticalHealthThreshold;
            if (nowCritical != _isCritical)
            {
                _isCritical = nowCritical;
                if (!_isCritical)
                {
                    ConfigureLight();
                    ApplyCoreColor(_defaultCoreColor, emissionIntensity: 1.4f);
                }

                OnBaseCriticalStateChanged?.Invoke(_isCritical);
            }
        }

        private void HandleDied()
        {
            _hitFlashTimer = 0f;
            _isCritical = false;

            if (_baseLight != null)
            {
                _baseLight.enabled = false;
            }

            ApplyCoreColor(new Color(0.15f, 0.15f, 0.15f, 1f), emissionIntensity: 0f);

            float blastRadius = _data != null ? _data.DestroyedExplosionRadius : 6.5f;
            Color blastColor = _data != null ? _data.CriticalLightColor : new Color(1f, 0.25f, 0.15f, 1f);
            ExplosionVisualEffect.Spawn(transform.position + Vector3.up * 1.2f, blastRadius, blastColor, 0.55f);

            if (_cameraController != null && _data != null && _data.DestroyedCameraShake > 0f)
            {
                _cameraController.AddShake(_data.DestroyedCameraShake);
            }

            OnBaseDestroyed?.Invoke();
        }

        private void ApplyCoreColor(Color color, float emissionIntensity = 1.4f)
        {
            if (_coreRenderers == null || _propertyBlock == null)
            {
                return;
            }

            Color emission = emissionIntensity > 0f ? color * emissionIntensity : Color.black;

            for (int i = 0; i < _coreRenderers.Length; i++)
            {
                if (_coreRenderers[i] == null)
                {
                    continue;
                }

                _coreRenderers[i].GetPropertyBlock(_propertyBlock);
                _propertyBlock.SetColor(BaseColorId, color);
                _propertyBlock.SetColor(ColorId, color);
                _propertyBlock.SetColor(EmissionColorId, emission);
                _coreRenderers[i].SetPropertyBlock(_propertyBlock);
            }
        }

        private void OnDrawGizmosSelected()
        {
            float radius = _data != null ? _data.VisionRadius : 18f;
            Gizmos.color = new Color(0.28f, 0.86f, 0.96f, 0.45f);
            Gizmos.DrawWireSphere(transform.position, radius);

            if (_playerRespawnPoint != null)
            {
                Gizmos.color = Color.green;
                Gizmos.DrawWireSphere(_playerRespawnPoint.position, 0.6f);
            }
        }
    }
}
