using System;
using System.Collections.Generic;

namespace GhostPalsSort.Logic.Tutorial
{
    // Where the player is in the current level's tutorial. A TapTube step first waits for the hinted tube to be lifted,
    // and the next TapTube step waits for the held group to move into its tube. A ValidityMarks step never completes.
    public sealed class TutorialProgress
    {
        private IReadOnlyList<TutorialStep> m_Steps;
        private int m_Index;
        private bool m_Holding;

        public bool IsActive => m_Steps != null && m_Index < m_Steps.Count;

        public bool IsHolding => IsActive && m_Holding;

        public TutorialStep Current => IsActive
            ? m_Steps[m_Index]
            : throw new InvalidOperationException("No tutorial step is active");

        public void Begin(IReadOnlyList<TutorialStep> steps)
        {
            m_Steps = steps ?? throw new ArgumentNullException(nameof(steps));
            m_Index = 0;
            m_Holding = false;
        }

        public void Clear()
        {
            m_Steps = null;
            m_Index = 0;
            m_Holding = false;
        }

        public bool AllowsTap(int tubeId)
        {
            if (!IsActive)
            {
                return true;
            }

            TutorialStep step = m_Steps[m_Index];
            return step.Kind != TutorialStepKind.TapTube || tubeId == step.TubeIndex;
        }

        // Returns true when the current step changed or ended.
        public bool OnGroupLifted(int tubeId)
        {
            if (!IsActive || m_Holding)
            {
                return false;
            }

            TutorialStep step = m_Steps[m_Index];
            if (step.Kind != TutorialStepKind.TapTube || step.TubeIndex != tubeId)
            {
                return false;
            }

            m_Index++;
            m_Holding = true;
            return true;
        }

        // A held group went back down without moving: return to the lift step so the player can lift it again.
        public bool OnGroupDropped()
        {
            if (!IsActive || !m_Holding)
            {
                return false;
            }

            m_Index--;
            m_Holding = false;
            return true;
        }

        public bool OnPalsMoved(int toTube)
        {
            if (!IsActive || !m_Holding)
            {
                return false;
            }

            TutorialStep step = m_Steps[m_Index];
            if (step.Kind != TutorialStepKind.TapTube || step.TubeIndex != toTube)
            {
                return false;
            }

            m_Index++;
            m_Holding = false;
            return true;
        }
    }
}
