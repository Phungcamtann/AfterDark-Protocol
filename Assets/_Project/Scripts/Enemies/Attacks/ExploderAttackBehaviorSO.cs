using System.Collections.Generic;
using AfterDarkProtocol.Combat.StatusEffects;
using AfterDarkProtocol.Core;
using UnityEngine;

namespace AfterDarkProtocol.Enemies.Attacks
{
    /// <summary>
    /// Kamikaze AoE explosion behavior. Damages all nearby <see cref="IDamageable"/> entities,
    /// triggers strong camera shake via <c>TopDownCameraController.AddShake</c>, and kills itself.
    /// </summary>
    [CreateAssetMenu(
        fileName = "SO_EnemyAttack_Explode",
        menuName = "AfterDark Protocol/Enemies/Attacks/Kamikaze Explosion")]
    public class ExploderAttackBehaviorSO : EnemyAttackBehaviorSO
    {
        private static readonly Collider[] OverlapBuffer = new Collider[32];
        private static readonly HashSet<IDamageable> DamagedTargets = new HashSet<IDamageable>();

        [Header("Explosion Settings")]
        [SerializeField, Min(0.5f)] private float _explosionRadius = 4.2f;
        [SerializeField, Min(0f)] private float _knockbackForce = 8f;
        [SerializeField] private LayerMask _hitMask = ~0;
        [SerializeField] private StatusEffectDataSO[] _onHitStatusEffects;

        [Header("Friendly Fire & Tactical Detonation")]
        [Tooltip("If false, self-detonation only hurts opposing teams so exploders don't wipe their own wave.")]
        [SerializeField] private bool _damageAlliesOnSelfDetonate = false;

        [Tooltip("If true, shooting and killing this exploder before it self-detonates triggers a hazard blast.")]
        [SerializeField] private bool _detonateWhenKilledByOpponent = true;

        [Tooltip("If true, a player-triggered detonation damages nearby enemies as a tactical reward.")]
        [SerializeField] private bool _damageAlliesWhenKilledByOpponent = true;

        [SerializeField, Range(0.1f, 2f)] private float _killedExplosionDamageMultiplier = 1f;

        [Header("Feedback")]
        [SerializeField, Range(0f, 1f)] private float _cameraShakeIntensity = 0.8f;
        [SerializeField] private Color _explosionColor = new Color(1f, 0.48f, 0.1f, 1f);

        public override bool ExecuteAttack(in EnemyAttackContext context)
        {
            Detonate(
                context,
                damageAllies: _damageAlliesOnSelfDetonate,
                damageMultiplier: 1f,
                damageSource: context.EnemyObject);

            // Detonation destroys the exploder itself (source == self prevents OnEnemyKilled from double-exploding)
            IDamageable selfDamageable = context.EnemyObject.GetComponent<IDamageable>();
            if (selfDamageable != null && selfDamageable.IsAlive)
            {
                DamageInfo selfKill = new DamageInfo(
                    amount: 999999f,
                    damageType: DamageType.Explosive,
                    hitPoint: context.EnemyTransform.position,
                    hitNormal: Vector3.up,
                    knockbackForce: 0f,
                    source: context.EnemyObject,
                    statusEffects: null);

                selfDamageable.TakeDamage(selfKill);
            }

            return true;
        }

        public override void OnEnemyKilled(in EnemyAttackContext context, in DamageInfo lethalDamage)
        {
            if (!_detonateWhenKilledByOpponent || lethalDamage.Source == null || lethalDamage.Source == context.EnemyObject)
            {
                return;
            }

            IDamageable selfDamageable = context.EnemyObject.GetComponent<IDamageable>();
            IDamageable killerDamageable = lethalDamage.Source.GetComponentInParent<IDamageable>();

            // Only trigger tactical hazard blast if killed by an opposing team (e.g., Player)
            if (selfDamageable != null && killerDamageable != null && killerDamageable.Team == selfDamageable.Team)
            {
                return;
            }

            Detonate(
                context,
                damageAllies: _damageAlliesWhenKilledByOpponent,
                damageMultiplier: _killedExplosionDamageMultiplier,
                damageSource: lethalDamage.Source);
        }

        private void Detonate(
            in EnemyAttackContext context,
            bool damageAllies,
            float damageMultiplier,
            GameObject damageSource)
        {
            Vector3 center = context.EnemyTransform.position;
            IDamageable selfDamageable = context.EnemyObject.GetComponent<IDamageable>();
            CombatTeam selfTeam = selfDamageable != null ? selfDamageable.Team : CombatTeam.Enemy;

            int hitCount = Physics.OverlapSphereNonAlloc(
                center,
                _explosionRadius,
                OverlapBuffer,
                _hitMask,
                QueryTriggerInteraction.Ignore);

            DamagedTargets.Clear();

            for (int i = 0; i < hitCount; i++)
            {
                Collider col = OverlapBuffer[i];
                if (col == null || col.transform.IsChildOf(context.EnemyTransform))
                {
                    continue;
                }

                IDamageable damageable = col.GetComponentInParent<IDamageable>();
                if (damageable == null || !damageable.IsAlive)
                {
                    continue;
                }

                if (!damageAllies && selfTeam != CombatTeam.Neutral && damageable.Team == selfTeam)
                {
                    continue;
                }

                if (!DamagedTargets.Add(damageable))
                {
                    continue;
                }

                Vector3 hitPoint = col.ClosestPoint(center);
                Vector3 hitNormal = (hitPoint - center).sqrMagnitude > 0.0001f
                    ? (hitPoint - center).normalized
                    : Vector3.up;

                DamageInfo explosionDamage = new DamageInfo(
                    amount: context.Data.AttackDamage * damageMultiplier,
                    damageType: DamageType.Explosive,
                    hitPoint: hitPoint,
                    hitNormal: hitNormal,
                    knockbackForce: _knockbackForce,
                    source: damageSource,
                    statusEffects: _onHitStatusEffects);

                damageable.TakeDamage(explosionDamage);
            }

            if (context.CameraController != null && _cameraShakeIntensity > 0f)
            {
                context.CameraController.AddShake(_cameraShakeIntensity);
            }

            ExplosionVisualEffect.Spawn(center + Vector3.up * 0.5f, _explosionRadius, _explosionColor);
        }
    }
}
