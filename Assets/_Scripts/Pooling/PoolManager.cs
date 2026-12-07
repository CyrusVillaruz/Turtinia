using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

namespace Turtinia.Pooling
{
    // One standard pool for prefabs that are created and destroyed often: the player's spell projectiles and
    // enemies spawned by code. (Enemy and boss bullets are not GameObjects; the BulletManager pools those.)
    // Use PoolManager.Spawn instead of Instantiate and PoolManager.Despawn instead of Destroy.
    // Without a PoolManager in the scene both fall back to Instantiate and Destroy, so nothing breaks.
    // Add one to a scene that is always loaded during gameplay (for example the Gameplay scene).
    public class PoolManager : MonoBehaviour
    {
        [Serializable]
        public struct PrewarmEntry
        {
            public GameObject Prefab;
            [Min(0)] public int Count;
        }

        public static PoolManager Instance { get; private set; }

        [Tooltip("Instances created at scene start, so the first spawns do not cause a hitch. Optional.")]
        [SerializeField] private PrewarmEntry[] _prewarm;
        [Tooltip("Instances each pool keeps ready before it has to grow (placeholder, to tune).")]
        [SerializeField, Min(1)] private int _defaultCapacity = 16;
        [Tooltip("Most idle instances each pool keeps. Extras are destroyed (placeholder, to tune).")]
        [SerializeField, Min(1)] private int _maxPoolSize = 128;

        private readonly Dictionary<GameObject, ObjectPool<GameObject>> _poolsByPrefab = new();
        private Transform _idleHolder;
        private static bool _hasWarnedAboutMissingManager;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Debug.LogWarning("Another PoolManager already exists. Destroying this one.", this);
                Destroy(this);
                return;
            }

            Instance = this;

            // Pooled objects are children of this object, so keep it neutral.
            transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            transform.localScale = Vector3.one;

            // Idle objects wait under a disabled holder. Anything under it is switched off without running
            // its OnEnable or Awake, so for example an enemy's NavMeshAgent does not wake up at the origin.
            var idleHolderObject = new GameObject("IdlePooledObjects");
            idleHolderObject.SetActive(false);
            _idleHolder = idleHolderObject.transform;
            _idleHolder.SetParent(transform, false);
        }

        private void Start()
        {
            if (Instance != this || _prewarm == null) return;

            foreach (PrewarmEntry entry in _prewarm)
            {
                if (entry.Prefab != null)
                {
                    Prewarm(entry.Prefab, entry.Count);
                }
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        // Gets an instance of the prefab at the given pose and activates it.
        public static GameObject Spawn(GameObject prefab, Vector3 position, Quaternion rotation)
        {
            if (Instance == null)
            {
                WarnAboutMissingManager();
                return Instantiate(prefab, position, rotation);
            }
            return Instance.SpawnFromPool(prefab, position, rotation);
        }

        // Same, for a prefab given as one of its components. Returns that component on the instance.
        public static T Spawn<T>(T prefab, Vector3 position, Quaternion rotation) where T : Component
        {
            return Spawn(prefab.gameObject, position, rotation).GetComponent<T>();
        }

        // Puts a spawned object back in its pool. Objects that did not come from a pool are destroyed.
        // Safe to call more than once in a frame.
        public static void Despawn(GameObject instance)
        {
            if (instance == null) return;

            if (!instance.TryGetComponent(out PooledObject pooledObject) || pooledObject.Pool == null)
            {
                Destroy(instance);
                return;
            }
            if (pooledObject.IsWaitingInPool) return;

            pooledObject.Pool.Release(instance);
        }

        // Creates count idle instances of the prefab now.
        public void Prewarm(GameObject prefab, int count)
        {
            ObjectPool<GameObject> pool = GetOrCreatePool(prefab);
            var instances = new List<GameObject>(count);
            for (int instanceIndex = 0; instanceIndex < count; instanceIndex++)
            {
                instances.Add(pool.Get());
            }
            foreach (GameObject instance in instances)
            {
                pool.Release(instance);
            }
        }

        private GameObject SpawnFromPool(GameObject prefab, Vector3 position, Quaternion rotation)
        {
            GameObject instance = GetOrCreatePool(prefab).Get();
            instance.transform.SetPositionAndRotation(position, rotation);
            if (instance.TryGetComponent(out PooledObject pooledObject))
            {
                pooledObject.NotifyTakenFromPool();
            }

            // Moving it under this active object is what switches it on, already in the right place.
            instance.transform.SetParent(transform, true);
            instance.SetActive(true);
            return instance;
        }

        private ObjectPool<GameObject> GetOrCreatePool(GameObject prefab)
        {
            if (_poolsByPrefab.TryGetValue(prefab, out ObjectPool<GameObject> existingPool)) return existingPool;

            ObjectPool<GameObject> pool = null;
            pool = new ObjectPool<GameObject>(
                createFunc: () => CreateInstance(prefab, pool),
                actionOnGet: OnInstanceTaken,
                actionOnRelease: OnInstanceReleased,
                actionOnDestroy: Destroy,
                collectionCheck: true,
                defaultCapacity: _defaultCapacity,
                maxSize: _maxPoolSize);

            _poolsByPrefab.Add(prefab, pool);
            return pool;
        }

        private GameObject CreateInstance(GameObject prefab, ObjectPool<GameObject> pool)
        {
            GameObject instance = Instantiate(prefab, _idleHolder);
            instance.AddComponent<PooledObject>().Initialize(pool);
            return instance;
        }

        private static void OnInstanceTaken(GameObject instance)
        {
            if (instance.TryGetComponent(out PooledObject pooledObject))
            {
                pooledObject.IsWaitingInPool = false;
            }
        }

        private void OnInstanceReleased(GameObject instance)
        {
            if (instance.TryGetComponent(out PooledObject pooledObject))
            {
                pooledObject.NotifyReturnedToPool();
                pooledObject.IsWaitingInPool = true;
            }

            // Moving it under the disabled holder is what switches it off.
            instance.transform.SetParent(_idleHolder, false);
        }

        private static void WarnAboutMissingManager()
        {
            if (_hasWarnedAboutMissingManager) return;

            _hasWarnedAboutMissingManager = true;
            Debug.LogWarning("PoolManager: none in the scene, so Spawn uses Instantiate and Despawn uses Destroy. " +
                             "Add a PoolManager to the Gameplay scene to enable pooling.");
        }
    }
}
