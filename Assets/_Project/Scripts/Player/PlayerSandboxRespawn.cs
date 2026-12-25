using System;
using AfterDarkProtocol.Combat.StatusEffects;
using AfterDarkProtocol.Combat.Weapons;
using AfterDarkProtocol.Core;
using AfterDarkProtocol.Towers;
using UnityEngine;

namespace AfterDarkProtocol.Player
{
    /// <summary>
    /// Handles player hit-flash, status tinting, and GDD V2 respawn rules: when the player dies
    /// while the <see cref="BaseCore"/> is still standing, the player respawns at the Base Core
    /// after the configured countdown (default 6 seconds) with brief spawn invulnerability.
    /// </summary>
    [RequireComponent(typeof(HealthComponent))]
    public class PlayerSandboxRespawn : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        [Header("Respawn Settings")]
        [SerializeField] private bool _respawnAtBaseEnabled = true;
        [SerializeField, Min(0.5f)] private float _fallbackRespawnDelay = 6.0f;
        [SerializeField, Min(0f)] private float _fallbackInvulnerabilityDuration = 1.5f;
        [SerializeField] private BaseCore _baseCore;

        [Header("Damage Feedback")]
        [SerializeField] private Color _hitFlashColor = new Color(1f, 0.25f, 0.25f, 1f);
        [SerializeField, Min(0.01f)] private float _hitFlashDuration = 0.1f;

        private HealthComponent _health;
        private StatusEffectHandler _statusEffects;
        private CharacterController _characterController;
        private PlayerMovement _movement;
        private PlayerDash _dash;
        private PlayerFlashlight _flashlight;
        private WeaponController _weaponController;
        private Renderer[] _renderers;
        private MaterialPropertyBlock _propertyBlock;

        private Vector3 _initialSpawnPosition;
        private Color _defaultColor = Color.white;
        private float _hitFlashTimer;
        private float _respawnTimer;
        private float _respawnDuration;
        private float _invulnerabilityTimer;
        private bool _isRespawning;
        private bool _wasFlashlightOnBeforeDeath = true;

        public bool IsRespawning => _isRespawning;
        public float RespawnRemaining => _respawnTimer;
        public float RespawnDuration => _respawnDuration;

        public event Action<float> OnRespawnStarted;
        public event Action<float, float> OnRespawnProgressChanged;
        public event Action OnRespawnCompleted;

        private void Awake()
        {
            _health = GetComponent<HealthComponent>();
            _statusEffects = GetComponent<StatusEffectHandler>();
            _characterController = GetComponent<CharacterController>();
            _movement = GetComponent<PlayerMovement>();
            _dash = GetComponent<PlayerDash>();
            _flashlight = GetComponent<PlayerFlashlight>();
            _weaponController = GetComponent<WeaponController>();
            _renderers = GetComponentsInChildren<Renderer>();
            _propertyBlock = new MaterialPropertyBlock();

            if (_baseCore == null)
            {
                _baseCore = FindAnyObjectByType<BaseCore>();
            }

            _initialSpawnPosition = transform.position;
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

            if (_baseCore != null)
            {
                _baseCore.OnBaseDestroyed += HandleBaseDestroyed;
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

            if (_baseCore != null)
            {
                _baseCore.OnBaseDestroyed -= HandleBaseDestroyed;
            }
        }

        private void Update()
        {
            if (_invulnerabilityTimer > 0f)
            {
                _invulnerabilityTimer -= Time.deltaTime;
                if (_invulnerabilityTimer <= 0f)
                {
                    _health.IsInvulnerable = false;
                }
            }

            if (_isRespawning)
            {
                _respawnTimer = Mathf.Max(0f, _respawnTimer - Time.deltaTime);
                OnRespawnProgressChanged?.Invoke(_respawnTimer, _respawnDuration);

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

            if (_flashlight != null)
            {
                _wasFlashlightOnBeforeDeath = _flashlight.IsOn;
                _flashlight.SetEnabled(false);
            }

            // Only respawn if enabled AND the BaseCore is still alive (or no BaseCore exists in legacy test scenes).
            bool canRespawn = _respawnAtBaseEnabled && (_baseCore == null || _baseCore.IsAlive);
            if (!canRespawn)
            {
                return;
            }

            if (_isRespawning)
            {
                return;
            }

            _respawnDuration = _baseCore != null ? _baseCore.PlayerRespawnDuration : _fallbackRespawnDelay;
            _respawnTimer = _respawnDuration;
            _isRespawning = true;
            SetRenderersVisible(false);

            OnRespawnStarted?.Invoke(_respawnDuration);
            OnRespawnProgressChanged?.Invoke(_respawnTimer, _respawnDuration);
        }

        private void HandleBaseDestroyed()
        {
            if (_isRespawning)
            {
                _isRespawning = false;
                _respawnTimer = 0f;
            }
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

            if (_baseCore != null && !_baseCore.IsAlive)
            {
                return;
            }

            Vector3 targetPos = _baseCore != null ? _baseCore.GetPlayerRespawnPosition() : _initialSpawnPosition;

            if (_characterController != null)
            {
                _characterController.enabled = false;
                transform.position = targetPos;
                _characterController.enabled = true;
            }
            else
            {
                transform.position = targetPos;
            }

            if (_statusEffects != null)
            {
                _statusEffects.ClearAllEffects();
            }

            _health.ResetHealth();

            float invuln = _baseCore != null ? _baseCore.RespawnInvulnerabilityDuration : _fallbackInvulnerabilityDuration;
            if (invuln > 0f)
            {
                _health.IsInvulnerable = true;
                _invulnerabilityTimer = invuln;
            }

            SetRenderersVisible(true);
            SetGameplayEnabled(true);
            ApplyColor(_defaultColor);

            if (_flashlight != null && _wasFlashlightOnBeforeDeath)
            {
                _flashlight.SetEnabled(true);
            }

            OnRespawnCompleted?.Invoke();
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
                if (_renderers[i] != null)
                {
                    _renderers[i].enabled = visible;
                }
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
    }
}
