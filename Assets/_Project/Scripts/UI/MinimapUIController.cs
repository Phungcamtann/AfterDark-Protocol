using System.Collections.Generic;
using AfterDarkProtocol.Core;
using AfterDarkProtocol.Enemies;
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
    /// Minimalist, zero-GC Tactical Radar Minimap built purely in uGUI:
    /// - Simple grey schematic blocks representing static walls/obstacles
    /// - Soft translucent vision circles for BaseCore and LightTowers (shows Fog-of-War blind spots)
    /// - Simple colored dots for BaseCore, Player (+ aim/flashlight tick), Towers, and Fog-filtered Enemies/Boss
    /// - Pulsing attack alert rings when any tower or BaseCore takes damage
    /// </summary>
    public class MinimapUIController : MonoBehaviour
    {
        private struct ActivePing
        {
            public RectTransform Rect;
            public UnityEngine.UI.Image Image;
            public float Elapsed;
            public float Duration;
            public Color BaseColor;
        }

        [Header("Map Bounds & Visuals")]
        [SerializeField, Min(10f)] private float _worldHalfSize = 50f;
        [SerializeField] private RectTransform _mapArea;
        [SerializeField] private RectTransform _blocksContainer;
        [SerializeField] private RectTransform _visionContainer;
        [SerializeField] private RectTransform _iconsContainer;
        [SerializeField] private RectTransform _pingsContainer;
        [SerializeField] private TMP_Text _phaseTagText;
        [SerializeField] private Sprite _squareSprite;
        [SerializeField] private Sprite _circleSprite;

        [Header("Scene References")]
        [SerializeField] private VisionManager _visionManager;
        [SerializeField] private DayNightCycleManager _cycleManager;
        [SerializeField] private WaveSpawner _waveSpawner;
        [SerializeField] private BaseCore _baseCore;
        [SerializeField] private Transform _playerTransform;
        [SerializeField] private PlayerFlashlight _playerFlashlight;

        [Header("Icon Colors")]
        [SerializeField] private Color _wallBlockColor = new Color(0.24f, 0.28f, 0.34f, 0.90f);
        [SerializeField] private Color _visionCircleColor = new Color(0.35f, 0.78f, 0.96f, 0.13f);
        [SerializeField] private Color _baseColor = new Color(0.22f, 0.88f, 0.98f, 1f);
        [SerializeField] private Color _playerColor = Color.white;
        [SerializeField] private Color _flashlightTickColor = new Color(1f, 0.92f, 0.55f, 0.9f);
        [SerializeField] private Color _turretDotColor = new Color(0.96f, 0.62f, 0.07f, 1f);
        [SerializeField] private Color _lightDotColor = new Color(0.65f, 0.92f, 1f, 1f);
        [SerializeField] private Color _barricadeDotColor = new Color(0.70f, 0.74f, 0.80f, 1f);
        [SerializeField] private Color _enemyDotColor = new Color(0.96f, 0.22f, 0.22f, 1f);
        [SerializeField] private Color _bossDotColor = new Color(1.0f, 0.15f, 0.35f, 1f);
        [SerializeField] private Color _alertPingColor = new Color(1f, 0.32f, 0.15f, 0.95f);

        private readonly List<UnityEngine.UI.Image> _towerDots = new List<UnityEngine.UI.Image>(24);
        private readonly List<UnityEngine.UI.Image> _lightVisionCircles = new List<UnityEngine.UI.Image>(12);
        private readonly List<UnityEngine.UI.Image> _enemyDots = new List<UnityEngine.UI.Image>(64);
        private readonly List<ActivePing> _activePings = new List<ActivePing>(8);
        private readonly Dictionary<Object, float> _lastPingTimeByTarget = new Dictionary<Object, float>(16);

        private RectTransform _baseDot;
        private RectTransform _baseVisionCircle;
        private RectTransform _playerDot;
        private RectTransform _playerAimTick;
        private UnityEngine.UI.Image _bossDot;

        private void Awake()
        {
            ResolveDependencies();
        }

        private void OnEnable()
        {
            TowerBase.OnAnyTowerDamaged += HandleAnyTowerDamaged;

            if (_baseCore != null)
            {
                _baseCore.OnBaseDamaged += HandleBaseDamaged;
            }

            if (_cycleManager != null)
            {
                _cycleManager.OnPhaseChanged += HandlePhaseChanged;
            }
        }

        private void OnDisable()
        {
            TowerBase.OnAnyTowerDamaged -= HandleAnyTowerDamaged;

            if (_baseCore != null)
            {
                _baseCore.OnBaseDamaged -= HandleBaseDamaged;
            }

            if (_cycleManager != null)
            {
                _cycleManager.OnPhaseChanged -= HandlePhaseChanged;
            }
        }

        private void Start()
        {
            if (_mapArea == null)
            {
                return;
            }

            BuildStaticObstacleBlocks();
            BuildPersistentDots();

            if (_cycleManager != null)
            {
                HandlePhaseChanged(_cycleManager.CurrentPhase, _cycleManager.CurrentDayNumber, _cycleManager.TotalNights);
            }
        }

        private void LateUpdate()
        {
            if (_mapArea == null)
            {
                return;
            }

            UpdateBaseAndPlayer();
            UpdateTowersAndVisionCircles();
            UpdateVisibleEnemiesAndBoss();
            UpdateAlertPings();
        }

        private void BuildStaticObstacleBlocks()
        {
            if (_blocksContainer == null)
            {
                return;
            }

            int obstacleLayer = LayerMask.NameToLayer("Obstacle");
            if (obstacleLayer < 0)
            {
                return;
            }

            BoxCollider[] allBoxes = FindObjectsByType<BoxCollider>();
            Vector2 mapSize = _mapArea.rect.size;
            float scaleX = mapSize.x / (_worldHalfSize * 2f);
            float scaleZ = mapSize.y / (_worldHalfSize * 2f);

            for (int i = 0; i < allBoxes.Length; i++)
            {
                BoxCollider box = allBoxes[i];
                if (box == null || box.gameObject.layer != obstacleLayer)
                {
                    continue;
                }

                // Skip BaseCore's pedestal since BaseCore has its own highlighted icon.
                if (_baseCore != null && box.transform.IsChildOf(_baseCore.transform))
                {
                    continue;
                }

                Vector3 worldCenter = box.transform.TransformPoint(box.center);
                Vector3 lossy = box.transform.lossyScale;
                float worldW = Mathf.Abs(box.size.x * lossy.x);
                float worldD = Mathf.Abs(box.size.z * lossy.z);

                UnityEngine.UI.Image block = CreateDot("WallBlock", _blocksContainer, _squareSprite, _wallBlockColor,
                    new Vector2(Mathf.Max(2f, worldW * scaleX), Mathf.Max(2f, worldD * scaleZ)));
                RectTransform rt = block.rectTransform;
                rt.anchoredPosition = WorldToMap(worldCenter);
                rt.localRotation = Quaternion.Euler(0f, 0f, -box.transform.eulerAngles.y);
            }
        }

        private void BuildPersistentDots()
        {
            if (_visionContainer != null)
            {
                var baseVis = CreateDot("BaseVision", _visionContainer, _circleSprite, _visionCircleColor, Vector2.zero);
                _baseVisionCircle = baseVis.rectTransform;
            }

            if (_iconsContainer != null)
            {
                _baseDot = CreateDot("BaseDot", _iconsContainer, _squareSprite, _baseColor, new Vector2(10f, 10f)).rectTransform;
                _playerDot = CreateDot("PlayerDot", _iconsContainer, _circleSprite, _playerColor, new Vector2(8f, 8f)).rectTransform;

                var aimTick = CreateDot("AimTick", _playerDot, _squareSprite, _flashlightTickColor, new Vector2(3f, 16f));
                _playerAimTick = aimTick.rectTransform;
                _playerAimTick.pivot = new Vector2(0.5f, 0f);
                _playerAimTick.anchoredPosition = Vector2.zero;

                _bossDot = CreateDot("BossDot", _iconsContainer, _circleSprite, _bossDotColor, new Vector2(11f, 11f));
                _bossDot.gameObject.SetActive(false);
            }
        }

        private void UpdateBaseAndPlayer()
        {
            bool baseAlive = _baseCore != null && _baseCore.IsAlive;
            if (_baseDot != null)
            {
                _baseDot.gameObject.SetActive(baseAlive);
                if (baseAlive)
                {
                    _baseDot.anchoredPosition = WorldToMap(_baseCore.transform.position);
                }
            }

            if (_baseVisionCircle != null)
            {
                bool showVision = baseAlive && (_visionManager == null || _visionManager.IsNightFogActive);
                _baseVisionCircle.gameObject.SetActive(showVision);
                if (showVision)
                {
                    float r = _visionManager != null ? _visionManager.BaseVisionRadius : _baseCore.VisionRadius;
                    _baseVisionCircle.anchoredPosition = WorldToMap(_baseCore.transform.position);
                    _baseVisionCircle.sizeDelta = WorldRadiusToMapDiameter(r);
                }
            }

            if (_playerDot != null && _playerTransform != null)
            {
                bool playerActive = _playerTransform.gameObject.activeInHierarchy;
                _playerDot.gameObject.SetActive(playerActive);
                if (playerActive)
                {
                    _playerDot.anchoredPosition = WorldToMap(_playerTransform.position);
                    if (_playerAimTick != null)
                    {
                        bool showCone = _playerFlashlight == null || _playerFlashlight.IsOn;
                        _playerAimTick.gameObject.SetActive(showCone);
                        _playerAimTick.localRotation = Quaternion.Euler(0f, 0f, -_playerTransform.eulerAngles.y);
                    }
                }
            }
        }

        private void UpdateTowersAndVisionCircles()
        {
            var towers = TowerBase.ActiveTowers;
            bool isNight = _visionManager == null || _visionManager.IsNightFogActive;
            int dotUsed = 0;
            int visionUsed = 0;

            for (int i = 0; i < towers.Count; i++)
            {
                TowerBase tower = towers[i];
                if (tower == null || !tower.IsAlive || tower.Data == null)
                {
                    continue;
                }

                UnityEngine.UI.Image dot = GetOrCreatePooledDot(_towerDots, dotUsed++, "TowerDot", _iconsContainer, _squareSprite, new Vector2(6f, 6f));
                dot.color = GetTowerColor(tower.Data.TowerType);
                dot.rectTransform.anchoredPosition = WorldToMap(tower.transform.position);
                dot.gameObject.SetActive(true);

                // Show soft vision ring on minimap for Light Towers (and subtle ring for others during Night).
                if (isNight && _visionContainer != null && tower.Data.TowerType == TowerType.Light && tower.Data.VisionRadius > 1f)
                {
                    UnityEngine.UI.Image ring = GetOrCreatePooledDot(_lightVisionCircles, visionUsed++, "TowerVision", _visionContainer, _circleSprite, Vector2.zero);
                    ring.color = _visionCircleColor;
                    ring.rectTransform.anchoredPosition = WorldToMap(tower.transform.position);
                    ring.rectTransform.sizeDelta = WorldRadiusToMapDiameter(tower.Data.VisionRadius);
                    ring.gameObject.SetActive(true);
                }
            }

            DeactivateUnused(_towerDots, dotUsed);
            DeactivateUnused(_lightVisionCircles, visionUsed);
        }

        private void UpdateVisibleEnemiesAndBoss()
        {
            int enemyUsed = 0;

            if (_waveSpawner != null)
            {
                foreach (EnemyController enemy in _waveSpawner.AliveEnemies)
                {
                    if (enemy == null || !enemy.gameObject.activeInHierarchy || enemy.CurrentState == EnemyState.Dead)
                    {
                        continue;
                    }

                    Vector3 pos = enemy.transform.position;
                    if (_visionManager != null && !_visionManager.IsPointVisible(pos))
                    {
                        continue;
                    }

                    UnityEngine.UI.Image dot = GetOrCreatePooledDot(_enemyDots, enemyUsed++, "EnemyDot", _iconsContainer, _circleSprite, new Vector2(5f, 5f));
                    dot.color = _enemyDotColor;
                    dot.rectTransform.anchoredPosition = WorldToMap(pos);
                    dot.gameObject.SetActive(true);
                }

                BossController boss = _waveSpawner.ActiveBoss;
                if (_bossDot != null)
                {
                    bool showBoss = boss != null
                        && boss.CurrentState != BossState.Dead
                        && (_visionManager == null || _visionManager.IsPointVisible(boss.transform.position));

                    _bossDot.gameObject.SetActive(showBoss);
                    if (showBoss)
                    {
                        _bossDot.rectTransform.anchoredPosition = WorldToMap(boss.transform.position);
                    }
                }
            }

            DeactivateUnused(_enemyDots, enemyUsed);
        }

        private void HandleAnyTowerDamaged(TowerBase tower, DamageInfo _)
        {
            if (tower != null)
            {
                TrySpawnAlertPing(tower, tower.transform.position, _alertPingColor);
            }
        }

        private void HandleBaseDamaged(DamageInfo _)
        {
            if (_baseCore != null)
            {
                TrySpawnAlertPing(_baseCore, _baseCore.transform.position, _enemyDotColor);
            }
        }

        private void TrySpawnAlertPing(Object targetObj, Vector3 worldPos, Color color)
        {
            if (_pingsContainer == null || _mapArea == null || targetObj == null)
            {
                return;
            }

            float now = Time.unscaledTime;
            if (_lastPingTimeByTarget.TryGetValue(targetObj, out float lastTime) && now - lastTime < 0.65f)
            {
                return;
            }

            _lastPingTimeByTarget[targetObj] = now;

            var pingImg = CreateDot("AlertPing", _pingsContainer, _circleSprite, color, new Vector2(8f, 8f));
            pingImg.rectTransform.anchoredPosition = WorldToMap(worldPos);
            _activePings.Add(new ActivePing
            {
                Rect = pingImg.rectTransform,
                Image = pingImg,
                Elapsed = 0f,
                Duration = 1.2f,
                BaseColor = color
            });
        }

        private void UpdateAlertPings()
        {
            float dt = Time.unscaledDeltaTime;
            for (int i = _activePings.Count - 1; i >= 0; i--)
            {
                ActivePing ping = _activePings[i];
                ping.Elapsed += dt;
                float t = Mathf.Clamp01(ping.Elapsed / ping.Duration);

                if (ping.Rect != null)
                {
                    float size = Mathf.Lerp(8f, 34f, t);
                    ping.Rect.sizeDelta = new Vector2(size, size);
                }

                if (ping.Image != null)
                {
                    Color c = ping.BaseColor;
                    c.a = Mathf.Lerp(0.95f, 0f, t);
                    ping.Image.color = c;
                }

                if (t >= 1f)
                {
                    if (ping.Rect != null)
                    {
                        Destroy(ping.Rect.gameObject);
                    }
                    _activePings.RemoveAt(i);
                }
                else
                {
                    _activePings[i] = ping;
                }
            }
        }

        private void HandlePhaseChanged(DayNightPhase phase, int dayNumber, int totalNights)
        {
            if (_phaseTagText == null)
            {
                return;
            }

            if (phase == DayNightPhase.DayPreparation)
            {
                _phaseTagText.text = $"DAY {dayNumber} - PREP";
                _phaseTagText.color = UIThemePalette.AccentAmber;
            }
            else
            {
                _phaseTagText.text = $"NIGHT {dayNumber} / {totalNights}";
                _phaseTagText.color = UIThemePalette.AccentCyan;
            }
        }

        private Vector2 WorldToMap(Vector3 worldPos)
        {
            Vector2 mapSize = _mapArea.rect.size;
            float nx = Mathf.Clamp(worldPos.x / _worldHalfSize, -1f, 1f);
            float nz = Mathf.Clamp(worldPos.z / _worldHalfSize, -1f, 1f);
            return new Vector2(nx * (mapSize.x * 0.5f), nz * (mapSize.y * 0.5f));
        }

        private Vector2 WorldRadiusToMapDiameter(float worldRadius)
        {
            Vector2 mapSize = _mapArea.rect.size;
            float dx = (worldRadius / _worldHalfSize) * mapSize.x;
            float dy = (worldRadius / _worldHalfSize) * mapSize.y;
            return new Vector2(dx, dy);
        }

        private Color GetTowerColor(TowerType type)
        {
            switch (type)
            {
                case TowerType.Turret: return _turretDotColor;
                case TowerType.Light: return _lightDotColor;
                default: return _barricadeDotColor;
            }
        }

        private UnityEngine.UI.Image CreateDot(string objName, Transform parent, Sprite sprite, Color color, Vector2 size)
        {
            GameObject go = new GameObject(objName, typeof(RectTransform));
            go.layer = 5;
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;

            UnityEngine.UI.Image img = go.AddComponent<UnityEngine.UI.Image>();
            img.sprite = sprite != null ? sprite : _squareSprite;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        private UnityEngine.UI.Image GetOrCreatePooledDot(
            List<UnityEngine.UI.Image> pool,
            int index,
            string namePrefix,
            Transform parent,
            Sprite sprite,
            Vector2 size)
        {
            if (index < pool.Count)
            {
                return pool[index];
            }

            UnityEngine.UI.Image created = CreateDot($"{namePrefix}_{index}", parent, sprite, Color.white, size);
            pool.Add(created);
            return created;
        }

        private static void DeactivateUnused(List<UnityEngine.UI.Image> pool, int usedCount)
        {
            for (int i = usedCount; i < pool.Count; i++)
            {
                if (pool[i] != null && pool[i].gameObject.activeSelf)
                {
                    pool[i].gameObject.SetActive(false);
                }
            }
        }

        private void ResolveDependencies()
        {
            if (_visionManager == null) _visionManager = FindAnyObjectByType<VisionManager>();
            if (_cycleManager == null) _cycleManager = FindAnyObjectByType<DayNightCycleManager>();
            if (_waveSpawner == null) _waveSpawner = FindAnyObjectByType<WaveSpawner>();
            if (_baseCore == null) _baseCore = FindAnyObjectByType<BaseCore>();
            if (_playerFlashlight == null) _playerFlashlight = FindAnyObjectByType<PlayerFlashlight>();
            if (_playerTransform == null && _playerFlashlight != null) _playerTransform = _playerFlashlight.transform;
        }
    }
}
