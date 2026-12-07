using System;
using System.Collections.Generic;
using Turtinia.Combat;
using UnityEngine;

namespace Turtinia.BossAI
{
    [Serializable]
    public class BossHealthBarDefinition
    {
        public const int NO_SUB_PHASE = -1;

        [SerializeField, Min(1f)] private float _maxHealth = 400f;
        [SerializeField] private BossAttack[] _attacks;
        [SerializeField] private BossSubPhase[] _subPhases;

        public float MaxHealth => _maxHealth;
        public IReadOnlyList<BossAttack> Attacks => _attacks ?? Array.Empty<BossAttack>();
        public IReadOnlyList<BossSubPhase> SubPhases => _subPhases ?? Array.Empty<BossSubPhase>();

        public IReadOnlyList<BossAttack> GetActiveAttacks(float healthFraction, out int subPhaseIndex)
        {
            subPhaseIndex = NO_SUB_PHASE;
            float lowestReachedFraction = float.MaxValue;

            IReadOnlyList<BossSubPhase> subPhases = SubPhases;
            for (int index = 0; index < subPhases.Count; index++)
            {
                BossSubPhase subPhase = subPhases[index];
                if (subPhase == null || subPhase.Attacks.Count == 0) continue;
                if (healthFraction > subPhase.HealthFraction) continue;
                if (subPhase.HealthFraction >= lowestReachedFraction) continue;

                lowestReachedFraction = subPhase.HealthFraction;
                subPhaseIndex = index;
            }

            return subPhaseIndex == NO_SUB_PHASE ? Attacks : subPhases[subPhaseIndex].Attacks;
        }

        // How many different patterns this bar uses, up to three per phase.
        public int CountDistinctPatterns()
        {
            var distinctPatterns = new HashSet<PatternDefinition>();
            CollectPatterns(Attacks, distinctPatterns);
            foreach (BossSubPhase subPhase in SubPhases)
            {
                if (subPhase != null) CollectPatterns(subPhase.Attacks, distinctPatterns);
            }
            return distinctPatterns.Count;
        }

        private static void CollectPatterns(IReadOnlyList<BossAttack> attacks, HashSet<PatternDefinition> patterns)
        {
            foreach (BossAttack attack in attacks)
            {
                if (attack == null) continue;
                foreach (BossEmission emission in attack.Emissions)
                {
                    if (emission != null && emission.Pattern != null) patterns.Add(emission.Pattern);
                }
            }
        }
    }
}