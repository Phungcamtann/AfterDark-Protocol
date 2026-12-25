using AfterDarkProtocol.Combat.StatusEffects;
using AfterDarkProtocol.Combat.Weapons;
using AfterDarkProtocol.Core;
using AfterDarkProtocol.Enemies.Boss;
using AfterDarkProtocol.Enemies.Waves;
using AfterDarkProtocol.Environment;
using AfterDarkProtocol.Player;
using AfterDarkProtocol.Towers;
using TMPro;
using UnityEngine;

namespace AfterDarkProtocol.UI
{
    /// <summary>
    /// Decoupled Combat HUD controller listening exclusively to C# events from Player,
    /// WeaponController, StatusEffectHandler, WaveSpawner, and BossController.
    /// All user-facing strings are sourced from <see cref="UIStringTableSO"/>.
    /// </summary>
    public class CombatHUDController : MonoBehaviour
    {
        [Header("Data & Scene References")]
        [SerializeField] private UIStringTableSO _strings;
        [SerializeField] private BaseCore _baseCore;
        [SerializeField] private ResourceWallet _resourceWallet;
        [SerializeField] private TowerPlacementSystem _placementSystem;
        [SerializeField] private DayNightCycleManager _dayNightCycle;
        [SerializeField] private HealthComponent _playerHealth;
        [SerializeField] private PlayerSandboxRespawn _playerRespawn;
        [SerializeField] private StatusEffectHandler _playerStatusEffects;
        [SerializeField] private PlayerDash _playerDash;
        [SerializeField] private PlayerFlashlight _playerFlashlight;
        [SerializeField] private WeaponController _weaponController;
        [SerializeField] private WaveSpawner _waveSpawner;

        [Header("Top-Left: Base Core Status")]
        [SerializeField] private GameObject _baseCorePanelRoot;
        [SerializeField] private TMP_Text _baseCoreLabelText;
        [SerializeField] private TMP_Text _baseCoreValueText;
        [SerializeField] private UnityEngine.UI.Image _baseCoreHealthFill;
        [SerializeField] private TMP_Text _baseCoreWarningText;

        [Header("Center: Player Respawn Countdown")]
        [SerializeField] private GameObject _respawnBannerRoot;
        [SerializeField] private TMP_Text _respawnCountdownText;
        [SerializeField] private UnityEngine.UI.Image _respawnProgressFill;

        [Header("Towers & Scrap HUD")]
        [SerializeField] private TMP_Text _scrapCounterText;
        [SerializeField] private GameObject _buildModeBarRoot;
        [SerializeField] private TMP_Text _buildModeHintText;
        [SerializeField] private UnityEngine.UI.Image[] _towerSlotBackgrounds;
        [SerializeField] private TMP_Text[] _towerSlotLabels;
        [SerializeField] private GameObject _towerInspectPanelRoot;
        [SerializeField] private TMP_Text _towerInspectNameText;
        [SerializeField] private TMP_Text _towerInspectHpText;
        [SerializeField] private TMP_Text _towerInspectActionsText;

        [Header("Bottom-Left: Player Status")]
        [SerializeField] private UnityEngine.UI.Image _healthFill;
        [SerializeField] private TMP_Text _healthValueText;
        [SerializeField] private TMP_Text _healthLabelText;
        [SerializeField] private UnityEngine.UI.Image _dashFill;
        [SerializeField] private TMP_Text _dashStatusText;
        [SerializeField] private TMP_Text _flashlightStatusText;
        [SerializeField] private GameObject _statusBadgeRoot;
        [SerializeField] private UnityEngine.UI.Image _statusBadgeBackground;
        [SerializeField] private TMP_Text _statusBadgeText;

        [Header("Bottom-Right: Weapon & Ammo")]
        [SerializeField] private TMP_Text _weaponNameText;
        [SerializeField] private TMP_Text _ammoText;
        [SerializeField] private GameObject _reloadBarRoot;
        [SerializeField] private UnityEngine.UI.Image _reloadBarFill;
        [SerializeField] private TMP_Text _reloadingLabelText;
        [SerializeField] private UnityEngine.UI.Image[] _weaponSlotBackgrounds;
        [SerializeField] private TMP_Text[] _weaponSlotLabels;

        [Header("Top-Center: Wave & Boss")]
        [SerializeField] private TMP_Text _waveCounterText;
        [SerializeField] private TMP_Text _hostilesCounterText;
        [SerializeField] private GameObject _startNightButtonRoot;
        [SerializeField] private UnityEngine.UI.Button _startNightButton;
        [SerializeField] private TMP_Text _startNightButtonText;
        [SerializeField] private CanvasGroup _waveBannerGroup;
        [SerializeField] private TMP_Text _waveBannerText;
        [SerializeField] private GameObject _bossBarRoot;
        [SerializeField] private TMP_Text _bossNameText;
        [SerializeField] private TMP_Text _bossPhaseBadgeText;
        [SerializeField] private UnityEngine.UI.Image _bossHealthFill;

