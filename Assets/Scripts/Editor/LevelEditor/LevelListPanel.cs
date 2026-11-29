using System;
using GhostPalsSort.Config.Levels;
using UnityEditor;
using UnityEngine;

namespace GhostPalsSort.Editor.LevelEditor
{
    public sealed class LevelListPanel
    {
        private const string k_SequencePath = "Assets/Data/Levels/LevelSequence.asset";
        private const string k_LevelFolder = "Assets/Data/Levels";
        private const string k_LevelsProperty = "m_Levels";

        private readonly Action<LevelDefinition> m_OnOpen;

        private LevelSequence m_Sequence;
        private SerializedObject m_SequenceSO;
        private Vector2 m_Scroll;

        public LevelListPanel(Action<LevelDefinition> onOpen)
        {
            m_OnOpen = onOpen;
        }

        public LevelSequence Sequence
        {
            get
            {
                EnsureSequence();
                return m_Sequence;
            }
        }

        public int IndexOf(LevelDefinition level)
        {
            EnsureSequence();
            if (m_Sequence == null || level == null)
            {
                return -1;
            }

            for (int levelIndex = 0; levelIndex < m_Sequence.Count; levelIndex++)
            {
                if (m_Sequence.Get(levelIndex) == level)
                {
                    return levelIndex;
                }
            }

            return -1;
        }

        public void Draw(LevelDefinition current)
        {
            EnsureSequence();
            if (m_Sequence == null)
            {
                GUILayout.Label("Levels", EditorStyles.boldLabel);
                EditorGUILayout.HelpBox($"LevelSequence not found at {k_SequencePath}", MessageType.Warning);
                return;
            }

            m_SequenceSO.Update();
            SerializedProperty levels = m_SequenceSO.FindProperty(k_LevelsProperty);
            GUILayout.Label($"Levels ({levels.arraySize})", EditorStyles.boldLabel);
            int currentIndex = IndexOf(current);
            m_Scroll = EditorGUILayout.BeginScrollView(m_Scroll);
            for (int levelIndex = 0; levelIndex < levels.arraySize; levelIndex++)
            {
                DrawRow(levels, levelIndex, levelIndex == currentIndex);
            }

            EditorGUILayout.EndScrollView();
            DrawButtons(levels, current, currentIndex);
        }

        private void EnsureSequence()
        {
            if (m_Sequence != null)
            {
                return;
            }

            m_Sequence = AssetDatabase.LoadAssetAtPath<LevelSequence>(k_SequencePath);
            m_SequenceSO = m_Sequence != null ? new SerializedObject(m_Sequence) : null;
        }

        private void DrawRow(SerializedProperty levels, int levelIndex, bool selected)
        {
            var level = levels.GetArrayElementAtIndex(levelIndex).objectReferenceValue as LevelDefinition;
            string label = $"{levelIndex + 1}  {(level != null ? level.name : "(missing)")}";
            GUIStyle style = selected ? EditorStyles.toolbarButton : EditorStyles.miniButton;
            if (GUILayout.Button(label, style) && level != null)
            {
                m_OnOpen(level);
            }
        }

        private void DrawButtons(SerializedProperty levels, LevelDefinition current, int currentIndex)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                using (new EditorGUI.DisabledScope(currentIndex <= 0))
                {
                    if (GUILayout.Button("Up"))
                    {
                        MoveLevel(levels, currentIndex, currentIndex - 1);
                    }
                }

                using (new EditorGUI.DisabledScope(currentIndex < 0 || currentIndex >= levels.arraySize - 1))
                {
                    if (GUILayout.Button("Down"))
                    {
                        MoveLevel(levels, currentIndex, currentIndex + 1);
                    }
                }
            }

            if (GUILayout.Button("Add new level"))
            {
                CreateLevel(levels, currentIndex);
            }

            using (new EditorGUI.DisabledScope(current == null))
            {
                if (GUILayout.Button("Duplicate"))
                {
                    DuplicateLevel(levels, current, currentIndex);
                }

                if (GUILayout.Button("Remove from sequence"))
                {
                    DeleteLevel(levels, current, currentIndex);
                }

                if (GUILayout.Button("Open asset"))
                {
                    Selection.activeObject = current;
                    EditorGUIUtility.PingObject(current);
                }
            }
        }

        private void CreateLevel(SerializedProperty levels, int currentIndex)
        {
            string path = AssetDatabase.GenerateUniqueAssetPath($"{k_LevelFolder}/Level_{levels.arraySize + 1:000}.asset");
            var level = ScriptableObject.CreateInstance<LevelDefinition>();
            var created = new SerializedObject(level);
            created.FindProperty(LevelEditorState.k_IdPath).stringValue = System.IO.Path.GetFileNameWithoutExtension(path);
            created.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.CreateAsset(level, path);
            Undo.RegisterCreatedObjectUndo(level, "Create Level");
            AppendToSequence(levels, currentIndex < 0 ? levels.arraySize : currentIndex + 1, level);
            m_OnOpen(level);
        }

        private void DuplicateLevel(SerializedProperty levels, LevelDefinition current, int currentIndex)
        {
            string source = AssetDatabase.GetAssetPath(current);
            string path = AssetDatabase.GenerateUniqueAssetPath($"{k_LevelFolder}/{current.name}_Copy.asset");
            if (!AssetDatabase.CopyAsset(source, path))
            {
                return;
            }

            var copy = AssetDatabase.LoadAssetAtPath<LevelDefinition>(path);
            var copySO = new SerializedObject(copy);
            copySO.FindProperty(LevelEditorState.k_IdPath).stringValue = copy.name;
            copySO.ApplyModifiedPropertiesWithoutUndo();
            AppendToSequence(levels, currentIndex < 0 ? levels.arraySize : currentIndex + 1, copy);
            m_OnOpen(copy);
        }

        private void DeleteLevel(SerializedProperty levels, LevelDefinition current, int currentIndex)
        {
            if (!EditorUtility.DisplayDialog("Delete level", $"Remove '{current.name}' from the sequence?", "Remove", "Cancel"))
            {
                return;
            }

            if (currentIndex >= 0)
            {
                levels.GetArrayElementAtIndex(currentIndex).objectReferenceValue = null;
                levels.DeleteArrayElementAtIndex(currentIndex);
                m_SequenceSO.ApplyModifiedProperties();
                EditorUtility.SetDirty(m_Sequence);
            }

            if (EditorUtility.DisplayDialog("Delete asset", $"Also delete the asset '{current.name}' from disk?", "Delete asset", "Keep"))
            {
                AssetDatabase.DeleteAsset(AssetDatabase.GetAssetPath(current));
            }

            AssetDatabase.SaveAssets();
            int next = Mathf.Min(Mathf.Max(currentIndex, 0), levels.arraySize - 1);
            m_OnOpen(next >= 0 ? levels.GetArrayElementAtIndex(next).objectReferenceValue as LevelDefinition : null);
        }

        private void MoveLevel(SerializedProperty levels, int from, int to)
        {
            levels.MoveArrayElement(from, to);
            m_SequenceSO.ApplyModifiedProperties();
            EditorUtility.SetDirty(m_Sequence);
            AssetDatabase.SaveAssets();
        }

        private void AppendToSequence(SerializedProperty levels, int index, LevelDefinition level)
        {
            levels.InsertArrayElementAtIndex(index);
            levels.GetArrayElementAtIndex(index).objectReferenceValue = level;
            m_SequenceSO.ApplyModifiedProperties();
            EditorUtility.SetDirty(m_Sequence);
            AssetDatabase.SaveAssets();
        }
    }
}
