using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace AfterDarkProtocol.Environment
{
    /// <summary>
    /// Smoothly interpolates directional light, flat ambient light, fog, and URP post-processing
    /// overrides between Day and Night <see cref="LightingPresetSO"/> configurations.
    /// </summary>
    public class DayNightLightingController : MonoBehaviour
    {
        [Header("Lighting Presets")]
        [SerializeField] private LightingPresetSO _dayPreset;
        [SerializeField] private LightingPresetSO _nightPreset;

        [Header("Scene References")]
        [SerializeField] private Light _directionalLight;
        [SerializeField] private Volume _globalVolume;

        [Header("Transition Settings")]
        [SerializeField] private bool _startAtNight = true;
        [SerializeField, Min(0.1f)] private float _defaultTransitionDuration = 2.0f;

        [Header("Sandbox Debug")]
        [SerializeField] private bool _enableDebugToggleKey = true;

        private ColorAdjustments _colorAdjustments;
        private Vignette _vignette;
        private Bloom _bloom;

        private bool _isTransitioning;
        private float _transitionElapsed;
        private float _transitionDuration;

        // Snapshot of starting values for smooth mid-transition reversals.
        private Color _fromDirColor;
        private float _fromDirIntensity;
        private Quaternion _fromDirRotation;
        private Color _fromAmbientColor;
        private Color _fromFogColor;
        private float _fromFogDensity;
        private float _fromPostExposure;
        private float _fromVignetteIntensity;
        private float _fromBloomIntensity;

        private LightingPresetSO _targetPreset;

        public bool IsNight { get; private set; }
        public bool IsTransitioning => _isTransitioning;

        public event Action<bool> OnTimeOfDayChanged;
        public event Action<bool> OnTransitionCompleted;

        private void Awake()
        {
            CacheVolumeOverrides();
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
        }

        private void Start()
        {
            ApplyImmediate(_startAtNight);
        }

        private void Update()
        {
            if (_enableDebugToggleKey && Keyboard.current != null && Keyboard.current.tKey.wasPressedThisFrame)
            {
                if (IsNight)
                {
                    TransitionToDay();
                }
                else
                {
                    TransitionToNight();
                }
            }

            if (!_isTransitioning || _targetPreset == null)
            {
                return;
            }

            _transitionElapsed += Time.deltaTime;
            float rawT = _transitionDuration > 0f ? Mathf.Clamp01(_transitionElapsed / _transitionDuration) : 1f;
            float smoothT = Mathf.SmoothStep(0f, 1f, rawT);

            ApplyBlendedValues(smoothT, _targetPreset);

            if (rawT >= 1f)
            {
                _isTransitioning = false;
                OnTransitionCompleted?.Invoke(IsNight);
            }
        }

        [ContextMenu("Test: Transition To Day")]
        public void TransitionToDay()
        {
            TransitionToDay(_defaultTransitionDuration);
        }

        public void TransitionToDay(float duration)
        {
            StartTransition(isNight: false, _dayPreset, duration);
        }

        [ContextMenu("Test: Transition To Night")]
        public void TransitionToNight()
        {
            TransitionToNight(_defaultTransitionDuration);
        }

        public void TransitionToNight(float duration)
        {
            StartTransition(isNight: true, _nightPreset, duration);
        }

        public void ApplyImmediate(bool isNight)
        {
            LightingPresetSO preset = isNight ? _nightPreset : _dayPreset;
            if (preset == null)
            {
                return;
            }

            IsNight = isNight;
            _isTransitioning = false;
            _targetPreset = preset;

            if (_directionalLight != null)
            {
                _directionalLight.color = preset.DirectionalColor;
                _directionalLight.intensity = preset.DirectionalIntensity;
                _directionalLight.transform.rotation = Quaternion.Euler(preset.DirectionalEulerAngles);
            }

            RenderSettings.ambientLight = preset.AmbientColor;
            RenderSettings.fog = preset.FogEnabled;
            RenderSettings.fogColor = preset.FogColor;
            RenderSettings.fogDensity = preset.FogDensity;

            ApplyVolumeValues(preset.PostExposure, preset.VignetteIntensity, preset.BloomIntensity);
            OnTimeOfDayChanged?.Invoke(IsNight);
        }

        private void StartTransition(bool isNight, LightingPresetSO targetPreset, float duration)
        {
            if (targetPreset == null)
            {
                Debug.LogWarning($"[{nameof(DayNightLightingController)}] Target lighting preset is not assigned.", this);
                return;
            }

            SnapshotCurrentState();
            IsNight = isNight;
            _targetPreset = targetPreset;
            _transitionDuration = Mathf.Max(0.05f, duration);
            _transitionElapsed = 0f;
            _isTransitioning = true;

            if (targetPreset.FogEnabled)
            {
                RenderSettings.fog = true;
            }

            OnTimeOfDayChanged?.Invoke(IsNight);
        }

        private void SnapshotCurrentState()
        {
            if (_directionalLight != null)
            {
                _fromDirColor = _directionalLight.color;
                _fromDirIntensity = _directionalLight.intensity;
                _fromDirRotation = _directionalLight.transform.rotation;
            }

            _fromAmbientColor = RenderSettings.ambientLight;
            _fromFogColor = RenderSettings.fogColor;
            _fromFogDensity = RenderSettings.fog ? RenderSettings.fogDensity : 0f;

            _fromPostExposure = _colorAdjustments != null ? _colorAdjustments.postExposure.value : 0f;
            _fromVignetteIntensity = _vignette != null ? _vignette.intensity.value : 0f;
            _fromBloomIntensity = _bloom != null ? _bloom.intensity.value : 0f;
        }

        private void ApplyBlendedValues(float t, LightingPresetSO target)
        {
            if (_directionalLight != null)
            {
                _directionalLight.color = Color.Lerp(_fromDirColor, target.DirectionalColor, t);
                _directionalLight.intensity = Mathf.Lerp(_fromDirIntensity, target.DirectionalIntensity, t);
                _directionalLight.transform.rotation = Quaternion.Slerp(
                    _fromDirRotation,
                    Quaternion.Euler(target.DirectionalEulerAngles),
                    t);
            }

            RenderSettings.ambientLight = Color.Lerp(_fromAmbientColor, target.AmbientColor, t);
            RenderSettings.fogColor = Color.Lerp(_fromFogColor, target.FogColor, t);
            RenderSettings.fogDensity = Mathf.Lerp(_fromFogDensity, target.FogEnabled ? target.FogDensity : 0f, t);

            if (t >= 1f && !target.FogEnabled)
            {
                RenderSettings.fog = false;
            }

            float exposure = Mathf.Lerp(_fromPostExposure, target.PostExposure, t);
            float vignette = Mathf.Lerp(_fromVignetteIntensity, target.VignetteIntensity, t);
            float bloom = Mathf.Lerp(_fromBloomIntensity, target.BloomIntensity, t);
            ApplyVolumeValues(exposure, vignette, bloom);
        }

        private void ApplyVolumeValues(float postExposure, float vignetteIntensity, float bloomIntensity)
        {
            if (_colorAdjustments != null)
            {
                _colorAdjustments.postExposure.overrideState = true;
                _colorAdjustments.postExposure.value = postExposure;
            }

            if (_vignette != null)
            {
                _vignette.intensity.overrideState = true;
                _vignette.intensity.value = vignetteIntensity;
            }

            if (_bloom != null)
            {
                _bloom.intensity.overrideState = true;
                _bloom.intensity.value = bloomIntensity;
            }
        }

        private void CacheVolumeOverrides()
        {
            if (_globalVolume == null || _globalVolume.profile == null)
            {
                return;
            }

            // Accessing _globalVolume.profile in Play Mode instantiates a runtime clone, leaving project assets untouched.
            VolumeProfile runtimeProfile = _globalVolume.profile;
            runtimeProfile.TryGet(out _colorAdjustments);
            runtimeProfile.TryGet(out _vignette);
            runtimeProfile.TryGet(out _bloom);
        }
    }
}
