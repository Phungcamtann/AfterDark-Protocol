using System;
using System.Collections.Generic;
using AfterDarkProtocol.Core;
using UnityEngine;

namespace AfterDarkProtocol.Combat.StatusEffects
{
    /// <summary>
    /// Manages active status effects on an entity. Automatically listens to <see cref="HealthComponent"/>
    /// when present so any projectile/attack carrying status effects applies them seamlessly.
    /// </summary>
    public class StatusEffectHandler : MonoBehaviour
    {
        private readonly List<StatusEffectInstance> _activeEffects = new List<StatusEffectInstance>();
        private HealthComponent _healthComponent;

        public IReadOnlyList<StatusEffectInstance> ActiveEffects => _activeEffects;
        public bool HasActiveEffects => _activeEffects.Count > 0;

        public event Action<StatusEffectInstance> OnEffectApplied;
        public event Action<StatusEffectInstance> OnEffectRefreshed;
        public event Action<StatusEffectInstance> OnEffectRemoved;

        private void Awake()
        {
            _healthComponent = GetComponent<HealthComponent>();
        }

        private void OnEnable()
        {
            if (_healthComponent != null)
            {
                _healthComponent.OnDamaged += HandleDamaged;
                _healthComponent.OnDied += ClearAllEffects;
            }
        }

        private void OnDisable()
        {
            if (_healthComponent != null)
            {
                _healthComponent.OnDamaged -= HandleDamaged;
                _healthComponent.OnDied -= ClearAllEffects;
            }
        }

        private void Update()
        {
            if (_activeEffects.Count == 0)
            {
                return;
            }

            float dt = Time.deltaTime;
            for (int i = _activeEffects.Count - 1; i >= 0; i--)
            {
                StatusEffectInstance effect = _activeEffects[i];
                effect.Update(dt);

                if (effect.IsExpired)
                {
                    _activeEffects.RemoveAt(i);
                    effect.OnExpire();
                    OnEffectRemoved?.Invoke(effect);
                }
            }
        }

        public void ApplyEffect(StatusEffectDataSO effectData, GameObject source = null)
        {
            if (effectData == null)
            {
                return;
            }

            if (_healthComponent != null && !_healthComponent.IsAlive)
            {
                return;
            }

            for (int i = 0; i < _activeEffects.Count; i++)
            {
                if (_activeEffects[i].Data.EffectId == effectData.EffectId)
                {
                    _activeEffects[i].Reapply(source);
                    OnEffectRefreshed?.Invoke(_activeEffects[i]);
                    return;
                }
            }

            StatusEffectInstance instance = effectData.CreateInstance(gameObject, source);
            if (instance == null)
            {
                return;
            }

            _activeEffects.Add(instance);
            instance.OnApply();
            OnEffectApplied?.Invoke(instance);
        }

        public void ClearAllEffects()
        {
            for (int i = _activeEffects.Count - 1; i >= 0; i--)
            {
                StatusEffectInstance effect = _activeEffects[i];
                _activeEffects.RemoveAt(i);
                effect.OnExpire();
                OnEffectRemoved?.Invoke(effect);
            }
        }

        private void HandleDamaged(DamageInfo damageInfo)
        {
            if (damageInfo.StatusEffects == null || damageInfo.StatusEffects.Count == 0)
            {
                return;
            }

            for (int i = 0; i < damageInfo.StatusEffects.Count; i++)
            {
                if (damageInfo.StatusEffects[i] is StatusEffectDataSO effectData)
                {
                    ApplyEffect(effectData, damageInfo.Source);
                }
            }
        }
    }
}
