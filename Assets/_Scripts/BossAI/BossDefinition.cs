using System;
using System.Collections.Generic;
using UnityEngine;

namespace Turtinia.BossAI
{
    [CreateAssetMenu(menuName = "Combat/Boss Definition", fileName = "NewBoss")]
    public class BossDefinition : ScriptableObject
    {
        public const float CLOSE_RANGE_MAX = 20f;
        public const float LONG_RANGE_MIN = 30f;

        [SerializeField] private string _displayName = "Boss";

        [Header("Health bars")]
        [SerializeField] private BossHealthBarDefinition[] _healthBars;

        [Header("Attack timing")]
        [SerializeField, Min(0f)] private float _telegraphSeconds = 1f;
        [SerializeField, Min(0.1f)] private float _firingSeconds = 5f;
        [SerializeField, Min(0f)] private float _cooldownSeconds = 3f;
        [SerializeField, Min(0f)] private float _rangeChangeExtraDelaySeconds = 1f;

        [Header("Phase change")]
        [SerializeField, Min(0f)] private float _phaseChangeInvulSeconds = 2f;

        [Header("Threshold")]
        [SerializeField, Min(0f)] private float _thresholdChangeSeconds = 1f;

        [Header("Encounter start")]
        [Tooltip("Seconds between BeginEncounter and the first warning. Temporary grace period until Dialogue System is added.")]
        [SerializeField, Min(0f)] private float _introSeconds = 1f;

        [Header("Movement")]
        [SerializeField, Min(0.1f)] private float _repositionSpeed = 14f;
        [SerializeField, Min(0.1f)] private float _maxRepositionSeconds = 2.5f;
        [SerializeField, Min(0.1f)] private float _returnSpeed = 20f;
        [SerializeField, Min(0f)] private float _closeDistance = 12f;
        [SerializeField, Min(0f)] private float _midDistance = 25f;
        [SerializeField, Min(0f)] private float _longDistance = 35f;

        public string DisplayName => _displayName;
        public IReadOnlyList<BossHealthBarDefinition> HealthBars => _healthBars ?? Array.Empty<BossHealthBarDefinition>();
        public int HealthBarCount => HealthBars.Count;
        public float TelegraphSeconds => _telegraphSeconds;
        public float FiringSeconds => _firingSeconds;
        public float CooldownSeconds => _cooldownSeconds;
        public float RangeChangeExtraDelaySeconds => _rangeChangeExtraDelaySeconds;
        public float PhaseChangeInvulSeconds => _phaseChangeInvulSeconds;
        public float ThresholdChangeSeconds => _thresholdChangeSeconds;
        public float IntroSeconds => _introSeconds;
        public float RepositionSpeed => _repositionSpeed;
        public float MaxRepositionSeconds => Mathf.Max(_maxRepositionSeconds, _rangeChangeExtraDelaySeconds);
        public float ReturnSpeed => _returnSpeed;

        public float GetPreferredDistance(BossRangeTier tier)
        {
            return tier switch
            {
                BossRangeTier.Close => _closeDistance,
                BossRangeTier.Long => _longDistance,
                _ => _midDistance
            };
        }

        public static bool IsWithinRange(BossRangeTier tier, float distanceMetres)
        {
            return tier switch
            {
                BossRangeTier.Close => distanceMetres < CLOSE_RANGE_MAX,
                BossRangeTier.Long => distanceMetres >= LONG_RANGE_MIN,
                _ => distanceMetres >= CLOSE_RANGE_MAX && distanceMetres < LONG_RANGE_MIN
            };
        }

        private void OnValidate()
        {
            for (int barIndex = 0; barIndex < HealthBarCount; barIndex++)
            {
                BossHealthBarDefinition bar = _healthBars[barIndex];
                if (bar == null) continue;

                if (bar.CountDistinctPatterns() > 3)
                {
                    Debug.LogWarning($"{name}: health bar {barIndex + 1} uses {bar.CountDistinctPatterns()} different " +
                                     "patterns. There should only be at most three per phase.", this);
                }
                if (bar.Attacks.Count == 0)
                {
                    Debug.LogWarning($"{name}: health bar {barIndex + 1} has no attacks.", this);
                }
                foreach (BossAttack attack in bar.Attacks)
                {
                    WarnAboutDuplicateEmitters(barIndex, attack);
                }
                foreach (BossSubPhase subPhase in bar.SubPhases)
                {
                    if (subPhase == null) continue;
                    foreach (BossAttack attack in subPhase.Attacks)
                    {
                        WarnAboutDuplicateEmitters(barIndex, attack);
                    }
                }
            }
        }

        // Two emissions on one emitter would overwrite each other, because an emitter plays one pattern at a time.
        private void WarnAboutDuplicateEmitters(int barIndex, BossAttack attack)
        {
            if (attack == null) return;

            var seenEmitterIds = new HashSet<string>();
            foreach (BossEmission emission in attack.Emissions)
            {
                if (emission == null) continue;
                string emitterId = emission.EmitterId ?? string.Empty;
                if (!seenEmitterIds.Add(emitterId))
                {
                    Debug.LogWarning($"{name}: attack '{attack.Name}' in health bar {barIndex + 1} fires two patterns " +
                                     $"from the same emitter ('{emitterId}'). Only the last one will play.", this);
                }
            }
        }
    }
}