        [Header("Screen Feedback")]
        [SerializeField] private UnityEngine.UI.Image _damageVignette;
        [SerializeField, Min(0.1f)] private float _damageFlashFadeSpeed = 2.8f;
        [SerializeField, Range(0.1f, 0.7f)] private float _damageFlashMaxAlpha = 0.42f;

        private BossController _trackedBoss;
        private TowerBase _inspectedTower;
        private float _damageVignetteAlpha;
        private float _baseWarningTimer;
        private float _bannerTimer;
        private float _bannerDuration = 2.2f;

        private void Awake()
        {
            ResolveDependencies();
            if (_startNightButton != null)
            {
                _startNightButton.onClick.AddListener(() => _dayNightCycle?.StartNight());
            }
        }

        private void OnEnable()
        {
            if (_dayNightCycle != null)
            {
                _dayNightCycle.OnPhaseChanged += HandleDayNightPhaseChanged;
                _dayNightCycle.OnNightBonusAwarded += HandleNightBonusAwarded;
            }

            if (_resourceWallet != null)
            {
                _resourceWallet.OnScrapChanged += HandleScrapChanged;
            }

            if (_placementSystem != null)
            {
                _placementSystem.OnBuildModeChanged += HandleBuildModeChanged;
                _placementSystem.OnInspectedTowerChanged += HandleInspectedTowerChanged;
            }

            if (_baseCore != null)
            {
                if (_baseCore.Health != null)
                {
                    _baseCore.Health.OnHealthChanged += HandleBaseHealthChanged;
                }

                _baseCore.OnBaseDamaged += HandleBaseDamaged;
                _baseCore.OnBaseCriticalStateChanged += HandleBaseCriticalChanged;
            }

            if (_playerRespawn != null)
            {
                _playerRespawn.OnRespawnStarted += HandlePlayerRespawnStarted;
                _playerRespawn.OnRespawnProgressChanged += HandlePlayerRespawnProgress;
                _playerRespawn.OnRespawnCompleted += HandlePlayerRespawnCompleted;
            }

            if (_playerHealth != null)
            {
                _playerHealth.OnHealthChanged += HandlePlayerHealthChanged;
                _playerHealth.OnDamaged += HandlePlayerDamaged;
            }

            if (_playerStatusEffects != null)
            {
                _playerStatusEffects.OnEffectApplied += HandleStatusEffectChanged;
                _playerStatusEffects.OnEffectRemoved += HandleStatusEffectChanged;
            }

            if (_playerDash != null)
            {
                _playerDash.OnDashCooldownChanged += HandleDashCooldownChanged;
            }

            if (_playerFlashlight != null)
            {
                _playerFlashlight.OnFlashlightToggled += HandleFlashlightToggled;
            }

            if (_weaponController != null)
            {
                _weaponController.OnWeaponSwitched += HandleWeaponSwitched;
                _weaponController.OnAmmoChanged += HandleAmmoChanged;
                _weaponController.OnReloadStarted += HandleReloadStarted;
                _weaponController.OnReloadCompleted += HandleReloadCompleted;
            }

            if (_waveSpawner != null)
            {
                _waveSpawner.OnWaveStarting += HandleWaveStarting;
                _waveSpawner.OnWaveStarted += HandleWaveStarted;
                _waveSpawner.OnEnemyCountChanged += HandleEnemyCountChanged;
                _waveSpawner.OnWaveCleared += HandleWaveCleared;
                _waveSpawner.OnBossSpawned += HandleBossSpawned;
            }
        }

