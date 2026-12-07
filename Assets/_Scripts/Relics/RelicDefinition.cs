using Turtinia.Combat;
using Turtinia.Spells;
using UnityEngine;

namespace Turtinia.Relics
{
    // Data for one relic. The effects are listed here and applied by the RelicInventory on the player.
    // GDD examples (all values come from the GDD; Percent fields are fractions, 0.25 = +25%):
    //   Wind Necklace: Stamina MaxAmount 0.5, Stamina RegenRate 0.25.
    //   Mana Blast: Granted Spell = a ProjectileSpell (150 damage, 25 mana, 5 s cooldown).
    //   Hellfire Cloak: Granted Spell = an InvulnerabilitySpell (3 s, 50 mana).
    //   Vampire Ring: Mana MaxAmount 0.4, Mana RegenRate 0.2, Spell Cost Percent -0.4, Mana in Resources Regenerating In Combat.
    [CreateAssetMenu(menuName = "Relics/Relic Definition")]
    public class RelicDefinition : ScriptableObject
    {
        [SerializeField] private string _displayName;
        [SerializeField, TextArea] private string _description;
        [SerializeField] private Sprite _icon;

        [Header("Effects")]
        [SerializeField] private RelicResourceModifier[] _resourceModifiers;
        [Tooltip("Changes every spell cost by this fraction. GDD Vampire Ring: -0.4. Leave 0 for no change.")]
        [SerializeField] private float _spellCostPercent;
        [Tooltip("Resources that keep regenerating in combat while this relic is owned. GDD Vampire Ring: Mana.")]
        [SerializeField] private ResourceType[] _resourcesRegeneratingInCombat;
        [Tooltip("Spell this relic gives, cast with Cast Relic 1 or 2. It takes the first free slot (GDD: spell 1 is the first relic spell obtained).")]
        [SerializeField] private SpellDefinition _grantedSpell;

        public string DisplayName => _displayName;
        public string Description => _description;
        public Sprite Icon => _icon;
        public RelicResourceModifier[] ResourceModifiers => _resourceModifiers;
        public float SpellCostPercent => _spellCostPercent;
        public ResourceType[] ResourcesRegeneratingInCombat => _resourcesRegeneratingInCombat;
        public SpellDefinition GrantedSpell => _grantedSpell;
    }
}
