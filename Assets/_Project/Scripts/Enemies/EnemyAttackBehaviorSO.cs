using AfterDarkProtocol.Core;
using UnityEngine;

namespace AfterDarkProtocol.Enemies
{
    /// <summary>
    /// Strategy ScriptableObject defining how an enemy attacks (melee strike, ranged projectile,
    /// kamikaze explosion, etc.). Subclass to add new enemy attacks without editing EnemyController.
    /// </summary>
    public abstract class EnemyAttackBehaviorSO : ScriptableObject
    {
        /// <summary>
        /// Executes the attack using the provided runtime context.
        /// Returns true if the attack fired successfully and should trigger cooldown.
        /// </summary>
        public abstract bool ExecuteAttack(in EnemyAttackContext context);

        /// <summary>
        /// Optional hook called when the enemy dies (e.g., triggering a tactical explosion when
        /// killed by the player before self-detonation).
        /// </summary>
        public virtual void OnEnemyKilled(in EnemyAttackContext context, in DamageInfo lethalDamage) { }
    }
}
