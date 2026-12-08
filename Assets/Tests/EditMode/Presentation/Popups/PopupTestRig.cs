#if UNITY_EDITOR
using System.Collections.Generic;
using GhostPalsSort.Presentation.Ui;
using GhostPalsSort.Presentation.Ui.Popups;
using UnityEditor;
using UnityEngine;

namespace GhostPalsSort.Presentation.Tests.Popups
{
    // Builds popup "prefabs" (scene templates), PopupInfo / PopupCatalog assets and a popup root; destroys them all.
    public sealed class PopupTestRig
    {
        private readonly List<Object> m_Created = new();

        public T CreatePopupTemplate<T>() where T : Popup
        {
            var go = new GameObject(typeof(T).Name, typeof(RectTransform));
            m_Created.Add(go);
            var view = go.AddComponent<PopupView>();
            var popup = go.AddComponent<T>();

            var viewObject = new SerializedObject(view);
            viewObject.FindProperty("m_CanvasGroup").objectReferenceValue = go.GetComponent<CanvasGroup>();
            viewObject.FindProperty("m_Content").objectReferenceValue = go.GetComponent<RectTransform>();
            viewObject.ApplyModifiedPropertiesWithoutUndo();

            var popupObject = new SerializedObject(popup);
            popupObject.FindProperty("m_Popup").objectReferenceValue = view;
            popupObject.ApplyModifiedPropertiesWithoutUndo();
            return popup;
        }

        public PopupInfo CreateInfo(Popup prefab)
        {
            var info = ScriptableObject.CreateInstance<PopupInfo>();
            m_Created.Add(info);
            var infoObject = new SerializedObject(info);
            infoObject.FindProperty("m_Prefab").objectReferenceValue = prefab;
            infoObject.ApplyModifiedPropertiesWithoutUndo();
            return info;
        }

        public PopupCatalog CreateCatalog(params PopupInfo[] infos)
        {
            var catalog = ScriptableObject.CreateInstance<PopupCatalog>();
            m_Created.Add(catalog);
            var catalogObject = new SerializedObject(catalog);
            SerializedProperty entries = catalogObject.FindProperty("m_Popups");
            entries.arraySize = infos.Length;
            for (int infoIndex = 0; infoIndex < infos.Length; infoIndex++)
            {
                entries.GetArrayElementAtIndex(infoIndex).objectReferenceValue = infos[infoIndex];
            }

            catalogObject.ApplyModifiedPropertiesWithoutUndo();
            return catalog;
        }

        public PopupRoot CreateRoot()
        {
            var go = new GameObject("PopupCanvas", typeof(RectTransform), typeof(Canvas));
            m_Created.Add(go);
            var root = go.AddComponent<PopupRoot>();
            var rootObject = new SerializedObject(root);
            rootObject.FindProperty("m_Canvas").objectReferenceValue = go.GetComponent<Canvas>();
            rootObject.FindProperty("m_Content").objectReferenceValue = go.GetComponent<RectTransform>();
            rootObject.ApplyModifiedPropertiesWithoutUndo();
            go.GetComponent<Canvas>().enabled = false;
            return root;
        }

        public void DestroyAll()
        {
            for (int createdIndex = m_Created.Count - 1; createdIndex >= 0; createdIndex--)
            {
                if (m_Created[createdIndex] != null)
                {
                    Object.DestroyImmediate(m_Created[createdIndex]);
                }
            }

            m_Created.Clear();
        }
    }
}
#endif
