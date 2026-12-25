using System;
using System.Collections.Generic;
using AfterDarkProtocol.Combat.Projectiles;
using AfterDarkProtocol.Player;
using UnityEngine;

namespace AfterDarkProtocol.Combat.Weapons
{
    /// <summary>
    /// Handles weapon loadout, firing (semi/full-auto), per-weapon magazine tracking,
    /// auto-reload, manual reload, and combat feedback events on the player.
    /// Intentionally allows firing while dashing.
    /// </summary>
    [RequireComponent(typeof(PlayerInputHandler))]
    [RequireComponent(typeof(PlayerAim))]
    public class WeaponController : MonoBehaviour
    {
        [Header("Loadout")]
        [SerializeField] private List<WeaponDataSO> _weapons = new List<WeaponDataSO>();

        [Header("References")]
        [SerializeField] private Transform _muzzlePoint;
        [SerializeField] private ProjectilePool _projectilePool;
        [SerializeField] private TopDownCameraController _cameraController;

        private PlayerInputHandler _inputHandler;
        private PlayerAim _playerAim;

        private int[] _ammoPerSlot;
        private int _currentWeaponIndex;
        private float _nextFireTime;
        private bool _isReloading;
        private float _reloadTimeRemaining;

        public WeaponDataSO CurrentWeapon =>
            _weapons != null && _currentWeaponIndex >= 0 && _currentWeaponIndex < _weapons.Count
                ? _weapons[_currentWeaponIndex]
                : null;

        public int CurrentWeaponIndex => _currentWeaponIndex;
        public int WeaponCount => _weapons != null ? _weapons.Count : 0;
        public int CurrentAmmo => _ammoPerSlot != null && _currentWeaponIndex < _ammoPerSlot.Length ? _ammoPerSlot[_currentWeaponIndex] : 0;
        public int MaxAmmo => CurrentWeapon != null ? CurrentWeapon.MagazineSize : 0;
        public bool IsReloading => _isReloading;
        public bool IsFiringSuppressed { get; set; }
        public bool IsWeaponSwitchSuppressed { get; set; }
        public float ReloadProgress =>
            _isReloading && CurrentWeapon != null && CurrentWeapon.ReloadTime > 0f
                ? 1f - (_reloadTimeRemaining / CurrentWeapon.ReloadTime)
                : 0f;

        public event Action<WeaponDataSO> OnWeaponFired;
        public event Action<int, int> OnAmmoChanged;
        public event Action<float> OnReloadStarted;
        public event Action OnReloadCompleted;
        public event Action<int, WeaponDataSO> OnWeaponSwitched;

        private void Awake()
        {
            _inputHandler = GetComponent<PlayerInputHandler>();
            _playerAim = GetComponent<PlayerAim>();

            if (_muzzlePoint == null)
            {
                _muzzlePoint = transform;
            }

            if (_projectilePool == null)
            {
                _projectilePool = FindAnyObjectByType<ProjectilePool>();
                if (_projectilePool == null)
                {
                    GameObject poolObject = new GameObject("ProjectilePool");
                    _projectilePool = poolObject.AddComponent<ProjectilePool>();
                }
            }

            if (_cameraController == null && Camera.main != null)
            {
                _cameraController = Camera.main.GetComponent<TopDownCameraController>();
            }

            InitializeLoadoutAmmo();
        }

        private void OnEnable()
        {
            _inputHandler.OnAttackPressed += HandleAttackPressed;
            _inputHandler.OnReloadPressed += HandleReloadPressed;
            _inputHandler.OnWeaponCycle += HandleWeaponCycle;
            _inputHandler.OnWeaponSlotSelected += SelectWeapon;
        }

        private void OnDisable()
        {
            _inputHandler.OnAttackPressed -= HandleAttackPressed;
            _inputHandler.OnReloadPressed -= HandleReloadPressed;
            _inputHandler.OnWeaponCycle -= HandleWeaponCycle;
            _inputHandler.OnWeaponSlotSelected -= SelectWeapon;
        }

        private void Start()
        {
            if (CurrentWeapon != null)
            {
                OnWeaponSwitched?.Invoke(_currentWeaponIndex, CurrentWeapon);
                OnAmmoChanged?.Invoke(CurrentAmmo, MaxAmmo);
            }
        }

        private void Update()
        {
            WeaponDataSO weapon = CurrentWeapon;
            if (weapon == null)
            {
                return;
            }

            if (_isReloading)
            {
                _reloadTimeRemaining -= Time.deltaTime;
                if (_reloadTimeRemaining <= 0f)
                {
                    CompleteReload();
                }

                return;
            }

            if (weapon.FireMode == FireMode.FullAuto && _inputHandler.IsAttackHeld)
            {
                TryFire();
            }
        }

