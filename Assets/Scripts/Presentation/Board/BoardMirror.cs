using System;
using System.Collections.Generic;
using System.Diagnostics;
using GhostPalsSort.Logic.Session;
using GhostPalsSort.Presentation.Pal;

namespace GhostPalsSort.Presentation.Board
{
    public sealed class BoardMirror
    {
        private readonly List<PalView>[] m_Tubes;

        public BoardMirror(int tubeSlots, int palsPerTube)
        {
            if (tubeSlots <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(tubeSlots));
            }

            m_Tubes = new List<PalView>[tubeSlots];
            for (int tubeId = 0; tubeId < tubeSlots; tubeId++)
            {
                m_Tubes[tubeId] = new List<PalView>(palsPerTube);
            }
        }

        public int TubeSlots => m_Tubes.Length;

        public List<PalView> GetPals(int tubeId)
        {
            if (tubeId < 0 || tubeId >= m_Tubes.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(tubeId));
            }

            return m_Tubes[tubeId];
        }

        public void Add(int tubeId, PalView pal)
        {
            GetPals(tubeId).Add(pal);
        }

        public void Clear()
        {
            for (int tubeId = 0; tubeId < m_Tubes.Length; tubeId++)
            {
                m_Tubes[tubeId].Clear();
            }
        }

        public void MoveTop(int fromTube, int toTube, int count)
        {
            List<PalView> source = GetPals(fromTube);
            List<PalView> target = GetPals(toTube);
            if (count < 0 || count > source.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(count));
            }

            int start = source.Count - count;
            for (int offset = 0; offset < count; offset++)
            {
                target.Add(source[start + offset]);
            }

            source.RemoveRange(start, count);
        }

        // Reverses the order of the top `count` views but keeps each slot's PalId, so the mirror still matches
        // the model. The moved Pals share one revealed color, so only which view instance sits where changes.
        public void ReverseTopKeepingIds(int tubeId, int count)
        {
            List<PalView> pals = GetPals(tubeId);
            int low = pals.Count - count;
            int high = pals.Count - 1;
            while (low < high)
            {
                PalView lower = pals[low];
                PalView upper = pals[high];
                (lower.PalId, upper.PalId) = (upper.PalId, lower.PalId);
                pals[low] = upper;
                pals[high] = lower;
                low++;
                high--;
            }
        }

        public PalView FindPal(int tubeId, int palId)
        {
            List<PalView> pals = GetPals(tubeId);
            for (int slot = pals.Count - 1; slot >= 0; slot--)
            {
                if (pals[slot].PalId == palId)
                {
                    return pals[slot];
                }
            }

            return null;
        }

        [Conditional("UNITY_EDITOR")]
        public void AssertMatches(IBoardReader reader)
        {
            for (int tubeId = 0; tubeId < reader.TubeCount && tubeId < m_Tubes.Length; tubeId++)
            {
                List<PalView> pals = m_Tubes[tubeId];
                int count = reader.GetCount(tubeId);
                if (pals.Count != count)
                {
                    UnityEngine.Debug.LogError($"BoardMirror desync on tube {tubeId}: mirror {pals.Count}, board {count}");
                    continue;
                }

                for (int slot = 0; slot < count; slot++)
                {
                    int expected = reader.GetPal(tubeId, slot).PalId;
                    if (pals[slot].PalId != expected)
                    {
                        UnityEngine.Debug.LogError($"BoardMirror desync on tube {tubeId} slot {slot}: mirror pal {pals[slot].PalId}, board pal {expected}");
                    }
                }
            }
        }
    }
}
