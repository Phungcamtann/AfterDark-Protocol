using UnityEngine;
using UnityEngine.AI;

namespace AfterDarkProtocol.Enemies.Waves
{
    /// <summary>
    /// Marks a world-space location where horde enemies or a raid boss can spawn.
    /// Samples the NavMesh to ensure spawned agents always land on walkable surfaces.
    /// </summary>
    public class EnemySpawnPoint : MonoBehaviour
    {
        [Header("Spawn Settings")]
        [SerializeField, Min(0f)] private float _spawnRadius = 1.5f;
        [SerializeField] private bool _isBossSpawnPoint;

        public float SpawnRadius => _spawnRadius;
        public bool IsBossSpawnPoint => _isBossSpawnPoint;

        public Vector3 GetNavMeshSpawnPosition()
        {
            Vector2 randomOffset = Random.insideUnitCircle * _spawnRadius;
            Vector3 candidate = transform.position + new Vector3(randomOffset.x, 0f, randomOffset.y);

            if (NavMesh.SamplePosition(candidate, out NavMeshHit hit, Mathf.Max(3f, _spawnRadius + 2f), NavMesh.AllAreas))
            {
                return hit.position;
            }

            if (NavMesh.SamplePosition(transform.position, out NavMeshHit fallbackHit, 5f, NavMesh.AllAreas))
            {
                return fallbackHit.position;
            }

            return transform.position;
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = _isBossSpawnPoint
                ? new Color(1f, 0.25f, 0.2f, 0.8f)
                : new Color(0.2f, 0.9f, 0.45f, 0.7f);

            Gizmos.DrawWireSphere(transform.position, Mathf.Max(0.4f, _spawnRadius));
            Gizmos.DrawCube(transform.position + Vector3.up * 0.5f, new Vector3(0.35f, 1f, 0.35f));
        }
    }
}
