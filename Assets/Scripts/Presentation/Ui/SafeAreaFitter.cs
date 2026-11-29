using UnityEngine;

namespace GhostPalsSort.Presentation.Ui
{
    [RequireComponent(typeof(RectTransform))]
    public sealed class SafeAreaFitter : MonoBehaviour
    {
        private RectTransform m_Rect;
        private Rect m_AppliedSafeArea;
        private Vector2Int m_AppliedResolution;

        private void Awake()
        {
            m_Rect = (RectTransform)transform;
        }

        private void OnEnable()
        {
            Apply();
        }

        private void Update()
        {
            if (Screen.safeArea != m_AppliedSafeArea
                || Screen.width != m_AppliedResolution.x
                || Screen.height != m_AppliedResolution.y)
            {
                Apply();
            }
        }

        private void Apply()
        {
            m_AppliedSafeArea = Screen.safeArea;
            m_AppliedResolution = new Vector2Int(Screen.width, Screen.height);
            if (m_AppliedResolution.x <= 0 || m_AppliedResolution.y <= 0)
            {
                return;
            }

            Vector2 min = m_AppliedSafeArea.position;
            Vector2 max = min + m_AppliedSafeArea.size;
            min.x /= m_AppliedResolution.x;
            min.y /= m_AppliedResolution.y;
            max.x /= m_AppliedResolution.x;
            max.y /= m_AppliedResolution.y;

            m_Rect.anchorMin = min;
            m_Rect.anchorMax = max;
            m_Rect.offsetMin = Vector2.zero;
            m_Rect.offsetMax = Vector2.zero;
        }
    }
}
