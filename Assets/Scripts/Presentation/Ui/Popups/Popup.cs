using System;
using UnityEngine;

namespace GhostPalsSort.Presentation.Ui.Popups
{
    // Base of every popup. Created once by PopupService from its catalog prefab, then reused; inactive while hidden.
    public abstract class Popup : MonoBehaviour
    {
        [SerializeField] protected PopupView m_Popup;

        private bool m_Concealed;

        public bool IsOpen { get; private set; }

        public virtual bool HidesPreviousOnShow => false;

        public event Action<Popup> Closed;

        public event Action<Popup> Hidden;

        protected virtual void Awake()
        {
            m_Popup.Hidden += OnViewHidden;
        }

        protected virtual void OnDestroy()
        {
            if (m_Popup != null)
            {
                m_Popup.Hidden -= OnViewHidden;
            }

            Closed = null;
            Hidden = null;
        }

        public void Open(float delay)
        {
            if (IsOpen && !m_Concealed)
            {
                return;
            }

            m_Concealed = false;
            gameObject.SetActive(true);
            if (!IsOpen)
            {
                IsOpen = true;
                OnOpening();
            }

            m_Popup.Show(delay);
        }

        public void Close()
        {
            if (!IsOpen)
            {
                return;
            }

            MarkClosed();
            if (m_Popup.IsShown && gameObject.activeSelf)
            {
                m_Popup.Hide();
            }
            else
            {
                Deactivate();
            }
        }

        public void CloseImmediate()
        {
            if (IsOpen)
            {
                MarkClosed();
            }

            m_Popup.HideImmediate();
            Deactivate();
        }

        // Hidden without closing, because a popup shown above it hides the one below.
        public void Conceal()
        {
            if (!IsOpen)
            {
                return;
            }

            m_Concealed = true;
            m_Popup.HideImmediate();
            gameObject.SetActive(false);
        }

        // Shown again once the popup above it closed; does nothing unless it was concealed.
        public void Reveal()
        {
            if (!m_Concealed)
            {
                return;
            }

            m_Concealed = false;
            gameObject.SetActive(true);
            m_Popup.Show(0f);
        }

        protected virtual void OnOpening()
        {
        }

        protected virtual void OnClosed()
        {
        }

        private void MarkClosed()
        {
            IsOpen = false;
            m_Concealed = false;
            OnClosed();
            Closed?.Invoke(this);
        }

        private void OnViewHidden()
        {
            if (!IsOpen)
            {
                Deactivate();
            }
        }

        private void Deactivate()
        {
            gameObject.SetActive(false);
            Hidden?.Invoke(this);
        }
    }
}
