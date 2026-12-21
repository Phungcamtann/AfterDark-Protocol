using AfterDarkProtocol.Core;
using UnityEngine;

namespace AfterDarkProtocol.Enemies
{
    /// <summary>
    /// Data-driven enemy archetype configuration combining locomotion, aggro rules,
    /// combat stats, visuals, and a pluggable <see cref="EnemyAttackBehaviorSO"/>.
    /// </summary>
    [CreateAssetMenu(
        fileName = "SO_Enemy_New",
        menuName = "AfterDark Protocol/Enemies/Enemy Data")]
    public class EnemyDataSO : ScriptableObject
    {
        [Header("Identity & Visuals")]
        [SerializeField] private string _enemyName = "Stalker";
        [SerializeField] private Color _baseColor = new Color(0.65f, 0.18f, 0.22f, 1f);

        [Header("Health & Locomotion")]
        [SerializeField, Min(1f)] private float _maxHealth = 80f;
        [SerializeField, Min(0.5f)] private float _moveSpeed = 4.5f;
        [SerializeField, Min(1f)] private float _acceleration = 28f;
        [SerializeField, Min(60f)] private float _angularSpeed = 360f;
        [SerializeField, Min(0.2f)] private float _stoppingDistance = 1.6f;

        [Header("Aggro & Detection")]
        [SerializeField] private EnemyAggroMode _aggroMode = EnemyAggroMode.DetectionRange;
        [SerializeField, Min(1f)] private float _detectionRange = 11f;
        [SerializeField] private bool _aggroOnDamaged = true;

        [Header("Combat")]
        [SerializeField, Min(0.5f)] private float _attackRange = 2f;
        [SerializeField, Min(0.1f)] private float _attackCooldown = 1.1f;
        [SerializeField, Min(0f)] private float _attackDamage = 15f;
        [SerializeField] private DamageType _damageType = DamageType.Physical;
        [SerializeField] private EnemyAttackBehaviorSO _attackBehavior;
        [SerializeField, Min(0f)] private float _destroyDelayOnDeath = 1.2f;

        [Header("Line of Sight")]
        [SerializeField] private bool _requiresLineOfSight = true;
        [SerializeField, Min(0.05f)] private float _lineOfSightRadius = 0.15f;
        [SerializeField] private LayerMask _lineOfSightMask = ~0;

        public string EnemyName => _enemyName;
        public Color BaseColor => _baseColor;
        public float MaxHealth => _maxHealth;
        public float MoveSpeed => _moveSpeed;
        public float Acceleration => _acceleration;
        public float AngularSpeed => _angularSpeed;
        public float StoppingDistance => _stoppingDistance;
        public EnemyAggroMode AggroMode => _aggroMode;
        public float DetectionRange => _detectionRange;
        public bool AggroOnDamaged => _aggroOnDamaged;
        public float AttackRange => _attackRange;
        public float AttackCooldown => _attackCooldown;
        public float AttackDamage => _attackDamage;
        public DamageType DamageType => _damageType;
        public EnemyAttackBehaviorSO AttackBehavior => _attackBehavior;
        public float DestroyDelayOnDeath => _destroyDelayOnDeath;
        public bool RequiresLineOfSight => _requiresLineOfSight;
        public float LineOfSightRadius => _lineOfSightRadius;
        public LayerMask LineOfSightMask => _lineOfSightMask;
    }
}
