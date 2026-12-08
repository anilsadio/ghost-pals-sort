using System;
using GhostPalsSort.Logic.Model;
using UnityEditor;

namespace GhostPalsSort.Editor.LevelEditor
{
    // The level editor's own EditorPrefs (the play override keys live in LevelOverrideKeys).
    public static class LevelEditorPrefs
    {
        private const string k_LastLevelKey = "GhostPalsSort.LevelEditor.LastLevel";
        private const string k_BrushColorKey = "GhostPalsSort.LevelEditor.BrushColor";
        private const string k_BrushToolKey = "GhostPalsSort.LevelEditor.BrushTool";

        public static string LastLevelPath
        {
            get => EditorPrefs.GetString(k_LastLevelKey, string.Empty);
            set => EditorPrefs.SetString(k_LastLevelKey, value ?? string.Empty);
        }

        public static void LoadBrush(LevelEditorState state)
        {
            state.BrushColor = (PalColor)EditorPrefs.GetInt(k_BrushColorKey, (int)PalColor.Red);
            var tool = (BrushTool)EditorPrefs.GetInt(k_BrushToolKey, (int)BrushTool.Paint);
            state.Tool = Enum.IsDefined(typeof(BrushTool), tool) ? tool : BrushTool.Paint;
        }

        public static void SaveBrush(LevelEditorState state)
        {
            EditorPrefs.SetInt(k_BrushColorKey, (int)state.BrushColor);
            EditorPrefs.SetInt(k_BrushToolKey, (int)state.Tool);
        }
    }
}
