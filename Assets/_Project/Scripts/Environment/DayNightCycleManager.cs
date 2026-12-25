using System;
using System.Collections.Generic;
using AfterDarkProtocol.Core;
using AfterDarkProtocol.Enemies.Waves;
using UnityEngine;
using UnityEngine.InputSystem;

namespace AfterDarkProtocol.Environment
{
    public enum DayNightPhase
    {
        DayPreparation = 0,
        NightDefense = 1
    }

    /// <summary>
    /// Orchestrates the GDD V2 player-triggered Day <-> Night gameplay loop:
    /// Daytime (bright lighting, build/upgrade defenses, press [G] or Start Night button)
    /// -> Full Nighttime sequence (multiple waves + night-end Boss via <see cref="NightDataSO"/>)
    /// -> Night Clear Bonus Scrap + smooth transition back to next Day (or Victory after final night).
    /// </summary>
    public class DayNightCycleManager : MonoBehaviour
    {
        [Header("Night Schedule")]
        [SerializeField] private List<NightDataSO> _nights = new List<NightDataSO>();

        [Header("Scene References")]
        [SerializeField] private DayNightLightingController _lightingController;
        [SerializeField] private WaveSpawner _waveSpawner;
        [SerializeField] private ResourceWallet _resourceWallet;
        [SerializeField] private RaidGameManager _raidManager;

        [Header("Transition Timing")]
        [SerializeField, Min(0.2f)] private float _nightTransitionDuration = 2.0f;
        [SerializeField, Min(0.2f)] private float _dayTransitionDuration = 2.5f;

        private int _currentNightIndex;

        public DayNightPhase CurrentPhase { get; private set; } = DayNightPhase.DayPreparation;
        public int CurrentDayNumber => _currentNightIndex + 1;
        public int TotalNights => _nights != null && _nights.Count > 0 ? _nights.Count : 1;
        public NightDataSO CurrentNightData =>
            _nights != null && _currentNightIndex >= 0 && _currentNightIndex < _nights.Count
                ? _nights[_currentNightIndex]
                : null;
        public bool HasMoreNights => _nights != null && _currentNightIndex < _nights.Count;
        public bool CanStartNight => CurrentPhase == DayNightPhase.DayPreparation
            && (_raidManager == null || _raidManager.CurrentState == RaidState.Playing)
            && HasMoreNights;

        public event Action<DayNightPhase, int, int> OnPhaseChanged;
        public event Action<int, int> OnNightBonusAwarded;
        public event Action OnAllNightsCleared;

        private void Awake()
        {
            ResolveDependencies();
        }

        private void OnEnable()
        {
            if (_waveSpawner != null)
            {
                _waveSpawner.OnAllWavesCleared += HandleNightWavesCleared;
            }
        }

        private void OnDisable()
        {
            if (_waveSpawner != null)
            {
                _waveSpawner.OnAllWavesCleared -= HandleNightWavesCleared;
            }
        }

        private void Start()
        {
            _currentNightIndex = 0;
            CurrentPhase = DayNightPhase.DayPreparation;

            if (_lightingController != null)
            {
                _lightingController.ApplyImmediate(isNight: false);
            }

            OnPhaseChanged?.Invoke(CurrentPhase, CurrentDayNumber, TotalNights);
        }

        private void Update()
        {
            if (!CanStartNight)
            {
                return;
            }

            if (Keyboard.current != null && Keyboard.current.gKey.wasPressedThisFrame)
            {
                StartNight();
            }
        }

        public void StartNight()
        {
            if (!CanStartNight)
            {
                return;
            }

            NightDataSO night = CurrentNightData;
            if (night == null || night.Waves == null || night.Waves.Count == 0)
            {
                Debug.LogWarning($"[{nameof(DayNightCycleManager)}] Night {CurrentDayNumber} has no waves configured.", this);
                return;
            }

            CurrentPhase = DayNightPhase.NightDefense;

            if (_lightingController != null)
            {
                _lightingController.TransitionToNight(_nightTransitionDuration);
            }

            if (_waveSpawner != null)
            {
                _waveSpawner.StartWaveSequence(night.Waves);
            }

            OnPhaseChanged?.Invoke(CurrentPhase, CurrentDayNumber, TotalNights);
        }

        private void HandleNightWavesCleared()
        {
            if (CurrentPhase != DayNightPhase.NightDefense)
            {
                return;
            }

            int completedNightNumber = CurrentDayNumber;
            NightDataSO completedNight = CurrentNightData;
            int bonusScrap = completedNight != null ? completedNight.NightClearBonusScrap : 0;

            if (bonusScrap > 0 && _resourceWallet != null)
            {
                _resourceWallet.AddScrap(bonusScrap);
                OnNightBonusAwarded?.Invoke(completedNightNumber, bonusScrap);
            }

            _currentNightIndex++;

            if (HasMoreNights)
            {
                CurrentPhase = DayNightPhase.DayPreparation;
                if (_lightingController != null)
                {
                    _lightingController.TransitionToDay(_dayTransitionDuration);
                }

                OnPhaseChanged?.Invoke(CurrentPhase, CurrentDayNumber, TotalNights);
            }
            else
            {
                OnAllNightsCleared?.Invoke();
            }
        }

        private void ResolveDependencies()
        {
            if (_lightingController == null)
            {
                _lightingController = FindAnyObjectByType<DayNightLightingController>();
            }

            if (_waveSpawner == null)
            {
                _waveSpawner = FindAnyObjectByType<WaveSpawner>();
            }

            if (_resourceWallet == null)
            {
                _resourceWallet = FindAnyObjectByType<ResourceWallet>();
            }

            if (_raidManager == null)
            {
                _raidManager = FindAnyObjectByType<RaidGameManager>();
            }
        }
    }
}