        private void OnDisable()
        {
            if (_dayNightCycle != null)
            {
                _dayNightCycle.OnPhaseChanged -= HandleDayNightPhaseChanged;
                _dayNightCycle.OnNightBonusAwarded -= HandleNightBonusAwarded;
            }

            if (_resourceWallet != null)
            {
                _resourceWallet.OnScrapChanged -= HandleScrapChanged;
            }

            if (_placementSystem != null)
            {
                _placementSystem.OnBuildModeChanged -= HandleBuildModeChanged;
                _placementSystem.OnInspectedTowerChanged -= HandleInspectedTowerChanged;
            }

            UntrackInspectedTower();

            if (_baseCore != null)
            {
                if (_baseCore.Health != null)
                {
                    _baseCore.Health.OnHealthChanged -= HandleBaseHealthChanged;
                }

                _baseCore.OnBaseDamaged -= HandleBaseDamaged;
                _baseCore.OnBaseCriticalStateChanged -= HandleBaseCriticalChanged;
            }

            if (_playerRespawn != null)
            {
                _playerRespawn.OnRespawnStarted -= HandlePlayerRespawnStarted;
                _playerRespawn.OnRespawnProgressChanged -= HandlePlayerRespawnProgress;
                _playerRespawn.OnRespawnCompleted -= HandlePlayerRespawnCompleted;
            }

            if (_playerHealth != null)
            {
                _playerHealth.OnHealthChanged -= HandlePlayerHealthChanged;
                _playerHealth.OnDamaged -= HandlePlayerDamaged;
            }

            if (_playerStatusEffects != null)
            {
                _playerStatusEffects.OnEffectApplied -= HandleStatusEffectChanged;
                _playerStatusEffects.OnEffectRemoved -= HandleStatusEffectChanged;
            }

            if (_playerDash != null)
            {
                _playerDash.OnDashCooldownChanged -= HandleDashCooldownChanged;
            }

            if (_playerFlashlight != null)
            {
                _playerFlashlight.OnFlashlightToggled -= HandleFlashlightToggled;
            }

            if (_weaponController != null)
            {
                _weaponController.OnWeaponSwitched -= HandleWeaponSwitched;
                _weaponController.OnAmmoChanged -= HandleAmmoChanged;
                _weaponController.OnReloadStarted -= HandleReloadStarted;
                _weaponController.OnReloadCompleted -= HandleReloadCompleted;
            }

            if (_waveSpawner != null)
            {
                _waveSpawner.OnWaveStarting -= HandleWaveStarting;
                _waveSpawner.OnWaveStarted -= HandleWaveStarted;
                _waveSpawner.OnEnemyCountChanged -= HandleEnemyCountChanged;
                _waveSpawner.OnWaveCleared -= HandleWaveCleared;
                _waveSpawner.OnBossSpawned -= HandleBossSpawned;
            }

            UntrackBoss();
        }

        private void Start()
        {
            ApplyStaticLabels();
            SyncInitialState();
        }

        private void Update()
        {
            UpdateReloadProgress();
            UpdateDamageVignette();
            UpdateBaseWarning();
            UpdateWaveBanner();
        }

        public void ShowWaveBanner(string message, float duration = 2.2f)
        {
            if (_waveBannerGroup == null || _waveBannerText == null)
            {
                return;
            }

            _waveBannerText.text = message;
            _bannerDuration = Mathf.Max(0.4f, duration);
            _bannerTimer = _bannerDuration;
            _waveBannerGroup.alpha = 1f;
            _waveBannerGroup.gameObject.SetActive(true);
        }

        public void TriggerDamageFlash()
        {
            _damageVignetteAlpha = _damageFlashMaxAlpha;
            ApplyDamageVignetteAlpha(_damageVignetteAlpha);
        }

        public void SetBossBarPreview(bool visible, string bossName, float normalizedHealth, bool phase2)
        {
            if (_bossBarRoot == null)
            {
                return;
            }

            _bossBarRoot.SetActive(visible);
            if (!visible)
            {
                return;
            }

            if (_bossNameText != null)
            {
                _bossNameText.text = bossName;
            }

            if (_bossHealthFill != null)
            {
                _bossHealthFill.fillAmount = Mathf.Clamp01(normalizedHealth);
                _bossHealthFill.color = phase2 ? UIThemePalette.BossPhase2 : UIThemePalette.BossPhase1;
            }

            if (_bossPhaseBadgeText != null)
            {
                _bossPhaseBadgeText.gameObject.SetActive(phase2);
                _bossPhaseBadgeText.text = _strings != null ? _strings.BossPhase2Label : "PHASE 2 — ENRAGED";
            }
        }

        private void ApplyStaticLabels()
        {
            if (_healthLabelText != null)
            {
                _healthLabelText.text = _strings != null ? _strings.HealthLabel : "HP";
            }

            if (_baseCoreLabelText != null)
            {
                _baseCoreLabelText.text = _baseCore != null && _baseCore.Data != null
                    ? _baseCore.Data.BaseName.ToUpperInvariant()
                    : (_strings != null ? _strings.BaseCoreLabel : "BASE CORE");
            }

            if (_reloadingLabelText != null)
            {
                _reloadingLabelText.text = _strings != null ? _strings.ReloadingLabel : "RELOADING";
            }
        }

