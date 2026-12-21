using UnityEngine;

namespace AfterDarkProtocol.Player
{
    /// <summary>
    /// Rotates the player toward the mouse cursor projected onto a horizontal plane
    /// at the player's current height, without requiring a floor collider.
    /// </summary>
    [RequireComponent(typeof(PlayerInputHandler))]
    public class PlayerAim : MonoBehaviour
    {
        [Header("Aim References")]
        [SerializeField] private Camera _aimCamera;
        [SerializeField] private Transform _aimPivot;

        [Header("Rotation Settings")]
        [SerializeField] private float _rotationSpeed = 20f;

        private PlayerInputHandler _inputHandler;

        public Vector3 AimPoint { get; private set; }
        public Vector3 AimDirection { get; private set; } = Vector3.forward;

        private void Awake()
        {
            _inputHandler = GetComponent<PlayerInputHandler>();

            if (_aimCamera == null)
            {
                _aimCamera = Camera.main;
            }

            if (_aimPivot == null)
            {
                _aimPivot = transform;
            }

            if (_aimCamera == null)
            {
                Debug.LogError($"[{nameof(PlayerAim)}] No Camera assigned or tagged 'MainCamera'.", this);
                enabled = false;
            }
        }

        private void Update()
        {
            Ray cursorRay = _aimCamera.ScreenPointToRay(_inputHandler.PointerScreenPosition);
            Plane aimPlane = new Plane(Vector3.up, _aimPivot.position);

            if (!aimPlane.Raycast(cursorRay, out float hitDistance))
            {
                return;
            }

            AimPoint = cursorRay.GetPoint(hitDistance);

            Vector3 lookVector = AimPoint - _aimPivot.position;
            lookVector.y = 0f;

            if (lookVector.sqrMagnitude < 0.0001f)
            {
                return;
            }

            AimDirection = lookVector.normalized;
            Quaternion targetRotation = Quaternion.LookRotation(AimDirection, Vector3.up);

            if (_rotationSpeed <= 0f)
            {
                _aimPivot.rotation = targetRotation;
            }
            else
            {
                _aimPivot.rotation = Quaternion.Slerp(
                    _aimPivot.rotation,
                    targetRotation,
                    1f - Mathf.Exp(-_rotationSpeed * Time.deltaTime));
            }
        }
    }
}
