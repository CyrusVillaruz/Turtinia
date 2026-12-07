using System;
using System.Collections.Generic;
using Turtinia.Combat;
using Turtinia.Events;
using Turtinia.Interfaces;
using Turtinia.Spells;
using UnityEngine;

namespace Turtinia.Relics
{
    // Lives on the Player, which is in the always-loaded Gameplay scene, so relics stay across stages.
    // Obtaining a relic applies its modifiers to the player's resource pools, changes the spell cost multiplier
    // and puts its spell in the first free spell slot (slot 0 = Cast Relic 1, slot 1 = Cast Relic 2).
    [RequireComponent(typeof(ResourceHub))]
    public class RelicInventory : MonoBehaviour
    {
        public const int SPELL_SLOT_COUNT = 2;

        [Tooltip("Optional. Raised when a relic is obtained, for the Unlocked Relics screen and audio.")]
        [SerializeField] private RelicEventChannel _onRelicObtained;
        [Tooltip("Testing only: obtained when the scene starts, so a relic can be tried without clearing its stage. Leave empty otherwise.")]
        [SerializeField] private RelicDefinition[] _debugStartingRelics;

        private readonly List<RelicDefinition> _ownedRelics = new();
        private readonly SpellDefinition[] _spellSlots = new SpellDefinition[SPELL_SLOT_COUNT];
        private readonly Stat _spellCostStat = new Stat(1f);
        private ResourceHub _hub;

        // Local version of the event, for scripts on the player.
        public event Action<RelicDefinition> OnRelicObtained;

        public IReadOnlyList<RelicDefinition> OwnedRelics => _ownedRelics;

        // Multiplies every relic-spell cost (and any other cost that asks for it). 1 = no relic effect.
        public float SpellCostMultiplier => _spellCostStat.Value;

        private void Awake() => _hub = GetComponent<ResourceHub>();

        private void Start()
        {
            if (_debugStartingRelics == null) return;

            foreach (RelicDefinition relic in _debugStartingRelics)
            {
                TryObtain(relic);
            }
        }

        public bool HasRelic(RelicDefinition relic) => _ownedRelics.Contains(relic);

        // Null when the slot is empty or the index is out of range.
        public SpellDefinition GetSpell(int slotIndex)
        {
            return slotIndex >= 0 && slotIndex < SPELL_SLOT_COUNT ? _spellSlots[slotIndex] : null;
        }

        // Returns false if the relic is missing or already owned.
        public bool TryObtain(RelicDefinition relic)
        {
            if (relic == null || _ownedRelics.Contains(relic)) return false;

            ApplyEffects(relic);
            _ownedRelics.Add(relic);

            OnRelicObtained?.Invoke(relic);
            if (_onRelicObtained)
            {
                _onRelicObtained.Invoke(relic);
            }
            return true;
        }

        // Removes every relic and its effects. For the start of a new run and for testing.
        public void ClearAll()
        {
            foreach (RelicDefinition relic in _ownedRelics)
            {
                _hub.RemoveModifiers(relic);
                _spellCostStat.RemoveModifiersFrom(relic);
            }
            _ownedRelics.Clear();
            Array.Clear(_spellSlots, 0, _spellSlots.Length);
        }

        private void ApplyEffects(RelicDefinition relic)
        {
            if (relic.ResourceModifiers != null)
            {
                foreach (RelicResourceModifier modifier in relic.ResourceModifiers)
                {
                    if (TryGetPool(relic, modifier.Resource, out IResource pool))
                    {
                        pool.AddModifier(modifier.Stat, relic, modifier.Percent);
                    }
                }
            }

            if (relic.ResourcesRegeneratingInCombat != null)
            {
                foreach (ResourceType resource in relic.ResourcesRegeneratingInCombat)
                {
                    if (TryGetPool(relic, resource, out IResource pool))
                    {
                        pool.AllowRegenInCombat(relic);
                    }
                }
            }

            if (!Mathf.Approximately(relic.SpellCostPercent, 0f))
            {
                _spellCostStat.AddModifier(relic, relic.SpellCostPercent);
            }

            if (relic.GrantedSpell)
            {
                AssignSpellSlot(relic);
            }
        }

        private bool TryGetPool(RelicDefinition relic, ResourceType resource, out IResource pool)
        {
            if (resource != null && _hub.TryGet(resource, out pool)) return true;

            Debug.LogWarning($"RelicInventory: '{relic.name}' changes a resource the player does not have, so that effect was skipped.", this);
            pool = null;
            return false;
        }

        private void AssignSpellSlot(RelicDefinition relic)
        {
            for (int slotIndex = 0; slotIndex < SPELL_SLOT_COUNT; slotIndex++)
            {
                if (_spellSlots[slotIndex] != null) continue;

                _spellSlots[slotIndex] = relic.GrantedSpell;
                return;
            }
            Debug.LogWarning($"RelicInventory: both spell slots are full, so the spell of '{relic.name}' was not assigned.", this);
        }
    }
}
