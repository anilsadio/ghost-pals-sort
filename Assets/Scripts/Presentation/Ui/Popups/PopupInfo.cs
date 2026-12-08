using System;
using UnityEngine;

namespace GhostPalsSort.Presentation.Ui.Popups
{
    // One popup prefab. Holds no instance: PopupService owns the created popups.
    [CreateAssetMenu(menuName = "GhostPalsSort/PopupInfo", fileName = "PopupInfo")]
    public sealed class PopupInfo : ScriptableObject
    {
        [SerializeField] private Popup m_Prefab;

        public Popup Prefab => m_Prefab;

        public Type PopupType => m_Prefab == null ? null : m_Prefab.GetType();
    }
}
