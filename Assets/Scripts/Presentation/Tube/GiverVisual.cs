using DG.Tweening;
using TMPro;
using UnityEngine;

namespace GhostPalsSort.Presentation.Tube
{
    public sealed class GiverVisual : MonoBehaviour
    {
        [SerializeField] private Transform m_Door;
        [SerializeField] private TextMeshPro m_Counter;
        [SerializeField] private GameObject m_Checkmark;
        [SerializeField] private Vector3 m_DoorClosedOffset = new Vector3(0f, -0.3f, 0f);
        [SerializeField] private float m_DoorCloseDuration = 0.25f;

        private Tween m_DoorTween;
        private Vector3 m_DoorHome;
        private bool m_HomeCached;

        public void Activate()
        {
            CacheHome();
            ResetState();
            gameObject.SetActive(true);
        }

        public void SetRemaining(int remaining)
        {
            if (m_Counter != null)
            {
                m_Counter.gameObject.SetActive(true);
                m_Counter.SetText("{0}", remaining);
            }

            if (m_Checkmark != null)
            {
                m_Checkmark.SetActive(false);
            }
        }

        public void SetClosed()
        {
            CacheHome();
            if (m_Counter != null)
            {
                m_Counter.gameObject.SetActive(false);
            }

            if (m_Checkmark != null)
            {
                m_Checkmark.SetActive(true);
            }

            KillDoorTween();
            if (m_Door != null)
            {
                m_DoorTween = m_Door.DOLocalMove(m_DoorHome + m_DoorClosedOffset, m_DoorCloseDuration).SetEase(Ease.OutQuad);
                m_DoorTween.OnComplete(ClearDoorTween);
            }
        }

        public void ResetState()
        {
            KillDoorTween();
            if (m_HomeCached && m_Door != null)
            {
                m_Door.localPosition = m_DoorHome;
            }

            if (m_Counter != null)
            {
                m_Counter.gameObject.SetActive(true);
            }

            if (m_Checkmark != null)
            {
                m_Checkmark.SetActive(false);
            }
        }

        public void Hide()
        {
            ResetState();
            gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            KillDoorTween();
        }

        private void CacheHome()
        {
            if (m_HomeCached)
            {
                return;
            }

            if (m_Door != null)
            {
                m_DoorHome = m_Door.localPosition;
            }

            m_HomeCached = true;
        }

        private void ClearDoorTween()
        {
            m_DoorTween = null;
        }

        private void KillDoorTween()
        {
            if (m_DoorTween == null)
            {
                return;
            }

            m_DoorTween.Kill();
            m_DoorTween = null;
        }
    }
}
