using Turtinia.Combat;
using UnityEngine;

namespace Turtinia.Debugging
{
    public class TestTarget : ResourcePool, IDamageable
    {
        public bool TakeDamage(float damage)
        {
            UpdateResource(-damage);
            if (Current <= 0f)
            {
                Destroy(gameObject);
            }
            return true;
        }
    }
}