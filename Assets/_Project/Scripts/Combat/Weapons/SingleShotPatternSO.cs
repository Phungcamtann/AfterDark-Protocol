using UnityEngine;

namespace AfterDarkProtocol.Combat.Weapons
{
    /// <summary>
    /// Fires a single projectile along the aim direction with random horizontal spread.
    /// Ideal for pistols, SMGs, and assault rifles.
    /// </summary>
    [CreateAssetMenu(
        fileName = "SO_Pattern_SingleShot",
        menuName = "AfterDark Protocol/Combat/Fire Patterns/Single Shot")]
    public class SingleShotPatternSO : FirePatternSO
    {
        public override void ExecuteFire(in FireContext context)
        {
            WeaponDataSO weapon = context.WeaponData;
            float halfSpread = weapon.SpreadAngle * 0.5f;
            float randomAngle = halfSpread > 0f ? Random.Range(-halfSpread, halfSpread) : 0f;
            Vector3 fireDirection = RotateHorizontal(context.AimDirection, randomAngle);

            context.ProjectilePool.Spawn(
                weapon.ProjectileData,
                context.MuzzlePosition,
                fireDirection,
                weapon.Damage,
                context.Owner);
        }
    }
}
