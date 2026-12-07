using System;
using GhostPalsSort.Logic.Events;
using MessagePipe;
using UnityEngine;
using VContainer;

namespace GhostPalsSort.Presentation.Ui
{
    [RequireComponent(typeof(RectTransform))]
    public sealed class SafeAreaFitter : MonoBehaviour
    {
        private RectTransform m_Rect;
        private IDisposable m_Subscription;

        [Inject]
        public void Construct(ISubscriber<ScreenChangedMessage> screenChanged)
        {
            m_Subscription = screenChanged.Subscribe(OnScreenChanged);
        }

        private void Awake()
        {
            m_Rect = (RectTransform)transform;
        }

        private void OnEnable()
        {
            Apply();
        }

        private void OnDestroy()
        {
            m_Subscription?.Dispose();
        }

        private void OnScreenChanged(ScreenChangedMessage message)
        {
            // An inactive fitter (e.g. the debug canvas in release) may never have run Awake; OnEnable re-applies.
            if (!isActiveAndEnabled)
            {
                return;
            }

            Apply();
        }

        private void Apply()
        {
            if (Screen.width <= 0 || Screen.height <= 0)
            {
                return;
            }

            Rect safeArea = Screen.safeArea;
            Vector2 min = safeArea.position;
            Vector2 max = min + safeArea.size;
            min.x /= Screen.width;
            min.y /= Screen.height;
            max.x /= Screen.width;
            max.y /= Screen.height;

            m_Rect.anchorMin = min;
            m_Rect.anchorMax = max;
            m_Rect.offsetMin = Vector2.zero;
            m_Rect.offsetMax = Vector2.zero;
        }
    }
}
