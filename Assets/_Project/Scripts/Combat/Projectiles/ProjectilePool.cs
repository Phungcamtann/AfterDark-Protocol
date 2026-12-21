using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

namespace AfterDarkProtocol.Combat.Projectiles
{
    /// <summary>
    /// Manages separate <see cref="ObjectPool{T}"/> instances per projectile prefab so different
    /// weapons and special ammo types can spawn pooled projectiles without GC spikes.
    /// </summary>
    public class ProjectilePool : MonoBehaviour
    {
        [Header("Pool Defaults")]
        [SerializeField, Min(4)] private int _defaultCapacity = 32;
        [SerializeField, Min(16)] private int _maxPoolSize = 256;

        private readonly Dictionary<Projectile, ObjectPool<Projectile>> _pools =
            new Dictionary<Projectile, ObjectPool<Projectile>>();

        public Projectile Spawn(
            ProjectileDataSO data,
            Vector3 position,
            Vector3 direction,
            float weaponDamage,
            GameObject owner)
        {
            if (data == null || data.Prefab == null)
            {
                Debug.LogWarning($"[{nameof(ProjectilePool)}] Cannot spawn projectile: data or prefab is missing.", this);
                return null;
            }

            ObjectPool<Projectile> pool = GetOrCreatePool(data.Prefab);
            Projectile instance = pool.Get();
            instance.Initialize(data, position, direction, weaponDamage, owner, released => pool.Release(released));
            return instance;
        }

        private ObjectPool<Projectile> GetOrCreatePool(Projectile prefab)
        {
            if (_pools.TryGetValue(prefab, out ObjectPool<Projectile> existingPool))
            {
                return existingPool;
            }

            ObjectPool<Projectile> newPool = new ObjectPool<Projectile>(
                createFunc: () =>
                {
                    Projectile created = Instantiate(prefab, transform);
                    created.gameObject.SetActive(false);
                    return created;
                },
                actionOnGet: projectile => projectile.gameObject.SetActive(true),
                actionOnRelease: projectile => projectile.gameObject.SetActive(false),
                actionOnDestroy: projectile =>
                {
                    if (projectile != null)
                    {
                        Destroy(projectile.gameObject);
                    }
                },
                collectionCheck: false,
                defaultCapacity: _defaultCapacity,
                maxSize: _maxPoolSize);

            _pools.Add(prefab, newPool);
            return newPool;
        }

        private void OnDestroy()
        {
            foreach (ObjectPool<Projectile> pool in _pools.Values)
            {
                pool.Clear();
            }

            _pools.Clear();
        }
    }
}
