using System;
using GhostPalsSort.Logic.Model;
using UnityEngine;

namespace GhostPalsSort.Config.Levels
{
    [Serializable]
    public struct PalEntry
    {
        [SerializeField] private PalColor m_Color;
        [SerializeField] private bool m_IsMystery;

        public PalColor Color => m_Color;
        public bool IsMystery => m_IsMystery;
    }
}
