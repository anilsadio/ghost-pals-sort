using System.Collections.Generic;
using GhostPalsSort.Presentation.Tube;
using UnityEngine;

namespace GhostPalsSort.Presentation.Fx
{
    // One sparkle per lifted Pal. m_Sparkle is the first one and the template; copies are made on demand and reused.
    public sealed class SelectionFxView : MonoBehaviour
    {
        [SerializeField] private ParticleSystem m_Sparkle;

        private readonly List<ParticleSystem> m_Sparkles = new List<ParticleSystem>();

        public void ShowAt(TubeView tube, int groupCount)
        {
            if (m_Sparkle == null || tube == null)
            {
                return;
            }

            EnsureSparkles(groupCount);
            for (int index = 0; index < m_Sparkles.Count; index++)
            {
                ParticleSystem sparkle = m_Sparkles[index];
                if (index >= groupCount)
                {
                    sparkle.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                    continue;
                }

                sparkle.transform.position = tube.PalAnchor.TransformPoint(tube.GetHoverLocalPosition(index));
                sparkle.Play(true);
            }
        }

        public void Hide()
        {
            for (int index = 0; index < m_Sparkles.Count; index++)
            {
                m_Sparkles[index].Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
        }

        private void EnsureSparkles(int count)
        {
            if (m_Sparkles.Count == 0)
            {
                m_Sparkles.Add(m_Sparkle);
            }

            Transform parent = m_Sparkle.transform.parent;
            while (m_Sparkles.Count < count)
            {
                ParticleSystem copy = Instantiate(m_Sparkle, parent);
                copy.name = m_Sparkle.name + " " + m_Sparkles.Count;
                copy.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                m_Sparkles.Add(copy);
            }
        }
    }
}
