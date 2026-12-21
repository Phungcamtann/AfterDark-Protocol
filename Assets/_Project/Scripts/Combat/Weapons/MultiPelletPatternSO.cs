using UnityEngine;

namespace AfterDarkProtocol.Combat.Weapons
{
    /// <summary>
    /// Fires multiple pellets in a horizontal fan/cone with optional jitter.
    /// Ideal for shotguns or multi-barrel special weapons.
    /// </summary>
    [CreateAssetMenu(
        fileName = "SO_Pattern_MultiPellet",
        menuName = "AfterDark Protocol/Combat/Fire Patterns/Multi Pellet")]
    public class MultiPelletPatternSO : FirePatternSO
    {
        [Header("Pellet Spread")]
        [SerializeField, Min(2)] private int _pelletCount = 5;
        [SerializeField, Range(0f, 120f)] private float _totalArcAngle = 26f;
        [SerializeField, Range(0f, 1f)] private float _jitterRatio = 0.15f;

        [Tooltip("Multiplier applied to WeaponDataSO.Damage for each individual pellet.")]
        [SerializeField, Min(0.05f)] private float _damageScalePerPellet = 1f;

        public override void ExecuteFire(in FireContext context)
        {
            WeaponDataSO weapon = context.WeaponData;
            float pelletDamage = weapon.Damage * _damageScalePerPellet;
            float step = _pelletCount > 1 ? _totalArcAngle / (_pelletCount - 1) : 0f;
            float startAngle = -_totalArcAngle * 0.5f;
            float maxJitter = step * _jitterRatio + (weapon.SpreadAngle * 0.5f);

            for (int i = 0; i < _pelletCount; i++)
            {
                float baseAngle = startAngle + step * i;
                float jitter = maxJitter > 0f ? Random.Range(-maxJitter, maxJitter) : 0f;
                Vector3 fireDirection = RotateHorizontal(context.AimDirection, baseAngle + jitter);

                context.ProjectilePool.Spawn(
                    weapon.ProjectileData,
                    context.MuzzlePosition,
                    fireDirection,
                    pelletDamage,
                    context.Owner);
            }
        }
    }
}
