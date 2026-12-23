using UnityEngine;

namespace AfterDarkProtocol.Environment
{
    /// <summary>
    /// Data-driven URP lighting and atmosphere preset for Day (strategic preparation)
    /// and Night (dark tactical defense with faint blue moonlight).
    /// </summary>
    [CreateAssetMenu(
        fileName = "SO_Lighting_New",
        menuName = "AfterDark Protocol/Environment/Lighting Preset")]
    public class LightingPresetSO : ScriptableObject
    {
        [Header("Directional Light (Sun / Moonlight)")]
        [SerializeField] private Color _directionalColor = new Color(0.95f, 0.96f, 1f, 1f);
        [SerializeField, Min(0f)] private float _directionalIntensity = 1.4f;
        [SerializeField] private Vector3 _directionalEulerAngles = new Vector3(52f, -32f, 0f);

        [Header("Ambient Light (Flat Mode)")]
        [SerializeField] private Color _ambientColor = new Color(0.32f, 0.36f, 0.42f, 1f);

        [Header("Exponential Fog")]
        [SerializeField] private bool _fogEnabled = true;
        [SerializeField] private Color _fogColor = new Color(0.08f, 0.10f, 0.14f, 1f);
        [SerializeField, Range(0f, 0.08f)] private float _fogDensity = 0.01f;

        [Header("URP Post-Processing Overrides")]
        [SerializeField, Range(-3f, 2f)] private float _postExposure = 0f;
        [SerializeField, Range(0f, 0.65f)] private float _vignetteIntensity = 0.2f;
        [SerializeField, Range(0f, 2f)] private float _bloomIntensity = 0.35f;

        public Color DirectionalColor => _directionalColor;
        public float DirectionalIntensity => _directionalIntensity;
        public Vector3 DirectionalEulerAngles => _directionalEulerAngles;

        public Color AmbientColor => _ambientColor;

        public bool FogEnabled => _fogEnabled;
        public Color FogColor => _fogColor;
        public float FogDensity => _fogDensity;

        public float PostExposure => _postExposure;
        public float VignetteIntensity => _vignetteIntensity;
        public float BloomIntensity => _bloomIntensity;
    }
}
