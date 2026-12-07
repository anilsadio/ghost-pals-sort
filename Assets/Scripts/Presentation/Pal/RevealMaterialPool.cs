using System;
using System.Collections.Generic;
using UnityEngine;

namespace GhostPalsSort.Presentation.Pal
{
    public sealed class RevealMaterialPool : IDisposable
    {
        private readonly List<Material> m_All = new(16);
        private readonly Stack<Material> m_Free = new(16);

        public int Capacity => m_All.Count;
        public int FreeCount => m_Free.Count;

        public void Warm(Material source, int size)
        {
            if (source == null)
            {
                return;
            }

            while (m_All.Count < size)
            {
                var clone = new Material(source);
                clone.name = source.name + " (Reveal)";
                m_All.Add(clone);
                m_Free.Push(clone);
            }
        }

        public bool TryRent(out Material material)
        {
            if (m_Free.Count == 0)
            {
                material = null;
                return false;
            }

            material = m_Free.Pop();
            return true;
        }

        public void Return(Material material)
        {
            if (material == null || !m_All.Contains(material) || m_Free.Contains(material))
            {
                return;
            }

            m_Free.Push(material);
        }

        public void Dispose()
        {
            for (int cloneIndex = 0; cloneIndex < m_All.Count; cloneIndex++)
            {
                Material clone = m_All[cloneIndex];
                if (clone == null)
                {
                    continue;
                }

                if (Application.isPlaying)
                {
                    UnityEngine.Object.Destroy(clone);
                }
                else
                {
                    UnityEngine.Object.DestroyImmediate(clone);
                }
            }

            m_All.Clear();
            m_Free.Clear();
        }
    }
}
