using AfterDarkProtocol.Combat.Projectiles;
using UnityEngine;

namespace AfterDarkProtocol.Combat.Weapons
{
    /// <summary>
    /// Data-driven weapon configuration combining stats, a <see cref="FirePatternSO"/>,
    /// and a <see cref="ProjectileDataSO"/>.
    /// </summary>
    [CreateAssetMenu(
        fileName = "SO_Weapon_New",
        menuName = "AfterDark Protocol/Combat/Weapon Data")]
    public class WeaponDataSO : ScriptableObject
    {
        [Header("Identity")]
        [SerializeField] private string _weaponName = "Pistol";
        [SerializeField] private FireMode _fireMode = FireMode.SemiAuto;

        [Header("Firing Composition")]
        [SerializeField] private FirePatternSO _firePattern;
        [SerializeField] private ProjectileDataSO _projectileData;

        [Header("Combat Stats")]
        [SerializeField, Min(0.1f)] private float _damage = 18f;
        [SerializeField, Min(0.1f)] private float _fireRate = 5f;
        [SerializeField, Range(0f, 45f)] private float _spreadAngle = 2f;

        [Header("Magazine & Reload")]
        [SerializeField, Min(1)] private int _magazineSize = 12;
        [SerializeField, Min(0.1f)] private float _reloadTime = 1.2f;
        [SerializeField] private bool _autoReloadWhenEmpty = true;

        [Header("Feedback")]
        [SerializeField, Range(0f, 1f)] private float _cameraShakeIntensity = 0.14f;

        public string WeaponName => _weaponName;
        public FireMode FireMode => _fireMode;
        public FirePatternSO FirePattern => _firePattern;
        public ProjectileDataSO ProjectileData => _projectileData;
        public float Damage => _damage;
        public float FireRate => _fireRate;
        public float SpreadAngle => _spreadAngle;
        public int MagazineSize => _magazineSize;
        public float ReloadTime => _reloadTime;
        public bool AutoReloadWhenEmpty => _autoReloadWhenEmpty;
        public float CameraShakeIntensity => _cameraShakeIntensity;
    }
}
