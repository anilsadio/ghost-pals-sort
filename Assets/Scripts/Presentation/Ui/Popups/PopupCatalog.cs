using System;
using System.Collections.Generic;
using UnityEngine;

namespace GhostPalsSort.Presentation.Ui.Popups
{
    [CreateAssetMenu(menuName = "GhostPalsSort/PopupCatalog", fileName = "PopupCatalog")]
    public sealed class PopupCatalog : ScriptableObject
    {
        [SerializeField] private PopupInfo[] m_Popups = new PopupInfo[0];

        public bool TryGetPrefab(Type popupType, out Popup prefab)
        {
            for (int infoIndex = 0; infoIndex < m_Popups.Length; infoIndex++)
            {
                PopupInfo info = m_Popups[infoIndex];
                if (info != null && info.PopupType == popupType)
                {
                    prefab = info.Prefab;
                    return true;
                }
            }

            Debug.LogError("[PopupCatalog] No popup registered for " + popupType.Name + ".", this);
            prefab = null;
            return false;
        }

        public void CollectProblems(List<string> problems)
        {
            for (int infoIndex = 0; infoIndex < m_Popups.Length; infoIndex++)
            {
                Type popupType = m_Popups[infoIndex] == null ? null : m_Popups[infoIndex].PopupType;
                if (popupType == null)
                {
                    problems.Add("Entry " + infoIndex + " has no popup prefab.");
                    continue;
                }

                for (int earlierIndex = 0; earlierIndex < infoIndex; earlierIndex++)
                {
                    if (m_Popups[earlierIndex] != null && m_Popups[earlierIndex].PopupType == popupType)
                    {
                        problems.Add("Entry " + infoIndex + " repeats " + popupType.Name + " (first at " + earlierIndex + ").");
                        break;
                    }
                }
            }
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            var problems = new List<string>();
            CollectProblems(problems);
            for (int problemIndex = 0; problemIndex < problems.Count; problemIndex++)
            {
                Debug.LogWarning("[PopupCatalog] " + problems[problemIndex], this);
            }
        }
#endif
    }
}
