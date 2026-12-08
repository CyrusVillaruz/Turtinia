using Turtinia.Pooling;
using Unity.Behavior;
using UnityEngine;

namespace Turtinia.EnemyAI
{
    // TODO: Test when enemy spawning is implemented for bosses that summon enemies.
    public class EnemyPoolReset : MonoBehaviour, IPoolable
    {
        public void OnTakenFromPool()
        {
            BehaviorGraphAgent behaviorAgent = GetComponentInChildren<BehaviorGraphAgent>(true);
            if (behaviorAgent != null)
            {
                behaviorAgent.Restart();
            }
        }

        public void OnReturnedToPool()
        {
        }
    }
}
