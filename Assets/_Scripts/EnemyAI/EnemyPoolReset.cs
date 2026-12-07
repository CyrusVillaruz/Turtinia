using Turtinia.Pooling;
using Unity.Behavior;
using UnityEngine;

namespace Turtinia.EnemyAI
{
    // Add to an enemy prefab that is spawned through the PoolManager. Makes the behaviour tree start from
    // the beginning every time the enemy is reused. Enemies placed in the scene do not need it.
    public class EnemyPoolReset : MonoBehaviour, IPoolable
    {
        public void OnTakenFromPool()
        {
            BehaviorGraphAgent behaviorAgent = GetComponentInChildren<BehaviorGraphAgent>(true);
            if (behaviorAgent != null)
            {
                // Called while inactive: this ends the old run, and the agent starts a fresh one when enabled.
                behaviorAgent.Restart();
            }
        }

        public void OnReturnedToPool()
        {
        }
    }
}
