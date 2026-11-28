using System;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;
using UnityEngine.Pool;
using Object = UnityEngine.Object;

namespace GhostPalsSort.Presentation.Pooling
{
    public sealed class ComponentPool<T> : IDisposable where T : Component
    {
#if UNITY_EDITOR
        private const bool k_CollectionCheck = true;
#else
        private const bool k_CollectionCheck = false;
#endif

        private readonly T m_Prefab;
        private readonly Transform m_Parent;
        private readonly int m_MaxSize;
        private readonly ObjectPool<T> m_Pool;
        private readonly Dictionary<T, IPoolable[]> m_Poolables;
        private bool m_Prewarming;
        private bool m_Disposed;

        public ComponentPool(T prefab, Transform parent, int prewarmCount, int maxSize)
        {
            if (prefab == null)
            {
                throw new ArgumentNullException(nameof(prefab));
            }

            if (prewarmCount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(prewarmCount));
            }

            if (maxSize < 1 || maxSize < prewarmCount)
            {
                throw new ArgumentOutOfRangeException(nameof(maxSize));
            }

            m_Prefab = prefab;
            m_Parent = parent;
            m_MaxSize = maxSize;
            m_Poolables = new Dictionary<T, IPoolable[]>(maxSize);
            m_Pool = new ObjectPool<T>(CreateInstance, OnGet, OnRelease, OnDestroyInstance, k_CollectionCheck, Math.Max(1, prewarmCount), maxSize);
            Prewarm(prewarmCount);
        }

        public int CountActive => m_Pool.CountActive;

        public int CountInactive => m_Pool.CountInactive;

        public T Get()
        {
            if (m_Disposed)
            {
                throw new ObjectDisposedException(nameof(ComponentPool<T>));
            }

            if (m_Pool.CountInactive == 0)
            {
                WarnExhausted();
            }

            return m_Pool.Get();
        }

        public void Release(T instance)
        {
            if (instance == null)
            {
                throw new ArgumentNullException(nameof(instance));
            }

            m_Pool.Release(instance);
        }

        public void Dispose()
        {
            if (m_Disposed)
            {
                return;
            }

            m_Disposed = true;
            m_Pool.Clear();
            foreach (KeyValuePair<T, IPoolable[]> entry in m_Poolables)
            {
                DestroyGameObject(entry.Key);
            }

            m_Poolables.Clear();
        }

        private void Prewarm(int count)
        {
            if (count == 0)
            {
                return;
            }

            m_Prewarming = true;
            var buffer = new T[count];
            for (int instanceIndex = 0; instanceIndex < count; instanceIndex++)
            {
                buffer[instanceIndex] = m_Pool.Get();
            }

            for (int instanceIndex = 0; instanceIndex < count; instanceIndex++)
            {
                m_Pool.Release(buffer[instanceIndex]);
            }

            m_Prewarming = false;
        }

        private T CreateInstance()
        {
            T instance = Object.Instantiate(m_Prefab, m_Parent, false);
            instance.gameObject.SetActive(false);
            m_Poolables[instance] = instance.GetComponents<IPoolable>();
            return instance;
        }

        private void OnGet(T instance)
        {
            if (m_Prewarming)
            {
                return;
            }

            instance.gameObject.SetActive(true);
            IPoolable[] poolables = m_Poolables[instance];
            for (int poolableIndex = 0; poolableIndex < poolables.Length; poolableIndex++)
            {
                poolables[poolableIndex].OnSpawn();
            }
        }

        private void OnRelease(T instance)
        {
            if (!m_Prewarming)
            {
                IPoolable[] poolables = m_Poolables[instance];
                for (int poolableIndex = 0; poolableIndex < poolables.Length; poolableIndex++)
                {
                    poolables[poolableIndex].OnDespawn();
                }

                instance.gameObject.SetActive(false);
            }

            instance.transform.SetParent(m_Parent, false);
        }

        private void OnDestroyInstance(T instance)
        {
            m_Poolables.Remove(instance);
            DestroyGameObject(instance);
        }

        private static void DestroyGameObject(T instance)
        {
            if (instance == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                Object.Destroy(instance.gameObject);
            }
            else
            {
                Object.DestroyImmediate(instance.gameObject);
            }
        }

        private void WarnExhausted()
        {
            if (m_Pool.CountInactive == 0 && !m_Prewarming)
            {
                LogExhaustedWarning();
            }
        }

        [Conditional("UNITY_EDITOR")]
        private void LogExhaustedWarning()
        {
            UnityEngine.Debug.LogWarning($"ComponentPool<{typeof(T).Name}> exhausted (max {m_MaxSize}); creating an extra instance.");
        }
    }
}
