using System;
using UnityEngine;

namespace AfterDarkProtocol.Player
{
    /// <summary>
    /// Executes a short burst dash with cooldown and notifies listeners via C# events.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    [RequireComponent(typeof(PlayerInputHandler))]
    [RequireComponent(typeof(PlayerMovement))]
    public class PlayerDash : MonoBehaviour
    {
        [Header("Dash Settings")]
        [SerializeField] private float _dashSpeed = 18f;
        [SerializeField] private float _dashDuration = 0.16f;
        [SerializeField] private float _dashCooldown = 1.25f;

        private CharacterController _characterController;
        private PlayerInputHandler _inputHandler;
        private PlayerMovement _playerMovement;

        private bool _isDashing;
        private float _dashTimeRemaining;
        private float _cooldownRemaining;
        private Vector3 _dashDirection;

        public bool IsDashing => _isDashing;
        public bool IsReady => !_isDashing && _cooldownRemaining <= 0f;

        public event Action OnDashStarted;
        public event Action OnDashEnded;
        public event Action<float, float> OnDashCooldownChanged;

        private void Awake()
        {
            _characterController = GetComponent<CharacterController>();
            _inputHandler = GetComponent<PlayerInputHandler>();
            _playerMovement = GetComponent<PlayerMovement>();
        }

        private void OnEnable()
        {
            _inputHandler.OnDashPressed += TryStartDash;
        }

        private void OnDisable()
        {
            _inputHandler.OnDashPressed -= TryStartDash;

            if (_isDashing)
            {
                EndDash();
            }
        }

        private void Update()
        {
            if (_isDashing)
            {
                _characterController.Move(_dashDirection * (_dashSpeed * Time.deltaTime));
                _dashTimeRemaining -= Time.deltaTime;

                if (_dashTimeRemaining <= 0f)
                {
                    EndDash();
                }
            }

            if (_cooldownRemaining > 0f)
            {
                _cooldownRemaining = Mathf.Max(0f, _cooldownRemaining - Time.deltaTime);
                OnDashCooldownChanged?.Invoke(_cooldownRemaining, _dashCooldown);
            }
        }

        private void TryStartDash()
        {
            if (!IsReady)
            {
                return;
            }

            Vector3 moveDir = _playerMovement.MoveDirection;
            _dashDirection = moveDir.sqrMagnitude > 0.01f ? moveDir.normalized : transform.forward;
            _dashDirection.y = 0f;

            if (_dashDirection.sqrMagnitude < 0.0001f)
            {
                _dashDirection = Vector3.forward;
            }
            else
            {
                _dashDirection.Normalize();
            }

            _isDashing = true;
            _dashTimeRemaining = _dashDuration;
            _cooldownRemaining = _dashCooldown;
            _playerMovement.IsMovementLocked = true;

            OnDashStarted?.Invoke();
            OnDashCooldownChanged?.Invoke(_cooldownRemaining, _dashCooldown);
        }

        private void EndDash()
        {
            _isDashing = false;
            _dashTimeRemaining = 0f;
            _playerMovement.IsMovementLocked = false;
            OnDashEnded?.Invoke();
        }
    }
}
