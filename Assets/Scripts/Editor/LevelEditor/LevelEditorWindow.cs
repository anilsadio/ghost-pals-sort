using GhostPalsSort.Config.Levels;
using GhostPalsSort.Logic.Model;
using GhostPalsSort.Logic.Validation;
using GhostPalsSort.Presentation.Layout;
using UnityEditor;
using UnityEngine;

namespace GhostPalsSort.Editor.LevelEditor
{
    // Roster on the left; on the right the level settings, brush, selection, board and validation. Every edit is
    // saved to the asset as soon as no drag is in progress.
    public sealed class LevelEditorWindow : EditorWindow
    {
        private const string k_LastLevelPref = "GhostPalsSort.LevelEditor.LastLevel";
        private const string k_BrushColorPref = "GhostPalsSort.LevelEditor.BrushColor";
        private const string k_BrushToolPref = "GhostPalsSort.LevelEditor.BrushTool";
        private const float k_RosterWidth = 210f;
        private const float k_ValidationHeight = 130f;

        private readonly LevelEditorState m_State = new();

        private LevelDefinition m_Level;
        private RosterPanel m_Roster;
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
            EditorPrefs.SetString(k_LastLevelPref, level != null ? AssetDatabase.GetAssetPath(level) : string.Empty);
            m_LastContentVersion = m_State.ContentVersion;
            m_LastSavedVersion = m_State.Version;
            m_Validation.ClearSolve();
            m_Validation.Revalidate(m_Level);
            m_Canvas.FitToContent();
            Repaint();
        }

        private void OnEnable()
        {
            minSize = new Vector2(960f, 720f);
            wantsMouseMove = true;
            m_State.ReloadAssets();
            m_State.BrushColor = (PalColor)EditorPrefs.GetInt(k_BrushColorPref, (int)PalColor.Red);
            var tool = (BrushTool)EditorPrefs.GetInt(k_BrushToolPref, (int)BrushTool.Paint);
            m_State.Tool = System.Enum.IsDefined(typeof(BrushTool), tool) ? tool : BrushTool.Paint;
            m_Roster = new RosterPanel(SetLevel);
            m_Brush = new BrushPanel(m_State);
            m_Selection = new SelectionPanel(m_State);
            m_Canvas = new LevelCanvasDrawer(m_State, Repaint);
            m_Validation = new ValidationPanel(m_State, m_Roster);
            Undo.undoRedoPerformed += OnUndoRedo;
            string path = EditorPrefs.GetString(k_LastLevelPref, string.Empty);
            SetLevel(string.IsNullOrEmpty(path) ? null : AssetDatabase.LoadAssetAtPath<LevelDefinition>(path));
        }

        private void OnDisable()
        {
            SaveIfNeeded();
            EditorPrefs.SetInt(k_BrushColorPref, (int)m_State.BrushColor);
            EditorPrefs.SetInt(k_BrushToolPref, (int)m_State.Tool);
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
                m_State.Version++;
                m_State.ContentVersion++;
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
                    DrawHeader();
                    m_Brush.Draw();
                    GUILayout.Space(2f);
                    m_Selection.Draw();
                    Rect board = GUILayoutUtility.GetRect(200f, 200f, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
                    m_Canvas.Draw(board);
                    using (new EditorGUILayout.VerticalScope(GUILayout.Height(k_ValidationHeight)))
                    {
                        m_Validation.Draw(m_Level);
                    }
                }
            }

            AfterEdits();
        }

        private void DrawHeader()
        {
            int rosterIndex = m_Roster.IndexOf(m_Level);
            string where = rosterIndex >= 0 ? $"(roster #{rosterIndex + 1})" : "(not in roster)";
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label($"{m_Level.name}  {where}", EditorStyles.boldLabel);
                GUILayout.FlexibleSpace();
                m_State.SnapEnabled = GUILayout.Toggle(m_State.SnapEnabled, "Snap 0.25", EditorStyles.miniButtonLeft, GUILayout.Width(80f));
                if (GUILayout.Button("Fit view", EditorStyles.miniButtonRight, GUILayout.Width(80f)))
                {
                    m_Canvas.FitToContent();
                }
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                SerializedProperty id = m_State.LevelSO.FindProperty(LevelEditorState.k_IdPath);
                GUILayout.Label("Id", GUILayout.Width(18f));
                EditorGUI.BeginChangeCheck();
                string typedId = EditorGUILayout.DelayedTextField(id.stringValue, GUILayout.Width(140f));
                if (EditorGUI.EndChangeCheck())
                {
                    id.stringValue = typedId;
                    LevelEdits.Commit(m_State, false);
                }

                GUILayout.Space(12f);
                GUILayout.Label(new GUIContent("Target capacity", "Ghosts per color and size of every normal tube."), GUILayout.Width(100f));
                int capacity = m_State.TargetCapacity;
                int picked = EditorGUILayout.IntSlider(capacity, LevelValidator.k_MinTargetCapacity, LevelValidator.k_MaxTargetCapacity, GUILayout.Width(200f));
                if (picked != capacity)
                {
                    LevelEdits.SetTargetCapacity(m_State, picked);
                }

                GUILayout.Space(12f);
                GUILayout.Label($"Tubes ({m_State.TubeCount})", GUILayout.Width(64f));
                if (GUILayout.Button("➕ Tube", EditorStyles.miniButtonLeft, GUILayout.Width(70f)))
                {
                    LevelEdits.AddTube(m_State, TubeKind.Target);
                }

                if (GUILayout.Button("➕ Reserve", EditorStyles.miniButtonMid, GUILayout.Width(80f)))
                {
                    LevelEdits.AddTube(m_State, TubeKind.Reserve);
                }

                if (GUILayout.Button("➕ Giver", EditorStyles.miniButtonRight, GUILayout.Width(70f)))
                {
                    LevelEdits.AddTube(m_State, TubeKind.Giver);
                }

                GUILayout.Space(12f);
                GUILayout.Label($"Shelves ({m_State.ShelfCount})", GUILayout.Width(80f));
                using (new EditorGUI.DisabledScope(m_State.ShelfCount >= BoardLayout.k_MaxShelves))
                {
                    if (GUILayout.Button("+ Shelf", EditorStyles.miniButton, GUILayout.Width(70f)))
                    {
                        LevelEdits.AddShelf(m_State, m_Canvas.NewShelfPosition());
                        GUIUtility.ExitGUI();
                    }
                }

                GUILayout.FlexibleSpace();
            }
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
