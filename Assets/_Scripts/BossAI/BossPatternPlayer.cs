using System.Collections.Generic;
using Turtinia.Combat;
using Turtinia.Combat.Bullets;
using UnityEngine;

namespace Turtinia.BossAI
{
    public class BossPatternPlayer
    {
        private readonly MonoBehaviour _owner;
        private readonly PatternRunner _bodyRunner;
        private readonly Dictionary<string, BossEmitter> _emittersById = new();
        private readonly HashSet<string> _warnedEmitterIds = new();
        private readonly List<(PatternRunner Runner, PatternDefinition Pattern)> _activeEmissions = new();

        public BossPatternPlayer(MonoBehaviour owner, PatternRunner bodyRunner)
        {
            _owner = owner;
            _bodyRunner = bodyRunner;
            RegisterEmitters();
        }

        public void BeginTelegraph(BossAttack attack, float telegraphSeconds)
        {
            _activeEmissions.Clear();

            foreach (BossEmission emission in attack.Emissions)
            {
                if (emission == null || emission.Pattern == null) continue;

                PatternRunner runner = FindRunner(emission.EmitterId);
                if (runner == null) continue;

                _activeEmissions.Add((runner, emission.Pattern));
                if (telegraphSeconds > 0f)
                {
                    runner.BeginTelegraph(emission.Pattern, telegraphSeconds);
                }
            }
        }

        public void StartFiring()
        {
            foreach (var emission in _activeEmissions)
            {
                if (emission.Runner != null)
                {
                    emission.Runner.PlayPattern(emission.Pattern);
                }
            }
        }

        public void StopAll()
        {
            foreach (var emission in _activeEmissions)
            {
                if (emission.Runner != null)
                {
                    emission.Runner.StopPattern();
                }
            }
            _activeEmissions.Clear();
        }

        private void RegisterEmitters()
        {
            foreach (BossEmitter emitter in _owner.GetComponentsInChildren<BossEmitter>(true))
            {
                if (string.IsNullOrEmpty(emitter.Id))
                {
                    Debug.LogWarning("BossController: a BossEmitter has no ID, so no attack can use it.", emitter);
                    continue;
                }
                if (!_emittersById.TryAdd(emitter.Id, emitter))
                {
                    Debug.LogWarning($"BossController: two BossEmitters share the ID '{emitter.Id}'.", emitter);
                }
            }
        }

        private PatternRunner FindRunner(string emitterId)
        {
            if (string.IsNullOrEmpty(emitterId))
            {
                if (_bodyRunner == null)
                {
                    WarnOnce("", "an attack fires from the boss itself, but the boss has no PatternRunner");
                }
                return _bodyRunner;
            }

            if (_emittersById.TryGetValue(emitterId, out BossEmitter emitter))
            {
                return emitter.Runner;
            }

            WarnOnce(emitterId, $"no BossEmitter has the ID '{emitterId}'");
            return null;
        }

        private void WarnOnce(string emitterId, string message)
        {
            if (_warnedEmitterIds.Add(emitterId))
            {
                Debug.LogWarning($"BossController: {message}.", _owner);
            }
        }
    }
}