        private void SyncInitialState()
        {
            if (_baseCorePanelRoot != null)
            {
                _baseCorePanelRoot.SetActive(_baseCore != null);
            }

            if (_baseCore != null && _baseCore.Health != null)
            {
                HandleBaseHealthChanged(_baseCore.Health.CurrentHealth, _baseCore.Health.MaxHealth);
            }

            if (_baseCoreWarningText != null)
            {
                _baseCoreWarningText.gameObject.SetActive(false);
            }

            if (_respawnBannerRoot != null)
            {
                _respawnBannerRoot.SetActive(false);
            }

            if (_resourceWallet != null)
            {
                HandleScrapChanged(_resourceWallet.CurrentScrap);
            }

            HandleBuildModeChanged(false, 0, null);
            HandleInspectedTowerChanged(null);

            if (_dayNightCycle != null)
            {
                HandleDayNightPhaseChanged(_dayNightCycle.CurrentPhase, _dayNightCycle.CurrentDayNumber, _dayNightCycle.TotalNights);
            }
            else if (_startNightButtonRoot != null)
            {
                _startNightButtonRoot.SetActive(false);
            }

            if (_playerHealth != null)
            {
                HandlePlayerHealthChanged(_playerHealth.CurrentHealth, _playerHealth.MaxHealth);
            }

            HandleDashCooldownChanged(0f, 1f);
            if (_playerFlashlight != null)
            {
                HandleFlashlightToggled(_playerFlashlight.IsOn);
            }
            RefreshStatusBadge();

            if (_weaponController != null && _weaponController.CurrentWeapon != null)
            {
                HandleWeaponSwitched(_weaponController.CurrentWeaponIndex, _weaponController.CurrentWeapon);
                HandleAmmoChanged(_weaponController.CurrentAmmo, _weaponController.MaxAmmo);
            }

            if (_reloadBarRoot != null)
            {
                _reloadBarRoot.SetActive(false);
            }

            if (_bossBarRoot != null)
            {
                _bossBarRoot.SetActive(false);
            }

            if (_waveBannerGroup != null)
            {
                _waveBannerGroup.alpha = 0f;
                _waveBannerGroup.gameObject.SetActive(false);
            }

            if (_waveSpawner != null && (_dayNightCycle == null || _dayNightCycle.CurrentPhase == DayNightPhase.NightDefense))
            {
                UpdateWaveCounter(Mathf.Max(1, _waveSpawner.CurrentWaveNumber), Mathf.Max(1, _waveSpawner.TotalWaves));
                HandleEnemyCountChanged(_waveSpawner.TotalAliveCount, _waveSpawner.RemainingToSpawn);
            }

            ApplyDamageVignetteAlpha(0f);
        }

        private void HandleDayNightPhaseChanged(DayNightPhase phase, int dayNumber, int totalNights)
        {
            bool isDay = phase == DayNightPhase.DayPreparation;

            if (_startNightButtonRoot != null)
            {
                _startNightButtonRoot.SetActive(isDay);
            }

            if (isDay)
            {
                if (_startNightButtonText != null)
                {
                    string btnFmt = _strings != null && !string.IsNullOrEmpty(_strings.StartNightButtonFormat)
                        ? _strings.StartNightButtonFormat
                        : "START NIGHT {0} [G]";
                    _startNightButtonText.text = string.Format(btnFmt, dayNumber);
                }

                if (_waveCounterText != null)
                {
                    string dayFmt = _strings != null && !string.IsNullOrEmpty(_strings.DayPrepHeaderFormat)
                        ? _strings.DayPrepHeaderFormat
                        : "DAY {0} - PREPARATION";
                    _waveCounterText.text = string.Format(dayFmt, dayNumber);
                }

                if (_hostilesCounterText != null)
                {
                    _hostilesCounterText.text = _strings != null && !string.IsNullOrEmpty(_strings.DayPrepSubtitle)
                        ? _strings.DayPrepSubtitle
                        : "BUILD DEFENSES - PRESS [G] WHEN READY";
                }
            }
        }

        private void HandleNightBonusAwarded(int nightNumber, int bonusScrap)
        {
            string fmt = _strings != null && !string.IsNullOrEmpty(_strings.NightBonusBannerFormat)
                ? _strings.NightBonusBannerFormat
                : "NIGHT {0} SURVIVED!  +{1} SCRAP";
            ShowWaveBanner(string.Format(fmt, nightNumber, bonusScrap), 2.8f);
        }

        private void HandleScrapChanged(int currentScrap)
        {
            if (_scrapCounterText != null)
            {
                string fmt = _strings != null ? _strings.ScrapFormat : "SCRAP: {0}";
                _scrapCounterText.text = string.Format(fmt, currentScrap);
            }

            if (_inspectedTower != null)
            {
                RefreshTowerInspectUI(_inspectedTower);
            }
        }

