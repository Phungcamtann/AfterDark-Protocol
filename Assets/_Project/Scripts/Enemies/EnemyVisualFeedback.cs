using AfterDarkProtocol.Combat.StatusEffects;
using AfterDarkProtocol.Core;
using UnityEngine;

namespace AfterDarkProtocol.Enemies
{
    /// <summary>
    /// Handles visual feedback for enemies (base archetype color, hit flash, active status tint,
    /// and darkened death tint) via MaterialPropertyBlock with zero material leaks.
    /// </summary>
    [RequireComponent(typeof(EnemyController))]
    [RequireComponent(typeof(HealthComponent))]
    [RequireComponent(typeof(StatusEffectHandler))]
    public class EnemyVisualFeedback : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        [Header("Feedback Settings")]
        [SerializeField] private Color _hitFlashColor = Color.white;
        [SerializeField, Min(0.01f)] private float _hitFlashDuration = 0.08f;
        [SerializeField] private Color _deadColor = new Color(0.15f, 0.15f, 0.15f, 1f);

        private EnemyController _controller;
        private HealthComponent _health;
        private StatusEffectHandler _statusEffects;
        private Renderer[] _renderers;
        private MaterialPropertyBlock _propertyBlock;

        private Color _baseColor = new Color(0.65f, 0.18f, 0.22f, 1f);
        private float _hitFlashTimer;
        private bool _isDead;

        private void Awake()
        {
            _controller = GetComponent<EnemyController>();
            _health = GetComponent<HealthComponent>();
            _statusEffects = GetComponent<StatusEffectHandler>();
            _renderers = GetComponentsInChildren<Renderer>();
            _propertyBlock = new MaterialPropertyBlock();

            if (_controller.Data != null)
            {
                _baseColor = _controller.Data.BaseColor;
            }

            ApplyColor(_baseColor);
        }

        private void OnEnable()
        {
            _controller.OnEnemySpawned += HandleEnemySpawned;
            _health.OnDamaged += HandleDamaged;
            _health.OnDied += HandleDied;
            _statusEffects.OnEffectApplied += HandleStatusChanged;
            _statusEffects.OnEffectRemoved += HandleStatusChanged;
        }

        private void OnDisable()
        {
            _controller.OnEnemySpawned -= HandleEnemySpawned;
            _health.OnDamaged -= HandleDamaged;
            _health.OnDied -= HandleDied;
            _statusEffects.OnEffectApplied -= HandleStatusChanged;
            _statusEffects.OnEffectRemoved -= HandleStatusChanged;
        }

        public void ResetVisuals()
        {
            _isDead = false;
            _hitFlashTimer = 0f;

            if (_controller != null && _controller.Data != null)
            {
                _baseColor = _controller.Data.BaseColor;
            }

            ApplyColor(_baseColor);
        }

        private void HandleEnemySpawned(EnemyController _)
        {
            ResetVisuals();
        }

        private void Update()
        {
            if (_isDead || _hitFlashTimer <= 0f)
            {
                return;
            }

            _hitFlashTimer -= Time.deltaTime;
            if (_hitFlashTimer <= 0f)
            {
                ApplyColor(GetRestingColor());
            }
        }

        private void HandleDamaged(DamageInfo _)
        {
            if (_isDead)
            {
                return;
            }

            _hitFlashTimer = _hitFlashDuration;
            ApplyColor(_hitFlashColor);
        }

        private void HandleDied()
        {
            _isDead = true;
            _hitFlashTimer = 0f;
            ApplyColor(_deadColor);
        }

        private void HandleStatusChanged(StatusEffectInstance _)
        {
            if (!_isDead && _hitFlashTimer <= 0f)
            {
                ApplyColor(GetRestingColor());
            }
        }

        private Color GetRestingColor()
        {
            if (_statusEffects != null && _statusEffects.ActiveEffects.Count > 0)
            {
                return _statusEffects.ActiveEffects[0].Data.TintColor;
            }

            return _baseColor;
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
