using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace AfterDarkProtocol.Player
{
    /// <summary>
    /// Reads player input via Unity's New Input System and exposes state/events
    /// to decouple raw input handling from gameplay components.
    /// </summary>
    public class PlayerInputHandler : MonoBehaviour
    {
        [Header("Input Asset")]
        [SerializeField] private InputActionAsset _inputActions;

        [Header("Action Names")]
        [SerializeField] private string _actionMapName = "Player";
        [SerializeField] private string _moveActionName = "Move";
        [SerializeField] private string _dashActionName = "Dash";
        [SerializeField] private string _fallbackDashActionName = "Jump";
        [SerializeField] private string _attackActionName = "Attack";
        [SerializeField] private string _reloadActionName = "Reload";
        [SerializeField] private string _previousWeaponActionName = "Previous";
        [SerializeField] private string _nextWeaponActionName = "Next";
        [SerializeField] private string _flashlightActionName = "Flashlight";

        private InputActionMap _playerActionMap;
        private InputAction _moveAction;
        private InputAction _dashAction;
        private InputAction _attackAction;
        private InputAction _reloadAction;
        private InputAction _previousWeaponAction;
        private InputAction _nextWeaponAction;
        private InputAction _flashlightAction;

        public Vector2 MoveInput { get; private set; }
        public Vector2 PointerScreenPosition { get; private set; }
        public bool IsAttackHeld { get; private set; }

        public event Action OnDashPressed;
        public event Action OnAttackPressed;
        public event Action OnReloadPressed;
        public event Action<int> OnWeaponCycle;
        public event Action<int> OnWeaponSlotSelected;
        public event Action OnFlashlightTogglePressed;

        private void Awake()
        {
            if (_inputActions == null)
            {
                Debug.LogError($"[{nameof(PlayerInputHandler)}] InputActionAsset is not assigned on '{name}'.", this);
                enabled = false;
                return;
            }

            _playerActionMap = _inputActions.FindActionMap(_actionMapName, throwIfNotFound: true);
            _moveAction = _playerActionMap.FindAction(_moveActionName, throwIfNotFound: true);
            _dashAction = _playerActionMap.FindAction(_dashActionName, throwIfNotFound: false)
                          ?? _playerActionMap.FindAction(_fallbackDashActionName, throwIfNotFound: true);
            _attackAction = _playerActionMap.FindAction(_attackActionName, throwIfNotFound: false);
            _reloadAction = _playerActionMap.FindAction(_reloadActionName, throwIfNotFound: false);
            _previousWeaponAction = _playerActionMap.FindAction(_previousWeaponActionName, throwIfNotFound: false);
            _nextWeaponAction = _playerActionMap.FindAction(_nextWeaponActionName, throwIfNotFound: false);
            _flashlightAction = _playerActionMap.FindAction(_flashlightActionName, throwIfNotFound: false);
        }

        private void OnEnable()
        {
            if (_playerActionMap == null)
            {
                return;
            }

            _playerActionMap.Enable();
            _dashAction.performed += HandleDashPerformed;

            if (_attackAction != null)
            {
                _attackAction.performed += HandleAttackPerformed;
            }

            if (_reloadAction != null)
            {
                _reloadAction.performed += HandleReloadPerformed;
            }

            if (_previousWeaponAction != null)
            {
                _previousWeaponAction.performed += HandlePreviousWeaponPerformed;
            }

            if (_nextWeaponAction != null)
            {
                _nextWeaponAction.performed += HandleNextWeaponPerformed;
            }

            if (_flashlightAction != null)
            {
                _flashlightAction.performed += HandleFlashlightPerformed;
            }
        }

        private void OnDisable()
        {
            if (_playerActionMap == null)
            {
                return;
            }

            _dashAction.performed -= HandleDashPerformed;

            if (_attackAction != null)
            {
                _attackAction.performed -= HandleAttackPerformed;
            }

            if (_reloadAction != null)
            {
                _reloadAction.performed -= HandleReloadPerformed;
            }

            if (_previousWeaponAction != null)
            {
                _previousWeaponAction.performed -= HandlePreviousWeaponPerformed;
            }

            if (_nextWeaponAction != null)
            {
                _nextWeaponAction.performed -= HandleNextWeaponPerformed;
            }

            if (_flashlightAction != null)
            {
                _flashlightAction.performed -= HandleFlashlightPerformed;
            }

            _playerActionMap.Disable();
            MoveInput = Vector2.zero;
            IsAttackHeld = false;
        }

        private void Update()
        {
            MoveInput = _moveAction.ReadValue<Vector2>();
            IsAttackHeld = _attackAction != null && _attackAction.IsPressed();

            Mouse mouse = Mouse.current;
            if (mouse != null)
            {
                PointerScreenPosition = mouse.position.ReadValue();

                float scrollY = mouse.scroll.ReadValue().y;
                if (scrollY > 0.01f)
                {
                    OnWeaponCycle?.Invoke(-1);
                }
                else if (scrollY < -0.01f)
                {
                    OnWeaponCycle?.Invoke(1);
                }
            }

            Keyboard keyboard = Keyboard.current;
            if (keyboard != null)
            {
                if (_reloadAction == null && keyboard.rKey.wasPressedThisFrame)
                {
                    OnReloadPressed?.Invoke();
                }

                if (_flashlightAction == null && keyboard.fKey.wasPressedThisFrame)
                {
                    OnFlashlightTogglePressed?.Invoke();
                }

                if (keyboard.digit1Key.wasPressedThisFrame) OnWeaponSlotSelected?.Invoke(0);
                else if (keyboard.digit2Key.wasPressedThisFrame) OnWeaponSlotSelected?.Invoke(1);
                else if (keyboard.digit3Key.wasPressedThisFrame) OnWeaponSlotSelected?.Invoke(2);
                else if (keyboard.digit4Key.wasPressedThisFrame) OnWeaponSlotSelected?.Invoke(3);
            }
        }

        private void HandleDashPerformed(InputAction.CallbackContext context)
        {
            OnDashPressed?.Invoke();
        }

        private void HandleAttackPerformed(InputAction.CallbackContext context)
        {
            OnAttackPressed?.Invoke();
        }

        private void HandleReloadPerformed(InputAction.CallbackContext context)
        {
            OnReloadPressed?.Invoke();
        }

        private void HandlePreviousWeaponPerformed(InputAction.CallbackContext context)
        {
            OnWeaponCycle?.Invoke(-1);
        }

        private void HandleNextWeaponPerformed(InputAction.CallbackContext context)
        {
            OnWeaponCycle?.Invoke(1);
        }

        private void HandleFlashlightPerformed(InputAction.CallbackContext context)
        {
            OnFlashlightTogglePressed?.Invoke();
        }
    }
}