        private void HandleBuildModeChanged(bool active, int selectedIndex, TowerDataSO selectedTower)
        {
            if (_buildModeBarRoot != null)
            {
                _buildModeBarRoot.SetActive(active);
            }

            if (_buildModeHintText != null)
            {
                _buildModeHintText.text = active
                    ? (_strings != null ? _strings.BuildModeHint : "[ALT] EXIT  |  [1/2/3] TOWER  |  [Q/E] ROTATE  |  [LMB] PLACE")
                    : (_strings != null ? _strings.BuildModePrompt : "[ALT] BUILD");
            }

            if (_towerSlotBackgrounds != null)
            {
                for (int i = 0; i < _towerSlotBackgrounds.Length; i++)
                {
                    if (_towerSlotBackgrounds[i] == null) continue;
                    bool isSelected = active && i == selectedIndex;
                    _towerSlotBackgrounds[i].color = isSelected ? UIThemePalette.SlotActive : UIThemePalette.SlotInactive;

                    if (_towerSlotLabels != null && i < _towerSlotLabels.Length && _towerSlotLabels[i] != null)
                    {
                        _towerSlotLabels[i].color = isSelected ? UIThemePalette.TextPrimary : UIThemePalette.TextSecondary;
                    }
                }
            }
        }

        private void HandleInspectedTowerChanged(TowerBase tower)
        {
            UntrackInspectedTower();
            _inspectedTower = tower;

            if (_towerInspectPanelRoot != null)
            {
                _towerInspectPanelRoot.SetActive(_inspectedTower != null);
            }

            if (_inspectedTower != null)
            {
                if (_inspectedTower.Health != null)
                {
                    _inspectedTower.Health.OnHealthChanged += HandleInspectedTowerHealthChanged;
                }

                RefreshTowerInspectUI(_inspectedTower);
            }
        }

        private void HandleInspectedTowerHealthChanged(float _, float __)
        {
            if (_inspectedTower != null)
            {
                RefreshTowerInspectUI(_inspectedTower);
            }
        }

        private void RefreshTowerInspectUI(TowerBase tower)
        {
            if (tower == null || tower.Data == null)
            {
                return;
            }

            if (_towerInspectNameText != null)
            {
                _towerInspectNameText.text = tower.Data.TowerName.ToUpperInvariant();
            }

            if (_towerInspectHpText != null && tower.Health != null)
            {
                _towerInspectHpText.text = $"HP: {Mathf.CeilToInt(tower.Health.CurrentHealth)} / {Mathf.CeilToInt(tower.Health.MaxHealth)}";
            }

            if (_towerInspectActionsText != null)
            {
                string repairPart = tower.NeedsRepair
                    ? string.Format(_strings != null ? _strings.TowerRepairFormat : "[E] REPAIR ({0})", tower.CurrentRepairCost)
                    : (_strings != null ? _strings.TowerFullHpLabel : "FULL HP");

                string sellPart = string.Format(_strings != null ? _strings.TowerSellFormat : "[V] SELL (+{0})", tower.SellRefundAmount);
                _towerInspectActionsText.text = $"{repairPart}   |   {sellPart}";
            }
        }

        private void UntrackInspectedTower()
        {
            if (_inspectedTower != null && _inspectedTower.Health != null)
            {
                _inspectedTower.Health.OnHealthChanged -= HandleInspectedTowerHealthChanged;
            }

            _inspectedTower = null;
        }

        private void HandleBaseHealthChanged(float current, float max)
        {
            float normalized = max > 0f ? Mathf.Clamp01(current / max) : 0f;

            if (_baseCoreHealthFill != null)
            {
                _baseCoreHealthFill.fillAmount = normalized;
                _baseCoreHealthFill.color = normalized > 0.55f
                    ? UIThemePalette.AccentCyan
                    : (normalized > 0.30f ? UIThemePalette.HealthMid : UIThemePalette.HealthLow);
            }

            if (_baseCoreValueText != null)
            {
                _baseCoreValueText.text = $"{Mathf.CeilToInt(current)} / {Mathf.CeilToInt(max)}";
            }
        }

        private void HandleBaseDamaged(DamageInfo _)
        {
            if (_baseCoreWarningText == null)
            {
                return;
            }

            _baseWarningTimer = 2.0f;
            bool isCritical = _baseCore != null && _baseCore.IsCritical;
            _baseCoreWarningText.text = isCritical
                ? (_strings != null ? _strings.BaseCriticalLabel : "CRITICAL: CORE INTEGRITY LOW")
                : (_strings != null ? _strings.BaseUnderAttackLabel : "BASE CORE UNDER ATTACK!");
            _baseCoreWarningText.color = isCritical ? UIThemePalette.TextDanger : UIThemePalette.AccentAmber;
            _baseCoreWarningText.gameObject.SetActive(true);
        }

        private void HandleBaseCriticalChanged(bool isCritical)
        {
            if (_baseCoreWarningText == null)
            {
                return;
            }

            if (isCritical)
            {
                _baseCoreWarningText.text = _strings != null ? _strings.BaseCriticalLabel : "CRITICAL: CORE INTEGRITY LOW";
                _baseCoreWarningText.color = UIThemePalette.TextDanger;
                _baseCoreWarningText.gameObject.SetActive(true);
            }
            else if (_baseWarningTimer <= 0f)
            {
                _baseCoreWarningText.gameObject.SetActive(false);
            }
        }

