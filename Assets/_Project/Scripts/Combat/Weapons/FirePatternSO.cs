using UnityEngine;

namespace AfterDarkProtocol.Combat.Weapons
{
    /// <summary>
    /// Strategy ScriptableObject that defines how a weapon fires projectiles (single shot,
    /// shotgun fan, burst, spiral, etc.). Subclass to add new firing patterns without editing WeaponController.
    /// </summary>
    public abstract class FirePatternSO : ScriptableObject
    {
        public abstract void ExecuteFire(in FireContext context);

        protected static Vector3 RotateHorizontal(Vector3 direction, float angleDegrees)
        {
            Vector3 flatDir = new Vector3(direction.x, 0f, direction.z);
            if (flatDir.sqrMagnitude < 0.0001f)
            {
                flatDir = Vector3.forward;
            }

            return (Quaternion.AngleAxis(angleDegrees, Vector3.up) * flatDir.normalized).normalized;
        }
    }
}
