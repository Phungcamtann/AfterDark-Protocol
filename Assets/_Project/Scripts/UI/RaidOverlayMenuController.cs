using System;
using AfterDarkProtocol.Core;
using TMPro;
using UnityEngine;

namespace AfterDarkProtocol.UI
{
    /// <summary>
    /// Controls Pause, Game Over, and Victory modal overlays, sourcing all text from
    /// <see cref="UIStringTableSO"/> and wiring button actions to <see cref="RaidGameManager"/>.
    /// </summary>
    public class RaidOverlayMenuController : MonoBehaviour
    {
        [Header("Data & Scene References")]
        [SerializeField] private UIStringTableSO _strings;
        [SerializeField] private RaidGameManager _raidManager;

        [Header("Backdrop")]
        [SerializeField] private GameObject _modalBackdrop;

        [Header("Pause Panel")]
        [SerializeField] private GameObject _pausePanel;
        [SerializeField] private TMP_Text _pauseTitleText;
        [SerializeField] private TMP_Text _pauseSubtitleText;
        [SerializeField] private UnityEngine.UI.Button _resumeButton;
        [SerializeField] private TMP_Text _resumeButtonText;
        [SerializeField] private UnityEngine.UI.Button _pauseRestartButton;
        [SerializeField] private TMP_Text _pauseRestartButtonText;

        [Header("End-of-Raid Panel (Game Over / Victory)")]
        [SerializeField] private GameObject _endRaidPanel;
        [SerializeField] private TMP_Text _endRaidTitleText;
        [SerializeField] private TMP_Text _endRaidSubtitleText;
        [SerializeField] private TMP_Text _statWaveText;
        [SerializeField] private TMP_Text _statKillsText;
        [SerializeField] private TMP_Text _statTimeText;
        [SerializeField] private UnityEngine.UI.Button _endRaidActionButton;
        [SerializeField] private TMP_Text _endRaidActionButtonText;

        /// <summary>Optional hook for UI click sound effects.</summary>
        public event Action OnButtonClickedSfx;

        private void Awake()
        {
            if (_raidManager == null)
            {
                _raidManager = FindAnyObjectByType<RaidGameManager>();
            }

            WireButtons();
            ApplyStaticLabels();
        }

        private void OnEnable()
        {
            if (_raidManager != null)
            {
                _raidManager.OnRaidStateChanged += HandleRaidStateChanged;
            }
        }

        private void OnDisable()
        {
            if (_raidManager != null)
            {
                _raidManager.OnRaidStateChanged -= HandleRaidStateChanged;
            }
        }

        private void Start()
        {
            HandleRaidStateChanged(_raidManager != null ? _raidManager.CurrentState : RaidState.Playing);
        }

        public void HandleRaidStateChanged(RaidState state)
        {
            bool showBackdrop = state != RaidState.Playing;
            if (_modalBackdrop != null) _modalBackdrop.SetActive(showBackdrop);
            if (_pausePanel != null) _pausePanel.SetActive(state == RaidState.Paused);
            if (_endRaidPanel != null) _endRaidPanel.SetActive(state == RaidState.GameOver || state == RaidState.Victory);

            if (state == RaidState.GameOver)
            {
                PopulateEndRaidPanel(isVictory: false);
            }
            else if (state == RaidState.Victory)
            {
                PopulateEndRaidPanel(isVictory: true);
            }
        }

        private void WireButtons()
        {
            if (_resumeButton != null)
            {
                _resumeButton.onClick.AddListener(() =>
                {
                    OnButtonClickedSfx?.Invoke();
                    _raidManager?.ResumeGame();
                });
            }

            if (_pauseRestartButton != null)
            {
                _pauseRestartButton.onClick.AddListener(() =>
                {
                    OnButtonClickedSfx?.Invoke();
                    _raidManager?.RestartRaid();
                });
            }

            if (_endRaidActionButton != null)
            {
                _endRaidActionButton.onClick.AddListener(() =>
                {
                    OnButtonClickedSfx?.Invoke();
                    _raidManager?.RestartRaid();
                });
            }
        }

        private void ApplyStaticLabels()
        {
            if (_pauseTitleText != null)
            {
                _pauseTitleText.text = _strings != null ? _strings.PausedTitle : "PAUSED";
            }

            if (_pauseSubtitleText != null)
            {
                _pauseSubtitleText.text = _strings != null ? _strings.PausedSubtitle : "TACTICAL OVERLAY ACTIVE";
            }

            if (_resumeButtonText != null)
            {
                _resumeButtonText.text = _strings != null ? _strings.ResumeButton : "RESUME";
            }

            if (_pauseRestartButtonText != null)
            {
                _pauseRestartButtonText.text = _strings != null ? _strings.RestartButton : "RESTART";
            }
        }

        private void PopulateEndRaidPanel(bool isVictory)
        {
            if (_endRaidTitleText != null)
            {
                _endRaidTitleText.text = isVictory
                    ? (_strings != null ? _strings.VictoryTitle : "RAID CLEARED")
                    : (_strings != null ? _strings.GameOverTitle : "MISSION FAILED");
                _endRaidTitleText.color = isVictory ? UIThemePalette.TextVictory : UIThemePalette.TextDanger;
            }

            if (_endRaidSubtitleText != null)
            {
                _endRaidSubtitleText.text = isVictory
                    ? (_strings != null ? _strings.VictorySubtitle : "SECTOR SECURED — READY FOR EXTRACTION")
                    : (_strings != null ? _strings.GameOverSubtitle : "SIGNAL LOST IN THE DARK");
            }

            if (_endRaidActionButtonText != null)
            {
                _endRaidActionButtonText.text = isVictory
                    ? (_strings != null ? _strings.PlayAgainButton : "PLAY AGAIN")
                    : (_strings != null ? _strings.RetryButton : "RETRY");
            }

            int waveReached = _raidManager != null ? _raidManager.WaveReached : 1;
            int totalWaves = _raidManager != null ? _raidManager.TotalWaves : 3;
            int kills = _raidManager != null ? _raidManager.HostilesEliminated : 0;
            float elapsed = _raidManager != null ? _raidManager.ElapsedRaidTime : 0f;
            int minutes = Mathf.FloorToInt(elapsed / 60f);
            int seconds = Mathf.FloorToInt(elapsed % 60f);

            if (_statWaveText != null)
            {
                string fmt = _strings != null ? _strings.StatWaveReachedFormat : "WAVE REACHED: {0} / {1}";
                _statWaveText.text = string.Format(fmt, waveReached, totalWaves);
            }

            if (_statKillsText != null)
            {
                string fmt = _strings != null ? _strings.StatHostilesEliminatedFormat : "HOSTILES ELIMINATED: {0}";
                _statKillsText.text = string.Format(fmt, kills);
            }

            if (_statTimeText != null)
            {
                string fmt = _strings != null ? _strings.StatTimeFormat : "SURVIVAL TIME: {0:00}:{1:00}";
                _statTimeText.text = string.Format(fmt, minutes, seconds);
            }
        }
    }
}
