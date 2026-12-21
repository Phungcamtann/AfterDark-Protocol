using UnityEngine;

namespace AfterDarkProtocol.Player
{
    /// <summary>
    /// Handles 8-directional top-down locomotion using CharacterController.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    [RequireComponent(typeof(PlayerInputHandler))]
    public class PlayerMovement : MonoBehaviour
    {
        [Header("Locomotion Settings")]
        [SerializeField] private float _moveSpeed = 6.5f;
        [SerializeField] private float _gravity = -20f;
        [SerializeField] private float _groundedStickForce = -2f;

        private CharacterController _characterController;
        private PlayerInputHandler _inputHandler;
        private float _verticalVelocity;

        /// <summary>Normalized world-space horizontal movement direction from current input.</summary>
        public Vector3 MoveDirection { get; private set; }

        /// <summary>When true, horizontal movement is paused (e.g., while dashing).</summary>
        public bool IsMovementLocked { get; set; }

        private void Awake()
        {
            _characterController = GetComponent<CharacterController>();
            _inputHandler = GetComponent<PlayerInputHandler>();
        }

        private void Update()
        {
            Vector2 rawInput = _inputHandler.MoveInput;
            Vector3 horizontalDirection = new Vector3(rawInput.x, 0f, rawInput.y);

            if (horizontalDirection.sqrMagnitude > 1f)
            {
                horizontalDirection.Normalize();
            }

            MoveDirection = horizontalDirection;

            UpdateGravity();

            Vector3 velocity = IsMovementLocked
                ? new Vector3(0f, _verticalVelocity, 0f)
                : new Vector3(horizontalDirection.x * _moveSpeed, _verticalVelocity, horizontalDirection.z * _moveSpeed);

            _characterController.Move(velocity * Time.deltaTime);
        }

        private void UpdateGravity()
        {
            if (_characterController.isGrounded && _verticalVelocity < 0f)
            {
                _verticalVelocity = _groundedStickForce;
            }
            else
            {
                _verticalVelocity += _gravity * Time.deltaTime;
            }
        }
    }
}
