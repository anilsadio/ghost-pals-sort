using UnityEngine;

namespace GhostPalsSort.Config
{
    [CreateAssetMenu(menuName = "GhostPalsSort/BoardLayoutConfig", fileName = "BoardLayoutConfig")]
    public sealed class BoardLayoutConfig : ScriptableObject
    {
        [SerializeField, Min(0.01f)] private float m_SlotHeight = 0.55f;
        [SerializeField, Min(0.01f)] private float m_TubeWidth = 0.9f;
        [SerializeField, Min(0f)] private float m_TubeBaseHeight = 0.2f;
        [SerializeField, Min(0f)] private float m_TubeRimHeight = 0.15f;
        [SerializeField, Min(0.01f)] private float m_PalScale = 1f;
        [SerializeField, Range(0f, 0.5f)] private float m_HudTopMarginFraction = 0.12f;
        [SerializeField, Range(0f, 0.5f)] private float m_HudBottomMarginFraction = 0.12f;
        [SerializeField, Range(0.05f, 1f)] private float m_MinBoardScale = 0.5f;
        // Cap for boards with few tubes, so an early level is not blown up to fill the screen.
        [SerializeField, Range(1f, 3f)] private float m_MaxBoardScale = 1.6f;

        [SerializeField, Min(0f)] private float m_SidePadding = 0.35f;

        public float SidePadding => m_SidePadding;
        public float SlotHeight => m_SlotHeight;
        public float TubeWidth => m_TubeWidth;
        public float TubeBaseHeight => m_TubeBaseHeight;
        public float TubeRimHeight => m_TubeRimHeight;
        public float PalScale => m_PalScale;
        public float HudTopMarginFraction => m_HudTopMarginFraction;
        public float HudBottomMarginFraction => m_HudBottomMarginFraction;
        public float MinBoardScale => m_MinBoardScale;
        public float MaxBoardScale => m_MaxBoardScale;
    }
}
