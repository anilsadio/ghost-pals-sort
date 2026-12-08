using GhostPalsSort.Config.Levels;
using UnityEditor;
using UnityEngine;

namespace GhostPalsSort.Editor.LevelEditor
{
    // Roster on the left; on the right the level settings, brush, selection, board and validation. Every edit is
    // saved to the asset as soon as no drag is in progress.
    public sealed class LevelEditorWindow : EditorWindow
    {
        private const float k_RosterWidth = 210f;
        private const float k_ValidationHeight = 130f;
        private const float k_BoardMinSize = 200f;
        private const float k_SectionGap = 2f;
        private static readonly Vector2 s_MinWindowSize = new Vector2(960f, 720f);

        private readonly LevelEditorState m_State = new();

        private LevelDefinition m_Level;
        private RosterPanel m_Roster;
        private LevelHeaderPanel m_Header;
        private BrushPanel m_Brush;
        private SelectionPanel m_Selection;
        private LevelCanvasDrawer m_Canvas;
        private ValidationPanel m_Validation;
        private int m_LastNotifiedVersion;
        private int m_LastContentVersion;
        private int m_LastSavedVersion;

        public LevelDefinition Level => m_Level;
        public LevelEditorState State => m_State;

        [MenuItem("GhostPalsSort/Level Editor")]
        public static void Open()
        {
            GetWindow<LevelEditorWindow>("Level Editor");
        }

        public void SetLevel(LevelDefinition level)
        {
            SaveIfNeeded();
            m_Level = level;
            m_State.LevelSO = level != null ? new SerializedObject(level) : null;
            m_State.ClearSelection();
            LevelEditorPrefs.LastLevelPath = level != null ? AssetDatabase.GetAssetPath(level) : string.Empty;
            m_LastContentVersion = m_State.ContentVersion;
            m_LastSavedVersion = m_State.Version;
            m_Validation.ClearSolve();
            m_Validation.Revalidate(m_Level);
            m_Canvas.FitToContent();
            Repaint();
        }

        private void OnEnable()
        {
            minSize = s_MinWindowSize;
            wantsMouseMove = true;
            m_State.ReloadAssets();
            LevelEditorPrefs.LoadBrush(m_State);
            var commands = new LevelEditCommands(m_State);
            var brushApplier = new BrushApplier(m_State, commands);
            m_Roster = new RosterPanel(SetLevel);
            m_Canvas = new LevelCanvasDrawer(m_State, commands, brushApplier, Repaint);
            m_Header = new LevelHeaderPanel(m_State, commands, m_Roster, m_Canvas.FitToContent, m_Canvas.NewShelfPosition);
            m_Brush = new BrushPanel(m_State);
            m_Selection = new SelectionPanel(m_State, commands, brushApplier);
            m_Validation = new ValidationPanel(m_State, m_Roster);
            Undo.undoRedoPerformed += OnUndoRedo;
            string path = LevelEditorPrefs.LastLevelPath;
            SetLevel(string.IsNullOrEmpty(path) ? null : AssetDatabase.LoadAssetAtPath<LevelDefinition>(path));
        }

        private void OnDisable()
        {
            SaveIfNeeded();
            LevelEditorPrefs.SaveBrush(m_State);
            m_Validation?.CancelSolve();
            Undo.undoRedoPerformed -= OnUndoRedo;
        }

        private void OnProjectChange()
        {
            m_Roster?.Refresh();
            Repaint();
        }

        private void OnInspectorUpdate()
        {
            if (m_Validation != null && m_Validation.Poll())
            {
                Repaint();
            }
        }

        private void OnUndoRedo()
        {
            if (HasLevel())
            {
                m_State.LevelSO.Update();
                m_State.ClampSelection();
                m_State.MarkModified();
            }

            Repaint();
        }

        private bool HasLevel()
        {
            return m_Level != null && m_State.LevelSO != null && m_State.LevelSO.targetObject != null;
        }

        private void OnGUI()
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                m_Roster.Draw(m_Level, k_RosterWidth);
                using (new EditorGUILayout.VerticalScope())
                {
                    if (!HasLevel())
                    {
                        EditorGUILayout.HelpBox("Select a level on the left, or add a new one.", MessageType.Info);
                        return;
                    }

                    m_State.LevelSO.Update();
                    m_State.ClampSelection();
                    m_Header.Draw(m_Level);
                    m_Brush.Draw();
                    GUILayout.Space(k_SectionGap);
                    m_Selection.Draw();
                    Rect board = GUILayoutUtility.GetRect(k_BoardMinSize, k_BoardMinSize, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
                    m_Canvas.Draw(board);
                    using (new EditorGUILayout.VerticalScope(GUILayout.Height(k_ValidationHeight)))
                    {
                        m_Validation.Draw(m_Level);
                    }
                }
            }

            AfterEdits();
        }

        private void AfterEdits()
        {
            if (!HasLevel())
            {
                return;
            }

            if (m_State.Version != m_LastNotifiedVersion)
            {
                m_LastNotifiedVersion = m_State.Version;
                if (m_State.ContentVersion != m_LastContentVersion)
                {
                    m_LastContentVersion = m_State.ContentVersion;
                    m_Validation.ClearSolve();
                }

                m_Validation.Revalidate(m_Level);
                Repaint();
            }

            // Not while a tube is being dragged: that would write the asset every frame.
            if (GUIUtility.hotControl == 0)
            {
                SaveIfNeeded();
            }
        }

        private void SaveIfNeeded()
        {
            if (m_Level == null || m_State.Version == m_LastSavedVersion)
            {
                return;
            }

            m_LastSavedVersion = m_State.Version;
            EditorUtility.SetDirty(m_Level);
            AssetDatabase.SaveAssetIfDirty(m_Level);
        }
    }
}
