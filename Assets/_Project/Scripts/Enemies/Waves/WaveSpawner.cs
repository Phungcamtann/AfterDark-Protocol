using System;
using System.Collections.Generic;
using AfterDarkProtocol.Combat.Projectiles;
using AfterDarkProtocol.Enemies.Boss;
using AfterDarkProtocol.Player;
using UnityEngine;

namespace AfterDarkProtocol.Enemies.Waves
{
    /// <summary>
    /// Orchestrates data-driven horde waves using <see cref="EnemyPool"/>, safe distance-filtered
    /// <see cref="EnemySpawnPoint"/> selection, concurrent enemy caps, and optional boss encounters.
    /// Emits decoupled C# events for HUD and GameManager listeners.
    /// </summary>
    public class WaveSpawner : MonoBehaviour
    {
        private struct ActiveGroupTracker
        {
            public WaveSpawnGroup Group;
            public int SpawnedCount;
            public float NextSpawnTime;
        }

        [Header("Wave Configuration")]
        [SerializeField] private List<WaveDataSO> _waves = new List<WaveDataSO>();
        [SerializeField] private bool _autoStartOnPlay = false;
        [SerializeField] private bool _prewarmPoolsOnStart = true;
        [SerializeField, Min(0)] private int _prewarmPerPrefabCap = 20;

        [Header("Spawn Points")]
        [SerializeField] private List<EnemySpawnPoint> _spawnPoints = new List<EnemySpawnPoint>();
        [SerializeField, Min(0f)] private float _minSpawnDistanceFromPlayer = 10f;

        [Header("Scene Dependencies")]
        [SerializeField] private EnemyPool _enemyPool;
        [SerializeField] private ProjectilePool _projectilePool;
        [SerializeField] private TopDownCameraController _cameraController;
        [SerializeField] private Transform _playerTarget;

        private readonly List<ActiveGroupTracker> _activeGroups = new List<ActiveGroupTracker>(8);
        private readonly List<EnemySpawnPoint> _validSpawnCandidates = new List<EnemySpawnPoint>(16);
        private readonly HashSet<EnemyController> _aliveEnemies = new HashSet<EnemyController>();

        private WaveDataSO _currentWave;
        private BossController _activeBoss;
        private int _currentWaveIndex = -1;
        private int _remainingRegularToSpawn;
        private float _wavePrepTimer;
        private float _bossSpawnTime;
        private bool _bossPendingSpawn;

        public WaveSpawnerState State { get; private set; } = WaveSpawnerState.Idle;
        public int CurrentWaveNumber => _currentWaveIndex + 1;
        public int NextWaveNumber => Mathf.Min(TotalWaves, _currentWaveIndex + 2);
        public int TotalWaves => _waves != null ? _waves.Count : 0;
        public bool HasMoreWaves => _waves != null && (_currentWaveIndex + 1) < _waves.Count;
        public WaveDataSO CurrentWaveData => _currentWave;
        public int AliveRegularEnemyCount => _aliveEnemies.Count;
        public IReadOnlyCollection<EnemyController> AliveEnemies => _aliveEnemies;
        public int TotalAliveCount => _aliveEnemies.Count + (_activeBoss != null ? 1 : 0);
        public int RemainingToSpawn => _remainingRegularToSpawn + (_bossPendingSpawn ? 1 : 0);
        public BossController ActiveBoss => _activeBoss;

        public event Action<int, int, float> OnWaveStarting;
        public event Action<int, int, WaveDataSO> OnWaveStarted;
        public event Action<int, int> OnEnemyCountChanged;
        public event Action OnAnyEnemyKilled;
        public event Action<BossController> OnBossSpawned;
        public event Action<int, int> OnWaveCleared;
        public event Action OnAllWavesCleared;

        private void Awake()
        {
            ResolveDependencies();
        }

        private void Start()
        {
            if (_prewarmPoolsOnStart)
            {
                PrewarmWavePools();
            }

            if (_autoStartOnPlay && _waves != null && _waves.Count > 0)
            {
                StartWaves();
            }
        }

        private void OnDestroy()
        {
            foreach (EnemyController enemy in _aliveEnemies)
            {
                if (enemy != null)
                {
                    enemy.OnEnemyDied -= HandleRegularEnemyDied;
                }
            }

            _aliveEnemies.Clear();

            if (_activeBoss != null)
            {
                _activeBoss.OnBossDied -= HandleBossDied;
                _activeBoss = null;
            }
        }

