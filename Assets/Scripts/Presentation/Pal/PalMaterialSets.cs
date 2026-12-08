using GhostPalsSort.Config;
using GhostPalsSort.Logic.Model;
using UnityEngine;

namespace GhostPalsSort.Presentation.Pal
{
    // One shared cache of the {body, eyes} material arrays and the face meshes a skinned Pal assigns, built once
    // from the catalog so a Pal changing color, face or dimming never allocates.
    public sealed class PalMaterialSets
    {
        private const int k_MaterialSlots = 2;
        private const int k_MaxColors = 16;

        private readonly Material[][] m_Normal = new Material[k_MaxColors][];
        private readonly Material[][] m_Dimmed = new Material[k_MaxColors][];
        private readonly Mesh[] m_Meshes = new Mesh[k_MaxColors];
        private readonly Material[] m_Mystery;

        public PalMaterialSets(PalCatalog catalog)
        {
            Material eyes = catalog.EyesMaterial;
            NeutralMesh = catalog.NeutralMesh;
            for (int colorIndex = 1; colorIndex < k_MaxColors; colorIndex++)
            {
                if (!catalog.TryGet((PalColor)colorIndex, out PalCatalog.ColorVisual visual))
                {
                    continue;
                }

                Material colorEyes = visual.EyesMaterial != null ? visual.EyesMaterial : eyes;
                m_Normal[colorIndex] = Build(visual.Material, colorEyes);
                if (visual.DimmedMaterial != null)
                {
                    m_Dimmed[colorIndex] = Build(visual.DimmedMaterial, colorEyes);
                }

                m_Meshes[colorIndex] = visual.Mesh;
            }

            m_Mystery = Build(catalog.HiddenMaterial, eyes);
        }

        public Material[] Mystery => m_Mystery;

        // The face a Mystery Pal shows (null when the catalog has none).
        public Mesh NeutralMesh { get; }

        public Material[] Get(PalColor color, bool dimmed)
        {
            int colorIndex = (int)color;
            if (colorIndex < 0 || colorIndex >= k_MaxColors)
            {
                return null;
            }

            return dimmed ? m_Dimmed[colorIndex] : m_Normal[colorIndex];
        }

        // The color's face mesh; null when the color has none.
        public Mesh GetMesh(PalColor color)
        {
            int colorIndex = (int)color;
            if (colorIndex < 0 || colorIndex >= k_MaxColors)
            {
                return null;
            }

            return m_Meshes[colorIndex];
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
