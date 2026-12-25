using UnityEngine;

namespace AfterDarkProtocol.UI
{
    /// <summary>
    /// Data-driven UI string table for localization readiness. Swap the ScriptableObject
    /// asset (e.g., EN -> VI) or bind to Unity Localization without modifying UI scripts.
    /// </summary>
    [CreateAssetMenu(
        fileName = "SO_UIStringTable_EN",
        menuName = "AfterDark Protocol/UI/String Table")]
    public class UIStringTableSO : ScriptableObject
    {
        [Header("Player HUD")]
        [SerializeField] private string _healthLabel = "HP";
        [SerializeField] private string _dashReadyLabel = "DASH READY";
        [SerializeField] private string _dashCooldownFormat = "DASH {0:F1}s";
        [SerializeField] private string _flashlightOnLabel = "FLASHLIGHT [F]: ON";
        [SerializeField] private string _flashlightOffLabel = "FLASHLIGHT [F]: OFF";
        [SerializeField] private string _reloadingLabel = "RELOADING";

        [Header("Base Core & Respawn HUD")]
        [SerializeField] private string _baseCoreLabel = "BASE CORE";
        [SerializeField] private string _baseUnderAttackLabel = "BASE CORE UNDER ATTACK!";
        [SerializeField] private string _baseCriticalLabel = "CRITICAL: CORE INTEGRITY LOW";
        [SerializeField] private string _playerRespawningFormat = "SYSTEM REBOOT — RESPAWNING IN {0:F1}s";

        [Header("Towers & Resources HUD")]
        [SerializeField] private string _scrapFormat = "SCRAP: {0}";
        [SerializeField] private string _buildModeHint = "[ALT] EXIT  |  [1/2/3] TOWER  |  [Q/E] ROTATE  |  [LMB] PLACE";
        [SerializeField] private string _buildModePrompt = "[ALT] BUILD";
        [SerializeField] private string _towerRepairFormat = "[E] REPAIR ({0})";
        [SerializeField] private string _towerFullHpLabel = "FULL HP";
        [SerializeField] private string _towerSellFormat = "[V] SELL (+{0})";

        [Header("Day / Night Cycle HUD")]
        [SerializeField] private string _dayPrepHeaderFormat = "DAY {0} — PREPARATION";
        [SerializeField] private string _dayPrepSubtitle = "BUILD DEFENSES — PRESS [G] WHEN READY";
        [SerializeField] private string _startNightButtonFormat = "START NIGHT {0} [G]";
        [SerializeField] private string _nightBonusBannerFormat = "NIGHT {0} SURVIVED!  +{1} SCRAP";

        [Header("Wave & Boss HUD")]
        [SerializeField] private string _waveFormat = "WAVE {0} / {1}";
        [SerializeField] private string _hostilesFormat = "HOSTILES: {0}";
        [SerializeField] private string _waveIncomingFormat = "WAVE {0} INCOMING...";
        [SerializeField] private string _waveClearedFormat = "WAVE {0} CLEARED";
        [SerializeField] private string _bossDefaultName = "BROOD TYRANT";
        [SerializeField] private string _bossPhase2Label = "PHASE 2 — ENRAGED";

        [Header("Pause Menu")]
        [SerializeField] private string _pausedTitle = "PAUSED";
        [SerializeField] private string _pausedSubtitle = "TACTICAL OVERLAY ACTIVE";
        [SerializeField] private string _resumeButton = "RESUME";
        [SerializeField] private string _restartButton = "RESTART";

        [Header("Game Over Menu")]
        [SerializeField] private string _gameOverTitle = "MISSION FAILED";
        [SerializeField] private string _gameOverSubtitle = "BASE CORE DESTROYED — SECTOR LOST";
        [SerializeField] private string _retryButton = "RETRY";

        [Header("Victory Menu")]
        [SerializeField] private string _victoryTitle = "RAID CLEARED";
        [SerializeField] private string _victorySubtitle = "SECTOR SECURED — READY FOR EXTRACTION";
        [SerializeField] private string _playAgainButton = "PLAY AGAIN";

        [Header("Raid Summary Stats")]
        [SerializeField] private string _statWaveReachedFormat = "WAVE REACHED: {0} / {1}";
        [SerializeField] private string _statHostilesEliminatedFormat = "HOSTILES ELIMINATED: {0}";
        [SerializeField] private string _statTimeFormat = "SURVIVAL TIME: {0:00}:{1:00}";

        public string HealthLabel => _healthLabel;
        public string DashReadyLabel => _dashReadyLabel;
        public string DashCooldownFormat => _dashCooldownFormat;
        public string FlashlightOnLabel => _flashlightOnLabel;
        public string FlashlightOffLabel => _flashlightOffLabel;
        public string ReloadingLabel => _reloadingLabel;

        public string BaseCoreLabel => _baseCoreLabel;
        public string BaseUnderAttackLabel => _baseUnderAttackLabel;
        public string BaseCriticalLabel => _baseCriticalLabel;
        public string PlayerRespawningFormat => _playerRespawningFormat;

        public string ScrapFormat => _scrapFormat;
        public string BuildModeHint => _buildModeHint;
        public string BuildModePrompt => _buildModePrompt;
        public string TowerRepairFormat => _towerRepairFormat;
        public string TowerFullHpLabel => _towerFullHpLabel;
        public string TowerSellFormat => _towerSellFormat;

        public string DayPrepHeaderFormat => _dayPrepHeaderFormat;
        public string DayPrepSubtitle => _dayPrepSubtitle;
        public string StartNightButtonFormat => _startNightButtonFormat;
        public string NightBonusBannerFormat => _nightBonusBannerFormat;

        public string WaveFormat => _waveFormat;
        public string HostilesFormat => _hostilesFormat;
        public string WaveIncomingFormat => _waveIncomingFormat;
        public string WaveClearedFormat => _waveClearedFormat;
        public string BossDefaultName => _bossDefaultName;
        public string BossPhase2Label => _bossPhase2Label;

        public string PausedTitle => _pausedTitle;
        public string PausedSubtitle => _pausedSubtitle;
        public string ResumeButton => _resumeButton;
        public string RestartButton => _restartButton;

        public string GameOverTitle => _gameOverTitle;
        public string GameOverSubtitle => _gameOverSubtitle;
        public string RetryButton => _retryButton;

        public string VictoryTitle => _victoryTitle;
        public string VictorySubtitle => _victorySubtitle;
        public string PlayAgainButton => _playAgainButton;

        public string StatWaveReachedFormat => _statWaveReachedFormat;
        public string StatHostilesEliminatedFormat => _statHostilesEliminatedFormat;
        public string StatTimeFormat => _statTimeFormat;
    }
}
