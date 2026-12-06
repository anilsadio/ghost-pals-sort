using UnityEngine;

namespace GhostPalsSort.Config
{
    [CreateAssetMenu(menuName = "GhostPalsSort/BoardLayoutConfig", fileName = "BoardLayoutConfig")]
    public sealed class BoardLayoutConfig : ScriptableObject
    {
        // Standard shelf width as a multiple of TubeWidth (tuned so 3 touching shelves span a full board; kept from the 394 px / 251 px art).
        public const float k_DefaultShelfWidthRatio = 394f / 251f;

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

        // Board-local depth. The camera looks down +z, so a negative z is closer to it (drawn in front).
        [SerializeField, Min(0.01f)] private float m_ShelfWidthRatio = k_DefaultShelfWidthRatio;
        [SerializeField] private float m_ShelfZ = 0.5f;
        [SerializeField] private float m_TubeFrontZ = 0.3f;
        [SerializeField] private float m_AirborneZ = 0.6f;

        public float SidePadding => m_SidePadding;
        public float ShelfWidthRatio => m_ShelfWidthRatio;
        public float ShelfZ => m_ShelfZ;
        public float TubeFrontZ => m_TubeFrontZ;
        public float AirborneZ => m_AirborneZ;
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
