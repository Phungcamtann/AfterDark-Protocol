namespace AfterDarkProtocol.Core
{
    /// <summary>
    /// Common contract for any entity that can receive damage (enemies, destructible props, player, dummies).
    /// </summary>
    public interface IDamageable
    {
        CombatTeam Team { get; }
        bool IsAlive { get; }
        void TakeDamage(in DamageInfo damageInfo);
    }
}
