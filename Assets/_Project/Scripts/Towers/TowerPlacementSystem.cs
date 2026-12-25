using System;
using System.Collections.Generic;
using AfterDarkProtocol.Combat.Weapons;
using AfterDarkProtocol.Core;
using AfterDarkProtocol.Player;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace AfterDarkProtocol.Towers
{
    /// <summary>
    /// Handles GDD V2 free-form tower placement (Left Alt toggle, 1/2/3 tower selection,
    /// Q/E rotation, translucent Green/Red Ghost Preview, OverlapBox validation, Range Ring)
    /// and proximity-gated tower Repair [E] / Sell [V] inspection (within 1m of tower edge).
    /// </summary>
    public class TowerPlacementSystem : MonoBehaviour
    {
        [Header("Available Towers (Hotkeys 1 / 2 / 3 in Build Mode)")]
        [SerializeField] private List<TowerDataSO> _availableTowers = new List<TowerDataSO>();

        [Header("Scene References")]
        [SerializeField] private Camera _mainCamera;
        [SerializeField] private Transform _playerTransform;
        [SerializeField] private WeaponController _weaponController;
        [SerializeField] private ResourceWallet _resourceWallet;
        [SerializeField] private RaidGameManager _raidManager;
        [SerializeField] private Transform _towersParent;

        [Header("Placement Rules")]
        [SerializeField] private LayerMask _groundLayerMask;
        [SerializeField] private LayerMask _blockingLayerMask;
        [SerializeField] private LayerMask _towerLayerMask;
        [SerializeField, Min(15f)] private float _holdRotationSpeed = 135f;
        [SerializeField, Min(5f)] private float _scrollSnapDegrees = 45f;
        [SerializeField, Min(0.2f)] private float _minPlayerClearance = 1.1f;

        [Header("Proximity Inspection (Repair / Sell)")]
        [SerializeField, Min(0.2f)] private float _interactSurfaceDistance = 1.0f;
        [SerializeField, Min(0.1f)] private float _playerRadiusAllowance = 0.5f;

        [Header("Ghost Visuals")]
        [SerializeField] private Material _validGhostMaterial;
        [SerializeField] private Material _invalidGhostMaterial;
        [SerializeField] private Color _validRangeRingColor = new Color(0.22f, 0.90f, 0.55f, 0.75f);
        [SerializeField] private Color _invalidRangeRingColor = new Color(0.95f, 0.25f, 0.22f, 0.75f);

        private readonly Collider[] _overlapBuffer = new Collider[16];

        private GameObject _ghostInstance;
        private Renderer[] _ghostRenderers;
        private LineRenderer _rangeRing;
        private int _selectedTowerIndex;
        private float _currentYaw;
        private Vector3 _currentPreviewPosition;
        private bool _canPlaceCurrent;

        public bool IsBuildModeActive { get; private set; }
        public int SelectedTowerIndex => _selectedTowerIndex;
        public TowerDataSO SelectedTower =>
            _availableTowers != null && _selectedTowerIndex >= 0 && _selectedTowerIndex < _availableTowers.Count
                ? _availableTowers[_selectedTowerIndex]
                : null;
        public IReadOnlyList<TowerDataSO> AvailableTowers => _availableTowers;
        public TowerBase InspectedTower { get; private set; }

        public event Action<bool, int, TowerDataSO> OnBuildModeChanged;
        public event Action<TowerBase> OnTowerPlaced;
        public event Action<TowerBase> OnInspectedTowerChanged;

        private void Awake()
        {
            ResolveDependencies();
            ConfigureDefaultLayerMasks();
            CreateRangeRing();
        }

        private void OnDisable()
        {
            if (IsBuildModeActive)
            {
                ExitBuildMode();
            }

            ClearInspectedTower();
        }

        private void OnDestroy()
        {
            DestroyGhost();
            if (_rangeRing != null)
            {
                Destroy(_rangeRing.gameObject);
            }
        }

        private void Update()
        {
            if (_raidManager != null && _raidManager.CurrentState != RaidState.Playing)
            {
                return;
            }

            Keyboard keyboard = Keyboard.current;
            Mouse mouse = Mouse.current;
            if (keyboard == null || mouse == null)
            {
                return;
            }

            // Left Alt toggles Build Mode cleanly without leaving WASD.
            if (keyboard.leftAltKey.wasPressedThisFrame)
            {
                if (IsBuildModeActive)
                {
                    ExitBuildMode();
                }
                else
                {
                    EnterBuildMode(_selectedTowerIndex);
                }

                return;
            }

            if (IsBuildModeActive)
            {
                UpdateBuildMode(keyboard, mouse);
            }
            else
            {
                UpdateTowerInspection(keyboard, mouse);
            }
        }

        public void EnterBuildMode(int towerIndex = 0)
        {
            if (_availableTowers == null || _availableTowers.Count == 0)
            {
                return;
            }

            ClearInspectedTower();

            int clamped = Mathf.Clamp(towerIndex, 0, _availableTowers.Count - 1);
            bool alreadyActive = IsBuildModeActive;
            IsBuildModeActive = true;
            _selectedTowerIndex = clamped;

            if (_weaponController != null)
            {
                _weaponController.IsFiringSuppressed = true;
                _weaponController.IsWeaponSwitchSuppressed = true;
            }

            RebuildGhostForSelectedTower();

            if (!alreadyActive || SelectedTower != null)
            {
                OnBuildModeChanged?.Invoke(true, _selectedTowerIndex, SelectedTower);
            }
        }

        public void SelectTowerSlot(int slotIndex)
        {
            if (!IsBuildModeActive || _availableTowers == null || slotIndex < 0 || slotIndex >= _availableTowers.Count)
            {
                return;
            }

            if (_selectedTowerIndex == slotIndex && _ghostInstance != null)
            {
                return;
            }

            _selectedTowerIndex = slotIndex;
            RebuildGhostForSelectedTower();
            OnBuildModeChanged?.Invoke(true, _selectedTowerIndex, SelectedTower);
        }

        public void ExitBuildMode()
        {
            if (!IsBuildModeActive)
            {
                return;
            }

            IsBuildModeActive = false;

            if (_weaponController != null)
            {
                _weaponController.IsFiringSuppressed = false;
                _weaponController.IsWeaponSwitchSuppressed = false;
            }

            DestroyGhost();
            SetRangeRingVisible(false);
            OnBuildModeChanged?.Invoke(false, _selectedTowerIndex, SelectedTower);
        }

        /// <summary>
        /// Called by <see cref="RaidGameManager"/> when ESC is pressed.
        /// Consumes ESC to exit Build Mode or close tower inspection before opening Pause Menu.
        /// </summary>
        public bool TryConsumeCancelInput()
        {
            if (IsBuildModeActive)
            {
                ExitBuildMode();
                return true;
            }

            if (InspectedTower != null)
            {
                ClearInspectedTower();
                return true;
            }

            return false;
        }

        private void UpdateBuildMode(Keyboard keyboard, Mouse mouse)
        {
            if (mouse.rightButton.wasPressedThisFrame)
            {
                ExitBuildMode();
                return;
            }

            if (keyboard.digit1Key.wasPressedThisFrame) SelectTowerSlot(0);
            else if (keyboard.digit2Key.wasPressedThisFrame) SelectTowerSlot(1);
            else if (keyboard.digit3Key.wasPressedThisFrame) SelectTowerSlot(2);

            TowerDataSO data = SelectedTower;
            if (data == null)
            {
                return;
            }

            if (data.AllowRotation)
            {
                if (keyboard.qKey.isPressed)
                {
                    _currentYaw -= _holdRotationSpeed * Time.unscaledDeltaTime;
                }
                else if (keyboard.eKey.isPressed)
                {
                    _currentYaw += _holdRotationSpeed * Time.unscaledDeltaTime;
                }

                float scrollY = mouse.scroll.ReadValue().y;
                if (scrollY > 0.01f)
                {
                    _currentYaw = Mathf.Floor(_currentYaw / _scrollSnapDegrees + 1.001f) * _scrollSnapDegrees;
                }
                else if (scrollY < -0.01f)
                {
                    _currentYaw = Mathf.Ceil(_currentYaw / _scrollSnapDegrees - 1.001f) * _scrollSnapDegrees;
                }
            }

            if (!TryGetCursorGroundPoint(mouse.position.ReadValue(), out Vector3 groundPoint))
            {
                if (_ghostInstance != null) _ghostInstance.SetActive(false);
                SetRangeRingVisible(false);
                return;
            }

            _currentPreviewPosition = groundPoint;
            Quaternion previewRot = Quaternion.Euler(0f, _currentYaw, 0f);

            if (_ghostInstance != null)
            {
                if (!_ghostInstance.activeSelf) _ghostInstance.SetActive(true);
                _ghostInstance.transform.SetPositionAndRotation(_currentPreviewPosition, previewRot);
            }

            _canPlaceCurrent = EvaluatePlacementValidity(data, _currentPreviewPosition, previewRot);
            ApplyGhostValidityVisual(_canPlaceCurrent);
            UpdateRangeRing(_currentPreviewPosition, data.PreviewRangeRadius, _canPlaceCurrent);

            if (mouse.leftButton.wasPressedThisFrame && !IsPointerOverUI())
            {
                TryPlaceSelectedTower(previewRot);
            }
        }

        private void TryPlaceSelectedTower(Quaternion rotation)
        {
            TowerDataSO data = SelectedTower;
            if (!_canPlaceCurrent || data == null || data.Prefab == null)
            {
                return;
            }

            if (_resourceWallet != null && !_resourceWallet.TrySpend(data.BuildCost))
            {
                return;
            }

            TowerBase placed = Instantiate(data.Prefab, _currentPreviewPosition, rotation, _towersParent);
            int towerLayer = LayerMask.NameToLayer("Tower");
            if (towerLayer >= 0)
            {
                SetLayerRecursively(placed.gameObject, towerLayer);
            }

            placed.InitializePlaced(data);
            OnTowerPlaced?.Invoke(placed);
        }

        private bool EvaluatePlacementValidity(TowerDataSO data, Vector3 position, Quaternion rotation)
        {
            if (data == null || data.Prefab == null)
            {
                return false;
            }

            if (_resourceWallet != null && !_resourceWallet.CanAfford(data.BuildCost))
            {
                return false;
            }

            // Must lie on walkable NavMesh ground.
            if (!NavMesh.SamplePosition(position, out NavMeshHit navHit, 1.0f, NavMesh.AllAreas))
            {
                return false;
            }

            // Check distance to player so tower does not trap the player inside its collider.
            if (_playerTransform != null)
            {
                float dx = _playerTransform.position.x - position.x;
                float dz = _playerTransform.position.z - position.z;
                float minPlayerRadius = Mathf.Max(_minPlayerClearance, Mathf.Max(data.FootprintSize.x, data.FootprintSize.z) * 0.5f + 0.45f);
                if (dx * dx + dz * dz < minPlayerRadius * minPlayerRadius)
                {
                    return false;
                }
            }

            // Check overlap against Obstacles, other Towers, and Enemies.
            Vector3 halfExtents = data.FootprintSize * 0.5f;
            Vector3 boxCenter = position + Vector3.up * (halfExtents.y + 0.08f);
            int hitCount = Physics.OverlapBoxNonAlloc(
                boxCenter,
                halfExtents,
                _overlapBuffer,
                rotation,
                _blockingLayerMask,
                QueryTriggerInteraction.Ignore);

            return hitCount == 0;
        }

        private void UpdateTowerInspection(Keyboard keyboard, Mouse mouse)
        {
            // Auto-close inspection if tower died/sold or player walked farther than 1m from tower surface.
            if (InspectedTower != null)
            {
                if (!InspectedTower.IsAlive || !IsPlayerWithinInteractRange(InspectedTower, extraBuffer: 0.5f))
                {
                    ClearInspectedTower();
                }
            }

            // Right-click on a tower while standing within 1m of its edge to inspect (Repair / Sell).
            if (mouse.rightButton.wasPressedThisFrame && !IsPointerOverUI())
            {
                if (TryRaycastTower(mouse.position.ReadValue(), out TowerBase clickedTower)
                    && IsPlayerWithinInteractRange(clickedTower, extraBuffer: 0f))
                {
                    SetInspectedTower(clickedTower);
                }
                else
                {
                    ClearInspectedTower();
                }
            }

            if (InspectedTower == null)
            {
                return;
            }

            // [E] Repair inspected tower
            if (keyboard.eKey.wasPressedThisFrame && InspectedTower.NeedsRepair)
            {
                int cost = InspectedTower.CurrentRepairCost;
                if (_resourceWallet == null || _resourceWallet.TrySpend(cost))
                {
                    InspectedTower.RepairFull();
                    OnInspectedTowerChanged?.Invoke(InspectedTower);
                }
            }
            // [V] or [Delete] Sell inspected tower (refunds 70% Scrap)
            else if (keyboard.vKey.wasPressedThisFrame || keyboard.deleteKey.wasPressedThisFrame)
            {
                TowerBase toSell = InspectedTower;
                int refund = toSell.SellRefundAmount;
                ClearInspectedTower();
                toSell.Sell();
                _resourceWallet?.AddScrap(refund);
            }
        }

        private bool IsPlayerWithinInteractRange(TowerBase tower, float extraBuffer)
        {
            if (tower == null || _playerTransform == null)
            {
                return false;
            }

            Vector3 closestEdge = tower.GetClosestPoint(_playerTransform.position);
            float dx = _playerTransform.position.x - closestEdge.x;
            float dz = _playerTransform.position.z - closestEdge.z;
            float maxDist = _interactSurfaceDistance + _playerRadiusAllowance + extraBuffer;
            return dx * dx + dz * dz <= maxDist * maxDist;
        }

        private bool TryRaycastTower(Vector2 screenPos, out TowerBase tower)
        {
            tower = null;
            if (_mainCamera == null)
            {
                return false;
            }

            Ray ray = _mainCamera.ScreenPointToRay(screenPos);
            if (Physics.Raycast(ray, out RaycastHit hit, 120f, _towerLayerMask, QueryTriggerInteraction.Ignore))
            {
                tower = hit.collider.GetComponentInParent<TowerBase>();
                return tower != null && tower.IsAlive;
            }

            return false;
        }

        private bool TryGetCursorGroundPoint(Vector2 screenPos, out Vector3 worldPoint)
        {
            worldPoint = Vector3.zero;
            if (_mainCamera == null)
            {
                return false;
            }

            Ray ray = _mainCamera.ScreenPointToRay(screenPos);
            if (_groundLayerMask.value != 0 && Physics.Raycast(ray, out RaycastHit hit, 150f, _groundLayerMask, QueryTriggerInteraction.Ignore))
            {
                worldPoint = hit.point;
                return true;
            }

            Plane fallbackPlane = new Plane(Vector3.up, Vector3.zero);
            if (fallbackPlane.Raycast(ray, out float enter))
            {
                worldPoint = ray.GetPoint(enter);
                return true;
            }

            return false;
        }

        private void RebuildGhostForSelectedTower()
        {
            DestroyGhost();

            TowerDataSO data = SelectedTower;
            if (data == null || data.Prefab == null)
            {
                return;
            }

            _ghostInstance = Instantiate(data.Prefab.gameObject);
            _ghostInstance.name = $"Ghost_{data.TowerName}";

            // Disable runtime scripts (avoids RequireComponent Destroy errors) and strip colliders/lights/obstacles.
            MonoBehaviour[] behaviours = _ghostInstance.GetComponentsInChildren<MonoBehaviour>(true);
            for (int i = behaviours.Length - 1; i >= 0; i--)
            {
                if (behaviours[i] != null)
                {
                    behaviours[i].enabled = false;
                }
            }

            foreach (Collider col in _ghostInstance.GetComponentsInChildren<Collider>(true))
            {
                Destroy(col);
            }

            foreach (NavMeshObstacle obs in _ghostInstance.GetComponentsInChildren<NavMeshObstacle>(true))
            {
                Destroy(obs);
            }

            foreach (Light l in _ghostInstance.GetComponentsInChildren<Light>(true))
            {
                Destroy(l);
            }

            _ghostRenderers = _ghostInstance.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < _ghostRenderers.Length; i++)
            {
                _ghostRenderers[i].shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                _ghostRenderers[i].receiveShadows = false;
            }
        }

        private void DestroyGhost()
        {
            if (_ghostInstance != null)
            {
                Destroy(_ghostInstance);
                _ghostInstance = null;
                _ghostRenderers = null;
            }
        }

        private void ApplyGhostValidityVisual(bool isValid)
        {
            if (_ghostRenderers == null)
            {
                return;
            }

            Material mat = isValid ? _validGhostMaterial : _invalidGhostMaterial;
            if (mat == null)
            {
                return;
            }

            for (int i = 0; i < _ghostRenderers.Length; i++)
            {
                if (_ghostRenderers[i] != null)
                {
                    _ghostRenderers[i].sharedMaterial = mat;
                }
            }
        }

        private void CreateRangeRing()
        {
            GameObject ringGo = new GameObject("PlacementRangeRing");
            ringGo.transform.SetParent(transform, false);
            _rangeRing = ringGo.AddComponent<LineRenderer>();
            _rangeRing.useWorldSpace = true;
            _rangeRing.loop = true;
            _rangeRing.positionCount = 48;
            _rangeRing.startWidth = 0.12f;
            _rangeRing.endWidth = 0.12f;
            _rangeRing.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _rangeRing.receiveShadows = false;

            Shader ringShader = Shader.Find("Sprites/Default") ?? Shader.Find("Universal Render Pipeline/Unlit");
            if (ringShader != null)
            {
                _rangeRing.sharedMaterial = new Material(ringShader);
            }

            _rangeRing.enabled = false;
        }

        private void UpdateRangeRing(Vector3 center, float radius, bool isValid)
        {
            if (_rangeRing == null)
            {
                return;
            }

            if (radius <= 0.1f)
            {
                _rangeRing.enabled = false;
                return;
            }

            _rangeRing.enabled = true;
            Color color = isValid ? _validRangeRingColor : _invalidRangeRingColor;
            _rangeRing.startColor = color;
            _rangeRing.endColor = color;

            int count = _rangeRing.positionCount;
            float step = (Mathf.PI * 2f) / count;
            for (int i = 0; i < count; i++)
            {
                float angle = i * step;
                _rangeRing.SetPosition(i, new Vector3(
                    center.x + Mathf.Cos(angle) * radius,
                    center.y + 0.08f,
                    center.z + Mathf.Sin(angle) * radius));
            }
        }

        private void SetRangeRingVisible(bool visible)
        {
            if (_rangeRing != null)
            {
                _rangeRing.enabled = visible;
            }
        }

        private void SetInspectedTower(TowerBase tower)
        {
            if (InspectedTower == tower)
            {
                return;
            }

            InspectedTower = tower;
            OnInspectedTowerChanged?.Invoke(InspectedTower);
        }

        private void ClearInspectedTower()
        {
            if (InspectedTower == null)
            {
                return;
            }

            InspectedTower = null;
            OnInspectedTowerChanged?.Invoke(null);
        }

        private static bool IsPointerOverUI()
        {
            return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        }

        private static void SetLayerRecursively(GameObject go, int layer)
        {
            go.layer = layer;
            Transform t = go.transform;
            for (int i = 0; i < t.childCount; i++)
            {
                SetLayerRecursively(t.GetChild(i).gameObject, layer);
            }
        }

        private void ConfigureDefaultLayerMasks()
        {
            int groundLayer = LayerMask.NameToLayer("Ground");
            if (_groundLayerMask.value == 0 && groundLayer >= 0)
            {
                _groundLayerMask = 1 << groundLayer;
            }

            int towerLayer = LayerMask.NameToLayer("Tower");
            if (_towerLayerMask.value == 0 && towerLayer >= 0)
            {
                _towerLayerMask = 1 << towerLayer;
            }

            if (_blockingLayerMask.value == 0)
            {
                int mask = 0;
                int obs = LayerMask.NameToLayer("Obstacle");
                int enemy = LayerMask.NameToLayer("Enemy");
                if (obs >= 0) mask |= 1 << obs;
                if (towerLayer >= 0) mask |= 1 << towerLayer;
                if (enemy >= 0) mask |= 1 << enemy;
                _blockingLayerMask = mask;
            }
        }

        private void ResolveDependencies()
        {
            if (_mainCamera == null)
            {
                _mainCamera = Camera.main;
            }

            if (_weaponController == null)
            {
                _weaponController = FindAnyObjectByType<WeaponController>();
            }

            if (_playerTransform == null && _weaponController != null)
            {
                _playerTransform = _weaponController.transform;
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
