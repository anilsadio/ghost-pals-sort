using GhostPalsSort.Presentation.Pooling;
using GhostPalsSort.Presentation.Tube;
using UnityEngine;

namespace GhostPalsSort.Presentation.Fx
{
    // Sparkles under every Pal of the lifted group (m_DropBelowPal puts the emitter at its feet). m_Sparkle is the
    // template: a pool prewarms k_PrewarmCount clones under this object; a larger group rents more once (editor
    // warning) and keeps them. The rented set is reused; hiding stops emitting, so sparkles fade out.
    public sealed class SelectionFxView : MonoBehaviour
    {
        private const int k_MaxGroup = 11;
        private const int k_PrewarmCount = 5;

        [SerializeField] private ParticleSystem m_Sparkle;
        [Tooltip("Emitter height below the Pal's centre, in tube-local units (the Pal mesh reaches about -0.32).")]
        [SerializeField] private float m_DropBelowPal = 0.3f;

        private readonly ParticleSystem[] m_Sparkles = new ParticleSystem[k_MaxGroup];
        private ComponentPool<ParticleSystem> m_Pool;
        private int m_RentedCount;
        private int m_PlayingCount;

        private void Awake()
        {
            if (m_Sparkle == null)
            {
                return;
            }

            m_Sparkle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            m_Sparkle.gameObject.SetActive(false);
            m_Pool = new ComponentPool<ParticleSystem>(m_Sparkle, transform, k_PrewarmCount);
            m_Pool.Prewarm();
            EnsureRented(k_PrewarmCount);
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
            EnsureRented(count);
            for (int index = 0; index < count; index++)
            {
                ParticleSystem sparkle = m_Sparkles[index];
                Vector3 local = tube.GetLiftLocalPosition(topSlot - index, lift);
                local.y -= m_DropBelowPal;
                sparkle.transform.position = tube.PalAnchor.TransformPoint(local);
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

        private void EnsureRented(int count)
        {
            while (m_RentedCount < count)
            {
                ParticleSystem sparkle = m_Pool.Rent();
                sparkle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                m_Sparkles[m_RentedCount] = sparkle;
                m_RentedCount++;
            }
        }
    }
}
