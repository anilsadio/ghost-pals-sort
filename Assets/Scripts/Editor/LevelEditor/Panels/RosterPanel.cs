using System;
using System.Collections.Generic;
using GhostPalsSort.Config.Levels;
using GhostPalsSort.Logic.Model;
using UnityEditor;
using UnityEngine;

namespace GhostPalsSort.Editor.LevelEditor
{
    // Left column: the roster (LevelSequence, in play order) and the level assets it does not list (test levels).
    public sealed class RosterPanel : IRosterQuery
    {
        private const string k_SequencePath = "Assets/Data/Levels/LevelSequence.asset";
        private const string k_LevelFolder = "Assets/Data/Levels";
        private const string k_LevelsProperty = "m_Levels";

        private readonly Action<LevelDefinition> m_OnOpen;
        private readonly List<LevelDefinition> m_Spares = new();

        private LevelSequence m_Sequence;
        private SerializedObject m_SequenceSO;
        private bool m_SparesDirty = true;
        private Vector2 m_Scroll;

        public RosterPanel(Action<LevelDefinition> onOpen)
        {
            m_OnOpen = onOpen;
        }

        public void Refresh()
        {
            m_SparesDirty = true;
            if (m_Sequence == null)
            {
                m_SequenceSO = null;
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

        public void Draw(LevelDefinition current, float width)
        {
            EnsureSequence();
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox, GUILayout.Width(width), GUILayout.ExpandHeight(true)))
            {
                if (m_Sequence == null)
                {
                    GUILayout.Label("📋 Roster", EditorStyles.boldLabel);
                    EditorGUILayout.HelpBox($"LevelSequence not found at {k_SequencePath}", MessageType.Warning);
                    return;
                }

                if (m_SparesDirty)
                {
                    FindSpares();
                }

                m_SequenceSO.Update();
                SerializedProperty levels = m_SequenceSO.FindProperty(k_LevelsProperty);
                int currentIndex = IndexOf(current);
                m_Scroll = EditorGUILayout.BeginScrollView(m_Scroll);
                GUILayout.Label($"📋 Roster ({levels.arraySize})", EditorStyles.boldLabel);
                for (int levelIndex = 0; levelIndex < levels.arraySize; levelIndex++)
                {
                    var level = levels.GetArrayElementAtIndex(levelIndex).objectReferenceValue as LevelDefinition;
                    string label = $"{levelIndex + 1}  {(level != null ? level.name + DifficultyTag(level) : "(missing)")}";
                    if (Row(label, levelIndex == currentIndex) && level != null)
                    {
                        m_OnOpen(level);
                    }
                }

                GUILayout.Space(4f);
                GUILayout.Label($"🧪 Not in roster ({m_Spares.Count})", EditorStyles.boldLabel);
                for (int spareIndex = 0; spareIndex < m_Spares.Count; spareIndex++)
                {
                    LevelDefinition spare = m_Spares[spareIndex];
                    if (spare != null && Row(spare.name + DifficultyTag(spare), spare == current))
                    {
                        m_OnOpen(spare);
                    }
                }

                EditorGUILayout.EndScrollView();
                DrawButtons(levels, current, currentIndex);
            }
        }

        private static string DifficultyTag(LevelDefinition level)
        {
            return level.Difficulty switch
            {
                LevelDifficulty.Hard => "  [H]",
                LevelDifficulty.SuperHard => "  [SH]",
                _ => string.Empty
            };
        }

        private static bool Row(string label, bool selected)
        {
            return GUILayout.Button(label, selected ? EditorStyles.toolbarButton : EditorStyles.miniButton);
        }

        private void EnsureSequence()
        {
            if (m_Sequence != null && m_SequenceSO != null)
            {
                return;
            }

            m_Sequence = AssetDatabase.LoadAssetAtPath<LevelSequence>(k_SequencePath);
            m_SequenceSO = m_Sequence != null ? new SerializedObject(m_Sequence) : null;
            m_SparesDirty = true;
        }

        private void FindSpares()
        {
            m_SparesDirty = false;
            m_Spares.Clear();
            string[] guids = AssetDatabase.FindAssets("t:" + nameof(LevelDefinition), new[] { k_LevelFolder });
            for (int guidIndex = 0; guidIndex < guids.Length; guidIndex++)
            {
                var level = AssetDatabase.LoadAssetAtPath<LevelDefinition>(AssetDatabase.GUIDToAssetPath(guids[guidIndex]));
                if (level != null && IndexOf(level) < 0)
                {
                    m_Spares.Add(level);
                }
            }

            m_Spares.Sort((left, right) => string.CompareOrdinal(left.name, right.name));
        }