        private void HandlePlayerRespawnStarted(float duration)
        {
            if (_respawnBannerRoot != null)
            {
                _respawnBannerRoot.SetActive(true);
            }

            HandlePlayerRespawnProgress(duration, duration);
        }

        private void HandlePlayerRespawnProgress(float remaining, float duration)
        {
            if (_respawnCountdownText != null)
            {
                string fmt = _strings != null ? _strings.PlayerRespawningFormat : "SYSTEM REBOOT — RESPAWNING IN {0:F1}s";
                _respawnCountdownText.text = string.Format(fmt, remaining);
            }

            if (_respawnProgressFill != null)
            {
                float progress = duration > 0f ? 1f - Mathf.Clamp01(remaining / duration) : 1f;
                _respawnProgressFill.fillAmount = progress;
            }
        }

        private void HandlePlayerRespawnCompleted()
        {
            if (_respawnBannerRoot != null)
            {
                _respawnBannerRoot.SetActive(false);
            }

            if (_resourceWallet != null)
            {
                HandleScrapChanged(_resourceWallet.CurrentScrap);
            }

            HandleBuildModeChanged(false, 0, null);
            HandleInspectedTowerChanged(null);

            if (_dayNightCycle != null)
            {
                HandleDayNightPhaseChanged(_dayNightCycle.CurrentPhase, _dayNightCycle.CurrentDayNumber, _dayNightCycle.TotalNights);
            }
            else if (_startNightButtonRoot != null)
            {
                _startNightButtonRoot.SetActive(false);
            }
        }

        private void UpdateBaseWarning()
        {
            if (_baseWarningTimer <= 0f || _baseCoreWarningText == null)
            {
                return;
            }

            _baseWarningTimer -= Time.unscaledDeltaTime;
            if (_baseWarningTimer <= 0f && (_baseCore == null || !_baseCore.IsCritical))
            {
                _baseCoreWarningText.gameObject.SetActive(false);
            }
        }

        private void HandlePlayerHealthChanged(float current, float max)
        {
            float normalized = max > 0f ? Mathf.Clamp01(current / max) : 0f;

            if (_healthFill != null)
            {
                _healthFill.fillAmount = normalized;
                _healthFill.color = normalized > 0.55f
                    ? UIThemePalette.HealthHigh
                    : (normalized > 0.25f ? UIThemePalette.HealthMid : UIThemePalette.HealthLow);
            }

            if (_healthValueText != null)
            {
                _healthValueText.text = $"{Mathf.CeilToInt(current)} / {Mathf.CeilToInt(max)}";
            }
        }

        private void HandlePlayerDamaged(DamageInfo _)
        {
            TriggerDamageFlash();
        }

        private void HandleStatusEffectChanged(StatusEffectInstance _)
        {
            RefreshStatusBadge();
        }

        private void RefreshStatusBadge()
        {
            if (_statusBadgeRoot == null)
            {
                return;
            }

            bool hasEffects = _playerStatusEffects != null && _playerStatusEffects.HasActiveEffects;
            _statusBadgeRoot.SetActive(hasEffects);

            if (!hasEffects)
            {
                return;
            }

            StatusEffectInstance active = _playerStatusEffects.ActiveEffects[0];
            if (_statusBadgeText != null)
            {
                _statusBadgeText.text = active.Data.DisplayName.ToUpperInvariant();
            }

            if (_statusBadgeBackground != null)
            {
                Color tint = active.Data.TintColor;
                tint.a = 0.88f;
                _statusBadgeBackground.color = tint;
            }
        }

        private void HandleDashCooldownChanged(float remaining, float total)
        {
            bool isReady = remaining <= 0.01f;
            float fill = total > 0f ? 1f - Mathf.Clamp01(remaining / total) : 1f;

            if (_dashFill != null)
            {
                _dashFill.fillAmount = isReady ? 1f : fill;
                _dashFill.color = isReady ? UIThemePalette.AccentCyan : UIThemePalette.TextSecondary;
            }

            if (_dashStatusText != null)
            {
                if (isReady)
                {
                    _dashStatusText.text = _strings != null ? _strings.DashReadyLabel : "DASH READY";
                    _dashStatusText.color = UIThemePalette.AccentCyan;
                }
                else
                {
                    string fmt = _strings != null ? _strings.DashCooldownFormat : "DASH {0:F1}s";
                    _dashStatusText.text = string.Format(fmt, remaining);
                    _dashStatusText.color = UIThemePalette.TextSecondary;
                }
            }
        }

