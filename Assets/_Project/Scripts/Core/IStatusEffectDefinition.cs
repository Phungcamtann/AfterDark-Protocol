namespace AfterDarkProtocol.Core
{
    /// <summary>
    /// Core-layer contract for status effect definitions carried inside <see cref="DamageInfo"/>.
    /// Keeps <c>AfterDarkProtocol.Core</c> decoupled from concrete combat status effect implementations.
    /// </summary>
    public interface IStatusEffectDefinition
    {
        string EffectId { get; }
    }
}
