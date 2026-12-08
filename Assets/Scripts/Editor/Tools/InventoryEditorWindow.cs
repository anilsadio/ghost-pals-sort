using System.Collections.Generic;
using GhostPalsSort.App.Scopes;
using GhostPalsSort.App.Services;
using GhostPalsSort.Config.Inventory;
using GhostPalsSort.Logic.Services;
using UnityEditor;
using UnityEngine;
using VContainer;

namespace GhostPalsSort.Editor.Tools
{
    /// <summary>
    /// Designer window for the booster inventory. Outside play mode it edits the PlayerPrefs save; in play mode it
    /// goes through the live inventory service so the HUD follows.
    /// </summary>
    public sealed class InventoryEditorWindow : EditorWindow
    {
        private const int k_AddStep = 5;

        private InventoryItemCatalog m_Catalog;
        private IInventoryService m_Service;
        private bool m_LiveService;
        private readonly Dictionary<InventoryItemType, int> m_Pending = new();

        [MenuItem("GhostPalsSort/Inventory Editor")]
        public static void Open()
        {
            GetWindow<InventoryEditorWindow>("Inventory Editor");
        }

        private void OnEnable()
        {
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
        }

        private void OnDisable()
        {
            EditorApplication.playModeStateChanged -= OnPlayModeChanged;
        }

        private void OnPlayModeChanged(PlayModeStateChange change)
        {
            m_Service = null;
            m_Catalog = null;
            Repaint();
        }

        private void OnInspectorUpdate()
        {
            Repaint();
        }

        private void OnGUI()
        {
            if (!Resolve())
            {
                EditorGUILayout.HelpBox(
                    "No InventoryItemCatalog asset found, or the game is starting up. Create one in Data/Config/Inventory.",
                    MessageType.Warning);
                return;
            }

            EditorGUILayout.LabelField(
                m_LiveService ? "Play mode: live inventory" : "Edit mode: saved inventory (PlayerPrefs)",
                EditorStyles.boldLabel);
            if (m_Service == null)
            {
                EditorGUILayout.HelpBox(
                    "No save - first launch will grant start amounts. Editing an amount creates the save.",
                    MessageType.Info);
            }

            for (int itemIndex = 0; itemIndex < m_Catalog.Items.Count; itemIndex++)
            {
                InventoryItemInfo info = m_Catalog.Items[itemIndex];
                if (info != null)
                {
                    DrawItem(info);
                }
            }

            EditorGUILayout.Space();
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Reset To Start Amounts"))
                {
                    ResetToStart();
                }

                if (GUILayout.Button("Clear Save"))
                {
                    ClearSave();
                }
            }
        }

        private void DrawItem(InventoryItemInfo info)
        {
            int amount = m_Service != null ? m_Service.GetAmount(info.Type) : info.StartAmount;
            m_Pending.TryGetValue(info.Type, out int pending);
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label(info.DisplayName, GUILayout.Width(110f));
                GUILayout.Label(amount.ToString(), EditorStyles.boldLabel, GUILayout.Width(50f));
                m_Pending[info.Type] = EditorGUILayout.IntField(pending, GUILayout.Width(60f));
                if (GUILayout.Button("Set", GUILayout.Width(45f)))
                {
                    Service().Set(info.Type, pending);
                }

                if (GUILayout.Button("Add", GUILayout.Width(45f)))
                {
                    Service().Add(info.Type, pending);
                }

                if (GUILayout.Button("+" + k_AddStep, GUILayout.Width(40f)))
                {
                    Service().Add(info.Type, k_AddStep);
                }
            }
        }

        // Edit mode has no service until the first edit: creating one writes the save (and grants start amounts).
        private IInventoryService Service()
        {
            if (m_Service == null)
            {
                m_Service = new PlayerPrefsInventoryService(m_Catalog, null);
            }

            return m_Service;
        }

        private void ResetToStart()
        {
            for (int itemIndex = 0; itemIndex < m_Catalog.Items.Count; itemIndex++)
            {
                InventoryItemInfo info = m_Catalog.Items[itemIndex];
                if (info != null)
                {
                    Service().Set(info.Type, info.StartAmount);
                }
            }
        }

        // Deleting the save makes the next launch grant the start amounts again; in play mode the live amounts stay.
        private void ClearSave()
        {
            PlayerPrefs.DeleteKey(PlayerPrefsInventoryService.SaveKey);
            PlayerPrefs.Save();
            if (!m_LiveService)
            {
                m_Service = null;
            }
        }

        private bool Resolve()
        {
            if (m_Catalog != null && (m_Service != null || !m_LiveService))
            {
                return true;
            }

            if (Application.isPlaying)
            {
                RootLifetimeScope root = FindAnyObjectByType<RootLifetimeScope>();
                if (root == null || root.Container == null)
                {
                    return false;
                }

                m_Service = root.Container.Resolve<IInventoryService>();
                m_Catalog = root.Container.Resolve<InventoryItemCatalog>();
                m_LiveService = true;
                return true;
            }

            string[] guids = AssetDatabase.FindAssets("t:InventoryItemCatalog");
            if (guids.Length == 0)
            {
                return false;
            }

            m_Catalog = AssetDatabase.LoadAssetAtPath<InventoryItemCatalog>(AssetDatabase.GUIDToAssetPath(guids[0]));
            m_LiveService = false;
            m_Service = PlayerPrefs.HasKey(PlayerPrefsInventoryService.SaveKey)
                ? new PlayerPrefsInventoryService(m_Catalog, null)
                : null;
            return true;
        }
    }
}
