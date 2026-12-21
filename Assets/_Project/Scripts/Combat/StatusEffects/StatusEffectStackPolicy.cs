namespace AfterDarkProtocol.Combat.StatusEffects
{
    /// <summary>
    /// Controls how re-applying an already active status effect behaves.
    /// </summary>
    public enum StatusEffectStackPolicy
    {
        Refresh = 0,
        Stack = 1,
        Ignore = 2
    }
}
