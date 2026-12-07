using Turtinia.Combat;
using Turtinia.Pooling;
using UnityEngine;

namespace Turtinia.Debugging
{
    public class TestTarget : ResourcePool, IDamageable, IPoolable
    {
        public bool HasTakenDamage(float damage)
        {
            UpdateResource(-damage);
            if (Current <= 0f)
            {
                PoolManager.Despawn(gameObject);
            }
            return true;
        }

        public void OnTakenFromPool()
        {
            Restore(Max);
        }

        public void OnReturnedToPool()
        {
        }
    }
}