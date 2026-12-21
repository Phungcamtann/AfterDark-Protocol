using AfterDarkProtocol.Combat.Projectiles;
using UnityEngine;

namespace AfterDarkProtocol.Combat.Weapons
{
    /// <summary>
    /// Contextual parameters passed into a <see cref="FirePatternSO"/> when executing a shot.
    /// </summary>
    public readonly struct FireContext
    {
        public Vector3 MuzzlePosition { get; }
        public Vector3 AimDirection { get; }
        public WeaponDataSO WeaponData { get; }
        public GameObject Owner { get; }
        public ProjectilePool ProjectilePool { get; }

        public FireContext(
            Vector3 muzzlePosition,
            Vector3 aimDirection,
            WeaponDataSO weaponData,
            GameObject owner,
            ProjectilePool projectilePool)
        {
            MuzzlePosition = muzzlePosition;
            AimDirection = aimDirection;
            WeaponData = weaponData;
            Owner = owner;
            ProjectilePool = projectilePool;
        }
    }
}
