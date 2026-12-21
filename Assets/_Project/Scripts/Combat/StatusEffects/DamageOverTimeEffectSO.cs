using AfterDarkProtocol.Core;
using UnityEngine;

namespace AfterDarkProtocol.Combat.StatusEffects
{
    /// <summary>
    /// Reusable Damage-over-Time (DoT) status effect asset.
    /// Configure in Inspector to create Burn, Poison, Bleed, etc. without writing new code.
    /// </summary>
    [CreateAssetMenu(
        fileName = "SO_Effect_DoT",
        menuName = "AfterDark Protocol/Combat/Status Effects/Damage Over Time")]
    public class DamageOverTimeEffectSO : StatusEffectDataSO
    {
        [Header("DoT Settings")]
        [SerializeField, Min(0.1f)] private float _damagePerTick = 5f;
        [SerializeField] private DamageType _damageType = DamageType.Fire;

        public float DamagePerTick => _damagePerTick;
        public DamageType DamageType => _damageType;

        public override StatusEffectInstance CreateInstance(GameObject target, GameObject source)
        {
            return new DamageOverTimeInstance(this, target, source);
        }

        private sealed class DamageOverTimeInstance : StatusEffectInstance
        {
            private readonly DamageOverTimeEffectSO _dotData;
            private readonly IDamageable _damageable;

            public DamageOverTimeInstance(DamageOverTimeEffectSO data, GameObject target, GameObject source)
                : base(data, target, source)
            {
                _dotData = data;
                _damageable = target != null ? target.GetComponent<IDamageable>() : null;
            }

            public override void OnTick()
            {
                if (_damageable == null || !_damageable.IsAlive)
                {
                    return;
                }

                float tickDamage = _dotData.DamagePerTick * Stacks;
                Vector3 hitPoint = Target != null ? Target.transform.position : Vector3.zero;

                DamageInfo dotDamage = new DamageInfo(
                    amount: tickDamage,
                    damageType: _dotData.DamageType,
                    hitPoint: hitPoint,
                    hitNormal: Vector3.up,
                    knockbackForce: 0f,
                    source: Source,
                    statusEffects: null);

                _damageable.TakeDamage(dotDamage);
            }
        }
    }
}
