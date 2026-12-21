namespace AfterDarkProtocol.Core
{
    /// <summary>
    /// Common contract for any entity that can receive damage (enemies, destructible props, player, dummies).
    /// </summary>
    public interface IDamageable
    {
        bool IsAlive { get; }
        void TakeDamage(in DamageInfo damageInfo);
    }
}
