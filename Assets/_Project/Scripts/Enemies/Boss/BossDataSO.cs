using AfterDarkProtocol.Combat.Projectiles;
using AfterDarkProtocol.Core;
using UnityEngine;

namespace AfterDarkProtocol.Enemies.Boss
{
    /// <summary>
    /// Data-driven configuration for a 2-phase raid boss featuring Slam AoE,
    /// Acid Barrage fan projectiles, and Phase 2 Summon Adds.
    /// </summary>
    [CreateAssetMenu(
        fileName = "SO_Boss_New",
        menuName = "AfterDark Protocol/Enemies/Boss Data")]
    public class BossDataSO : ScriptableObject
    {
        [Header("Identity & Visuals")]
        [SerializeField] private string _bossName = "Brood Tyrant";
        [SerializeField] private Color _phase1Color = new Color(0.45f, 0.12f, 0.22f, 1f);
        [SerializeField] private Color _phase2EnrageColor = new Color(0.78f, 0.12f, 0.12f, 1f);

        [Header("Health & Phase Transition")]
        [SerializeField, Min(100f)] private float _maxHealth = 1200f;
        [SerializeField, Range(0.15f, 0.85f)] private float _phase2HealthThreshold = 0.5f;
        [SerializeField, Min(1f)] private float _phase2SpeedMultiplier = 1.25f;
        [SerializeField, Range(0.4f, 1f)] private float _phase2CooldownMultiplier = 0.72f;

        [Header("Locomotion")]
        [SerializeField, Min(0.5f)] private float _moveSpeed = 3.8f;
        [SerializeField, Min(1f)] private float _acceleration = 24f;
        [SerializeField, Min(60f)] private float _angularSpeed = 240f;
        [SerializeField, Min(0.5f)] private float _stoppingDistance = 2.6f;

        [Header("Skill 1: Slam AoE (Melee)")]
        [SerializeField, Min(1f)] private float _slamRange = 3.6f;
        [SerializeField, Min(1f)] private float _slamRadius = 4.2f;
        [SerializeField, Min(1f)] private float _slamDamage = 32f;
        [SerializeField] private DamageType _slamDamageType = DamageType.Physical;
        [SerializeField, Min(0.2f)] private float _slamTelegraphDuration = 0.85f;
        [SerializeField, Min(0.5f)] private float _slamCooldown = 3.5f;
        [SerializeField, Min(0.1f)] private float _slamRecoverDuration = 0.55f;
        [SerializeField, Min(0f)] private float _slamCameraShake = 0.45f;
        [SerializeField] private Color _slamTelegraphColor = new Color(1f, 0.18f, 0.12f, 1f);

        [Header("Skill 2: Acid Barrage (Ranged Fan)")]
        [SerializeField, Min(1f)] private float _barrageMinRange = 4.0f;
        [SerializeField, Min(4f)] private float _barrageMaxRange = 16.0f;
        [SerializeField] private ProjectileDataSO _barrageProjectileData;
        [SerializeField, Min(1f)] private float _barrageDamage = 14f;
        [SerializeField, Min(3)] private int _barragePelletCountPhase1 = 5;
        [SerializeField, Min(3)] private int _barragePelletCountPhase2 = 7;
        [SerializeField, Range(15f, 120f)] private float _barrageSpreadAngle = 55f;
        [SerializeField, Min(0.2f)] private float _barrageTelegraphDuration = 0.75f;
        [SerializeField, Min(0.5f)] private float _barrageCooldown = 5.0f;
        [SerializeField, Min(0.1f)] private float _barrageRecoverDuration = 0.45f;
        [SerializeField] private Color _barrageTelegraphColor = new Color(0.28f, 0.92f, 0.25f, 1f);

        [Header("Skill 3: Summon Adds (Phase 2 Only)")]
        [SerializeField] private EnemyController[] _summonPrefabs;
        [SerializeField, Min(1)] private int _summonCount = 4;
        [SerializeField, Min(1.5f)] private float _summonRadius = 4.5f;
        [SerializeField, Min(0.2f)] private float _summonTelegraphDuration = 0.9f;
        [SerializeField, Min(2f)] private float _summonCooldown = 14.0f;
        [SerializeField, Min(0.1f)] private float _summonRecoverDuration = 0.45f;
        [SerializeField, Min(1)] private int _summonMaxConcurrentEnemies = 18;
        [SerializeField] private Color _summonTelegraphColor = new Color(0.75f, 0.22f, 0.95f, 1f);

        [Header("Death")]
        [SerializeField, Min(0f)] private float _destroyDelayOnDeath = 2.0f;

        public string BossName => _bossName;
        public Color Phase1Color => _phase1Color;
        public Color Phase2EnrageColor => _phase2EnrageColor;
        public float MaxHealth => _maxHealth;
        public float Phase2HealthThreshold => _phase2HealthThreshold;
        public float Phase2SpeedMultiplier => _phase2SpeedMultiplier;
        public float Phase2CooldownMultiplier => _phase2CooldownMultiplier;

        public float MoveSpeed => _moveSpeed;
        public float Acceleration => _acceleration;
        public float AngularSpeed => _angularSpeed;
        public float StoppingDistance => _stoppingDistance;

        public float SlamRange => _slamRange;
        public float SlamRadius => _slamRadius;
        public float SlamDamage => _slamDamage;
        public DamageType SlamDamageType => _slamDamageType;
        public float SlamTelegraphDuration => _slamTelegraphDuration;
        public float SlamCooldown => _slamCooldown;
        public float SlamRecoverDuration => _slamRecoverDuration;
        public float SlamCameraShake => _slamCameraShake;
        public Color SlamTelegraphColor => _slamTelegraphColor;

        public float BarrageMinRange => _barrageMinRange;
        public float BarrageMaxRange => _barrageMaxRange;
        public ProjectileDataSO BarrageProjectileData => _barrageProjectileData;
        public float BarrageDamage => _barrageDamage;
        public int BarragePelletCountPhase1 => _barragePelletCountPhase1;
        public int BarragePelletCountPhase2 => _barragePelletCountPhase2;
        public float BarrageSpreadAngle => _barrageSpreadAngle;
        public float BarrageTelegraphDuration => _barrageTelegraphDuration;
        public float BarrageCooldown => _barrageCooldown;
        public float BarrageRecoverDuration => _barrageRecoverDuration;
        public Color BarrageTelegraphColor => _barrageTelegraphColor;

        public EnemyController[] SummonPrefabs => _summonPrefabs;
        public int SummonCount => _summonCount;
        public float SummonRadius => _summonRadius;
        public float SummonTelegraphDuration => _summonTelegraphDuration;
        public float SummonCooldown => _summonCooldown;
        public float SummonRecoverDuration => _summonRecoverDuration;
        public int SummonMaxConcurrentEnemies => _summonMaxConcurrentEnemies;
        public Color SummonTelegraphColor => _summonTelegraphColor;

        public float DestroyDelayOnDeath => _destroyDelayOnDeath;
    }
}
