using System;
using Turtinia.Combat;
using UnityEngine;

namespace Turtinia.BossAI
{
    public class BossHealth : MonoBehaviour, IDamageable
    {
        private BossDefinition _definition;
        private int _barIndex;
        private float _currentHealth;

        public bool IsInvulnerable { get; private set; }

        // Current health and the size of the current bar.
        public event Action<float, float> OnHealthChanged;

        // Raised on start and whenever the next health bar fills.
        public event Action<int, int> OnBarChanged;

        // The current health bar reached zero.
        public event Action OnBarDepleted;

        public int BarIndex => _barIndex;
        public int BarCount => _definition != null ? _definition.HealthBarCount : 0;

        public int PhasesRemaining => Mathf.Max(0, BarCount - _barIndex);
        public bool HasNextBar => _barIndex + 1 < BarCount;
        public float CurrentHealth => _currentHealth;
        public float MaxHealth => CurrentBar != null ? CurrentBar.MaxHealth : 0f;
        public float HealthFraction => MaxHealth > 0f ? _currentHealth / MaxHealth : 0f;
        public bool IsDepleted => _currentHealth <= 0f;
        public bool IsDefeated => IsDepleted && !HasNextBar;

        public BossHealthBarDefinition CurrentBar
        {
            get
            {
                if (_definition == null || _barIndex < 0 || _barIndex >= _definition.HealthBarCount) return null;
                return _definition.HealthBars[_barIndex];
            }
        }

        public void Initialize(BossDefinition definition)
        {
            _definition = definition;
            _barIndex = 0;
            _currentHealth = MaxHealth;
            RaiseChanged();
        }

        public void SetInvulnerable(bool isInvulnerable)
        {
            IsInvulnerable = isInvulnerable;
        }

        public bool HasTakenDamage(float damage)
        {
            if (CurrentBar == null || damage <= 0f) return false;
            if (IsInvulnerable || IsDepleted) return false;

            _currentHealth = Mathf.Max(0f, _currentHealth - damage);
            OnHealthChanged?.Invoke(_currentHealth, MaxHealth);

            if (IsDepleted)
            {
                OnBarDepleted?.Invoke();
            }
            return true;
        }

        public void AdvanceToNextPhase()
        {
            if (!HasNextBar) return;

            _barIndex++;
            _currentHealth = MaxHealth;
            RaiseChanged();
        }

        private void RaiseChanged()
        {
            OnBarChanged?.Invoke(_barIndex, BarCount);
            OnHealthChanged?.Invoke(_currentHealth, MaxHealth);
        }
    }
}