        public void StartWaves()
        {
            if (_waves == null || _waves.Count == 0)
            {
                Debug.LogWarning($"[{nameof(WaveSpawner)}] No waves configured.", this);
                return;
            }

            ResolveDependencies();
            _currentWaveIndex = -1;
            AdvanceToNextWave();
        }

        /// <summary>
        /// Loads and starts a full multi-wave sequence for a single Night (called by DayNightCycleManager).
        /// Runs every wave in order (with breather delays between waves) and fires <see cref="OnAllWavesCleared"/>
        /// only after the final wave and boss of that night are defeated.
        /// </summary>
        public bool StartWaveSequence(IReadOnlyList<WaveDataSO> nightWaves)
        {
            if (nightWaves == null || nightWaves.Count == 0)
            {
                Debug.LogWarning($"[{nameof(WaveSpawner)}] Cannot start empty night wave sequence.", this);
                return false;
            }

            if (State != WaveSpawnerState.Idle && State != WaveSpawnerState.Completed)
            {
                return false;
            }

            _waves.Clear();
            for (int i = 0; i < nightWaves.Count; i++)
            {
                if (nightWaves[i] != null)
                {
                    _waves.Add(nightWaves[i]);
                }
            }

            if (_waves.Count == 0)
            {
                return false;
            }

            ResolveDependencies();
            PrewarmWavePools();
            _currentWaveIndex = -1;
            AdvanceToNextWave();
            return true;
        }

        /// <summary>
        /// Registers an enemy spawned externally (e.g., by Boss Phase 2 Summon Adds) so wave
        /// completion and HUD enemy counts remain accurate.
        /// </summary>
        public void RegisterExternalEnemy(EnemyController enemy)
        {
            if (enemy == null)
            {
                return;
            }

            if (_aliveEnemies.Add(enemy))
            {
                enemy.OnEnemyDied += HandleRegularEnemyDied;
                NotifyEnemyCountChanged();
            }
        }

        private void Update()
        {
            switch (State)
            {
                case WaveSpawnerState.PreparingWave:
                    UpdatePreparingWave();
                    break;

                case WaveSpawnerState.Spawning:
                    UpdateSpawning();
                    break;

                case WaveSpawnerState.WaitingForClear:
                    CheckWaveCleared();
                    break;
            }
        }

        private void AdvanceToNextWave()
        {
            _currentWaveIndex++;
            if (_waves == null || _currentWaveIndex >= _waves.Count)
            {
                State = WaveSpawnerState.Completed;
                OnAllWavesCleared?.Invoke();
                return;
            }

            _currentWave = _waves[_currentWaveIndex];
            if (_currentWave == null)
            {
                AdvanceToNextWave();
                return;
            }

            _wavePrepTimer = _currentWave.DelayBeforeWave;
            State = WaveSpawnerState.PreparingWave;
            OnWaveStarting?.Invoke(CurrentWaveNumber, TotalWaves, _wavePrepTimer);
        }

        private void UpdatePreparingWave()
        {
            _wavePrepTimer -= Time.deltaTime;
            if (_wavePrepTimer <= 0f)
            {
                BeginCurrentWave();
            }
        }

        private void BeginCurrentWave()
        {
            _activeGroups.Clear();
            _remainingRegularToSpawn = 0;

            float now = Time.time;
            IReadOnlyList<WaveSpawnGroup> groups = _currentWave.SpawnGroups;
            for (int i = 0; i < groups.Count; i++)
            {
                WaveSpawnGroup group = groups[i];
                if (group.EnemyPrefab == null || group.Count <= 0)
                {
                    continue;
                }

                _activeGroups.Add(new ActiveGroupTracker
                {
                    Group = group,
                    SpawnedCount = 0,
                    NextSpawnTime = now + group.StartDelay
                });

                _remainingRegularToSpawn += group.Count;
            }

            _bossPendingSpawn = _currentWave.HasBoss;
            _bossSpawnTime = now + _currentWave.BossSpawnDelay;

            State = WaveSpawnerState.Spawning;
            OnWaveStarted?.Invoke(CurrentWaveNumber, TotalWaves, _currentWave);
            NotifyEnemyCountChanged();
        }

