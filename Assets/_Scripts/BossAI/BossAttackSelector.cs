using System.Collections.Generic;

namespace Turtinia.BossAI
{
    public class BossAttackSelector
    {
        private int _attackIndex;
        private BossRangeTier? _lastRangeTier;

        public int ActiveSubPhaseIndex { get; private set; } = BossHealthBarDefinition.NO_SUB_PHASE;

        public void Reset()
        {
            _attackIndex = 0;
            ActiveSubPhaseIndex = BossHealthBarDefinition.NO_SUB_PHASE;
            _lastRangeTier = null;
        }

        public bool HasReachedNewSubPhase(BossHealthBarDefinition bar, float healthFraction)
        {
            bar.GetActiveAttacks(healthFraction, out int subPhaseIndex);
            return subPhaseIndex != ActiveSubPhaseIndex;
        }
        
        public BossAttack PickNext(BossHealthBarDefinition bar, float healthFraction,
            out bool hasSubPhaseChanged, out bool hasRangeChanged)
        {
            IReadOnlyList<BossAttack> attacks = bar.GetActiveAttacks(healthFraction, out int subPhaseIndex);

            hasSubPhaseChanged = subPhaseIndex != ActiveSubPhaseIndex;
            if (hasSubPhaseChanged)
            {
                ActiveSubPhaseIndex = subPhaseIndex;
                _attackIndex = 0;
            }

            hasRangeChanged = false;
            for (int attemptCount = 0; attemptCount < attacks.Count; attemptCount++)
            {
                BossAttack candidate = attacks[_attackIndex % attacks.Count];
                _attackIndex++;
                if (candidate == null || !candidate.HasPattern) continue;

                hasRangeChanged = _lastRangeTier.HasValue && _lastRangeTier.Value != candidate.RangeTier;
                _lastRangeTier = candidate.RangeTier;
                return candidate;
            }
            return null;
        }
    }
}
