using System;
using System.Collections.Generic;
using GhostPalsSort.Logic.Model;
using UnityEngine;

namespace GhostPalsSort.Config
{
    [CreateAssetMenu(menuName = "GhostPalsSort/PalCatalog", fileName = "PalCatalog")]
    public sealed class PalCatalog : ScriptableObject
    {
        [Serializable]
        public struct ColorVisual
        {
            [SerializeField] private PalColor m_Color;
            [SerializeField] private Mesh m_Mesh;
            [SerializeField] private Material m_Material;
            [SerializeField] private Material m_DimmedMaterial;
            [SerializeField] private Material m_ColorTubeMaterial;
            [SerializeField] private Material m_CoverMaterial;
            [SerializeField] private Sprite m_Symbol;
            [SerializeField] private Color m_DisplayTint;

            public PalColor Color => m_Color;
            public Mesh Mesh => m_Mesh;
            public Material Material => m_Material;
            public Material DimmedMaterial => m_DimmedMaterial;
            public Material ColorTubeMaterial => m_ColorTubeMaterial;
            public Material CoverMaterial => m_CoverMaterial;
            public Sprite Symbol => m_Symbol;
            public Color DisplayTint => m_DisplayTint;
        }

        [SerializeField] private List<ColorVisual> m_Entries = new();
        [SerializeField] private Mesh m_MysteryMesh;
        [SerializeField] private Material m_MysteryMaterial;
        [SerializeField] private Material m_EyesMaterial;
        [SerializeField] private Material m_HiddenMaterial;

        private ColorVisual[] m_Lookup;
        private bool[] m_Present;

        public Mesh MysteryMesh => m_MysteryMesh;
        public Material MysteryMaterial => m_MysteryMaterial;
        public Material EyesMaterial => m_EyesMaterial;
        public Material HiddenMaterial => m_HiddenMaterial;
        public Material MysteryLook => m_HiddenMaterial != null ? m_HiddenMaterial : m_MysteryMaterial;

        public bool TryGet(PalColor color, out ColorVisual entry)
        {
            EnsureLookup();
            int index = (int)color;
            if (index >= 0 && index < m_Lookup.Length && m_Present[index])
            {
                entry = m_Lookup[index];
                return true;
            }

            entry = default;
            return false;
        }

        public ColorVisual Get(PalColor color)
        {
            if (!TryGet(color, out ColorVisual entry))
            {
                throw new ArgumentException($"No catalog entry for {color}", nameof(color));
            }

            return entry;
        }

        private void OnEnable()
        {
            m_Lookup = null;
        }

        private void OnValidate()
        {
            m_Lookup = null;
        }

        private void EnsureLookup()
        {
            if (m_Lookup != null)
            {
                return;
            }

            int highest = 0;
            for (int entryIndex = 0; entryIndex < m_Entries.Count; entryIndex++)
            {
                PalColor color = m_Entries[entryIndex].Color;
                if (color != PalColor.Hidden && (int)color > highest)
                {
                    highest = (int)color;
                }
            }

            m_Lookup = new ColorVisual[highest + 1];
            m_Present = new bool[highest + 1];
            for (int entryIndex = 0; entryIndex < m_Entries.Count; entryIndex++)
            {
                ColorVisual entry = m_Entries[entryIndex];
                int colorIndex = (int)entry.Color;
                if (entry.Color != PalColor.Hidden && colorIndex > 0)
                {
                    m_Lookup[colorIndex] = entry;
                    m_Present[colorIndex] = true;
                }
            }
        }
    }
}
