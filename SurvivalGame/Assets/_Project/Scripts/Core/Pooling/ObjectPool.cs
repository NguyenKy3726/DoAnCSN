using System.Collections.Generic;
using UnityEngine;

namespace SurvivalGame.Core
{
    public class ObjectPool<T> where T : Component
    {
        private readonly T _prefab;
        private readonly Transform _parent;
        private readonly Queue<T> _pool = new Queue<T>();

        public ObjectPool(T prefab, int initialSize, Transform parent = null)
        {
            _prefab = prefab;
            _parent = parent;

            for (int i = 0; i < initialSize; i++)
            {
                T instance = CreateNew();
                instance.gameObject.SetActive(false);
                _pool.Enqueue(instance);
            }
        }

        private T CreateNew()
        {
            return Object.Instantiate(_prefab, _parent);
        }

        public T Get(Vector3 position, Quaternion rotation)
        {
            T instance = _pool.Count > 0 ? _pool.Dequeue() : CreateNew();
            instance.transform.SetPositionAndRotation(position, rotation);
            instance.gameObject.SetActive(true);
            return instance;
        }

        public void Return(T instance)
        {
            if (instance == null) return;
            instance.gameObject.SetActive(false);
            _pool.Enqueue(instance);
        }
    }
}