        private void UpdateSpawning()
        {
            float now = Time.time;
            int maxConcurrent = _currentWave.MaxConcurrentAlive;

            for (int i = _activeGroups.Count - 1; i >= 0; i--)
            {
                ActiveGroupTracker tracker = _activeGroups[i];
                if (tracker.SpawnedCount >= tracker.Group.Count)
                {
                    _activeGroups.RemoveAt(i);
                    continue;
                }

                if (now < tracker.NextSpawnTime)
                {
                    continue;
                }

                if (_aliveEnemies.Count >= maxConcurrent)
                {
                    continue;
                }

                if (SpawnRegularEnemy(tracker.Group.EnemyPrefab))
                {
                    tracker.SpawnedCount++;
                    _remainingRegularToSpawn = Mathf.Max(0, _remainingRegularToSpawn - 1);
                    tracker.NextSpawnTime = now + tracker.Group.SpawnInterval;

                    if (tracker.SpawnedCount >= tracker.Group.Count)
                    {
                        _activeGroups.RemoveAt(i);
                    }
                    else
                    {
                        _activeGroups[i] = tracker;
                    }

                    NotifyEnemyCountChanged();
                }
            }

            if (_bossPendingSpawn && now >= _bossSpawnTime)
            {
                SpawnWaveBoss(_currentWave.BossPrefab);
                _bossPendingSpawn = false;
                NotifyEnemyCountChanged();
            }

            if (_activeGroups.Count == 0 && !_bossPendingSpawn)
            {
                State = WaveSpawnerState.WaitingForClear;
                CheckWaveCleared();
            }
        }

        private bool SpawnRegularEnemy(EnemyController prefab)
        {
            if (_enemyPool == null || prefab == null)
            {
                return false;
            }

            Vector3 spawnPos = SelectSpawnPosition(isBoss: false);
            Quaternion spawnRot = GetRotationTowardPlayer(spawnPos);

            EnemyController enemy = _enemyPool.Spawn(
                prefab,
                spawnPos,
                spawnRot,
                _playerTarget,
                _projectilePool,
                _cameraController,
                EnemyAggroMode.AlwaysChase);

            if (enemy == null)
            {
                return false;
            }

            if (_aliveEnemies.Add(enemy))
            {
                enemy.OnEnemyDied += HandleRegularEnemyDied;
            }

            return true;
        }

        private void SpawnWaveBoss(BossController bossPrefab)
        {
            if (bossPrefab == null)
            {
                return;
            }

            Vector3 spawnPos = SelectSpawnPosition(isBoss: true);
            Quaternion spawnRot = GetRotationTowardPlayer(spawnPos);

            _activeBoss = Instantiate(bossPrefab, spawnPos, spawnRot);
            _activeBoss.Initialize(
                spawnPos,
                spawnRot,
                _playerTarget,
                _projectilePool,
                _enemyPool,
                _cameraController,
                onAddSummonedCallback: RegisterExternalEnemy,
                getAliveEnemyCount: () => _aliveEnemies.Count);

            _activeBoss.OnBossDied += HandleBossDied;
            OnBossSpawned?.Invoke(_activeBoss);
        }

        private void HandleRegularEnemyDied(EnemyController enemy)
        {
            if (enemy == null)
            {
                return;
            }

            enemy.OnEnemyDied -= HandleRegularEnemyDied;
            if (_aliveEnemies.Remove(enemy))
            {
                OnAnyEnemyKilled?.Invoke();
                NotifyEnemyCountChanged();
                if (State == WaveSpawnerState.WaitingForClear)
                {
                    CheckWaveCleared();
                }
            }
        }

        private void HandleBossDied(BossController boss)
        {
            if (boss != null)
            {
                boss.OnBossDied -= HandleBossDied;
            }

            if (_activeBoss == boss)
            {
                _activeBoss = null;
                OnAnyEnemyKilled?.Invoke();
                NotifyEnemyCountChanged();
                if (State == WaveSpawnerState.WaitingForClear)
                {
                    CheckWaveCleared();
                }
            }
        }

        private void CheckWaveCleared()
        {
            if (_aliveEnemies.Count == 0 && _activeBoss == null && _remainingRegularToSpawn == 0 && !_bossPendingSpawn)
            {
                int clearedWave = CurrentWaveNumber;
                OnWaveCleared?.Invoke(clearedWave, TotalWaves);
                AdvanceToNextWave();
            }
        }

