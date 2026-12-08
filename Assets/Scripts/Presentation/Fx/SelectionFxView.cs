using GhostPalsSort.Presentation.Pooling;
using GhostPalsSort.Presentation.Tube;
using UnityEngine;

namespace GhostPalsSort.Presentation.Fx
{
    // Sparkles around every Pal of the lifted group. m_Sparkle is the template: a pool clones it once under this
    // object, one per possible group member, and the set is reused. Hiding stops emitting, so sparkles fade out.
    public sealed class SelectionFxView : MonoBehaviour
    {
        private const int k_MaxGroup = 11;

        [SerializeField] private ParticleSystem m_Sparkle;

        private readonly ParticleSystem[] m_Sparkles = new ParticleSystem[k_MaxGroup];
        private ComponentPool<ParticleSystem> m_Pool;
        private int m_PlayingCount;

        private void Awake()
        {
            if (m_Sparkle == null)
            {
                return;
            }

            m_Sparkle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            m_Sparkle.gameObject.SetActive(false);
            m_Pool = new ComponentPool<ParticleSystem>(m_Sparkle, transform, k_MaxGroup);
            m_Pool.Prewarm();
            for (int index = 0; index < k_MaxGroup; index++)
            {
                m_Sparkles[index] = m_Pool.Rent();
                m_Sparkles[index].Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }

        private void OnDestroy()
        {
            m_Pool?.Dispose();
        }

        public void ShowAt(TubeView tube, int topSlot, int groupCount, float lift)
        {
            Hide();
            if (m_Pool == null || tube == null)
            {
                return;
            }

            int count = Mathf.Min(Mathf.Clamp(groupCount, 1, k_MaxGroup), topSlot + 1);
            for (int index = 0; index < count; index++)
            {
                ParticleSystem sparkle = m_Sparkles[index];
                sparkle.transform.position = tube.PalAnchor.TransformPoint(tube.GetLiftLocalPosition(topSlot - index, lift));
                sparkle.Play(true);
            }

            m_PlayingCount = count;
        }

        public void Hide()
        {
            for (int index = 0; index < m_PlayingCount; index++)
            {
                m_Sparkles[index].Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }

            m_PlayingCount = 0;
        }
    }
}
