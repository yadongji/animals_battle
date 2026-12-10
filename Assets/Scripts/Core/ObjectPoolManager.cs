using System.Collections.Generic;
using UnityEngine;

namespace ArenaAnimals.Core
{
    /// <summary>
    /// 通用对象池管理器：用于投掷物、粒子特效、世界空间血条与 LoL 表情气泡复用，控制战斗零 GC。
    /// </summary>
    public sealed class ObjectPoolManager : MonoBehaviour
    {
        public static ObjectPoolManager Instance { get; private set; }

        private readonly Dictionary<string, Queue<GameObject>> _pools = new();
        private readonly Dictionary<int, string> _instanceKeyMap = new();
        private Transform _poolRoot;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            _poolRoot = new GameObject("[ObjectPools]").transform;
            _poolRoot.SetParent(transform);
        }

        public GameObject Spawn(string key, GameObject prefab, Vector3 position, Quaternion rotation, Transform parent = null)
        {
            if (prefab == null) return null;

            GameObject go = null;
            if (_pools.TryGetValue(key, out var queue))
            {
                while (queue.Count > 0 && go == null)
                {
                    go = queue.Dequeue();
                }
            }

            if (go == null)
            {
                go = Instantiate(prefab, position, rotation, parent);
            }
            else
            {
                go.transform.SetParent(parent, false);
                go.transform.SetPositionAndRotation(position, rotation);
                go.SetActive(true);
            }

            _instanceKeyMap[go.GetInstanceID()] = key;
            return go;
        }

        public void Despawn(GameObject instance)
        {
            if (instance == null) return;
            var id = instance.GetInstanceID();
            if (!_instanceKeyMap.TryGetValue(id, out var key))
            {
                Destroy(instance);
                return;
            }

            instance.SetActive(false);
            instance.transform.SetParent(_poolRoot, false);

            if (!_pools.TryGetValue(key, out var queue))
            {
                queue = new Queue<GameObject>();
                _pools[key] = queue;
            }
            queue.Enqueue(instance);
        }
    }
}
