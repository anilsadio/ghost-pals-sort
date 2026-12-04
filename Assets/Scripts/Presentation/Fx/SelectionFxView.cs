using GhostPalsSort.Presentation.Tube;
using UnityEngine;

namespace GhostPalsSort.Presentation.Fx
{
    public sealed class SelectionFxView : MonoBehaviour
    {
        [SerializeField] private ParticleSystem m_Sparkle;

        public void ShowAt(TubeView tube, int topSlot, int groupCount, float lift)
        {
            if (m_Sparkle == null || tube == null)
            {
                return;
            }

            int bottomSlot = Mathf.Max(0, topSlot - Mathf.Max(1, groupCount) + 1);
            Vector3 local = Vector3.LerpUnclamped(tube.GetLiftLocalPosition(topSlot, lift), tube.GetLiftLocalPosition(bottomSlot, lift), 0.5f);
            Transform target = m_Sparkle.transform;
            target.position = tube.PalAnchor.TransformPoint(local);
            m_Sparkle.Play(true);
        }

        public void Hide()
        {
            if (m_Sparkle == null)
            {
                return;
            }

            m_Sparkle.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }
    }
}
