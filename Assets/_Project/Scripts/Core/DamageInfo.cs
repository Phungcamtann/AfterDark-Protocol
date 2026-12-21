using System.Collections.Generic;
using UnityEngine;

namespace AfterDarkProtocol.Core
{
    /// <summary>
    /// Immutable payload describing a single hit or damage tick.
    /// </summary>
    public readonly struct DamageInfo
    {
        public float Amount { get; }
        public DamageType DamageType { get; }
        public Vector3 HitPoint { get; }
        public Vector3 HitNormal { get; }
        public float KnockbackForce { get; }
        public GameObject Source { get; }
        public IReadOnlyList<IStatusEffectDefinition> StatusEffects { get; }

        public DamageInfo(
            float amount,
            DamageType damageType = DamageType.Physical,
            Vector3 hitPoint = default,
            Vector3 hitNormal = default,
            float knockbackForce = 0f,
            GameObject source = null,
            IReadOnlyList<IStatusEffectDefinition> statusEffects = null)
        {
            Amount = amount;
            DamageType = damageType;
            HitPoint = hitPoint;
            HitNormal = hitNormal;
            KnockbackForce = knockbackForce;
            Source = source;
            StatusEffects = statusEffects;
        }
    }
}
