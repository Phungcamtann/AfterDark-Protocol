using UnityEngine;

namespace AfterDarkProtocol.Towers
{
    /// <summary>
    /// Vision Beacon / Spotlight tower behavior: casts wide shadowless illumination into dark
    /// corridors and exposes its active vision circle for Phase D Minimap Fog-of-War queries.
    /// </summary>
    [RequireComponent(typeof(TowerBase))]
    public class LightTowerBehavior : MonoBehaviour
    {
        [Header("Light References")]
        [SerializeField] private Light _beaconLight;

        private TowerBase _towerBase;

        public Vector3 VisionOrigin => transform.position;
        public float VisionRadius => _towerBase != null && _towerBase.Data != null ? _towerBase.Data.VisionRadius : 16f;
        public bool IsProvidingVision => isActiveAndEnabled && _towerBase != null && _towerBase.IsAlive;

        private void Awake()
        {
            _towerBase = GetComponent<TowerBase>();
            if (_beaconLight == null)
            {
                _beaconLight = GetComponentInChildren<Light>(true);
            }
        }

        private void Start()
        {
            if (_beaconLight != null && _towerBase != null && _towerBase.Data != null)
            {
                _beaconLight.enabled = true;
                _beaconLight.color = _towerBase.Data.LightColor;
                _beaconLight.intensity = _towerBase.Data.LightIntensity;
                _beaconLight.range = _towerBase.Data.VisionRadius + 6f;
                _beaconLight.shadows = LightShadows.None;
            }
        }
    }
}
