using UnityEngine;

namespace AfterDarkProtocol.Player
{
    /// <summary>
    /// Top-down / isometric follow camera with smooth damping, subtle mouse look-ahead,
    /// and trauma-based screen shake ready for combat feedback.
    /// </summary>
    public class TopDownCameraController : MonoBehaviour
    {
        [Header("Target")]
        [SerializeField] private Transform _target;
        [SerializeField] private PlayerAim _playerAim;

        [Header("Follow Settings")]
        [SerializeField] private Vector3 _offset = new Vector3(0f, 14f, -9f);
        [SerializeField] private float _smoothTime = 0.12f;

        [Header("Mouse Look-Ahead")]
        [SerializeField, Range(0f, 0.5f)] private float _lookAheadFactor = 0.2f;
        [SerializeField] private float _maxLookAheadDistance = 3.5f;

        [Header("Screen Shake")]
        [SerializeField] private float _shakeDecay = 6f;
        [SerializeField] private float _maxShakeOffset = 0.6f;

        private Vector3 _followVelocity;
        private Vector3 _smoothedBasePosition;
        private float _shakeTrauma;
        private bool _isInitialized;

        private void LateUpdate()
        {
            if (_target == null)
            {
                return;
            }

            Vector3 lookAheadOffset = CalculateLookAheadOffset();
            Vector3 desiredPosition = _target.position + _offset + lookAheadOffset;

            if (!_isInitialized)
            {
                _smoothedBasePosition = desiredPosition;
                _isInitialized = true;
            }
            else
            {
                _smoothedBasePosition = Vector3.SmoothDamp(
                    _smoothedBasePosition,
                    desiredPosition,
                    ref _followVelocity,
                    _smoothTime);
            }

            Vector3 shakeOffset = CalculateShakeOffset();
            transform.position = _smoothedBasePosition + shakeOffset;
        }

        /// <summary>
        /// Adds camera shake trauma (clamped to [0, 1]) for gunshots, explosions, or impacts.
        /// </summary>
        public void AddShake(float intensity)
        {
            if (intensity <= 0f)
            {
                return;
            }

            _shakeTrauma = Mathf.Clamp01(_shakeTrauma + intensity);
        }

        private Vector3 CalculateLookAheadOffset()
        {
            if (_playerAim == null || _lookAheadFactor <= 0f || _maxLookAheadDistance <= 0f)
            {
                return Vector3.zero;
            }

            Vector3 toAim = _playerAim.AimPoint - _target.position;
            toAim.y = 0f;

            Vector3 scaledOffset = toAim * _lookAheadFactor;
            return Vector3.ClampMagnitude(scaledOffset, _maxLookAheadDistance);
        }

        private Vector3 CalculateShakeOffset()
        {
            if (_shakeTrauma <= 0f)
            {
                return Vector3.zero;
            }

            float shakeStrength = _shakeTrauma * _shakeTrauma * _maxShakeOffset;
            float offsetX = Random.Range(-1f, 1f) * shakeStrength;
            float offsetZ = Random.Range(-1f, 1f) * shakeStrength;

            _shakeTrauma = Mathf.Max(0f, _shakeTrauma - _shakeDecay * Time.deltaTime);

            return new Vector3(offsetX, 0f, offsetZ);
        }
    }
}
