using System;
using System.Collections.Generic;
using UnityEngine;

namespace CruzaYAprende
{
    public sealed class ObjectPool<T> : IDisposable where T : Component
    {
        private sealed class Entry
        {
            public T Item;
            public IPoolable[] Callbacks;
            public bool IsBorrowed;
        }

        private readonly T _prefab;
        private readonly Transform _parent;
        private readonly GameObject _storage;
        private readonly int _maxCapacity;
        private readonly int _growthBatch;
        private readonly bool _allowGrowth;
        private readonly Stack<Entry> _available;
        private readonly Dictionary<T, Entry> _entries;
        private bool _disposed;

        public int CountAll => _entries.Count;
        public int CountAvailable => _available.Count;
        public int CountActive => CountAll - CountAvailable;

        public ObjectPool(T prefab, Transform parent, int prewarm, int maxCapacity,
            int growthBatch = 1, bool allowGrowth = true)
        {
            if (prefab == null) throw new ArgumentNullException(nameof(prefab));
            if (maxCapacity < 1 || prewarm < 0 || prewarm > maxCapacity)
                throw new ArgumentOutOfRangeException(nameof(prewarm));
            if (growthBatch < 1) throw new ArgumentOutOfRangeException(nameof(growthBatch));

            _prefab = prefab;
            _parent = parent;
            _maxCapacity = maxCapacity;
            _growthBatch = growthBatch;
            _allowGrowth = allowGrowth;
            _available = new Stack<Entry>(maxCapacity);
            _entries = new Dictionary<T, Entry>(maxCapacity);
            // La raíz inactiva impide OnEnable antes de preparar los objetos.
            _storage = new GameObject(prefab.name + "_PoolStorage");
            _storage.transform.SetParent(parent, false);
            _storage.SetActive(false);
            Grow(prewarm);
        }

        public T Get()
        {
            if (!TryGet(out T item))
                throw new InvalidOperationException("Pool sin objetos disponibles y sin capacidad de crecimiento.");
            return item;
        }

        public bool TryGet(out T item)
        {
            ThrowIfDisposed();
            item = null;
            if (_available.Count == 0 && _allowGrowth)
                Grow(Math.Min(_growthBatch, _maxCapacity - CountAll));
            if (_available.Count == 0) return false;

            Entry entry = _available.Peek();
            if (entry.Item == null)
                throw new InvalidOperationException("Un objeto del pool fue destruido fuera de su propietario.");
            _available.Pop();
            Transform instance = entry.Item.transform;
            if (instance.parent != _parent) instance.SetParent(_parent, false);
            instance.localPosition = _prefab.transform.localPosition;
            instance.localRotation = _prefab.transform.localRotation;
            instance.localScale = _prefab.transform.localScale;
            try
            {
                foreach (IPoolable callback in entry.Callbacks) callback.OnPoolGet();
                entry.IsBorrowed = true;
                entry.Item.gameObject.SetActive(true);
                item = entry.Item;
                return true;
            }
            catch
            {
                entry.Item.gameObject.SetActive(false);
                entry.Item.transform.SetParent(_storage.transform, false);
                _available.Push(entry);
                throw;
            }
        }

        public bool Release(T item)
        {
            ThrowIfDisposed();
            if (item == null || !_entries.TryGetValue(item, out Entry entry) || !entry.IsBorrowed)
                return false;

            entry.IsBorrowed = false;
            try
            {
                foreach (IPoolable callback in entry.Callbacks) callback.OnPoolRelease();
            }
            finally
            {
                // Mantener el padre permite devolver desde OnDisable sin cambiar la jerarquía.
                item.gameObject.SetActive(false);
                _available.Push(entry);
            }
            return true;
        }

        public void ReleaseAll()
        {
            ThrowIfDisposed();
            foreach (Entry entry in _entries.Values)
                if (entry.IsBorrowed) Release(entry.Item);
        }

        private void Grow(int count)
        {
            for (int i = 0; i < count; i++)
            {
                T item = UnityEngine.Object.Instantiate(_prefab, _storage.transform, false);
                item.gameObject.SetActive(false);
                MonoBehaviour[] components = item.GetComponentsInChildren<MonoBehaviour>(true);
                var callbacks = new List<IPoolable>(components.Length);
                foreach (MonoBehaviour component in components)
                    if (component is IPoolable callback) callbacks.Add(callback);
                var entry = new Entry { Item = item, Callbacks = callbacks.ToArray() };
                _entries.Add(item, entry);
                _available.Push(entry);
            }
        }

        private void ThrowIfDisposed()
        {
            if (_disposed) throw new ObjectDisposedException(nameof(ObjectPool<T>));
        }

        public void Dispose()
        {
            if (_disposed) return;
            ReleaseAll();
            // Destroy se permite solamente al cerrar el propietario, no al reciclar.
            foreach (Entry entry in _entries.Values)
                if (entry.Item != null) UnityEngine.Object.Destroy(entry.Item.gameObject);
            if (_storage != null) UnityEngine.Object.Destroy(_storage);
            _available.Clear();
            _entries.Clear();
            _disposed = true;
        }
    }
}
