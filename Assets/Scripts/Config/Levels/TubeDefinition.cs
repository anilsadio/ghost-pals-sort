using System;
using System.Collections.Generic;
using GhostPalsSort.Logic.Model;
using UnityEngine;

namespace GhostPalsSort.Config.Levels
{
    [Serializable]
    public sealed class TubeDefinition
    {
        [SerializeField] private TubeKind m_Kind;
        [SerializeField] private int m_Capacity;
        [SerializeField] private Vector2 m_Position;
        [SerializeField] private PalColor m_BoundColor;
        [SerializeField] private PalColor m_CoverColor;
        [SerializeField] private List<PalEntry> m_Contents = new();
        [SerializeField] private int m_GiverVisibleSlots;
        [SerializeField] private List<PalEntry> m_GiverQueue = new();

        public TubeKind Kind => m_Kind;
        public int Capacity => m_Capacity;
        public Vector2 Position => m_Position;
        public PalColor BoundColor => m_BoundColor;
        public PalColor CoverColor => m_CoverColor;
        public IReadOnlyList<PalEntry> Contents => m_Contents;
        public int GiverVisibleSlots => m_GiverVisibleSlots;
        public IReadOnlyList<PalEntry> GiverQueue => m_GiverQueue;
    }
}
