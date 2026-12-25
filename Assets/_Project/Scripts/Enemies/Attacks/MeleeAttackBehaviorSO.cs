using AfterDarkProtocol.Combat.StatusEffects;
using AfterDarkProtocol.Core;
using UnityEngine;

namespace AfterDarkProtocol.Enemies.Attacks
{
    /// <summary>
    /// Direct close-range strike behavior for melee enemies (e.g., Stalkers, Runners).
    /// </summary>
    [CreateAssetMenu(
        fileName = "SO_EnemyAttack_Melee",
        menuName = "AfterDark Protocol/Enemies/Attacks/Melee Strike")]
    public class MeleeAttackBehaviorSO : EnemyAttackBehaviorSO
    {
        [Header("Melee Settings")]
        [SerializeField, Min(0f)] private float _reachTolerance = 0.45f;
        [SerializeField, Min(0f)] private float _knockbackForce = 3f;
        [SerializeField] private StatusEffectDataSO[] _onHitStatusEffects;

        public override bool ExecuteAttack(in EnemyAttackContext context)
        {
            if (context.Target == null)
            {
                return false;
            }

            Vector3 targetPoint = context.TargetPoint;
            Vector3 toTarget = targetPoint - context.EnemyTransform.position;
            toTarget.y = 0f;

            float maxReach = context.Data.AttackRange + _reachTolerance;
            if (toTarget.sqrMagnitude > maxReach * maxReach)
            {
                return false;
            }

            IDamageable targetDamageable = context.Target.GetComponentInParent<IDamageable>();
            if (targetDamageable == null || !targetDamageable.IsAlive)
            {
                return false;
            }

            Vector3 hitNormal = toTarget.sqrMagnitude > 0.0001f ? -toTarget.normalized : -context.EnemyTransform.forward;
            DamageInfo damageInfo = new DamageInfo(
                amount: context.Data.AttackDamage,
                damageType: context.Data.DamageType,
                hitPoint: targetPoint,
                hitNormal: hitNormal,
                knockbackForce: _knockbackForce,
                source: context.EnemyObject,
                statusEffects: _onHitStatusEffects);

            targetDamageable.TakeDamage(damageInfo);
            return true;
        }
    }
}
