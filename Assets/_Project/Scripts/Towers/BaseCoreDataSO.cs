using UnityEngine;

namespace AfterDarkProtocol.Towers
{
    /// <summary>
    /// Data-driven configuration for the central Command Core structure: health, vision radius,
    /// player respawn timing, lighting response, and damage/destruction feedback.
    /// </summary>
    [CreateAssetMenu(
        fileName = "SO_BaseCore_Default",
        menuName = "AfterDark Protocol/Towers/Base Core Data")]
    public class BaseCoreDataSO : ScriptableObject
    {
        [Header("Identity & Integrity")]
        [SerializeField] private string _baseName = "COMMAND CORE";
        [SerializeField, Min(50f)] private float _maxHealth = 1000f;
        [SerializeField, Range(0.1f, 0.5f)] private float _criticalHealthThreshold = 0.3f;

        [Header("Player Respawn Rule")]
        [SerializeField, Min(1f)] private float _playerRespawnDuration = 6.0f;
        [SerializeField, Min(0f)] private float _respawnInvulnerabilityDuration = 1.5f;

        [Header("Central Safe Light & Vision")]
        [SerializeField, Min(4f)] private float _visionRadius = 18f;
        [SerializeField] private Color _normalLightColor = new Color(0.28f, 0.86f, 0.96f, 1f);
        [SerializeField] private Color _criticalLightColor = new Color(1.0f, 0.22f, 0.16f, 1f);
        [SerializeField, Min(0f)] private float _normalLightIntensity = 38f;
        [SerializeField, Min(0f)] private float _criticalLightIntensity = 24f;
        [SerializeField, Min(0.5f)] private float _criticalPulseSpeed = 5.5f;

        [Header("Damage & Destruction Feedback")]
        [SerializeField] private Color _hitFlashColor = new Color(1f, 0.3f, 0.25f, 1f);
        [SerializeField, Min(0.02f)] private float _hitFlashDuration = 0.12f;
        [SerializeField, Min(0f)] private float _damagedCameraShake = 0.18f;
        [SerializeField, Min(0f)] private float _destroyedCameraShake = 0.7f;
        [SerializeField, Min(1f)] private float _destroyedExplosionRadius = 6.5f;

        public string BaseName => _baseName;
        public float MaxHealth => _maxHealth;
        public float CriticalHealthThreshold => _criticalHealthThreshold;
        public float PlayerRespawnDuration => _playerRespawnDuration;
        public float RespawnInvulnerabilityDuration => _respawnInvulnerabilityDuration;

        public float VisionRadius => _visionRadius;
        public Color NormalLightColor => _normalLightColor;
        public Color CriticalLightColor => _criticalLightColor;
        public float NormalLightIntensity => _normalLightIntensity;
        public float CriticalLightIntensity => _criticalLightIntensity;
        public float CriticalPulseSpeed => _criticalPulseSpeed;

        public Color HitFlashColor => _hitFlashColor;
        public float HitFlashDuration => _hitFlashDuration;
        public float DamagedCameraShake => _damagedCameraShake;
        public float DestroyedCameraShake => _destroyedCameraShake;
        public float DestroyedExplosionRadius => _destroyedExplosionRadius;
    }
}
