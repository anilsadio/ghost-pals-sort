using GhostPalsSort.Config.Levels;
using UnityEditor;
using UnityEngine;

namespace GhostPalsSort.Editor.LevelEditor
{
    public sealed partial class LevelEditorWindow : EditorWindow
    {
        private const string k_LastLevelPref = "GhostPalsSort.LevelEditor.LastLevel";
        private const float k_RightPanelWidth = 300f;

        private readonly LevelEditorState m_State = new();

        private LevelDefinition m_Level;
        private LevelCanvasDrawer m_Canvas;
        private TubeInspectorPanel m_Inspector;
        private int m_LastNotifiedVersion;
        private float m_LeftPanelWidth;
        private float m_BottomPanelHeight;

        public LevelDefinition Level => m_Level;
        public LevelEditorState State => m_State;

        [MenuItem("GhostPalsSort/Level Editor")]
        public static void Open()
        {
            GetWindow<LevelEditorWindow>("Level Editor");
        }

        public void SetLevel(LevelDefinition level)
        {
            m_Level = level;
            m_State.LevelSO = level != null ? new SerializedObject(level) : null;
            m_State.SelectedTube = -1;
            m_State.ExtraSpotSelected = false;
            string path = level != null ? AssetDatabase.GetAssetPath(level) : string.Empty;
            EditorPrefs.SetString(k_LastLevelPref, path);
            OnLevelChanged();
            Repaint();
        }

        partial void OnPanelsInit();
        partial void DrawLeftPanel();
        partial void DrawBottomPanel();
        partial void OnLevelChanged();
        partial void OnLevelModified();

        private void OnEnable()
        {
            minSize = new Vector2(900f, 560f);
            m_State.ReloadAssets();
            m_Canvas = new LevelCanvasDrawer(m_State);
            m_Inspector = new TubeInspectorPanel(m_State);
            Undo.undoRedoPerformed += OnUndoRedo;
            OnPanelsInit();
            string path = EditorPrefs.GetString(k_LastLevelPref, string.Empty);
            if (!string.IsNullOrEmpty(path))
            {
                SetLevel(AssetDatabase.LoadAssetAtPath<LevelDefinition>(path));
            }
        }

        private void OnDisable()
        {
            m_ValidationPanel?.CancelSolve();
            Undo.undoRedoPerformed -= OnUndoRedo;
        }

        private void OnUndoRedo()
        {
            if (m_State.LevelSO != null && m_State.LevelSO.targetObject != null)
            {
                m_State.LevelSO.Update();
                m_State.ClampSelection();
                m_State.Version++;
                m_State.ContentVersion++;
            }

            Repaint();
        }

        private void OnGUI()
        {
            DrawToolbar();
            EditorGUILayout.BeginHorizontal();
            DrawLeftColumn();
            if (m_State.LevelSO == null || m_State.LevelSO.targetObject == null)
            {
                EditorGUILayout.BeginVertical();
                EditorGUILayout.HelpBox("Select or add a level.", MessageType.Info);
                EditorGUILayout.EndVertical();
                EditorGUILayout.EndHorizontal();
                return;
            }

            m_State.LevelSO.Update();
            Rect canvasRect = GUILayoutUtility.GetRect(100f, 100f, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
            m_Canvas.Draw(canvasRect);
            m_Inspector.Draw(k_RightPanelWidth);
            EditorGUILayout.EndHorizontal();
            DrawBottomColumn();

            if (m_State.Version != m_LastNotifiedVersion)
            {
                m_LastNotifiedVersion = m_State.Version;
                OnLevelModified();
                Repaint();
            }
        }

        private void DrawToolbar()
        {
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
            EditorGUI.BeginChangeCheck();
            var picked = (LevelDefinition)EditorGUILayout.ObjectField(m_Level, typeof(LevelDefinition), false, GUILayout.Width(260f));
            if (EditorGUI.EndChangeCheck())
            {
                SetLevel(picked);
            }

            m_State.SnapEnabled = GUILayout.Toggle(m_State.SnapEnabled, "Snap 0.25", EditorStyles.toolbarButton, GUILayout.Width(80f));
            if (GUILayout.Button("Reset View", EditorStyles.toolbarButton, GUILayout.Width(80f)))
            {
                m_State.Pan = new Vector2(0f, 180f);
                m_State.Zoom = 60f;
            }

            GUILayout.FlexibleSpace();
            using (new EditorGUI.DisabledScope(m_Level == null))
            {
                if (GUILayout.Button("Save", EditorStyles.toolbarButton, GUILayout.Width(60f)))
                {
                    SaveLevel();
                }
            }

            EditorGUILayout.EndHorizontal();
        }

        private void SaveLevel()
        {
            m_ValidationPanel.Revalidate(m_Level);
            string summary = m_ValidationPanel.IssueSummary();
            if (summary != null && !EditorUtility.DisplayDialog("Level is invalid", summary, "Save anyway", "Cancel"))
            {
                return;
            }

            EditorUtility.SetDirty(m_Level);
            AssetDatabase.SaveAssets();
        }

        private void DrawLeftColumn()
        {
            if (m_LeftPanelWidth <= 0f)
            {
                return;
            }

            EditorGUILayout.BeginVertical(EditorStyles.helpBox, GUILayout.Width(m_LeftPanelWidth), GUILayout.ExpandHeight(true));
            DrawLeftPanel();
            EditorGUILayout.EndVertical();
        }

        private void DrawBottomColumn()
        {
            if (m_BottomPanelHeight <= 0f)
            {
                return;
            }

            EditorGUILayout.BeginVertical(GUILayout.Height(m_BottomPanelHeight));
            DrawBottomPanel();
            EditorGUILayout.EndVertical();
        }
    }
}
