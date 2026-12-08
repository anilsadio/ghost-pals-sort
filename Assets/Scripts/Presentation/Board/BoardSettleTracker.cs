using System;
using System.Collections.Generic;
using GhostPalsSort.Logic.Model;
using GhostPalsSort.Presentation.Pal;

namespace GhostPalsSort.Presentation.Board
{
    // When the animated board may show what the logic already did: Pals still flying per tube, locks waiting for
    // their last arrival, reveals waiting for a quiet tube, covers waiting for running completions, and the win gate.
    // Pure bookkeeping, no Unity calls; BoardView acts on its answers.
    public sealed class BoardSettleTracker
    {
        private readonly int[] m_Departures;
        private readonly int[] m_Arrivals;
        private readonly bool[] m_LockPending;
        private readonly List<PendingReveal> m_Reveals;
        private readonly List<int> m_Covers;
        private int m_InFlight;
        private int m_PendingLocks;
        private int m_RunningCompletions;
        private bool m_Won;
        private bool m_WinDone;

        public BoardSettleTracker(int tubeCapacity, int revealCapacity)
        {
            if (tubeCapacity <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(tubeCapacity));
            }

            m_Departures = new int[tubeCapacity];
            m_Arrivals = new int[tubeCapacity];
            m_LockPending = new bool[tubeCapacity];
            m_Reveals = new List<PendingReveal>(revealCapacity);
            m_Covers = new List<int>(tubeCapacity);
        }

        // No Pal is between two tubes anywhere on the board.
        public bool AllSettled => m_InFlight == 0;

        public void BeginTravel(int fromTube, int toTube)
        {
            m_Departures[fromTube]++;
            m_Arrivals[toTube]++;
            m_InFlight++;
        }

        // One traveling Pal arrived. True when it was the last arrival a pending lock waited for (the lock is consumed).
        public bool Settle(int fromTube, int toTube)
        {
            if (m_InFlight == 0 || m_Departures[fromTube] == 0 || m_Arrivals[toTube] == 0)
            {
                return false;
            }

            m_Departures[fromTube]--;
            m_Arrivals[toTube]--;
            m_InFlight--;
            if (m_Arrivals[toTube] > 0 || !m_LockPending[toTube])
            {
                return false;
            }

            m_LockPending[toTube] = false;
            m_PendingLocks--;
            return true;
        }

        // True: nothing is flying into the tube, start its completion now. False: it starts on its last arrival.
        public bool RequestLock(int tubeId)
        {
            if (m_Arrivals[tubeId] == 0)
            {
                return true;
            }

            if (!m_LockPending[tubeId])
            {
                m_LockPending[tubeId] = true;
                m_PendingLocks++;
            }

            return false;
        }

        public void CompletionStarted()
        {
            m_RunningCompletions++;
        }

        public void CompletionFinished()
        {
            if (m_RunningCompletions > 0)
            {
                m_RunningCompletions--;
            }
        }

        // A reveal waits while Pals leave or enter its tube, or while the tube's cover is still on.
        public bool IsRevealBlocked(int tubeId)
        {
            return m_Departures[tubeId] > 0 || m_Arrivals[tubeId] > 0 || m_Covers.Contains(tubeId);
        }

        public void QueueReveal(int tubeId, PalView pal, PalColor color)
        {
            m_Reveals.Add(new PendingReveal(tubeId, pal, color));
        }

        // Hands every reveal queued for the tube to the handler, unless the tube is still blocked.
        public void DrainReveals(int tubeId, Action<PalView, PalColor> handler)
        {
            if (IsRevealBlocked(tubeId))
            {
                return;
            }

            for (int revealIndex = m_Reveals.Count - 1; revealIndex >= 0; revealIndex--)
            {
                PendingReveal reveal = m_Reveals[revealIndex];
                if (reveal.TubeId != tubeId)
                {
                    continue;
                }

                m_Reveals.RemoveAt(revealIndex);
                handler(reveal.Pal, reveal.Color);
            }
        }

        public void QueueCover(int tubeId)
        {
            m_Covers.Add(tubeId);
        }

        // Covers lift only once no completion runs or waits (the cloth must not rise over a sinking tube).
        public bool TryDequeueCover(out int tubeId)
        {
            if (m_Covers.Count == 0 || m_RunningCompletions > 0 || m_PendingLocks > 0)
            {
                tubeId = TubeIds.k_NoTube;
                return false;
            }

            tubeId = m_Covers[0];
            m_Covers.RemoveAt(0);
            return true;
        }

        public void MarkWon()
        {
            m_Won = true;
        }

        // True once, when the level is won and no completion runs or waits.
        public bool TryConsumeWinDone()
        {
            if (!m_Won || m_WinDone || m_RunningCompletions > 0 || m_PendingLocks > 0)
            {
                return false;
            }

            m_WinDone = true;
            return true;
        }

        public void Reset()
        {
            Array.Clear(m_Departures, 0, m_Departures.Length);
            Array.Clear(m_Arrivals, 0, m_Arrivals.Length);
            Array.Clear(m_LockPending, 0, m_LockPending.Length);
            m_Reveals.Clear();
            m_Covers.Clear();
            m_InFlight = 0;
            m_PendingLocks = 0;
            m_RunningCompletions = 0;
            m_Won = false;
            m_WinDone = false;
        }

        private readonly struct PendingReveal
        {
            public readonly int TubeId;
            public readonly PalView Pal;
            public readonly PalColor Color;

            public PendingReveal(int tubeId, PalView pal, PalColor color)
            {
                TubeId = tubeId;
                Pal = pal;
                Color = color;
            }
        }
    }
}
