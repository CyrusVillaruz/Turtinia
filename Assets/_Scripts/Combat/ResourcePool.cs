using System;
using System.Collections.Generic;
using Turtinia.Events;
using Turtinia.Interfaces;
using UnityEngine;

namespace Turtinia.Combat
{
    public class ResourcePool : MonoBehaviour, IResource
    {
        [SerializeField] private ResourceType _type;
        [SerializeField] private float _baseMax = 10f;
        [SerializeField] private float _regenPerSecond;
        [SerializeField] private float _regenDelay = 1f;
        [Tooltip("Regeneration only runs out of combat (GDD: mana). Needs a CombatState on this object. " +
                 "A relic can allow regeneration in combat (Vampire Ring).")]
        [SerializeField] private bool _regenOnlyOutOfCombat;
        [Tooltip("Leave empty for enemies unless they should share the same resource.")]
        [SerializeField] private ResourceChangeEventChannel _onResourceChangedEventChannel;

        // Local version, used for individual enemies.
        public event Action<Resource> OnValueChanged;
        
        private float _current;
        private float _maxBonus;
        private float _regenResumesAt;
        private Stat _maxStat;
        private Stat _regenStat;
        private CombatState _combatState;
        private readonly HashSet<object> _combatRegenSources = new();

        public ResourceType Type => _type;
        public float Current => _current;
        public float Max => MaxStat.Value + _maxBonus;

        // Created on first use so relic modifiers can be added no matter which Awake runs first.
        private Stat MaxStat => _maxStat ??= new Stat(_baseMax);
        private Stat RegenStat => _regenStat ??= new Stat(_regenPerSecond);

        private bool IsRegenBlockedByCombat =>
            _regenOnlyOutOfCombat && _combatState != null && _combatState.IsInCombat && _combatRegenSources.Count == 0;

        protected virtual void Awake()
        {
            if (_regenOnlyOutOfCombat && !TryGetComponent(out _combatState))
            {
                Debug.LogWarning($"{name}: Regen Only Out Of Combat is ticked but there is no CombatState on this object, so regeneration is not limited.", this);
            }
            _current = Max;
        }

        protected virtual void Start() => RaiseEvent();

        private void Update()
        {
            float regenRate = RegenStat.Value;
            if (regenRate <= 0f || _current >= Max || Time.time < _regenResumesAt) return;
            if (IsRegenBlockedByCombat) return;
            UpdateResource(regenRate * Time.deltaTime);
        }

        public bool CanAfford(float amount) => _current >= amount;

        public bool TryConsume(float amount)
        {
            if (!CanAfford(amount)) return false;
            UpdateResource(-amount);
            _regenResumesAt = Time.time + _regenDelay;
            return true;
        }

        public void Restore(float amount) => UpdateResource(amount);

        // Flat bonus, not used by relics any more: relics use AddModifier, which takes percents.
        public void SetMaxBonus(float bonus)
        {
            _maxBonus = bonus;
            UpdateResource(0f);
        }

        public void AddModifier(ResourceStatType stat, object source, float percent)
        {
            float previousMax = Max;
            Stat changedStat = stat == ResourceStatType.MaxAmount ? MaxStat : RegenStat;
            changedStat.AddModifier(source, percent);
            ApplyMaxChange(previousMax);
        }

        public void AllowRegenInCombat(object source) => _combatRegenSources.Add(source);

        public void RemoveModifiers(object source)
        {
            float previousMax = Max;
            MaxStat.RemoveModifiersFrom(source);
            RegenStat.RemoveModifiersFrom(source);
            _combatRegenSources.Remove(source);
            ApplyMaxChange(previousMax);
        }

        protected void UpdateResource(float delta)
        {
            _current = Mathf.Clamp(_current + delta, 0f, Max);
            RaiseEvent();
        }

        // A higher maximum also fills the new space (placeholder decision, to tune); a lower one just clamps.
        private void ApplyMaxChange(float previousMax) => UpdateResource(Mathf.Max(0f, Max - previousMax));

        private void RaiseEvent()
        {
            Resource resource = new Resource { Current = _current, Max = Max };
            
            if (_onResourceChangedEventChannel)
            {
                _onResourceChangedEventChannel.Invoke(resource);
            }
            OnValueChanged?.Invoke(resource);
        }
    }
}
