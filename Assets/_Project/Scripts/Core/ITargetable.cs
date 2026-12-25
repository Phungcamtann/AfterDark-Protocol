using UnityEngine;

namespace AfterDarkProtocol.Core
{
    /// <summary>
    /// Implemented by large structures (such as BaseCore and Towers) so enemies and bosses
    /// can compute accurate attack distance and line-of-sight against the closest surface point
    /// rather than the structure's center pivot.
    /// </summary>
    public interface ITargetable
    {
        Transform Transform { get; }
        bool IsTargetAlive { get; }
        Vector3 GetClosestPoint(Vector3 fromPosition);
    }
}
