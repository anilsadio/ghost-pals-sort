using System;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GhostPalsSort.Presentation.Pooling
{
    // A stack of inactive instances of one prefab under a parent. Prewarm fills it once; Rent pops one (or, when the
    // pool runs dry, creates one more with an editor warning and keeps it afterwards); Return deactivates and pushes it
    // back. IPoolable components on an instance hear OnSpawn on Rent and OnDespawn on Return.
    public sealed class ComponentPool<T> : IDisposable where T : Component
    {
        private readonly T m_Prefab;
        private readonly Transform m_Parent;
        private readonly int m_PrewarmCount;
        private readonly Stack<T> m_Available;
        private readonly Dictionary<T, IPoolable[]> m_Poolables;
        private int m_ActiveCount;
        private bool m_Disposed;

        public ComponentPool(T prefab, Transform parent, int prewarmCount)
        {
            if (prefab == null)
            {
                throw new ArgumentNullException(nameof(prefab));
            }

            if (prewarmCount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(prewarmCount));
            }

            m_Prefab = prefab;
            m_Parent = parent;
            m_PrewarmCount = prewarmCount;
            int capacity = Math.Max(1, prewarmCount);
            m_Available = new Stack<T>(capacity);
            m_Poolables = new Dictionary<T, IPoolable[]>(capacity);
        }

        public int CountActive => m_ActiveCount;

        public int CountInactive => m_Available.Count;

        public void Prewarm()
        {
            while (m_Poolables.Count < m_PrewarmCount)
            {
                m_Available.Push(CreateInstance());
            }
        }

        public T Rent()
        {
            if (m_Disposed)
            {
                throw new ObjectDisposedException(nameof(ComponentPool<T>));
            }

            T instance;
            if (m_Available.Count > 0)
            {
                instance = m_Available.Pop();
            }
            else
            {
                LogExhausted();
                instance = CreateInstance();
            }

            m_ActiveCount++;
            instance.gameObject.SetActive(true);
            IPoolable[] poolables = m_Poolables[instance];
            for (int poolableIndex = 0; poolableIndex < poolables.Length; poolableIndex++)
            {
                poolables[poolableIndex].OnSpawn();
            }

            return instance;
        }

        public void Return(T instance)
        {
            if (instance == null || m_Disposed)
            {
                return;
            }

            CheckNotReturned(instance);
            IPoolable[] poolables = m_Poolables[instance];
            for (int poolableIndex = 0; poolableIndex < poolables.Length; poolableIndex++)
            {
                poolables[poolableIndex].OnDespawn();
            }

            instance.gameObject.SetActive(false);
            instance.transform.SetParent(m_Parent, false);
            m_ActiveCount--;
            m_Available.Push(instance);
        }

        public void Dispose()
        {
            if (m_Disposed)
            {
                return;
            }

            m_Disposed = true;
            foreach (KeyValuePair<T, IPoolable[]> entry in m_Poolables)
            {
                DestroyGameObject(entry.Key);
            }

            m_Poolables.Clear();
            m_Available.Clear();
            m_ActiveCount = 0;
        }

        // The only Instantiate: Prewarm, and Rent when the pool runs dry.
        private T CreateInstance()
        {
            T instance = Object.Instantiate(m_Prefab, m_Parent, false);
            instance.gameObject.SetActive(false);
            m_Poolables[instance] = instance.GetComponents<IPoolable>();
            return instance;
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

        [Conditional("UNITY_EDITOR")]
        private void LogExhausted()
        {
            UnityEngine.Debug.LogWarning($"ComponentPool<{typeof(T).Name}> exhausted for {m_Prefab.name}; instantiating one more. Raise the prewarm count.");
        }

        [Conditional("UNITY_EDITOR")]
        private void CheckNotReturned(T instance)
        {
            if (m_Available.Contains(instance))
            {
                throw new InvalidOperationException($"{instance.name} was returned to its pool twice.");
            }
        }
    }
}
