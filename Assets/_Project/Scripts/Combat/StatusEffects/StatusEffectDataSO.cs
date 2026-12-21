using AfterDarkProtocol.Core;
using UnityEngine;

namespace AfterDarkProtocol.Combat.StatusEffects
{
    /// <summary>
    /// Base ScriptableObject for all status effects (Burn, Poison, Slow, Shock, etc.).
    /// Subclass this to add new debuffs without modifying <see cref="StatusEffectHandler"/>.
    /// </summary>
    public abstract class StatusEffectDataSO : ScriptableObject, IStatusEffectDefinition
    {
        [Header("Identity")]
        [SerializeField] private string _effectId = "effect_default";
        [SerializeField] private string _displayName = "Status Effect";

        [Header("Timing & Stacking")]
        [SerializeField, Min(0.1f)] private float _duration = 4f;
        [SerializeField, Min(0f)] private float _tickInterval = 0.5f;
        [SerializeField] private StatusEffectStackPolicy _stackPolicy = StatusEffectStackPolicy.Refresh;
        [SerializeField, Min(1)] private int _maxStacks = 5;

        [Header("Visual Feedback")]
        [SerializeField] private Color _tintColor = new Color(1f, 0.45f, 0.1f, 1f);

        public string EffectId => string.IsNullOrWhiteSpace(_effectId) ? name : _effectId;
        public string DisplayName => _displayName;
        public float Duration => _duration;
        public float TickInterval => _tickInterval;
        public StatusEffectStackPolicy StackPolicy => _stackPolicy;
        public int MaxStacks => _maxStacks;
        public Color TintColor => _tintColor;

        public abstract StatusEffectInstance CreateInstance(GameObject target, GameObject source);
    }
}
