using UnityEngine;

namespace AfterDarkProtocol.Combat.StatusEffects
{
    /// <summary>
    /// Runtime state for a single active status effect on a target.
    /// </summary>
    public abstract class StatusEffectInstance
    {
        private float _tickAccumulator;

        public StatusEffectDataSO Data { get; }
        public GameObject Target { get; }
        public GameObject Source { get; private set; }
        public float RemainingDuration { get; private set; }
        public int Stacks { get; private set; } = 1;
        public bool IsExpired => RemainingDuration <= 0f;

        protected StatusEffectInstance(StatusEffectDataSO data, GameObject target, GameObject source)
        {
            Data = data;
            Target = target;
            Source = source;
            RemainingDuration = data.Duration;
        }

        public virtual void OnApply() { }

        public virtual void OnRefresh() { }

        public virtual void OnTick() { }

        public virtual void OnExpire() { }

        public void Reapply(GameObject newSource)
        {
            switch (Data.StackPolicy)
            {
                case StatusEffectStackPolicy.Ignore:
                    return;

                case StatusEffectStackPolicy.Refresh:
                    Source = newSource != null ? newSource : Source;
                    RemainingDuration = Data.Duration;
                    OnRefresh();
                    break;

                case StatusEffectStackPolicy.Stack:
                    Source = newSource != null ? newSource : Source;
                    Stacks = Mathf.Min(Data.MaxStacks, Stacks + 1);
                    RemainingDuration = Data.Duration;
                    OnRefresh();
                    break;
            }
        }

        public void Update(float deltaTime)
        {
            if (IsExpired)
            {
                return;
            }

            RemainingDuration -= deltaTime;

            if (Data.TickInterval > 0f)
            {
                _tickAccumulator += deltaTime;
                while (_tickAccumulator >= Data.TickInterval && !IsExpired)
                {
                    _tickAccumulator -= Data.TickInterval;
                    OnTick();
                }
            }
        }
    }
}
