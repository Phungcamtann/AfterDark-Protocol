using AfterDarkProtocol.Combat.Projectiles;
using AfterDarkProtocol.Player;
using UnityEngine;

namespace AfterDarkProtocol.Enemies
{
    /// <summary>
    /// Runtime context passed into an <see cref="EnemyAttackBehaviorSO"/> when evaluating or executing an attack.
    /// Includes <see cref="TargetPoint"/> so attacks accurately measure against large structure surfaces (BaseCore/Towers).
    /// </summary>
    public readonly struct EnemyAttackContext
    {
        public GameObject EnemyObject { get; }
        public Transform EnemyTransform { get; }
        public Transform Target { get; }
        public Vector3 TargetPoint { get; }
        public Vector3 AttackOrigin { get; }
        public EnemyDataSO Data { get; }
        public ProjectilePool ProjectilePool { get; }
        public TopDownCameraController CameraController { get; }

        public EnemyAttackContext(
            GameObject enemyObject,
            Transform enemyTransform,
            Transform target,
            Vector3 attackOrigin,
            EnemyDataSO data,
            ProjectilePool projectilePool,
            TopDownCameraController cameraController,
            Vector3? targetPoint = null)
        {
            EnemyObject = enemyObject;
            EnemyTransform = enemyTransform;
            Target = target;
            TargetPoint = targetPoint ?? (target != null ? target.position : enemyTransform.position);
            AttackOrigin = attackOrigin;
            Data = data;
            ProjectilePool = projectilePool;
            CameraController = cameraController;
        }
    }
}
