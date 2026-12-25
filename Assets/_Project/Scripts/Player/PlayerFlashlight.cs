using System;
using UnityEngine;

namespace AfterDarkProtocol.Player
{
    /// <summary>
    /// Controls the player's directional flashlight cone (SpotLight with real-time shadows)
    /// and a short-range personal fill PointLight. Toggles via the F key through
    /// <see cref="PlayerInputHandler"/> and exposes vision cone data for Fog-of-War Minimap queries.
    /// </summary>
    [RequireComponent(typeof(PlayerInputHandler))]
    public class PlayerFlashlight : MonoBehaviour
    {
        [Header("Light References")]
        [SerializeField] private Light _spotLight;
        [SerializeField] private Light _spillLight;
        [SerializeField] private Light _personalFillLight;

        [Header("Behavior")]
        [SerializeField] private bool _startEnabled = true;
        [SerializeField] private bool _keepPersonalLightWhenOff = true;

        private PlayerInputHandler _inputHandler;

        public bool IsOn { get; private set; }

        /// <summary>World-space origin of the flashlight cone (for VisionManager / Minimap Fog-of-War).</summary>
        public Vector3 Origin => _spotLight != null ? _spotLight.transform.position : transform.position;

        /// <summary>World-space aim direction of the flashlight cone.</summary>
        public Vector3 Forward => _spotLight != null ? _spotLight.transform.forward : transform.forward;

        /// <summary>Effective range of the flashlight cone in meters.</summary>
        public float Range => _spotLight != null ? _spotLight.range : 0f;

        /// <summary>Half-angle of the outer spot cone in degrees.</summary>
        public float HalfAngle => _spotLight != null ? _spotLight.spotAngle * 0.5f : 0f;

        /// <summary>Active radius of the close personal fill light around the player's feet.</summary>
        public float PersonalFillRadius =>
            _personalFillLight != null && _personalFillLight.enabled ? _personalFillLight.range : 0f;

        public event Action<bool> OnFlashlightToggled;

        private void Awake()
        {
            _inputHandler = GetComponent<PlayerInputHandler>();
            ApplyLightState(_startEnabled, notify: false);
        }

        private void OnEnable()
        {
            if (_inputHandler != null)
            {
                _inputHandler.OnFlashlightTogglePressed += Toggle;
            }
        }

        private void OnDisable()
        {
            if (_inputHandler != null)
            {
                _inputHandler.OnFlashlightTogglePressed -= Toggle;
            }
        }

        private void Start()
        {
            OnFlashlightToggled?.Invoke(IsOn);
        }

        public void Toggle()
        {
            SetEnabled(!IsOn);
        }

        public void SetEnabled(bool enabled)
        {
            if (IsOn == enabled)
            {
                return;
            }

            ApplyLightState(enabled, notify: true);
        }

        private void ApplyLightState(bool enabled, bool notify)
        {
            IsOn = enabled;

            if (_spotLight != null)
            {
                _spotLight.enabled = enabled;
            }

            if (_spillLight != null)
            {
                _spillLight.enabled = enabled;
            }

            if (_personalFillLight != null)
            {
                _personalFillLight.enabled = enabled || _keepPersonalLightWhenOff;
            }

            if (notify)
            {
                OnFlashlightToggled?.Invoke(IsOn);
            }
        }
    }
}
