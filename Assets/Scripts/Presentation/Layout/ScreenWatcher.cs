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

            Rect safeArea = Screen.safeArea;
            var resolution = new Vector2Int(Screen.width, Screen.height);
            if (safeArea == m_LastSafeArea && resolution == m_LastResolution)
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
        }
    }
}