        private void DrawButtons(SerializedProperty levels, LevelDefinition current, int currentIndex)
        {
            bool inRoster = currentIndex >= 0;
            bool isSpare = current != null && !inRoster;
            if (inRoster)
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    using (new EditorGUI.DisabledScope(currentIndex <= 0))
                    {
                        if (GUILayout.Button("⬆️ Up"))
                        {
                            Move(levels, currentIndex, currentIndex - 1);
                        }
                    }

                    using (new EditorGUI.DisabledScope(currentIndex >= levels.arraySize - 1))
                    {
                        if (GUILayout.Button("⬇️ Down"))
                        {
                            Move(levels, currentIndex, currentIndex + 1);
                        }
                    }
                }
            }

            if (isSpare && GUILayout.Button("➕ Add to roster"))
            {
                Insert(levels, levels.arraySize, current);
            }

            if (GUILayout.Button("🆕 Add new level"))
            {
                CreateLevel(levels, currentIndex);
            }

            using (new EditorGUI.DisabledScope(current == null))
            {
                if (GUILayout.Button("📄 Duplicate"))
                {
                    Duplicate(levels, current, currentIndex);
                }
            }

            if (inRoster && GUILayout.Button("➖ Remove from roster"))
            {
                RemoveFromRoster(levels, currentIndex);
            }

            if (isSpare && GUILayout.Button("🗑️ Delete asset"))
            {
                DeleteAsset(current);
            }

            using (new EditorGUI.DisabledScope(current == null))
            {
                if (GUILayout.Button("📂 Open asset"))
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
            created.FindProperty(LevelSchema.k_Id).stringValue = System.IO.Path.GetFileNameWithoutExtension(path);
            created.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.CreateAsset(level, path);
            AssetDatabase.SaveAssets();
            Insert(levels, currentIndex < 0 ? levels.arraySize : currentIndex + 1, level);
        }

        private void Duplicate(SerializedProperty levels, LevelDefinition current, int currentIndex)
        {
            string path = AssetDatabase.GenerateUniqueAssetPath($"{k_LevelFolder}/{current.name}_Copy.asset");
            if (!AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(current), path))
            {
                return;
            }

            var copy = AssetDatabase.LoadAssetAtPath<LevelDefinition>(path);
            var copySO = new SerializedObject(copy);
            copySO.FindProperty(LevelSchema.k_Id).stringValue = copy.name;
            copySO.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
            if (currentIndex >= 0)
            {
                Insert(levels, currentIndex + 1, copy);
                return;
            }

            m_SparesDirty = true;
            m_OnOpen(copy);
        }

        private void RemoveFromRoster(SerializedProperty levels, int currentIndex)
        {
            // The asset stays; it moves to "Not in roster".
            var level = levels.GetArrayElementAtIndex(currentIndex).objectReferenceValue as LevelDefinition;
            levels.GetArrayElementAtIndex(currentIndex).objectReferenceValue = null;
            levels.DeleteArrayElementAtIndex(currentIndex);
            Save();
            m_OnOpen(level);
        }

        private void DeleteAsset(LevelDefinition level)
        {
            if (!EditorUtility.DisplayDialog("Delete level", $"Delete the asset '{level.name}' from disk?", "Delete", "Cancel"))
            {
                return;
            }

            AssetDatabase.DeleteAsset(AssetDatabase.GetAssetPath(level));
            m_SparesDirty = true;
            m_OnOpen(null);
        }

        private void Move(SerializedProperty levels, int from, int to)
        {
            levels.MoveArrayElement(from, to);
            Save();
        }

        private void Insert(SerializedProperty levels, int index, LevelDefinition level)
        {
            levels.InsertArrayElementAtIndex(index);
            levels.GetArrayElementAtIndex(index).objectReferenceValue = level;
            Save();
            m_OnOpen(level);
        }

        private void Save()
        {
            m_SequenceSO.ApplyModifiedProperties();
            AssetDatabase.SaveAssetIfDirty(m_Sequence);
            m_SparesDirty = true;
        }
    }
}