        private void HandleFlashlightToggled(bool isOn)
        {
            if (_flashlightStatusText == null)
            {
                return;
            }

            if (isOn)
            {
                _flashlightStatusText.text = _strings != null ? _strings.FlashlightOnLabel : "FLASHLIGHT [F]: ON";
                _flashlightStatusText.color = UIThemePalette.AccentAmber;
            }
            else
            {
                _flashlightStatusText.text = _strings != null ? _strings.FlashlightOffLabel : "FLASHLIGHT [F]: OFF";
                _flashlightStatusText.color = UIThemePalette.TextSecondary;
            }
        }

        private void HandleWeaponSwitched(int slotIndex, WeaponDataSO weapon)
        {
            if (_weaponNameText != null && weapon != null)
            {
                _weaponNameText.text = weapon.WeaponName.ToUpperInvariant();
            }

            if (_weaponSlotBackgrounds != null)
            {
                for (int i = 0; i < _weaponSlotBackgrounds.Length; i++)
                {
                    if (_weaponSlotBackgrounds[i] == null)
                    {
                        continue;
                    }

                    bool isActive = i == slotIndex;
                    _weaponSlotBackgrounds[i].color = isActive ? UIThemePalette.SlotActive : UIThemePalette.SlotInactive;

                    if (_weaponSlotLabels != null && i < _weaponSlotLabels.Length && _weaponSlotLabels[i] != null)
                    {
                        _weaponSlotLabels[i].color = isActive ? UIThemePalette.TextPrimary : UIThemePalette.TextSecondary;
                    }
                }
            }

            if (_reloadBarRoot != null)
            {
                _reloadBarRoot.SetActive(false);
            }
        }

        private void HandleAmmoChanged(int current, int max)
        {
            if (_ammoText != null)
            {
                _ammoText.text = $"{current} <color=#9CA3AF>/ {max}</color>";
            }
        }

        private void HandleReloadStarted(float _)
        {
            if (_reloadBarRoot != null)
            {
                _reloadBarRoot.SetActive(true);
            }
        }

        private void HandleReloadCompleted()
        {
            if (_reloadBarRoot != null)
            {
                _reloadBarRoot.SetActive(false);
            }
        }

        private void HandleWaveStarting(int waveNumber, int totalWaves, float delay)
        {
            UpdateWaveCounter(waveNumber, totalWaves);
            if (_hostilesCounterText != null)
            {
                _hostilesCounterText.text = $"NEXT WAVE IN {Mathf.CeilToInt(Mathf.Max(1f, delay))}s";
            }

            if (waveNumber > 1 && delay >= 3.5f)
            {
                ShowWaveBanner($"WAVE {waveNumber - 1} CLEARED  -  WAVE {waveNumber} IN {Mathf.CeilToInt(delay)}s", Mathf.Min(3.5f, delay));
            }
            else
            {
                string fmt = _strings != null ? _strings.WaveIncomingFormat : "WAVE {0} INCOMING...";
                ShowWaveBanner(string.Format(fmt, waveNumber), Mathf.Max(1.6f, Mathf.Min(3.0f, delay)));
            }
        }

        private void HandleWaveStarted(int waveNumber, int totalWaves, WaveDataSO waveData)
        {
            UpdateWaveCounter(waveNumber, totalWaves);
            if (waveData != null && !string.IsNullOrEmpty(waveData.WaveName))
            {
                ShowWaveBanner(waveData.WaveName.ToUpperInvariant(), 2.0f);
            }
        }

        private void HandleWaveCleared(int waveNumber, int totalWaves)
        {
            string fmt = _strings != null ? _strings.WaveClearedFormat : "WAVE {0} CLEARED";
            ShowWaveBanner(string.Format(fmt, waveNumber), 1.8f);
        }

        private void HandleEnemyCountChanged(int aliveCount, int remainingToSpawn)
        {
            if (_hostilesCounterText != null)
            {
                int totalRemaining = Mathf.Max(0, aliveCount + remainingToSpawn);
                string fmt = _strings != null ? _strings.HostilesFormat : "HOSTILES: {0}";
                _hostilesCounterText.text = string.Format(fmt, totalRemaining);
            }
        }

        private void HandleBossSpawned(BossController boss)
        {
            UntrackBoss();
            if (boss == null)
            {
                return;
            }

            _trackedBoss = boss;
            _trackedBoss.Health.OnHealthChanged += HandleBossHealthChanged;
            _trackedBoss.OnPhaseChanged += HandleBossPhaseChanged;
            _trackedBoss.OnBossDied += HandleBossDied;

            string bossName = _trackedBoss.Data != null
                ? _trackedBoss.Data.BossName.ToUpperInvariant()
                : (_strings != null ? _strings.BossDefaultName : "BROOD TYRANT");

            SetBossBarPreview(true, bossName, _trackedBoss.Health.NormalizedHealth, _trackedBoss.CurrentPhase >= 2);
        }

