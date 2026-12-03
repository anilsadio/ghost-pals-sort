using UnityEngine;

namespace GhostPalsSort.Config
{
    [CreateAssetMenu(menuName = "GhostPalsSort/BoardLayoutConfig", fileName = "BoardLayoutConfig")]
    public sealed class BoardLayoutConfig : ScriptableObject
    {
        [SerializeField, Min(0.01f)] private float m_SlotHeight = 0.55f;
        [SerializeField, Min(0.01f)] private float m_TubeWidth = 0.612f;
        [SerializeField, Min(0f)] private float m_TubeBaseHeight = 0.2f;
        [SerializeField, Min(0f)] private float m_TubeRimHeight = 0.15f;
        [SerializeField, Min(0.01f)] private float m_PalScale = 1f;
        [SerializeField, Range(0f, 0.5f)] private float m_HudTopMarginFraction = 0.12f;
        [SerializeField, Range(0f, 0.5f)] private float m_HudBottomMarginFraction = 0.12f;
        [SerializeField, Range(0.05f, 1f)] private float m_MinBoardScale = 0.5f;
        // The one tube size every level uses: the scale at which a full row of 6 tubes fits the width of an iPhone
        // (1170x2532). Boards with fewer tubes stop here instead of growing, so a tube looks the same in every level.
        [SerializeField, Range(0.25f, 3f)] private float m_MaxBoardScale = 1.35f;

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
