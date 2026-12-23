using AfterDarkProtocol.Combat.StatusEffects;
using AfterDarkProtocol.Combat.Weapons;
using AfterDarkProtocol.Core;
using UnityEngine;

namespace AfterDarkProtocol.Player
{
    /// <summary>
    /// Temporary sandbox death/respawn & hit-feedback handler for the Player.
    /// Allows continuous combat testing until a dedicated UI/Game Over flow is added.
    /// </summary>
    [RequireComponent(typeof(HealthComponent))]
    public class PlayerSandboxRespawn : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        [Header("Respawn Settings")]
        [SerializeField] private bool _autoRespawnEnabled = false;
        [SerializeField, Min(0.2f)] private float _respawnDelay = 2f;

        [Header("Damage Feedback")]
        [SerializeField] private Color _hitFlashColor = new Color(1f, 0.25f, 0.25f, 1f);
        [SerializeField, Min(0.01f)] private float _hitFlashDuration = 0.1f;

        private HealthComponent _health;
        private StatusEffectHandler _statusEffects;
        private CharacterController _characterController;
        private PlayerMovement _movement;
        private PlayerDash _dash;
        private WeaponController _weaponController;
        private Renderer[] _renderers;
        private MaterialPropertyBlock _propertyBlock;

        private Vector3 _spawnPosition;
        private Color _defaultColor = Color.white;
        private float _hitFlashTimer;
        private float _respawnTimer;
        private bool _isRespawning;

        private void Awake()
        {
            _health = GetComponent<HealthComponent>();
            _statusEffects = GetComponent<StatusEffectHandler>();
            _characterController = GetComponent<CharacterController>();
            _movement = GetComponent<PlayerMovement>();
            _dash = GetComponent<PlayerDash>();
            _weaponController = GetComponent<WeaponController>();
            _renderers = GetComponentsInChildren<Renderer>();
            _propertyBlock = new MaterialPropertyBlock();

            _spawnPosition = transform.position;
            if (_renderers.Length > 0 && _renderers[0].sharedMaterial != null)
            {
                Material mat = _renderers[0].sharedMaterial;
                if (mat.HasProperty(BaseColorId)) _defaultColor = mat.GetColor(BaseColorId);
                else if (mat.HasProperty(ColorId)) _defaultColor = mat.GetColor(ColorId);
            }
        }

        private void OnEnable()
        {
            _health.OnDamaged += HandleDamaged;
            _health.OnDied += HandleDied;

            if (_statusEffects != null)
            {
                _statusEffects.OnEffectApplied += HandleStatusChanged;
                _statusEffects.OnEffectRemoved += HandleStatusChanged;
            }
        }

        private void OnDisable()
        {
            _health.OnDamaged -= HandleDamaged;
            _health.OnDied -= HandleDied;

            if (_statusEffects != null)
            {
                _statusEffects.OnEffectApplied -= HandleStatusChanged;
                _statusEffects.OnEffectRemoved -= HandleStatusChanged;
            }
        }

        private void Update()
        {
            if (_isRespawning)
            {
                _respawnTimer -= Time.deltaTime;
                if (_respawnTimer <= 0f)
                {
                    CompleteRespawn();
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

        private void HandleDamaged(DamageInfo _)
        {
            if (_isRespawning)
            {
                return;
            }

            _hitFlashTimer = _hitFlashDuration;
            ApplyColor(_hitFlashColor);
        }

        private void HandleDied()
        {
            _hitFlashTimer = 0f;
            SetGameplayEnabled(false);

            if (!_autoRespawnEnabled)
            {
                return;
            }

            _isRespawning = true;
            _respawnTimer = _respawnDelay;
            SetRenderersVisible(false);
        }

        private void HandleStatusChanged(StatusEffectInstance _)
        {
            if (!_isRespawning && _hitFlashTimer <= 0f)
            {
                ApplyColor(GetRestingColor());
            }
        }

        private void CompleteRespawn()
        {
            _isRespawning = false;

            if (_characterController != null)
            {
                _characterController.enabled = false;
                transform.position = _spawnPosition;
                _characterController.enabled = true;
            }
            else
            {
                transform.position = _spawnPosition;
            }

            if (_statusEffects != null)
            {
                _statusEffects.ClearAllEffects();
            }

            _health.ResetHealth();
            SetRenderersVisible(true);
            SetGameplayEnabled(true);
            ApplyColor(_defaultColor);
        }

        private void SetGameplayEnabled(bool enabledState)
        {
            if (_movement != null) _movement.enabled = enabledState;
            if (_dash != null) _dash.enabled = enabledState;
            if (_weaponController != null) _weaponController.enabled = enabledState;
        }

        private void SetRenderersVisible(bool visible)
        {
            for (int i = 0; i < _renderers.Length; i++)
            {
                _renderers[i].enabled = visible;
            }
        }

        private Color GetRestingColor()
        {
            if (_statusEffects != null && _statusEffects.ActiveEffects.Count > 0)
            {
                return _statusEffects.ActiveEffects[0].Data.TintColor;
            }

            return _defaultColor;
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
