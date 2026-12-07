using System;
using Turtinia.Combat;
using UnityEngine;

namespace Turtinia.BossAI
{
    // One pattern fired from one emitter.
    [Serializable]
    public class BossEmission
    {
        [Tooltip("ID of the BossEmitter that fires the pattern. Leave empty to fire from the boss itself.")]
        [SerializeField] private string _emitterId;
        [SerializeField] private PatternDefinition _pattern;

        public string EmitterId => _emitterId;
        public PatternDefinition Pattern => _pattern;
    }
}