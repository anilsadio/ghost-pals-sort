using System;
using GhostPalsSort.Config;
using GhostPalsSort.Logic.Model;
using GhostPalsSort.Presentation.Layout;
using UnityEditor;
using UnityEngine;

namespace GhostPalsSort.Editor.LevelEditor
{
    // Where the phone screen lands in level (board) space once the game fits the board, using the same
    // BoardLayout.FitBoard as the runtime BoardFitter. The editor draws this instead of a fixed frame.
    public sealed class RuntimeFrame
    {
        // Game.unity Main Camera: orthographic size 7 at the origin.
        private const float k_CameraHalfHeight = 7f;
        private const float k_ScreenAspect = 9f / 19.5f;

        // iPhone portrait safe area (points of an 852 pt tall screen): notch on top, home indicator below.
        private const float k_SafeTopFraction = 59f / 852f;
        private const float k_SafeBottomFraction = 34f / 852f;

        // BoardLayoutConfig defaults, used only when the asset is missing.
        private const float k_DefaultSidePadding = 0.35f;
        private const float k_DefaultHudFraction = 0.12f;
        private const float k_DefaultMinScale = 0.5f;

        private Vector2[] m_Positions = new Vector2[16];
        private int[] m_Capacities = new int[16];
        private bool[] m_IsGiver = new bool[16];
        private Vector2[] m_ShelfPositions = new Vector2[8];

        public Rect Screen { get; private set; }
        public Rect Safe { get; private set; }
        public Rect HudTop { get; private set; }
        public Rect HudBottom { get; private set; }
        public float Scale { get; private set; }

        // Fits the level's tubes, plus the extra tube at its spot when withExtraTube is set. False when there are no tubes.
        public bool Compute(LevelEditorState state, bool withExtraTube)
        {
            int count = state.TubeCount + (withExtraTube ? 1 : 0);
            if (state.TubeCount == 0)
            {
                return false;
            }

            if (m_Positions.Length < count)
            {
                m_Positions = new Vector2[count * 2];
                m_Capacities = new int[count * 2];
                m_IsGiver = new bool[count * 2];
            }

            for (int tubeIndex = 0; tubeIndex < state.TubeCount; tubeIndex++)
            {
                SerializedProperty tube = state.GetTube(tubeIndex);
                m_Positions[tubeIndex] = LevelEdits.Position(tube);
                m_Capacities[tubeIndex] = LevelEdits.Capacity(tube);
                m_IsGiver[tubeIndex] = LevelEdits.Kind(tube) == TubeKind.Giver;
            }

            if (withExtraTube)
            {
                m_Positions[count - 1] = state.LevelSO.FindProperty(LevelEditorState.k_ExtraSpotPath).vector2Value;
                m_Capacities[count - 1] = state.TargetCapacity;
                m_IsGiver[count - 1] = false;
            }

            SerializedProperty shelves = state.LevelSO.FindProperty(LevelEditorState.k_ShelvesPath);
            int shelfCount = shelves != null ? shelves.arraySize : 0;
            if (m_ShelfPositions.Length < shelfCount)
            {
                m_ShelfPositions = new Vector2[shelfCount * 2];
            }

            for (int shelfIndex = 0; shelfIndex < shelfCount; shelfIndex++)
            {
                m_ShelfPositions[shelfIndex] = shelves.GetArrayElementAtIndex(shelfIndex).vector2Value;
            }

            BoardLayoutConfig giverLayout = state.Layout;
            LayoutMetrics metrics = giverLayout != null
                ? BoardLayout.Metrics(state.TubeWidth, state.SlotHeight, state.BaseHeight, state.RimHeight,
                    giverLayout.GiverWidthRatio, giverLayout.GiverSlotY)
                : BoardLayout.Metrics(state.TubeWidth, state.SlotHeight, state.BaseHeight, state.RimHeight);
            Rect bounds = BoardLayout.BoardBounds(
                new ReadOnlySpan<Vector2>(m_Positions, 0, count),
                new ReadOnlySpan<int>(m_Capacities, 0, count),
                new ReadOnlySpan<bool>(m_IsGiver, 0, count),
                metrics,
                new ReadOnlySpan<Vector2>(m_ShelfPositions, 0, shelfCount),
                state.ShelfWidthRatio);

            float halfWidth = k_CameraHalfHeight * k_ScreenAspect;
            var screenWorld = Rect.MinMaxRect(-halfWidth, -k_CameraHalfHeight, halfWidth, k_CameraHalfHeight);
            float screenHeight = screenWorld.height;
            var safeWorld = Rect.MinMaxRect(screenWorld.xMin, screenWorld.yMin + screenHeight * k_SafeBottomFraction,
                screenWorld.xMax, screenWorld.yMax - screenHeight * k_SafeTopFraction);

            BoardLayoutConfig layout = state.Layout;
            float hudTopFraction = layout != null ? layout.HudTopMarginFraction : k_DefaultHudFraction;
            float hudBottomFraction = layout != null ? layout.HudBottomMarginFraction : k_DefaultHudFraction;
            FitResult fit = BoardLayout.FitBoard(bounds, safeWorld,
                layout != null ? layout.SidePadding : k_DefaultSidePadding,
                hudTopFraction, hudBottomFraction,
                layout != null ? layout.MinBoardScale : k_DefaultMinScale);

            Scale = fit.Scale;
            Screen = ToBoard(screenWorld, fit);
            Safe = ToBoard(safeWorld, fit);
            float hudTop = Safe.height * hudTopFraction;
            float hudBottom = Safe.height * hudBottomFraction;
            HudTop = Rect.MinMaxRect(Safe.xMin, Safe.yMax - hudTop, Safe.xMax, Safe.yMax);
            HudBottom = Rect.MinMaxRect(Safe.xMin, Safe.yMin, Safe.xMax, Safe.yMin + hudBottom);
            return true;
        }

        // A world-space rect back in board space: the game draws board point p at offset + p * scale.
        private static Rect ToBoard(Rect world, FitResult fit)
        {
            Vector2 min = (world.min - fit.Offset) / fit.Scale;
            return new Rect(min, world.size / fit.Scale);
        }
    }
}
