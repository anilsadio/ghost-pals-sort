using System;
using System.Collections.Generic;
using GhostPalsSort.Presentation.Pooling;
using UnityEngine;

namespace GhostPalsSort.Presentation.Fx
{
    // Dust trails for flying Pals: attach one when a flight starts, detach it at landing (it lingers, then returns).
    // Without a prefab every call is a no-op, so the board still runs without trails.
    public sealed class PalTrailPool : IDisposable
    {
        public const int k_PrewarmCount = 12;
        public const int k_MaxCount = 24;

        private readonly ComponentPool<PalTrailFx> m_Pool;
        private readonly Transform m_Root;
        private readonly float m_Linger;
        private readonly List<PalTrailFx> m_Active = new(k_MaxCount);

        public PalTrailPool(PalTrailFx prefab, Transform root, float linger)
        {
            m_Root = root;
            m_Linger = Mathf.Max(0f, linger);
            if (prefab != null)
            {
                m_Pool = new ComponentPool<PalTrailFx>(prefab, root, k_PrewarmCount);
                m_Pool.Prewarm();
            }
        }

        public int CountActive => m_Active.Count;

        public PalTrailFx Attach(Transform target)
        {
            if (m_Pool == null || target == null)
            {
                return null;
            }

            PalTrailFx trail = m_Pool.Rent();
            m_Active.Add(trail);
            trail.Follow(this, target);
            return trail;
        }

        // Stops the trail and lets its puffs fade before it returns to the pool.
        public void Detach(PalTrailFx trail)
        {
            if (trail == null)
            {
                return;
            }

            trail.Linger(m_Root, m_Linger);
        }

        public void Release(PalTrailFx trail)
        {
            int index = m_Active.IndexOf(trail);
            if (index < 0)
            {
                return;
            }

            int last = m_Active.Count - 1;
            m_Active[index] = m_Active[last];
            m_Active.RemoveAt(last);
            if (trail != null)
            {
                m_Pool.Return(trail);
            }
        }

        public void ReleaseAll()
        {
            for (int trailIndex = m_Active.Count - 1; trailIndex >= 0; trailIndex--)
            {
                Release(m_Active[trailIndex]);
            }
        }

        public void Dispose()
        {
            m_Active.Clear();
            m_Pool?.Dispose();
        }
    }
}
