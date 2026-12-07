using System.Collections.Generic;
using UnityEngine;

namespace AstralGuardians.Core
{
    public class PoolManager : MonoBehaviour
    {
        public static PoolManager Instance { get; private set; }
        private readonly Dictionary<string, Queue<GameObject>> _pools = new();
        private readonly Dictionary<string, GameObject> _prefabs = new();

        private void Awake()
        {
            if (Instance != null) { Destroy(gameObject); return; }
            Instance = this;
        }

        public void CreatePool(string key, GameObject prefab, int initialSize)
        {
            if (prefab == null || _pools.ContainsKey(key)) return;
            _pools[key] = new Queue<GameObject>();
            _prefabs[key] = prefab;

            for (int i = 0; i < initialSize; i++)
            {
                var obj = Instantiate(prefab, transform);
                obj.SetActive(false);
                _pools[key].Enqueue(obj);
            }
        }

        public GameObject Spawn(string key, Vector3 pos, Quaternion rot)
        {
            if (!_pools.ContainsKey(key)) return null;
            var obj = _pools[key].Count > 0 ? _pools[key].Dequeue() : Instantiate(_prefabs[key], transform);
            obj.transform.SetPositionAndRotation(pos, rot);
            obj.SetActive(true);
            return obj;
        }

        public void Despawn(string key, GameObject obj)
        {
            if (obj == null) return;
            obj.SetActive(false);
            if (_pools.ContainsKey(key)) _pools[key].Enqueue(obj);
        }
    }
}
