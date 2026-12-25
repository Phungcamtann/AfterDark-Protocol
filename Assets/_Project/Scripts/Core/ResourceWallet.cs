using System;
using AfterDarkProtocol.Enemies.Waves;
using UnityEngine;

namespace AfterDarkProtocol.Core
{
    /// <summary>
    /// Tracks player tactical resources (Scrap) for building, repairing, and selling towers.
    /// Automatically listens to <see cref="WaveSpawner.OnAnyEnemyKilled"/> for kill rewards
    /// and is designed to expand cleanly into Phase E multi-resource Auto-Loot.
    /// </summary>
    public class ResourceWallet : MonoBehaviour
    {
        [Header("Starting & Reward Settings")]
        [SerializeField, Min(0)] private int _startingScrap = 500;
        [SerializeField, Min(0)] private int _scrapPerKill = 15;
        [SerializeField] private WaveSpawner _waveSpawner;

        public int CurrentScrap { get; private set; }

        public event Action<int> OnScrapChanged;
        public event Action<int> OnScrapGained;
        public event Action<int> OnScrapSpent;

        private void Awake()
        {
            CurrentScrap = _startingScrap;

            if (_waveSpawner == null)
            {
                _waveSpawner = FindAnyObjectByType<WaveSpawner>();
            }
        }

        private void OnEnable()
        {
            if (_waveSpawner != null)
            {
                _waveSpawner.OnAnyEnemyKilled += HandleAnyEnemyKilled;
            }
        }

        private void OnDisable()
        {
            if (_waveSpawner != null)
            {
                _waveSpawner.OnAnyEnemyKilled -= HandleAnyEnemyKilled;
            }
        }

        private void Start()
        {
            OnScrapChanged?.Invoke(CurrentScrap);
        }

        public bool CanAfford(int cost)
        {
            return cost <= 0 || CurrentScrap >= cost;
        }

        public bool TrySpend(int cost)
        {
            if (cost <= 0)
            {
                return true;
            }

            if (CurrentScrap < cost)
            {
                return false;
            }

            CurrentScrap -= cost;
            OnScrapSpent?.Invoke(cost);
            OnScrapChanged?.Invoke(CurrentScrap);
            return true;
        }

        public void AddScrap(int amount)
        {
            if (amount <= 0)
            {
                return;
            }

            CurrentScrap += amount;
            OnScrapGained?.Invoke(amount);
            OnScrapChanged?.Invoke(CurrentScrap);
        }

        private void HandleAnyEnemyKilled()
        {
            if (_scrapPerKill > 0)
            {
                AddScrap(_scrapPerKill);
            }
        }
    }
}
