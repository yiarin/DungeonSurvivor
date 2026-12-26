using System.Collections.Generic;
using UnityEngine;

namespace DungeonSurvivor
{
    /// <summary>
    /// 通用组件对象池，用于高频生成回收的子弹、敌人、掉落物、预警标记和伤害飘字。
    /// </summary>
    public class ObjectPool : MonoBehaviour
    {
        public static ObjectPool Instance { get; private set; }

        private readonly Dictionary<string, Queue<GameObject>> pools = new Dictionary<string, Queue<GameObject>>();
        private readonly Dictionary<int, string> instanceKeyMap = new Dictionary<int, string>();
        private Transform poolRoot;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            poolRoot = new GameObject("PooledObjects").transform;
            poolRoot.SetParent(transform, false);
        }

        public GameObject Get(string key, System.Func<GameObject> factory, Vector3 position, Quaternion rotation)
        {
            if (!pools.TryGetValue(key, out var queue))
            {
                queue = new Queue<GameObject>();
                pools[key] = queue;
            }

            GameObject obj = null;
            while (queue.Count > 0 && obj == null)
            {
                obj = queue.Dequeue();
            }

            if (obj == null)
            {
                obj = factory();
                instanceKeyMap[obj.GetInstanceID()] = key;
            }

            obj.transform.SetParent(null);
            obj.transform.SetPositionAndRotation(position, rotation);
            obj.SetActive(true);
            return obj;
        }

        public void Release(GameObject obj)
        {
            if (obj == null) return;
            if (!instanceKeyMap.TryGetValue(obj.GetInstanceID(), out var key))
            {
                Destroy(obj);
                return;
            }

            obj.SetActive(false);
            obj.transform.SetParent(poolRoot, false);
            if (!pools.TryGetValue(key, out var queue))
            {
                queue = new Queue<GameObject>();
                pools[key] = queue;
            }
            queue.Enqueue(obj);
        }

        public void ClearAll()
        {
            foreach (var kv in pools)
            {
                while (kv.Value.Count > 0)
                {
                    var obj = kv.Value.Dequeue();
                    if (obj != null) Destroy(obj);
                }
            }
            pools.Clear();
            instanceKeyMap.Clear();
        }
    }
}
