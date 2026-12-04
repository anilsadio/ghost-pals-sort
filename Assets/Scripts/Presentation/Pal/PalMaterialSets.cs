using GhostPalsSort.Config;
using GhostPalsSort.Logic.Model;
using UnityEngine;

namespace GhostPalsSort.Presentation.Pal
{
    // One shared cache of the {body, eyes} material arrays a skinned Pal assigns, built once from the catalog
    // so a Pal changing color or dimming never allocates.
    public sealed class PalMaterialSets
    {
        private const int k_MaterialSlots = 2;
        private const int k_MaxColors = 16;

        private readonly Material[][] m_Normal = new Material[k_MaxColors][];
        private readonly Material[][] m_Dimmed = new Material[k_MaxColors][];
        private readonly Material[] m_Mystery;

        public PalMaterialSets(PalCatalog catalog)
        {
            Material eyes = catalog.EyesMaterial;
            for (int colorIndex = 1; colorIndex < k_MaxColors; colorIndex++)
            {
                if (!catalog.TryGet((PalColor)colorIndex, out PalCatalog.ColorVisual visual))
                {
                    continue;
                }

                m_Normal[colorIndex] = Build(visual.Material, eyes);
                if (visual.DimmedMaterial != null)
                {
                    m_Dimmed[colorIndex] = Build(visual.DimmedMaterial, eyes);
                }
            }

            m_Mystery = Build(catalog.MysteryMaterial, eyes);
        }

        public Material[] Mystery => m_Mystery;

        public Material[] Get(PalColor color, bool dimmed)
        {
            int colorIndex = (int)color;
            if (colorIndex < 0 || colorIndex >= k_MaxColors)
            {
                return null;
            }

            return dimmed ? m_Dimmed[colorIndex] : m_Normal[colorIndex];
        }

        private static Material[] Build(Material body, Material eyes)
        {
            if (body == null || eyes == null)
            {
                return null;
            }

            var set = new Material[k_MaterialSlots];
            set[0] = body;
            set[1] = eyes;
            return set;
        }
    }
}
