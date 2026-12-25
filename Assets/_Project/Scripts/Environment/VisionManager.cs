using AfterDarkProtocol.Player;
using AfterDarkProtocol.Towers;
using UnityEngine;

namespace AfterDarkProtocol.Environment
{
    /// <summary>
    /// Zero-GC mathematical Fog-of-War vision evaluator combining all active light sources:
    /// BaseCore safe radius, Player personal fill + directional flashlight cone (with obstacle LoS check),
    /// and all active player-built towers (LightTower beacon, Turret, Barricade).
    /// </summary>
    public class VisionManager : MonoBehaviour
    {
        [Header("Scene References")]
        [SerializeField] private DayNightLightingController _lightingController;
        [SerializeField] private BaseCore _baseCore;
        [SerializeField] private PlayerFlashlight _playerFlashlight;

        [Header("Vision Evaluation")]
        [SerializeField] private bool _checkFlashlightObstacleLoS = true;
        [SerializeField] private LayerMask _obstacleLayerMask;
        [SerializeField, Min(0.5f)] private float _baseCoreVisionOverride = 18f;

        public bool IsNightFogActive => _lightingController == null || _lightingController.IsNight;
        public BaseCore BaseCore => _baseCore;
        public PlayerFlashlight PlayerFlashlight => _playerFlashlight;
        public float BaseVisionRadius => _baseCore != null && _baseCore.IsAlive
            ? (_baseCoreVisionOverride > 0f ? _baseCoreVisionOverride : _baseCore.VisionRadius)
            : 0f;

        private void Awake()
        {
            ResolveDependencies();

            if (_obstacleLayerMask.value == 0)
            {
                int obs = LayerMask.NameToLayer("Obstacle");
                if (obs >= 0)
                {
                    _obstacleLayerMask = 1 << obs;
                }
            }
        }

        /// <summary>
        /// Returns true if <paramref name="worldPos"/> is currently visible on the tactical Minimap.
        /// During Daytime all points are visible; during Nighttime a point must lie inside at least one light source.
        /// </summary>
        public bool IsPointVisible(Vector3 worldPos)
        {
            if (!IsNightFogActive)
            {
                return true;
            }

            // 1. Base Core central safe light
            if (_baseCore != null && _baseCore.IsAlive)
            {
                float baseR = BaseVisionRadius;
                if (HorizontalSqrDistance(worldPos, _baseCore.transform.position) <= baseR * baseR)
                {
                    return true;
                }
            }

            // 2. Player personal fill + directional flashlight cone
            if (_playerFlashlight != null && _playerFlashlight.gameObject.activeInHierarchy)
            {
                float personalR = _playerFlashlight.PersonalFillRadius;
                if (personalR > 0.1f && HorizontalSqrDistance(worldPos, _playerFlashlight.transform.position) <= personalR * personalR)
                {
                    return true;
                }

                if (_playerFlashlight.IsOn)
                {
                    Vector3 origin = _playerFlashlight.Origin;
                    float range = _playerFlashlight.Range;
                    Vector3 toPoint = new Vector3(worldPos.x - origin.x, 0f, worldPos.z - origin.z);
                    float sqrDist = toPoint.sqrMagnitude;

                    if (sqrDist <= range * range && sqrDist > 0.0001f)
                    {
                        Vector3 forward = _playerFlashlight.Forward;
                        forward.y = 0f;
                        if (forward.sqrMagnitude > 0.0001f)
                        {
                            forward.Normalize();
                            float dist = Mathf.Sqrt(sqrDist);
                            Vector3 dir = toPoint / dist;
                            float cosHalfAngle = Mathf.Cos(_playerFlashlight.HalfAngle * Mathf.Deg2Rad);

                            if (Vector3.Dot(forward, dir) >= cosHalfAngle)
                            {
                                if (!_checkFlashlightObstacleLoS || !IsBlockedByWall(origin, worldPos))
                                {
                                    return true;
                                }
                            }
                        }
                    }
                }
            }

            // 3. Active player-built towers (Spotlight Beacon, Turret, Barricade)
            var towers = TowerBase.ActiveTowers;
            for (int i = 0; i < towers.Count; i++)
            {
                TowerBase tower = towers[i];
                if (tower == null || !tower.IsAlive || tower.Data == null)
                {
                    continue;
                }

                float towerR = tower.Data.VisionRadius;
                if (towerR > 0.1f && HorizontalSqrDistance(worldPos, tower.transform.position) <= towerR * towerR)
                {
                    return true;
                }
            }

            return false;
        }

        private bool IsBlockedByWall(Vector3 origin, Vector3 targetPos)
        {
            if (_obstacleLayerMask.value == 0)
            {
                return false;
            }

            Vector3 start = new Vector3(origin.x, 1.1f, origin.z);
            Vector3 end = new Vector3(targetPos.x, 1.1f, targetPos.z);
            return Physics.Linecast(start, end, _obstacleLayerMask, QueryTriggerInteraction.Ignore);
        }

        private static float HorizontalSqrDistance(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x;
            float dz = a.z - b.z;
            return dx * dx + dz * dz;
        }

        private void ResolveDependencies()
        {
            if (_lightingController == null)
            {
                _lightingController = FindAnyObjectByType<DayNightLightingController>();
            }

            if (_baseCore == null)
            {
                _baseCore = FindAnyObjectByType<BaseCore>();
            }

            if (_playerFlashlight == null)
            {
                _playerFlashlight = FindAnyObjectByType<PlayerFlashlight>();
            }
        }
    }
}
