using GhostPalsSort.Config;
using UnityEngine;

namespace GhostPalsSort.Presentation.Pal
{
    // Everything a PalView needs from config, read once per level (layers resolved once here, not per Pal).
    public readonly struct PalViewSettings
    {
        public readonly PalCatalog Catalog;
        public readonly PalMaterialSets MaterialSets;
        public readonly FloatRange IdleSpeed;
        public readonly FloatRange IdleRest;
        public readonly float IdleCycleSeconds;
        public readonly float BaseScale;
        public readonly float AirborneZ;
        public readonly int PalLayer;
        public readonly int SelectedPalLayer;

        public PalViewSettings(MotionConfig motion, BoardLayoutConfig layout, PalCatalog catalog, PalMaterialSets materialSets)
        {
            Catalog = catalog;
            MaterialSets = materialSets;
            IdleSpeed = motion.IdleSpeed;
            IdleRest = motion.IdleRest;
            IdleCycleSeconds = motion.IdleCycleSeconds;
            BaseScale = layout.PalScale;
            AirborneZ = layout.AirborneZ;
            PalLayer = LayerMask.NameToLayer(layout.PalLayer);
            SelectedPalLayer = LayerMask.NameToLayer(layout.SelectedPalLayer);
        }
    }
}
