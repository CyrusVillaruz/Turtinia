using System.Collections.Generic;
using UnityEngine;

namespace Turtinia.Combat
{
    // A number with a base value and percent modifiers (relics add them).
    // Value = BaseValue * (1 + sum of all percents), never below 0. Percents are fractions: 0.25 = +25%, -0.4 = -40%.
    // Each modifier remembers its source, so all modifiers of one relic can be removed together.
    public class Stat
    {
        private readonly struct Modifier
        {
            public readonly object Source;
            public readonly float Percent;

            public Modifier(object source, float percent)
            {
                Source = source;
                Percent = percent;
            }
        }

        private readonly List<Modifier> _modifiers = new();
        private float _baseValue;
        private float _value;

        public Stat(float baseValue)
        {
            _baseValue = baseValue;
            Recalculate();
        }

        public float BaseValue
        {
            get => _baseValue;
            set
            {
                _baseValue = value;
                Recalculate();
            }
        }

        public float Value => _value;

        public void AddModifier(object source, float percent)
        {
            _modifiers.Add(new Modifier(source, percent));
            Recalculate();
        }

        // Returns true if anything was removed.
        public bool RemoveModifiersFrom(object source)
        {
            int removedCount = _modifiers.RemoveAll(modifier => modifier.Source == source);
            if (removedCount == 0) return false;

            Recalculate();
            return true;
        }

        private void Recalculate()
        {
            float percentSum = 0f;
            foreach (Modifier modifier in _modifiers)
            {
                percentSum += modifier.Percent;
            }
            _value = Mathf.Max(0f, _baseValue * (1f + percentSum));
        }
    }
}
