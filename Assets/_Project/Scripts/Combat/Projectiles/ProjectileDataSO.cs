using System.Collections.Generic;
using AfterDarkProtocol.Combat.StatusEffects;
using AfterDarkProtocol.Core;
using UnityEngine;

namespace AfterDarkProtocol.Combat.Projectiles
{
    /// <summary>
    /// Defines a specific ammo/projectile type (ballistics, piercing, damage type, and attached status effects).
    /// Separate from <c>WeaponDataSO</c> so special weapons can share or swap distinct ammo types cleanly.
    /// </summary>
    [CreateAssetMenu(
        fileName = "SO_Projectile_Standard",
        menuName = "AfterDark Protocol/Combat/Projectile Data")]
    public class ProjectileDataSO : ScriptableObject
    {
        [Header("Prefab & Visuals")]
        [SerializeField] private Projectile _prefab;
        [SerializeField] private Color _tintColor = new Color(1f, 0.85f, 0.25f, 1f);

        [Header("Ballistics")]
        [SerializeField, Min(1f)] private float _speed = 32f;
        [SerializeField, Min(0.05f)] private float _lifetime = 2.5f;
        [SerializeField, Min(1f)] private float _maxRange = 40f;
        [SerializeField, Min(0.01f)] private float _hitRadius = 0.14f;
        [SerializeField, Min(0f)] private float _gravityMultiplier = 0f;
        [SerializeField, Min(0)] private int _pierceCount = 0;
        [SerializeField] private LayerMask _hitMask = ~0;

        [Header("Damage & Effects")]
        [SerializeField] private DamageType _damageType = DamageType.Physical;
        [SerializeField] private float _bonusDamage = 0f;
        [SerializeField, Min(0f)] private float _knockbackForce = 2f;
        [SerializeField] private StatusEffectDataSO[] _onHitStatusEffects;

        public Projectile Prefab => _prefab;
        public Color TintColor => _tintColor;
        public float Speed => _speed;
        public float Lifetime => _lifetime;
        public float MaxRange => _maxRange;
        public float HitRadius => _hitRadius;
        public float GravityMultiplier => _gravityMultiplier;
        public int PierceCount => _pierceCount;
        public LayerMask HitMask => _hitMask;
        public DamageType DamageType => _damageType;
        public float BonusDamage => _bonusDamage;
        public float KnockbackForce => _knockbackForce;
        public IReadOnlyList<IStatusEffectDefinition> OnHitStatusEffects => _onHitStatusEffects;
    }
}
