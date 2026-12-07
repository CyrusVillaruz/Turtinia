// ResourceHub.cs
using System.Collections.Generic;
using Turtinia.Interfaces;
using UnityEngine;

namespace Turtinia.Combat
{
    [System.Serializable]
    public struct ResourceCost
    {
        public ResourceType Type;
        public float Amount;
    }

    public class ResourceHub : MonoBehaviour
    {
        private readonly Dictionary<ResourceType, IResource> _pools = new();

        private void Awake()
        {
            foreach (IResource pool in GetComponents<IResource>())
            {
                _pools[pool.Type] = pool;
            }
        }

        public bool TryGet(ResourceType type, out IResource pool) => _pools.TryGetValue(type, out pool);

        public bool TryConsume(IReadOnlyList<ResourceCost> costs) => TryConsume(costs, 1f);

        // costMultiplier scales every cost: relics lower spell costs, while the dodge and other costs use 1.
        public bool TryConsume(IReadOnlyList<ResourceCost> costs, float costMultiplier)
        {
            foreach (ResourceCost cost in costs)
            {
                if (!_pools.TryGetValue(cost.Type, out IResource pool) || !pool.CanAfford(cost.Amount * costMultiplier))
                {
                    return false;
                }
            }
            foreach (ResourceCost cost in costs)
            {
                _pools[cost.Type].TryConsume(cost.Amount * costMultiplier);
            }
            return true;
        }

        // Removes every modifier a relic added, on all pools.
        public void RemoveModifiers(object source)
        {
            foreach (IResource pool in _pools.Values)
            {
                pool.RemoveModifiers(source);
            }
        }
    }
}
