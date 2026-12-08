using UnityEngine;

namespace GhostPalsSort.Presentation.Ui.Popups
{
    // The popup canvas. Popups are created under Content; the canvas is enabled only while one is on screen.
    [RequireComponent(typeof(Canvas))]
    public sealed class PopupRoot : MonoBehaviour
    {
        [SerializeField] private Canvas m_Canvas;
        [SerializeField] private RectTransform m_Content;

        public Canvas Canvas => m_Canvas;

        public RectTransform Content => m_Content;

        private void Reset()
        {
            m_Canvas = GetComponent<Canvas>();
            m_Content = (RectTransform)transform;
        }
    }
}
