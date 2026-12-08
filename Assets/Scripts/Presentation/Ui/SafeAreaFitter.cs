using System;
using GhostPalsSort.Logic.Events;
using GhostPalsSort.Presentation.Layout;
using MessagePipe;
using UnityEngine;
using VContainer;

namespace GhostPalsSort.Presentation.Ui
{
    [RequireComponent(typeof(RectTransform))]
    public sealed class SafeAreaFitter : MonoBehaviour
    {
        private RectTransform m_Rect;
        private Canvas m_Canvas;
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
            // A fitter that was never active (e.g. the disabled debug canvas) gets no OnDestroy when its scene unloads,
            // so it drops its own subscription the first time a message reaches the destroyed object.
            if (this == null)
            {
                m_Subscription?.Dispose();
                m_Subscription = null;
                return;
            }

            // An inactive fitter may never have run Awake; OnEnable re-applies.
            if (!isActiveAndEnabled)
            {
                return;
            }

            Apply();
        }

        private void Apply()
        {
            Vector2 pixelSize = PixelSize();
            if (pixelSize.x <= 0f || pixelSize.y <= 0f)
            {
                return;
            }

            Rect safe = SafeAreaMath.Normalize(Screen.safeArea, pixelSize);
            m_Rect.anchorMin = safe.min;
            m_Rect.anchorMax = safe.max;
            m_Rect.offsetMin = Vector2.zero;
            m_Rect.offsetMax = Vector2.zero;
        }

        // The root canvas renders to the same target the safe area is measured in; Screen is the fallback before the
        // canvas has a size.
        private Vector2 PixelSize()
        {
            if (m_Canvas == null)
            {
                Canvas canvas = GetComponentInParent<Canvas>(true);
                m_Canvas = canvas == null ? null : canvas.rootCanvas;
            }

            if (m_Canvas != null)
            {
                Rect pixelRect = m_Canvas.pixelRect;
                if (pixelRect.width > 0f && pixelRect.height > 0f)
                {
                    return pixelRect.size;
                }
            }

            return new Vector2(Screen.width, Screen.height);
        }
    }
}