        public void SelectWeapon(int slotIndex)
        {
            if (IsWeaponSwitchSuppressed)
            {
                return;
            }

            if (_weapons == null || slotIndex < 0 || slotIndex >= _weapons.Count || slotIndex == _currentWeaponIndex)
            {
                return;
            }

            CancelReload();
            _currentWeaponIndex = slotIndex;
            _nextFireTime = 0f;

            WeaponDataSO weapon = CurrentWeapon;
            OnWeaponSwitched?.Invoke(_currentWeaponIndex, weapon);
            OnAmmoChanged?.Invoke(CurrentAmmo, MaxAmmo);

            if (weapon != null && CurrentAmmo <= 0 && weapon.AutoReloadWhenEmpty)
            {
                StartReload();
            }
        }

        public bool TryFire()
        {
            if (IsFiringSuppressed)
            {
                return false;
            }

            WeaponDataSO weapon = CurrentWeapon;
            if (weapon == null || _isReloading || Time.time < _nextFireTime)
            {
                return false;
            }

            if (weapon.FirePattern == null || weapon.ProjectileData == null)
            {
                Debug.LogWarning($"[{nameof(WeaponController)}] Weapon '{weapon.WeaponName}' is missing FirePattern or ProjectileData.", this);
                return false;
            }

            if (CurrentAmmo <= 0)
            {
                if (weapon.AutoReloadWhenEmpty)
                {
                    StartReload();
                }

                return false;
            }

            _ammoPerSlot[_currentWeaponIndex]--;
            _nextFireTime = Time.time + (1f / weapon.FireRate);

            Vector3 aimDirection = _playerAim.AimDirection.sqrMagnitude > 0.0001f
                ? _playerAim.AimDirection
                : _muzzlePoint.forward;

            FireContext context = new FireContext(
                _muzzlePoint.position,
                aimDirection,
                weapon,
                gameObject,
                _projectilePool);

            weapon.FirePattern.ExecuteFire(context);

            if (_cameraController != null && weapon.CameraShakeIntensity > 0f)
            {
                _cameraController.AddShake(weapon.CameraShakeIntensity);
            }

            OnWeaponFired?.Invoke(weapon);
            OnAmmoChanged?.Invoke(CurrentAmmo, MaxAmmo);

            if (CurrentAmmo <= 0 && weapon.AutoReloadWhenEmpty)
            {
                StartReload();
            }

            return true;
        }

        public void StartReload()
        {
            WeaponDataSO weapon = CurrentWeapon;
            if (weapon == null || _isReloading || CurrentAmmo >= weapon.MagazineSize)
            {
                return;
            }

            _isReloading = true;
            _reloadTimeRemaining = weapon.ReloadTime;
            OnReloadStarted?.Invoke(weapon.ReloadTime);
        }

        private void CompleteReload()
        {
            WeaponDataSO weapon = CurrentWeapon;
            _isReloading = false;
            _reloadTimeRemaining = 0f;

            if (weapon != null)
            {
                _ammoPerSlot[_currentWeaponIndex] = weapon.MagazineSize;
                OnAmmoChanged?.Invoke(CurrentAmmo, MaxAmmo);
            }

            OnReloadCompleted?.Invoke();
        }

        private void CancelReload()
        {
            _isReloading = false;
            _reloadTimeRemaining = 0f;
        }

        private void InitializeLoadoutAmmo()
        {
            int count = _weapons != null ? _weapons.Count : 0;
            _ammoPerSlot = new int[count];

            for (int i = 0; i < count; i++)
            {
                _ammoPerSlot[i] = _weapons[i] != null ? _weapons[i].MagazineSize : 0;
            }

            _currentWeaponIndex = 0;
        }

        private void HandleAttackPressed()
        {
            WeaponDataSO weapon = CurrentWeapon;
            if (weapon == null)
            {
                return;
            }

            if (weapon.FireMode == FireMode.SemiAuto)
            {
                TryFire();
            }
        }

        private void HandleReloadPressed()
        {
            StartReload();
        }

        private void HandleWeaponCycle(int delta)
        {
            if (IsWeaponSwitchSuppressed || _weapons == null || _weapons.Count <= 1 || delta == 0)
            {
                return;
            }

            int nextIndex = (_currentWeaponIndex + delta) % _weapons.Count;
            if (nextIndex < 0)
            {
                nextIndex += _weapons.Count;
            }

            SelectWeapon(nextIndex);
        }
    }
}
