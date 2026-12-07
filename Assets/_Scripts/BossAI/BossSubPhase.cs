using System;
using System.Collections.Generic;
using UnityEngine;

namespace Turtinia.BossAI
{
    [Serializable]
    public class BossSubPhase
    {
        [Tooltip("Health threshold.")]
        [SerializeField, Range(0.01f, 0.99f)] private float _healthFraction = 0.3f;
        [Tooltip("Attacks used during this threshold, repeated in order. Replaces the bar's attacks. Leave empty to keep the phase's attacks.")]
        [SerializeField] private BossAttack[] _attacks;

        public float HealthFraction => _healthFraction;
        public IReadOnlyList<BossAttack> Attacks => _attacks ?? Array.Empty<BossAttack>();
    }
}