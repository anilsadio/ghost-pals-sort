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
            [SerializeField] private Material m_Material;
            [SerializeField] private Material m_DimmedMaterial;
            [SerializeField] private Color m_DisplayTint;
            [Tooltip("Face mesh of this color (body + its own eyes, on the shared Pal rig).")]
            [SerializeField] private Mesh m_Mesh;
            [Tooltip("Eyes material of this color; empty = the catalog's shared eyes material.")]
            [SerializeField] private Material m_EyesMaterial;
            [Tooltip("Color label sprite of this color (bound tubes and covers); drawn untinted.")]
            [SerializeField] private Sprite m_LabelSprite;

            public PalColor Color => m_Color;
            public Material Material => m_Material;
            public Material DimmedMaterial => m_DimmedMaterial;
            public Color DisplayTint => m_DisplayTint;
            public Mesh Mesh => m_Mesh;
            public Material EyesMaterial => m_EyesMaterial;
            public Sprite LabelSprite => m_LabelSprite;
        }

        [Tooltip("One entry per playable color: its normal and dimmed material, the tint used in the UI, its face mesh and eyes.")]
        [SerializeField] private List<ColorVisual> m_Entries = new();
        [Tooltip("Shared material of the Pal eyes.")]
        [SerializeField] private Material m_EyesMaterial;
        [Tooltip("Material of the Mystery question marks.")]
        [SerializeField] private Material m_HiddenMaterial;
        [Tooltip("Face a Mystery Pal shows; never reveals its color.")]
        [SerializeField] private Mesh m_NeutralMesh;

        private ColorVisual[] m_Lookup;
        private bool[] m_Present;

        public Material EyesMaterial => m_EyesMaterial;
        public Material HiddenMaterial => m_HiddenMaterial;
        public Mesh NeutralMesh => m_NeutralMesh;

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
#if UNITY_EDITOR
            WarnAboutEntries();
#endif
        }

#if UNITY_EDITOR
        private void WarnAboutEntries()
        {
            // Only saved assets warn; transient instances (tests, tools) stay quiet.
            if (!UnityEditor.EditorUtility.IsPersistent(this))
            {
                return;
            }

            var seen = new HashSet<PalColor>();
            for (int entryIndex = 0; entryIndex < m_Entries.Count; entryIndex++)
            {
                ColorVisual entry = m_Entries[entryIndex];
                if (!seen.Add(entry.Color))
                {
                    Debug.LogWarning($"PalCatalog: duplicate entry for {entry.Color} at index {entryIndex}.", this);
                }

                if (entry.Material == null || entry.DimmedMaterial == null)
                {
                    Debug.LogWarning($"PalCatalog: entry {entryIndex} ({entry.Color}) is missing its material or dimmed material.", this);
                }

                if (entry.Mesh == null)
                {
                    Debug.LogWarning($"PalCatalog: entry {entryIndex} ({entry.Color}) has no face mesh.", this);
                }
            }

            if (m_EyesMaterial == null || m_HiddenMaterial == null)
            {
                Debug.LogWarning("PalCatalog: the eyes or hidden material is not assigned.", this);
            }

            // Without it a Mystery Pal keeps whatever face it last showed, which can give its color away.
            if (m_NeutralMesh == null)
            {
                Debug.LogWarning("PalCatalog: the neutral (Mystery) mesh is not assigned.", this);
            }
        }
#endif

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
