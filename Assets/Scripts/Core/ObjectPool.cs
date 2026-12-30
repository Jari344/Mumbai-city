using System.Collections.Generic;
using UnityEngine;

namespace Mumbai.Core
{
    public class GameObjectPool
    {
        private readonly Queue<GameObject> _inactive = new Queue<GameObject>();
        private readonly HashSet<GameObject> _active = new HashSet<GameObject>();
        private readonly Transform _parent;
        private readonly System.Func<GameObject> _factory;

        public int ActiveCount => _active.Count;
        public int PooledCount => _inactive.Count;

        public GameObjectPool(Transform parent, System.Func<GameObject> factory, int prewarmCount = 0)
        {
            _parent = parent;
            _factory = factory;
            for (int i = 0; i < prewarmCount; i++)
            {
                var go = CreateNew();
                go.SetActive(false);
                _inactive.Enqueue(go);
            }
        }

        private GameObject CreateNew()
        {
            var go = _factory();
            if (_parent != null) go.transform.SetParent(_parent, false);
            return go;
        }

        public GameObject Get(Vector3 position, Quaternion rotation)
        {
            GameObject go = _inactive.Count > 0 ? _inactive.Dequeue() : CreateNew();
            if (go == null) go = CreateNew();
            go.transform.SetPositionAndRotation(position, rotation);
            go.SetActive(true);
            _active.Add(go);
            return go;
        }

        public void Release(GameObject go)
        {
            if (go == null || !_active.Remove(go)) return;
            go.SetActive(false);
            if (_parent != null) go.transform.SetParent(_parent, false);
            _inactive.Enqueue(go);
        }

        public void ReleaseAll()
        {
            var copy = new List<GameObject>(_active);
            foreach (var go in copy) Release(go);
        }
    }
}
