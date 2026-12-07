using Turtinia.Combat;

namespace Turtinia.Interfaces
{
    public interface IResource
    {
        ResourceType Type { get; }
        float Current { get; }
        float Max { get; }
        bool CanAfford(float amount);
        bool TryConsume(float amount);
        void Restore(float amount);

        // Relic hooks. The source (the relic) is how its modifiers are found again to remove them.
        void AddModifier(ResourceStatType stat, object source, float percent);
        void AllowRegenInCombat(object source);
        void RemoveModifiers(object source);
    }
}