        private Vector3 SelectSpawnPosition(bool isBoss)
        {
            if (_spawnPoints == null || _spawnPoints.Count == 0)
            {
                return transform.position;
            }

            _validSpawnCandidates.Clear();
            float minSqrDist = _minSpawnDistanceFromPlayer * _minSpawnDistanceFromPlayer;
            bool hasPlayer = _playerTarget != null;

            // First pass: match boss flag and respect safe distance from player.
            for (int i = 0; i < _spawnPoints.Count; i++)
            {
                EnemySpawnPoint sp = _spawnPoints[i];
                if (sp == null)
                {
                    continue;
                }

                if (isBoss && !sp.IsBossSpawnPoint)
                {
                    continue;
                }

                if (!isBoss && sp.IsBossSpawnPoint)
                {
                    continue;
                }

                if (!hasPlayer || GetHorizontalSqrDistance(sp.transform.position, _playerTarget.position) >= minSqrDist)
                {
                    _validSpawnCandidates.Add(sp);
                }
            }

            // Second pass: relax safe distance if player is standing near all matching spawn points.
            if (_validSpawnCandidates.Count == 0)
            {
                for (int i = 0; i < _spawnPoints.Count; i++)
                {
                    EnemySpawnPoint sp = _spawnPoints[i];
                    if (sp == null)
                    {
                        continue;
                    }

                    if (isBoss == sp.IsBossSpawnPoint)
                    {
                        _validSpawnCandidates.Add(sp);
                    }
                }
            }

            // Third pass: any spawn point at all.
            if (_validSpawnCandidates.Count == 0)
            {
                for (int i = 0; i < _spawnPoints.Count; i++)
                {
                    if (_spawnPoints[i] != null)
                    {
                        _validSpawnCandidates.Add(_spawnPoints[i]);
                    }
                }
            }

            if (_validSpawnCandidates.Count == 0)
            {
                return transform.position;
            }

            EnemySpawnPoint chosen = _validSpawnCandidates[UnityEngine.Random.Range(0, _validSpawnCandidates.Count)];
            return chosen.GetNavMeshSpawnPosition();
        }

        private Quaternion GetRotationTowardPlayer(Vector3 spawnPos)
        {
            if (_playerTarget == null)
            {
                return Quaternion.identity;
            }

            Vector3 dir = _playerTarget.position - spawnPos;
            dir.y = 0f;
            return dir.sqrMagnitude > 0.001f ? Quaternion.LookRotation(dir.normalized, Vector3.up) : Quaternion.identity;
        }

        private static float GetHorizontalSqrDistance(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x;
            float dz = a.z - b.z;
            return dx * dx + dz * dz;
        }

        private void PrewarmWavePools()
        {
            if (_enemyPool == null || _waves == null)
            {
                return;
            }

            Dictionary<EnemyController, int> maxCounts = new Dictionary<EnemyController, int>();

            for (int w = 0; w < _waves.Count; w++)
            {
                WaveDataSO wave = _waves[w];
                if (wave == null)
                {
                    continue;
                }

                IReadOnlyList<WaveSpawnGroup> groups = wave.SpawnGroups;
                for (int g = 0; g < groups.Count; g++)
                {
                    EnemyController prefab = groups[g].EnemyPrefab;
                    if (prefab == null)
                    {
                        continue;
                    }

                    int desired = Mathf.Min(groups[g].Count, _prewarmPerPrefabCap);
                    if (!maxCounts.TryGetValue(prefab, out int existing) || desired > existing)
                    {
                        maxCounts[prefab] = desired;
                    }
                }
            }

            foreach (KeyValuePair<EnemyController, int> entry in maxCounts)
            {
                _enemyPool.Prewarm(entry.Key, entry.Value);
            }
        }

        private void NotifyEnemyCountChanged()
        {
            OnEnemyCountChanged?.Invoke(TotalAliveCount, RemainingToSpawn);
        }

        private void ResolveDependencies()
        {
            if (_enemyPool == null)
            {
                _enemyPool = FindAnyObjectByType<EnemyPool>();
                if (_enemyPool == null)
                {
                    GameObject poolObj = new GameObject("EnemyPool");
                    _enemyPool = poolObj.AddComponent<EnemyPool>();
                }
            }

            if (_projectilePool == null)
            {
                _projectilePool = FindAnyObjectByType<ProjectilePool>();
            }

            if (_cameraController == null)
            {
                _cameraController = Camera.main != null
                    ? Camera.main.GetComponent<TopDownCameraController>()
                    : FindAnyObjectByType<TopDownCameraController>();
            }

            if (_playerTarget == null)
            {
                PlayerInputHandler player = FindAnyObjectByType<PlayerInputHandler>();
                if (player != null)
                {
                    _playerTarget = player.transform;
                }
            }

            if (_spawnPoints == null || _spawnPoints.Count == 0)
            {
                _spawnPoints = new List<EnemySpawnPoint>(GetComponentsInChildren<EnemySpawnPoint>());
            }
        }
    }
}
