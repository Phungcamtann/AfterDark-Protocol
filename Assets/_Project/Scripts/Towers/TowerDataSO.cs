using AfterDarkProtocol.Combat.Projectiles;
using UnityEngine;

namespace AfterDarkProtocol.Towers
{
    /// <summary>
    /// Data-driven configuration for any buildable defensive tower (Turret, Light, Barricade).
    /// Supports economy balance, OverlapBox placement footprint, vision radius, and combat stats.
    /// </summary>
    [CreateAssetMenu(
        fileName = "SO_Tower_New",
        menuName = "AfterDark Protocol/Towers/Tower Data")]
    public class TowerDataSO : ScriptableObject
    {
        [Header("Identity & Economy")]
        [SerializeField] private string _towerName = "Sentry Turret";
        [SerializeField] private TowerType _towerType = TowerType.Turret;
        [SerializeField] private string _hotkeyLabel = "1";
        [SerializeField, Min(0)] private int _buildCost = 120;
        [SerializeField, Range(0f, 1f)] private float _sellRefundRatio = 0.7f;
        [SerializeField, Min(0)] private int _repairCostPer100Hp = 20;

        [Header("Placement & Footprint")]
        [SerializeField] private TowerBase _prefab;
        [SerializeField] private Vector3 _footprintSize = new Vector3(2.2f, 2.5f, 2.2f);
        [SerializeField] private bool _allowRotation = true;

        [Header("Durability & Vision Light")]
        [SerializeField, Min(10f)] private float _maxHealth = 220f;
        [SerializeField, Min(0f)] private float _visionRadius = 6f;
        [SerializeField] private Color _lightColor = new Color(0.95f, 0.90f, 0.78f, 1f);
        [SerializeField, Min(0f)] private float _lightIntensity = 25f;

        [Header("Turret Combat (Turret Type Only)")]
        [SerializeField, Min(0f)] private float _attackRange = 14f;
        [SerializeField, Min(0.1f)] private float _fireRate = 4.5f;
        [SerializeField, Min(0f)] private float _damage = 14f;
        [SerializeField, Min(30f)] private float _turnSpeed = 280f;
        [SerializeField] private ProjectileDataSO _projectileData;

        [Header("Barricade Passive (Barricade Type Only)")]
        [SerializeField, Min(0f)] private float _thornsReflectDamage = 0f;

        [Header("Feedback")]
        [SerializeField] private Color _hitFlashColor = new Color(1f, 0.35f, 0.28f, 1f);
        [SerializeField, Min(0.02f)] private float _hitFlashDuration = 0.1f;

        public string TowerName => _towerName;
        public TowerType TowerType => _towerType;
        public string HotkeyLabel => _hotkeyLabel;
        public int BuildCost => _buildCost;
        public float SellRefundRatio => _sellRefundRatio;
        public int SellRefundAmount => Mathf.RoundToInt(_buildCost * _sellRefundRatio);
        public int RepairCostPer100Hp => _repairCostPer100Hp;

        public TowerBase Prefab => _prefab;
        public Vector3 FootprintSize => _footprintSize;
        public bool AllowRotation => _allowRotation;

        public float MaxHealth => _maxHealth;
        public float VisionRadius => _visionRadius;
        public Color LightColor => _lightColor;
        public float LightIntensity => _lightIntensity;

        public float AttackRange => _attackRange;
        public float FireRate => _fireRate;
        public float Damage => _damage;
        public float TurnSpeed => _turnSpeed;
        public ProjectileDataSO ProjectileData => _projectileData;

        public float ThornsReflectDamage => _thornsReflectDamage;
        public Color HitFlashColor => _hitFlashColor;
        public float HitFlashDuration => _hitFlashDuration;

        /// <summary>
        /// Preview radius shown under the placement ghost (attack range for Turret, vision radius for Light/Barricade).
        /// </summary>
        public float PreviewRangeRadius => _towerType == TowerType.Turret ? _attackRange : _visionRadius;

        public int CalculateRepairCost(float missingHealth)
        {
            if (missingHealth <= 0.5f || _repairCostPer100Hp <= 0)
            {
                return 0;
            }

            return Mathf.Max(1, Mathf.CeilToInt((missingHealth / 100f) * _repairCostPer100Hp));
        }
    }
}
