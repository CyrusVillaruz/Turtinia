using UnityEngine;
using UnityEngine.Pool;

namespace Turtinia.Pooling
{
    // Added automatically by the PoolManager to every pooled instance. Remembers which pool it came from,
    // so PoolManager.Despawn can send it back.
    public class PooledObject : MonoBehaviour
    {
        private IPoolable[] _poolables;

        internal ObjectPool<GameObject> Pool { get; private set; }
        internal bool IsWaitingInPool { get; set; }

        internal void Initialize(ObjectPool<GameObject> pool)
        {
            Pool = pool;
            _poolables = GetComponentsInChildren<IPoolable>(true);
        }

        internal void NotifyTakenFromPool()
        {
            foreach (IPoolable poolable in _poolables)
            {
                poolable.OnTakenFromPool();
            }
        }

        internal void NotifyReturnedToPool()
        {
            foreach (IPoolable poolable in _poolables)
            {
                poolable.OnReturnedToPool();
            }
        }
    }
}
