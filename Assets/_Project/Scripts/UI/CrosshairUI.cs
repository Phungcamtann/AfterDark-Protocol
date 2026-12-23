using AfterDarkProtocol.Combat.Weapons;
using AfterDarkProtocol.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace AfterDarkProtocol.UI
{
    /// <summary>
    /// Tactical uGUI crosshair that tracks the New Input System pointer, expands smoothly
    /// on weapon fire, displays an inline reload bar, and toggles OS cursor visibility
    /// based on <see cref="RaidGameManager"/> state.
    /// </summary>
    public class CrosshairUI : MonoBehaviour
    {
        [Header("Scene References")]
        [SerializeField] private WeaponController _weaponController;
        [SerializeField] private RaidGameManager _raidManager;

        [Header("Crosshair Elements")]
        [SerializeField] private RectTransform _crosshairRoot;
        [SerializeField] private RectTransform _topTick;
        [SerializeField] private RectTransform _bottomTick;
        [SerializeField] private RectTransform _leftTick;
        [SerializeField] private RectTransform _rightTick;
        [SerializeField] private UnityEngine.UI.Image _reloadBarFill;
        [SerializeField] private GameObject _reloadBarContainer;

        [Header("Recoil & Sizing")]
        [SerializeField, Min(4f)] private float _baseSpread = 12f;
        [SerializeField, Min(8f)] private float _maxSpread = 28f;
        [SerializeField, Min(1f)] private float _fireKick = 7f;
        [SerializeField, Min(1f)] private float _recoverySpeed = 42f;

        private float _currentSpread;
        private bool _isPlayingState = true;

        private void Awake()
        {
            ResolveDependencies();
            _currentSpread = _baseSpread;
        }

        private void OnEnable()
        {
            if (_weaponController != null)
            {
                _weaponController.OnWeaponFired += HandleWeaponFired;
            }

            if (_raidManager != null)
            {
                _raidManager.OnRaidStateChanged += HandleRaidStateChanged;
            }
        }

        private void OnDisable()
        {
            if (_weaponController != null)
            {
                _weaponController.OnWeaponFired -= HandleWeaponFired;
            }

            if (_raidManager != null)
            {
                _raidManager.OnRaidStateChanged -= HandleRaidStateChanged;
            }

            Cursor.visible = true;
        }

        private void Start()
        {
            HandleRaidStateChanged(_raidManager != null ? _raidManager.CurrentState : RaidState.Playing);
            ApplyTickSpread(_baseSpread);
        }

        private void Update()
        {
            if (!_isPlayingState || _crosshairRoot == null)
            {
                return;
            }

            if (Mouse.current != null)
            {
                Vector2 pointerPos = Mouse.current.position.ReadValue();
                _crosshairRoot.position = pointerPos;
            }

            if (_currentSpread > _baseSpread)
            {
                _currentSpread = Mathf.MoveTowards(_currentSpread, _baseSpread, _recoverySpeed * Time.unscaledDeltaTime);
                ApplyTickSpread(_currentSpread);
            }

            UpdateReloadBar();
        }

        private void HandleWeaponFired(WeaponDataSO _)
        {
            _currentSpread = Mathf.Min(_maxSpread, _currentSpread + _fireKick);
            ApplyTickSpread(_currentSpread);
        }

        private void HandleRaidStateChanged(RaidState state)
        {
            _isPlayingState = state == RaidState.Playing;
            Cursor.visible = !_isPlayingState;

            if (_crosshairRoot != null)
            {
                _crosshairRoot.gameObject.SetActive(_isPlayingState);
            }
        }

        private void ApplyTickSpread(float spread)
        {
            if (_topTick != null) _topTick.anchoredPosition = new Vector2(0f, spread);
            if (_bottomTick != null) _bottomTick.anchoredPosition = new Vector2(0f, -spread);
            if (_leftTick != null) _leftTick.anchoredPosition = new Vector2(-spread, 0f);
            if (_rightTick != null) _rightTick.anchoredPosition = new Vector2(spread, 0f);
        }

        private void UpdateReloadBar()
        {
            if (_weaponController == null || _reloadBarContainer == null)
            {
                return;
            }

            bool isReloading = _weaponController.IsReloading;
            if (_reloadBarContainer.activeSelf != isReloading)
            {
                _reloadBarContainer.SetActive(isReloading);
            }

            if (isReloading && _reloadBarFill != null)
            {
                _reloadBarFill.fillAmount = Mathf.Clamp01(_weaponController.ReloadProgress);
            }
        }

        private void ResolveDependencies()
        {
            if (_weaponController == null)
            {
                _weaponController = FindAnyObjectByType<WeaponController>();
            }

            if (_raidManager == null)
            {
                _raidManager = FindAnyObjectByType<RaidGameManager>();
            }
        }
    }
}
