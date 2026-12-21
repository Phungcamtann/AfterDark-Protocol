namespace AfterDarkProtocol.Core
{
    /// <summary>
    /// Faction/team affiliation used to prevent friendly fire and allow projectiles/LoS checks
    /// to pass through allies cleanly.
    /// </summary>
    public enum CombatTeam
    {
        Neutral = 0,
        Player = 1,
        Enemy = 2
    }
}
