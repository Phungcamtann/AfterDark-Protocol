namespace AfterDarkProtocol.Enemies.Boss
{
    public enum BossState
    {
        Idle = 0,
        Chase = 1,
        Telegraph = 2,
        ExecutingSkill = 3,
        Recover = 4,
        Dead = 5
    }

    public enum BossSkillType
    {
        None = 0,
        SlamAoE = 1,
        AcidBarrage = 2,
        SummonAdds = 3
    }
}
