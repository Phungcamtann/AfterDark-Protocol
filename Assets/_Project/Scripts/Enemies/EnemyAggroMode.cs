namespace AfterDarkProtocol.Enemies
{
    /// <summary>
    /// Controls how an enemy acquires the player target.
    /// </summary>
    public enum EnemyAggroMode
    {
        /// <summary>Stays idle until the player enters DetectionRange or damages the enemy.</summary>
        DetectionRange = 0,

        /// <summary>Immediately chases the player from anywhere on spawn (horde/survival mode).</summary>
        AlwaysChase = 1
    }
}
