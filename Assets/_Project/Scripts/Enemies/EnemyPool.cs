using System.Collections.Generic;
using AfterDarkProtocol.Combat.Projectiles;
using AfterDarkProtocol.Player;
using UnityEngine;
using UnityEngine.Pool;

namespace AfterDarkProtocol.Enemies
{
    /// <summary>
    /// Manages separate <see cref="ObjectPool{T}"/> instances per enemy prefab so horde waves
    /// (30-50 concurrent enemies) can spawn and recycle without runtime Instantiate/Destroy spikes.
    /// </summary>
    public class EnemyPool : MonoBehaviour
    {
        [Header("Pool Defaults")]
        [SerializeField, Min(4)] private int _defaultCapacity = 16;
        [SerializeField, Min(16)] private int _maxPoolSize = 96;

        private readonly Dictionary<EnemyController, ObjectPool<EnemyController>> _pools =
            new Dictionary<EnemyController, ObjectPool<EnemyController>>();

        public void Prewarm(EnemyController prefab, int count)
        {
            if (prefab == null || count <= 0)
            {
                return;
            }

            ObjectPool<EnemyController> pool = GetOrCreatePool(prefab);
            List<EnemyController> warmed = new List<EnemyController>(count);

            for (int i = 0; i < count; i++)
            {
                warmed.Add(pool.Get());
            }

            for (int i = 0; i < warmed.Count; i++)
            {
                pool.Release(warmed[i]);
            }
        }

        public EnemyController Spawn(
            EnemyController prefab,
            Vector3 position,
            Quaternion rotation,
            Transform target,
            ProjectilePool projectilePool,
            TopDownCameraController cameraController,
            EnemyAggroMode? overrideAggroMode = null)
        {
            if (prefab == null)
            {
                Debug.LogWarning($"[{nameof(EnemyPool)}] Cannot spawn enemy: prefab is null.", this);
                return null;
            }

            ObjectPool<EnemyController> pool = GetOrCreatePool(prefab);
            EnemyController instance = pool.Get();
            instance.InitializeFromPool(
                position,
                rotation,
                target,
                projectilePool,
                cameraController,
                released => pool.Release(released),
                overrideAggroMode);

            return instance;
        }

        private ObjectPool<EnemyController> GetOrCreatePool(EnemyController prefab)
        {
            if (_pools.TryGetValue(prefab, out ObjectPool<EnemyController> existingPool))
            {
                return existingPool;
            }

            ObjectPool<EnemyController> newPool = new ObjectPool<EnemyController>(
                createFunc: () =>
                {
                    EnemyController created = Instantiate(prefab, transform);
                    created.gameObject.SetActive(false);
                    return created;
                },
                actionOnGet: enemy => enemy.gameObject.SetActive(true),
                actionOnRelease: enemy => enemy.gameObject.SetActive(false),
                actionOnDestroy: enemy =>
                {
                    if (enemy != null)
                    {
                        Destroy(enemy.gameObject);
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
            foreach (ObjectPool<EnemyController> pool in _pools.Values)
            {
                pool.Clear();
            }

            _pools.Clear();
        }
    }
}
