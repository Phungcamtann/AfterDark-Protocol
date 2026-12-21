namespace AfterDarkProtocol.Core
{
    /// <summary>
    /// Categorizes damage sources so resistances, vulnerabilities, VFX, and status effects
    /// can react appropriately without coupling to specific weapon classes.
    /// </summary>
    public enum DamageType
    {
        Physical = 0,
        Fire = 1,
        Poison = 2,
        Explosive = 3,
        Electric = 4
    }
}
