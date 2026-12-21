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

        private InputActionMap _playerActionMap;
        private InputAction _moveAction;
        private InputAction _dashAction;

        public Vector2 MoveInput { get; private set; }
        public Vector2 PointerScreenPosition { get; private set; }

        public event Action OnDashPressed;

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
        }

        private void OnEnable()
        {
            if (_playerActionMap == null)
            {
                return;
            }

            _playerActionMap.Enable();
            _dashAction.performed += HandleDashPerformed;
        }

        private void OnDisable()
        {
            if (_playerActionMap == null)
            {
                return;
            }

            _dashAction.performed -= HandleDashPerformed;
            _playerActionMap.Disable();
            MoveInput = Vector2.zero;
        }

        private void Update()
        {
            MoveInput = _moveAction.ReadValue<Vector2>();

            Mouse mouse = Mouse.current;
            if (mouse != null)
            {
                PointerScreenPosition = mouse.position.ReadValue();
            }
        }

        private void HandleDashPerformed(InputAction.CallbackContext context)
        {
            OnDashPressed?.Invoke();
        }
    }
}
