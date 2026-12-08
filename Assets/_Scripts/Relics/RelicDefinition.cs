using Turtinia.Combat;
using Turtinia.Spells;
using UnityEngine;

namespace Turtinia.Relics
{
    [CreateAssetMenu(menuName = "Relics/Relic Definition")]
    public class RelicDefinition : ScriptableObject
    {
        [SerializeField] private string _displayName;
        [SerializeField, TextArea] private string _description;
        [SerializeField] private Sprite _icon;

        [Header("Effects")]
        [SerializeField] private RelicResourceModifier[] _resourceModifiers;
        [Tooltip("Changes every spell cost by this fraction.")]
        [SerializeField] private float _spellCostPercent;
        [Tooltip("Resources that keep regenerating in combat while this relic is owned.")]
        [SerializeField] private ResourceType[] _resourcesRegeneratingInCombat;
        [Tooltip("Spell this relic gives, cast with Cast Relic 1 or 2. It takes the first free slot.")]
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
