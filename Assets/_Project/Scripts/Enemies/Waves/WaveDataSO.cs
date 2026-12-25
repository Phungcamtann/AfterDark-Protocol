using System;
using System.Collections.Generic;
using AfterDarkProtocol.Enemies.Boss;
using UnityEngine;

namespace AfterDarkProtocol.Enemies.Waves
{
    [Serializable]
    public struct WaveSpawnGroup
    {
        [SerializeField] private EnemyController _enemyPrefab;
        [SerializeField, Min(1)] private int _count;
        [SerializeField, Min(0.05f)] private float _spawnInterval;
        [SerializeField, Min(0f)] private float _startDelay;

        public EnemyController EnemyPrefab => _enemyPrefab;
        public int Count => _count;
        public float SpawnInterval => _spawnInterval;
        public float StartDelay => _startDelay;

        public WaveSpawnGroup(EnemyController enemyPrefab, int count, float spawnInterval, float startDelay = 0f)
        {
            _enemyPrefab = enemyPrefab;
            _count = Mathf.Max(1, count);
            _spawnInterval = Mathf.Max(0.05f, spawnInterval);
            _startDelay = Mathf.Max(0f, startDelay);
        }
    }

    /// <summary>
    /// Data-driven configuration for a single horde wave, supporting multiple parallel
    /// enemy spawn groups, concurrent alive cap (30-50 horde performance), and an optional boss.
    /// </summary>
    [CreateAssetMenu(
        fileName = "SO_Wave_New",
        menuName = "AfterDark Protocol/Enemies/Wave Data")]
    public class WaveDataSO : ScriptableObject
    {
        [Header("Wave Identity & Pacing")]
        [SerializeField] private string _waveName = "Wave 1";
        [SerializeField, Min(0f)] private float _delayBeforeWave = 2.5f;
        [SerializeField, Min(1)] private int _maxConcurrentAlive = 35;
        [SerializeField, Min(0)] private int _roundClearBonusScrap = 150;

        [Header("Horde Spawn Groups")]
        [SerializeField] private List<WaveSpawnGroup> _spawnGroups = new List<WaveSpawnGroup>();

        [Header("Optional Boss")]
        [SerializeField] private BossController _bossPrefab;
        [SerializeField, Min(0f)] private float _bossSpawnDelay = 2.0f;

        public string WaveName => _waveName;
        public float DelayBeforeWave => _delayBeforeWave;
        public int MaxConcurrentAlive => _maxConcurrentAlive;
        public int RoundClearBonusScrap => _roundClearBonusScrap;
        public IReadOnlyList<WaveSpawnGroup> SpawnGroups => _spawnGroups;
        public BossController BossPrefab => _bossPrefab;
        public float BossSpawnDelay => _bossSpawnDelay;
        public bool HasBoss => _bossPrefab != null;

        public int GetTotalRegularEnemyCount()
        {
            int total = 0;
            if (_spawnGroups == null)
            {
                return total;
            }

            for (int i = 0; i < _spawnGroups.Count; i++)
            {
                if (_spawnGroups[i].EnemyPrefab != null)
                {
                    total += Mathf.Max(0, _spawnGroups[i].Count);
                }
            }

            return total;
        }
    }
}
