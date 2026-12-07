using System;
using System.Collections.Generic;
using UnityEngine;

namespace Turtinia.BossAI
{
    [Serializable]
    public class BossAttack
    {
        [SerializeField] private string _name = "Attack";
        [Tooltip("Range this attack is meant for. The boss moves into the range, with an extra delay, " +
                 "when the previous attack used a different tier.")]
        [SerializeField] private BossRangeTier _rangeTier = BossRangeTier.Mid;
        [SerializeField] private BossEmission[] _emissions;

        public string Name => _name;
        public BossRangeTier RangeTier => _rangeTier;
        public IReadOnlyList<BossEmission> Emissions => _emissions ?? Array.Empty<BossEmission>();

        public bool HasPattern
        {
            get
            {
                foreach (BossEmission emission in Emissions)
                {
                    if (emission != null && emission.Pattern != null) return true;
                }
                return false;
            }
        }
    }
}