using UnityEngine;
using UnityEngine.Serialization;

namespace GhostPalsSort.Config
{
    [CreateAssetMenu(menuName = "GhostPalsSort/BoardLayoutConfig", fileName = "BoardLayoutConfig")]
    public sealed class BoardLayoutConfig : ScriptableObject
    {
        // Shelf art is 366 px wide, a tube 251 px.
        public const float k_DefaultShelfWidthRatio = 366f / 251f;

        // Per-shelf stretch factor over the natural width (1 = natural).
        public const float k_MinShelfWidth = 1f;
        public const float k_MaxShelfWidth = 4f;

        [Header("Tube and Pal size")]
        [Tooltip("Board height of one Pal slot in a tube.")]
        [SerializeField, Min(0.01f)] private float m_SlotHeight = 0.55f;
        [Tooltip("Board width of a tube.")]
        [SerializeField, Min(0.01f)] private float m_TubeWidth = 0.9f;
        [Tooltip("Height of the tube base below the first slot.")]
        [SerializeField, Min(0f)] private float m_TubeBaseHeight = 0.2f;
        [Tooltip("Height of the tube rim above the last slot.")]
        [SerializeField, Min(0f)] private float m_TubeRimHeight = 0.15f;
        [Tooltip("Uniform scale of a Pal.")]
        [SerializeField, Min(0.01f)] private float m_PalScale = 1f;

        [Header("Board fit")]
        [Tooltip("Height kept free at the top for the HUD, as a fraction of the safe-area width (the HUD canvas scales with width).")]
        [FormerlySerializedAs("m_HudTopMarginFraction")]
        [SerializeField, Range(0f, 1f)] private float m_HudTopBandToWidth = 0.22f;
        [Tooltip("Height kept free at the bottom for the HUD, as a fraction of the safe-area width (the HUD canvas scales with width).")]
        [FormerlySerializedAs("m_HudBottomMarginFraction")]
        [SerializeField, Range(0f, 1f)] private float m_HudBottomBandToWidth = 0.275f;
        [Tooltip("The board never shrinks below this scale when it fits the screen.")]
        [SerializeField, Range(0.05f, 1f)] private float m_MinBoardScale = 0.5f;
        [Tooltip("Board units kept free at the left and right edges.")]
        [SerializeField, Min(0f)] private float m_SidePadding = 0.35f;

        // Board-local depth. The camera looks down +z, so a negative z is closer to it (drawn in front).
        [Header("Depth")]
        [Tooltip("Shelf width as a multiple of the tube width (the shelf art is 366 px wide, a tube 251 px).")]
        [SerializeField, Min(0.01f)] private float m_ShelfWidthRatio = k_DefaultShelfWidthRatio;
        [Tooltip("Local z of the shelves (positive = behind).")]
        [SerializeField] private float m_ShelfZ = 0.5f;
        [Tooltip("Depth of the tube glass in front of the resting Pals; cap, label and cover sit in front of it.")]
        [SerializeField] private float m_TubeFrontZ = 0.3f;
        [Tooltip("How far in front of the board plane a Pal in flight is drawn.")]
        [SerializeField] private float m_AirborneZ = 0.6f;

        [Header("Pooling")]
        [Tooltip("Pooled Pal_Hidden clones for simultaneous reveal wipes.")]
        [SerializeField, Min(0)] private int m_RevealPoolSize = 8;

        [Header("Giver, cap and cover art")]
        [Tooltip("Giver arch width as a multiple of the tube width (PalGiver.png keeps its 949:1147 aspect).")]
        [SerializeField, Min(0.1f)] private float m_GiverWidthRatio = 1.15f;
        [Tooltip("Local y of the giver's Pal slot, on the arch's bottom plate.")]
        [SerializeField, Min(0f)] private float m_GiverSlotY = 0.5f;
        [Tooltip("The arch sits this far behind the Pal (positive z = back).")]
        [SerializeField] private float m_GiverBackZ = 0.2f;
        [Tooltip("The color label sits this far in front of the tube glass.")]
        [SerializeField] private float m_LabelFrontZ = 0.05f;
        [Tooltip("Color label width (its ribbon) as a multiple of the tube width; the ribbon wraps the gold base.")]
        [SerializeField, Min(0.1f)] private float m_LabelWidthRatio = 0.9f;
        [Tooltip("Height of the label ribbon's top edge as a fraction of the tube base height: the ribbon wraps the base and the tag hangs in front of it.")]
        [SerializeField] private float m_LabelRibbonBaseFraction = 0.55f;
        [Tooltip("Lock cap width as a multiple of the tube width.")]
        [SerializeField, Min(0.1f)] private float m_CapWidthRatio = 0.85f;
        [Tooltip("How far below the rim top the cap's base sits: the glass sprite's clear top band plus a little overlap, so the brim covers the mouth.")]
        [SerializeField, Min(0f)] private float m_CapSeatDepth = 0.17f;
        [Tooltip("Height above the rim the lock cap starts its drop from.")]
        [SerializeField, Min(0f)] private float m_CapDropHeight = 1f;
        [Tooltip("How far the cover cloth rises above the tube's rim.")]
        [SerializeField, Min(0f)] private float m_ClothTopOverhang = 0.1f;
        [Tooltip("How far the cover cloth rises while it fades away.")]
        [SerializeField, Min(0f)] private float m_CoverLiftDistance = 1.2f;
        [Tooltip("A giver Pal starts this far behind the arch (on top of GiverBackZ) before it steps out.")]
        [SerializeField] private float m_GiverStepOutDepth = 0.1f;

        [Header("Rendering layers")]
        [Tooltip("Layer of a Pal at rest.")]
        [SerializeField] private string m_PalLayer = "Pal";
        [Tooltip("Layer of a selected Pal; the URP Render Objects feature draws its outline.")]
        [SerializeField] private string m_SelectedPalLayer = "SelectedPal";

        public int RevealPoolSize => m_RevealPoolSize;
        public float CoverLiftDistance => m_CoverLiftDistance;
        public float GiverStepOutDepth => m_GiverStepOutDepth;
        public string PalLayer => m_PalLayer;
        public string SelectedPalLayer => m_SelectedPalLayer;
        public float GiverWidthRatio => m_GiverWidthRatio;
        public float GiverSlotY => m_GiverSlotY;
        public float GiverBackZ => m_GiverBackZ;
        public float LabelFrontZ => m_LabelFrontZ;
        public float LabelWidthRatio => m_LabelWidthRatio;
        public float LabelRibbonBaseFraction => m_LabelRibbonBaseFraction;
        public float CapWidthRatio => m_CapWidthRatio;
        public float CapDropHeight => m_CapDropHeight;
        public float CapSeatDepth => m_CapSeatDepth;
        public float ClothTopOverhang => m_ClothTopOverhang;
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
        public float HudTopBandToWidth => m_HudTopBandToWidth;
        public float HudBottomBandToWidth => m_HudBottomBandToWidth;
        public float MinBoardScale => m_MinBoardScale;
    }
}
