using System;
using UnityEngine;

namespace AfterDarkProtocol.Core
{
    /// <summary>
    /// Reusable health component that implements <see cref="IDamageable"/> and exposes C# events
    /// for UI, VFX, audio, and status effect listeners.
    /// </summary>
    public class HealthComponent : MonoBehaviour, IDamageable
    {
        [Header("Health Settings")]
        [SerializeField] private float _maxHealth = 100f;
        [SerializeField] private CombatTeam _team = CombatTeam.Neutral;

        public CombatTeam Team => _team;
        public float MaxHealth => _maxHealth;
        public float CurrentHealth { get; private set; }
        public float NormalizedHealth => _maxHealth > 0f ? CurrentHealth / _maxHealth : 0f;
        public bool IsAlive => CurrentHealth > 0f;
        public DamageInfo LastDamageInfo { get; private set; }

        /// <summary>
        /// Generic invulnerability toggle (e.g., for shields or cutscenes).
        /// Intentionally not tied to PlayerDash.
        /// </summary>
        public bool IsInvulnerable { get; set; }

        public event Action<float, float> OnHealthChanged;
        public event Action<DamageInfo> OnDamaged;
        public event Action OnDied;

        private void Awake()
        {
            _maxHealth = Mathf.Max(1f, _maxHealth);
            CurrentHealth = _maxHealth;
        }

        public void TakeDamage(in DamageInfo damageInfo)
        {
            if (!IsAlive || IsInvulnerable || damageInfo.Amount <= 0f)
            {
                return;
            }

            LastDamageInfo = damageInfo;
            CurrentHealth = Mathf.Max(0f, CurrentHealth - damageInfo.Amount);
            OnHealthChanged?.Invoke(CurrentHealth, _maxHealth);
            OnDamaged?.Invoke(damageInfo);

            if (CurrentHealth <= 0f)
            {
                OnDied?.Invoke();
            }
        }

        public void Heal(float amount)
        {
            if (!IsAlive || amount <= 0f)
            {
                return;
            }

            float newHealth = Mathf.Min(_maxHealth, CurrentHealth + amount);
            if (Mathf.Approximately(newHealth, CurrentHealth))
            {
                return;
            }

            CurrentHealth = newHealth;
            OnHealthChanged?.Invoke(CurrentHealth, _maxHealth);
        }

        public void ResetHealth()
        {
            CurrentHealth = _maxHealth;
            OnHealthChanged?.Invoke(CurrentHealth, _maxHealth);
        }

        /// <summary>
        /// Sets maximum health dynamically (e.g., from an EnemyDataSO) and resets current health to full.
        /// </summary>
        public void InitializeHealth(float maxHealth)
        {
            _maxHealth = Mathf.Max(1f, maxHealth);
            CurrentHealth = _maxHealth;
            OnHealthChanged?.Invoke(CurrentHealth, _maxHealth);
        }

        public void SetTeam(CombatTeam team)
        {
            _team = team;
        }
    }
}
