using GhostPalsSort.Presentation.Tube;
using UnityEngine;

namespace GhostPalsSort.Presentation.Fx
{
    public sealed class SelectionFxView : MonoBehaviour
    {
        [SerializeField] private ParticleSystem m_Sparkle;

        public void ShowAt(TubeView tube, int groupCount)
        {
            if (m_Sparkle == null || tube == null)
            {
                return;
            }

            float centerIndex = Mathf.Max(0, groupCount - 1) * 0.5f;
            Vector3 hover = tube.GetHoverLocalPosition(0);
            Vector3 stacked = tube.GetHoverLocalPosition(1);
            Vector3 local = Vector3.LerpUnclamped(hover, stacked, centerIndex);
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
