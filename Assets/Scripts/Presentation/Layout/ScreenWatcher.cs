using GhostPalsSort.Logic.Events;
using MessagePipe;
using UnityEngine;
using VContainer;

namespace GhostPalsSort.Presentation.Layout
{
    [RequireComponent(typeof(RectTransform))]
    public sealed class ScreenWatcher : MonoBehaviour
    {
        private IPublisher<ScreenChangedMessage> m_Publisher;
        private Rect m_LastSafeArea;
        private Vector2Int m_LastResolution;
        private Vector2 m_LastCanvasSize;
        private RectTransform m_Rect;

        [Inject]
        public void Construct(IPublisher<ScreenChangedMessage> publisher)
        {
            m_Publisher = publisher;
            Capture();
        }

        private void OnRectTransformDimensionsChange()
        {
            // The canvas also resizes while it is being disabled or unloaded; only live screen changes count.
            if (m_Publisher == null || !isActiveAndEnabled)
            {
                return;
            }

            // The canvas size counts too: in the Device Simulator the render target settles a few frames after
            // Screen reports its final size, and the camera aspect follows the render target, not Screen.
            Rect safeArea = Screen.safeArea;
            var resolution = new Vector2Int(Screen.width, Screen.height);
            Vector2 canvasSize = CanvasSize();
            if (safeArea == m_LastSafeArea && resolution == m_LastResolution && canvasSize == m_LastCanvasSize)
            {
                return;
            }

            Capture();
            m_Publisher.Publish(new ScreenChangedMessage());
        }

        private void Capture()
        {
            m_LastSafeArea = Screen.safeArea;
            m_LastResolution = new Vector2Int(Screen.width, Screen.height);
            m_LastCanvasSize = CanvasSize();
        }

        private Vector2 CanvasSize()
        {
            if (m_Rect == null)
            {
                m_Rect = (RectTransform)transform;
            }

            return m_Rect.rect.size;
        }
    }
}