        private void HandleBossHealthChanged(float current, float max)
        {
            if (_bossHealthFill != null)
            {
                _bossHealthFill.fillAmount = max > 0f ? Mathf.Clamp01(current / max) : 0f;
            }
        }

        private void HandleBossPhaseChanged(int phase)
        {
            bool isPhase2 = phase >= 2;
            if (_bossHealthFill != null)
            {
                _bossHealthFill.color = isPhase2 ? UIThemePalette.BossPhase2 : UIThemePalette.BossPhase1;
            }

            if (_bossPhaseBadgeText != null)
            {
                _bossPhaseBadgeText.gameObject.SetActive(isPhase2);
                _bossPhaseBadgeText.text = _strings != null ? _strings.BossPhase2Label : "PHASE 2 — ENRAGED";
            }
        }

        private void HandleBossDied(BossController _)
        {
            UntrackBoss();
            if (_bossBarRoot != null)
            {
                _bossBarRoot.SetActive(false);
            }
        }

        private void UntrackBoss()
        {
            if (_trackedBoss == null)
            {
                return;
            }

            if (_trackedBoss.Health != null)
            {
                _trackedBoss.Health.OnHealthChanged -= HandleBossHealthChanged;
            }

            _trackedBoss.OnPhaseChanged -= HandleBossPhaseChanged;
            _trackedBoss.OnBossDied -= HandleBossDied;
            _trackedBoss = null;
        }

        private void UpdateWaveCounter(int waveNumber, int totalWaves)
        {
            if (_waveCounterText != null)
            {
                string fmt = _strings != null ? _strings.WaveFormat : "WAVE {0} / {1}";
                string wavePart = string.Format(fmt, waveNumber, totalWaves);
                _waveCounterText.text = _dayNightCycle != null
                    ? $"NIGHT {_dayNightCycle.CurrentDayNumber}  -  {wavePart}"
                    : wavePart;
            }
        }

        private void UpdateReloadProgress()
        {
            if (_weaponController == null || !_weaponController.IsReloading || _reloadBarFill == null)
            {
                return;
            }

            _reloadBarFill.fillAmount = Mathf.Clamp01(_weaponController.ReloadProgress);
        }

        private void UpdateDamageVignette()
        {
            if (_damageVignetteAlpha <= 0f)
            {
                return;
            }

            _damageVignetteAlpha = Mathf.MoveTowards(_damageVignetteAlpha, 0f, _damageFlashFadeSpeed * Time.unscaledDeltaTime);
            ApplyDamageVignetteAlpha(_damageVignetteAlpha);
        }

        private void ApplyDamageVignetteAlpha(float alpha)
        {
            if (_damageVignette == null)
            {
                return;
            }

            Color c = _damageVignette.color;
            c.a = alpha;
            _damageVignette.color = c;
            _damageVignette.enabled = alpha > 0.005f;
        }

        private void UpdateWaveBanner()
        {
            if (_bannerTimer <= 0f || _waveBannerGroup == null)
            {
                return;
            }

            _bannerTimer -= Time.unscaledDeltaTime;
            if (_bannerTimer <= 0f)
            {
                _waveBannerGroup.alpha = 0f;
                _waveBannerGroup.gameObject.SetActive(false);
            }
            else if (_bannerTimer < 0.45f)
            {
                _waveBannerGroup.alpha = Mathf.Clamp01(_bannerTimer / 0.45f);
            }
        }

        private void ResolveDependencies()
        {
            if (_baseCore == null)
            {
                _baseCore = FindAnyObjectByType<BaseCore>();
            }

            if (_resourceWallet == null)
            {
                _resourceWallet = FindAnyObjectByType<ResourceWallet>();
            }

            if (_placementSystem == null)
            {
                _placementSystem = FindAnyObjectByType<TowerPlacementSystem>();
            }

            if (_dayNightCycle == null)
            {
                _dayNightCycle = FindAnyObjectByType<DayNightCycleManager>();
            }

            if (_weaponController == null)
            {
                _weaponController = FindAnyObjectByType<WeaponController>();
            }

            if (_playerRespawn == null && _weaponController != null)
            {
                _playerRespawn = _weaponController.GetComponent<PlayerSandboxRespawn>();
            }

            if (_playerDash == null)
            {
                _playerDash = FindAnyObjectByType<PlayerDash>();
            }

            if (_playerFlashlight == null)
            {
                _playerFlashlight = FindAnyObjectByType<PlayerFlashlight>();
            }

            if (_playerHealth == null && _weaponController != null)
            {
                _playerHealth = _weaponController.GetComponent<HealthComponent>();
            }

            if (_playerStatusEffects == null && _weaponController != null)
            {
                _playerStatusEffects = _weaponController.GetComponent<StatusEffectHandler>();
            }

            if (_waveSpawner == null)
            {
                _waveSpawner = FindAnyObjectByType<WaveSpawner>();
            }
        }
    }
}
