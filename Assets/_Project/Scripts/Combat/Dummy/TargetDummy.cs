using AfterDarkProtocol.Combat.StatusEffects;
using AfterDarkProtocol.Core;
using UnityEngine;

namespace AfterDarkProtocol.Combat.Dummy
{
    /// <summary>
    /// Sandbox combat dummy that reacts visually to hits, active status effects (Burn/Poison),
    /// and automatically respawns after death for continuous testing.
    /// </summary>
    [RequireComponent(typeof(HealthComponent))]
    [RequireComponent(typeof(StatusEffectHandler))]
    public class TargetDummy : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        [Header("Visual Feedback")]
        [SerializeField] private Color _baseColor = new Color(0.75f, 0.25f, 0.25f, 1f);
        [SerializeField] private Color _hitFlashColor = Color.white;
        [SerializeField, Min(0.01f)] private float _hitFlashDuration = 0.08f;

        [Header("Respawn")]
        [SerializeField, Min(0.2f)] private float _respawnDelay = 2.5f;

        private HealthComponent _healthComponent;
        private StatusEffectHandler _statusEffectHandler;
        private Renderer[] _renderers;
        private Collider[] _colliders;
        private MaterialPropertyBlock _propertyBlock;

        private float _hitFlashTimer;
        private float _respawnTimer;
        private bool _isWaitingRespawn;

        private void Awake()
        {
            _healthComponent = GetComponent<HealthComponent>();
            _statusEffectHandler = GetComponent<StatusEffectHandler>();
            _renderers = GetComponentsInChildren<Renderer>();
            _colliders = GetComponentsInChildren<Collider>();
            _propertyBlock = new MaterialPropertyBlock();

            ApplyColor(_baseColor);
        }

        private void OnEnable()
        {
            _healthComponent.OnDamaged += HandleDamaged;
            _healthComponent.OnDied += HandleDied;
            _statusEffectHandler.OnEffectApplied += HandleStatusChanged;
            _statusEffectHandler.OnEffectRemoved += HandleStatusChanged;
        }

        private void OnDisable()
        {
            _healthComponent.OnDamaged -= HandleDamaged;
            _healthComponent.OnDied -= HandleDied;
            _statusEffectHandler.OnEffectApplied -= HandleStatusChanged;
            _statusEffectHandler.OnEffectRemoved -= HandleStatusChanged;
        }

        private void Update()
        {
            if (_isWaitingRespawn)
            {
                _respawnTimer -= Time.deltaTime;
                if (_respawnTimer <= 0f)
                {
                    Respawn();
                }

                return;
            }

            if (_hitFlashTimer > 0f)
            {
                _hitFlashTimer -= Time.deltaTime;
                if (_hitFlashTimer <= 0f)
                {
                    ApplyColor(GetRestingColor());
                }
            }
        }

        private void HandleDamaged(DamageInfo damageInfo)
        {
            _hitFlashTimer = _hitFlashDuration;
            ApplyColor(_hitFlashColor);
        }

        private void HandleDied()
        {
            _isWaitingRespawn = true;
            _respawnTimer = _respawnDelay;
            _hitFlashTimer = 0f;
            SetActiveVisualsAndColliders(false);
        }

        private void HandleStatusChanged(StatusEffectInstance _)
        {
            if (!_isWaitingRespawn && _hitFlashTimer <= 0f)
            {
                ApplyColor(GetRestingColor());
            }
        }

        private void Respawn()
        {
            _isWaitingRespawn = false;
            _healthComponent.ResetHealth();
            SetActiveVisualsAndColliders(true);
            ApplyColor(_baseColor);
        }

        private Color GetRestingColor()
        {
            if (_statusEffectHandler != null && _statusEffectHandler.ActiveEffects.Count > 0)
            {
                return _statusEffectHandler.ActiveEffects[0].Data.TintColor;
            }

            return _baseColor;
        }

        private void SetActiveVisualsAndColliders(bool active)
        {
            for (int i = 0; i < _renderers.Length; i++)
            {
                _renderers[i].enabled = active;
            }

            for (int i = 0; i < _colliders.Length; i++)
            {
                _colliders[i].enabled = active;
            }
        }

        private void ApplyColor(Color color)
        {
            for (int i = 0; i < _renderers.Length; i++)
            {
                _renderers[i].GetPropertyBlock(_propertyBlock);
                _propertyBlock.SetColor(BaseColorId, color);
                _propertyBlock.SetColor(ColorId, color);
                _renderers[i].SetPropertyBlock(_propertyBlock);
            }
        }
    }
}
