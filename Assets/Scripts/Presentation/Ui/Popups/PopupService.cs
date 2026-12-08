using System;
using System.Collections.Generic;
using VContainer;
using VContainer.Unity;

namespace GhostPalsSort.Presentation.Ui.Popups
{
    // Creates each popup on its first Show (injected through the scope), reuses it, and keeps the open ones in a stack.
    public sealed class PopupService : IPopupService, IDisposable
    {
        private readonly PopupCatalog m_Catalog;
        private readonly PopupRoot m_Root;
        private readonly IObjectResolver m_Resolver;
        private readonly Dictionary<Type, Popup> m_Instances = new();
        private readonly List<Popup> m_Stack = new();
        private readonly Action<Popup> m_OnClosed;
        private readonly Action<Popup> m_OnHidden;

        public PopupService(PopupCatalog catalog, PopupRoot root, IObjectResolver resolver)
        {
            if (catalog == null)
            {
                throw new ArgumentNullException(nameof(catalog));
            }

            if (root == null)
            {
                throw new ArgumentNullException(nameof(root));
            }

            m_Catalog = catalog;
            m_Root = root;
            m_Resolver = resolver ?? throw new ArgumentNullException(nameof(resolver));
            m_OnClosed = OnPopupClosed;
            m_OnHidden = OnPopupHidden;
        }

        public Popup Top => m_Stack.Count > 0 ? m_Stack[m_Stack.Count - 1] : null;

        public bool HasOpenPopup => m_Stack.Count > 0;

        public T Show<T>(float delay = 0f) where T : Popup
        {
            Popup popup = GetOrCreate(typeof(T));
            if (popup == null)
            {
                return null;
            }

            Popup previousTop = Top;
            m_Stack.Remove(popup);
            if (popup.HidesPreviousOnShow && previousTop != null && previousTop != popup)
            {
                previousTop.Conceal();
            }

            m_Stack.Add(popup);
            m_Root.Canvas.enabled = true;
            popup.transform.SetAsLastSibling();
            popup.Open(delay);
            return (T)popup;
        }

        public void Close(Popup popup)
        {
            if (popup == null)
            {
                return;
            }

            popup.Close();
        }

        public void Close<T>() where T : Popup
        {
            if (m_Instances.TryGetValue(typeof(T), out Popup popup) && popup != null)
            {
                popup.Close();
            }
        }

        public void CloseTop()
        {
            Close(Top);
        }

        public void CloseAll()
        {
            while (m_Stack.Count > 0)
            {
                Popup top = m_Stack[m_Stack.Count - 1];
                m_Stack.RemoveAt(m_Stack.Count - 1);
                if (top != null)
                {
                    top.CloseImmediate();
                }
            }

            foreach (Popup popup in m_Instances.Values)
            {
                if (popup != null && popup.gameObject.activeSelf)
                {
                    popup.CloseImmediate();
                }
            }

            m_Root.Canvas.enabled = false;
        }

        public bool IsOpen<T>() where T : Popup
        {
            return m_Instances.TryGetValue(typeof(T), out Popup popup) && popup != null && popup.IsOpen;
        }

        public void Dispose()
        {
            foreach (Popup popup in m_Instances.Values)
            {
                if (popup != null)
                {
                    popup.Closed -= m_OnClosed;
                    popup.Hidden -= m_OnHidden;
                }
            }

            m_Instances.Clear();
            m_Stack.Clear();
        }

        private Popup GetOrCreate(Type popupType)
        {
            if (m_Instances.TryGetValue(popupType, out Popup existing) && existing != null)
            {
                return existing;
            }

            if (!m_Catalog.TryGetPrefab(popupType, out Popup prefab) || prefab == null)
            {
                return null;
            }

            Popup created = m_Resolver.Instantiate(prefab, m_Root.Content);
            created.Closed += m_OnClosed;
            created.Hidden += m_OnHidden;
            m_Instances[popupType] = created;
            return created;
        }

        private void OnPopupClosed(Popup popup)
        {
            bool wasTop = Top == popup;
            m_Stack.Remove(popup);
            Popup newTop = Top;
            if (wasTop && newTop != null)
            {
                newTop.Reveal();
            }
        }

        private void OnPopupHidden(Popup popup)
        {
            foreach (Popup instance in m_Instances.Values)
            {
                if (instance != null && instance.gameObject.activeSelf)
                {
                    return;
                }
            }

            m_Root.Canvas.enabled = false;
        }
    }
}
