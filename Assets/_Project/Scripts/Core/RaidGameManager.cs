using System;
using AfterDarkProtocol.Enemies.Waves;
using AfterDarkProtocol.Environment;
using AfterDarkProtocol.Player;
using AfterDarkProtocol.Towers;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace AfterDarkProtocol.Core
{
    public enum RaidState
    {
        Playing = 0,
        Paused = 1,
        Victory = 2,
        GameOver = 3
    }

    /// <summary>
    /// Coordinates raid lifecycle states (Playing, Paused, Victory, GameOver), tracks
    /// raid statistics (kills, elapsed time), manages Time.timeScale and player input lock,
    /// and exposes decoupled C# events for UI overlays.
    /// </summary>
    public class RaidGameManager : MonoBehaviour
    {
        [Header("Scene References")]
        [SerializeField] private BaseCore _baseCore;
        [SerializeField] private TowerPlacementSystem _placementSystem;
        [SerializeField] private DayNightCycleManager _dayNightCycle;
        [SerializeField] private HealthComponent _playerHealth;
        [SerializeField] private PlayerInputHandler _playerInput;
        [SerializeField] private WaveSpawner _waveSpawner;

        public RaidState CurrentState { get; private set; } = RaidState.Playing;
        public int HostilesEliminated { get; private set; }
        public float ElapsedRaidTime { get; private set; }
        public int WaveReached => _waveSpawner != null ? Mathf.Max(1, _waveSpawner.CurrentWaveNumber) : 1;
        public int TotalWaves => _waveSpawner != null ? Mathf.Max(1, _waveSpawner.TotalWaves) : 1;

        public event Action<RaidState> OnRaidStateChanged;
        public event Action<int> OnKillCountChanged;

        private void Awake()
        {
            ResolveDependencies();
            Time.timeScale = 1f;
        }

        private void OnEnable()
        {
            if (_baseCore != null && _baseCore.Health != null)
            {
                _baseCore.Health.OnDied += HandleBaseDestroyed;
            }
            else if (_playerHealth != null)
            {
                _playerHealth.OnDied += HandlePlayerDied;
            }

            if (_dayNightCycle != null)
            {
                _dayNightCycle.OnAllNightsCleared += HandleAllWavesCleared;
            }
            else if (_waveSpawner != null)
            {
                _waveSpawner.OnAllWavesCleared += HandleAllWavesCleared;
            }

            if (_waveSpawner != null)
            {
                _waveSpawner.OnAnyEnemyKilled += HandleAnyEnemyKilled;
            }
        }

        private void OnDisable()
        {
            if (_baseCore != null && _baseCore.Health != null)
            {
                _baseCore.Health.OnDied -= HandleBaseDestroyed;
            }

            if (_playerHealth != null)
            {
                _playerHealth.OnDied -= HandlePlayerDied;
            }

            if (_dayNightCycle != null)
            {
                _dayNightCycle.OnAllNightsCleared -= HandleAllWavesCleared;
            }

            if (_waveSpawner != null)
            {
                _waveSpawner.OnAllWavesCleared -= HandleAllWavesCleared;
                _waveSpawner.OnAnyEnemyKilled -= HandleAnyEnemyKilled;
            }
        }

        private void OnDestroy()
        {
            Time.timeScale = 1f;
        }

        private void Start()
        {
            SetState(RaidState.Playing);
        }

        private void Update()
        {
            if (CurrentState == RaidState.Playing)
            {
                ElapsedRaidTime += Time.deltaTime;
            }

            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                if (CurrentState == RaidState.Playing && _placementSystem != null && _placementSystem.TryConsumeCancelInput())
                {
                    return;
                }

                if (CurrentState == RaidState.Playing || CurrentState == RaidState.Paused)
                {
                    TogglePause();
                }
            }
        }

        public void TogglePause()
        {
            if (CurrentState == RaidState.Playing)
            {
                SetState(RaidState.Paused);
            }
            else if (CurrentState == RaidState.Paused)
            {
                SetState(RaidState.Playing);
            }
        }

        public void ResumeGame()
        {
            if (CurrentState == RaidState.Paused)
            {
                SetState(RaidState.Playing);
            }
        }

        public void RestartRaid()
        {
            Time.timeScale = 1f;
            Scene activeScene = SceneManager.GetActiveScene();
            SceneManager.LoadScene(activeScene.buildIndex);
        }

        public void SetState(RaidState nextState)
        {
            CurrentState = nextState;

            bool isPlaying = nextState == RaidState.Playing;
            Time.timeScale = isPlaying ? 1f : 0f;

            if (_playerInput != null)
            {
                _playerInput.enabled = isPlaying;
            }

            OnRaidStateChanged?.Invoke(CurrentState);
        }

        private void HandleBaseDestroyed()
        {
            if (CurrentState == RaidState.Playing)
            {
                SetState(RaidState.GameOver);
            }
        }

        private void HandlePlayerDied()
        {
            if (CurrentState == RaidState.Playing)
            {
                SetState(RaidState.GameOver);
            }
        }

        private void HandleAllWavesCleared()
        {
            if (CurrentState == RaidState.Playing)
            {
                SetState(RaidState.Victory);
            }
        }

        private void HandleAnyEnemyKilled()
        {
            HostilesEliminated++;
            OnKillCountChanged?.Invoke(HostilesEliminated);
        }

        private void ResolveDependencies()
        {
            if (_baseCore == null)
            {
                _baseCore = FindAnyObjectByType<BaseCore>();
            }

            if (_placementSystem == null)
            {
                _placementSystem = FindAnyObjectByType<TowerPlacementSystem>();
            }

            if (_dayNightCycle == null)
            {
                _dayNightCycle = FindAnyObjectByType<DayNightCycleManager>();
            }

            if (_playerInput == null)
            {
                _playerInput = FindAnyObjectByType<PlayerInputHandler>();
            }

            if (_playerHealth == null && _playerInput != null)
            {
                _playerHealth = _playerInput.GetComponent<HealthComponent>();
            }

            if (_waveSpawner == null)
            {
                _waveSpawner = FindAnyObjectByType<WaveSpawner>();
            }
        }
    }
}
