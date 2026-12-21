using AfterDarkProtocol.Combat.Projectiles;
using UnityEngine;

namespace AfterDarkProtocol.Enemies.Attacks
{
    /// <summary>
    /// Ranged projectile attack behavior for shooter/spitter enemies.
    /// Reuses <see cref="ProjectileDataSO"/> and <see cref="ProjectilePool"/> from Combat_System.
    /// </summary>
    [CreateAssetMenu(
        fileName = "SO_EnemyAttack_Ranged",
        menuName = "AfterDark Protocol/Enemies/Attacks/Ranged Projectile")]
    public class RangedAttackBehaviorSO : EnemyAttackBehaviorSO
    {
        [Header("Projectile Settings")]
        [SerializeField] private ProjectileDataSO _projectileData;
        [SerializeField, Range(0f, 30f)] private float _spreadAngle = 4f;

        public override bool ExecuteAttack(in EnemyAttackContext context)
        {
            if (context.Target == null || context.ProjectilePool == null || _projectileData == null)
            {
                return false;
            }

            Vector3 toTarget = context.Target.position - context.AttackOrigin;
            toTarget.y = 0f;
            if (toTarget.sqrMagnitude < 0.0001f)
            {
                toTarget = context.EnemyTransform.forward;
            }

            float halfSpread = _spreadAngle * 0.5f;
            float angleOffset = halfSpread > 0f ? Random.Range(-halfSpread, halfSpread) : 0f;
            Vector3 fireDir = (Quaternion.AngleAxis(angleOffset, Vector3.up) * toTarget.normalized).normalized;

            context.ProjectilePool.Spawn(
                _projectileData,
                context.AttackOrigin,
                fireDir,
                context.Data.AttackDamage,
                context.EnemyObject);

            return true;
        }
    }
}
