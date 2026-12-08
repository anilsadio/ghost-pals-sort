using System;
using System.Collections.Generic;
using GhostPalsSort.Config;
using GhostPalsSort.Logic.Session;
using GhostPalsSort.Logic.Tutorial;

namespace GhostPalsSort.Presentation.Tutorial
{
    // Runs the tutorial for levels that have steps in the config (level number = level index + 1; a pinned test level,
    // index -1, has none). Pure: the bridge forwards the game messages, the view draws.
    public sealed class TutorialDirector : ITapFilter
    {
        private readonly TutorialConfig m_Config;
        private readonly ITutorialView m_View;
        private readonly IMoveHints m_Hints;
        private readonly IBoardLayout m_Board;
        private readonly TutorialProgress m_Progress = new TutorialProgress();

        public TutorialDirector(TutorialConfig config, ITutorialView view, IMoveHints hints, IBoardLayout board)
        {
            m_Config = config ?? throw new ArgumentNullException(nameof(config));
            m_View = view ?? throw new ArgumentNullException(nameof(view));
            m_Hints = hints ?? throw new ArgumentNullException(nameof(hints));
            m_Board = board ?? throw new ArgumentNullException(nameof(board));
        }

        public bool IsActive => m_Progress.IsActive;

        public bool Allows(int tubeId)
        {
            return m_Progress.AllowsTap(tubeId);
        }

        public void OnLevelStarted(int levelIndex)
        {
            m_Progress.Clear();
            if (levelIndex >= 0 && m_Config.TryGetSteps(levelIndex + 1, out IReadOnlyList<TutorialStep> steps))
            {
                m_Progress.Begin(steps);
            }

            ApplyStep();
        }

        public void OnGroupLifted(int tubeId)
        {
            if (!m_Progress.IsActive)
            {
                return;
            }

            if (m_Progress.Current.Kind == TutorialStepKind.ValidityMarks)
            {
                ShowMarks(tubeId);
            }
            else if (m_Progress.OnGroupLifted(tubeId))
            {
                ApplyStep();
            }
        }

        public void OnGroupDropped()
        {
            m_View.ClearMarks();
            if (m_Progress.OnGroupDropped())
            {
                ApplyStep();
            }
        }

        public void OnPalsMoved(int toTube, bool isUndo)
        {
            m_View.ClearMarks();
            if (!isUndo && m_Progress.OnPalsMoved(toTube))
            {
                ApplyStep();
            }
        }

        public void OnLevelWon()
        {
            m_Progress.Clear();
            m_View.HideAll();
        }

        private void ApplyStep()
        {
            m_View.ClearMarks();
            if (!m_Progress.IsActive)
            {
                m_View.HideAll();
                return;
            }

            TutorialStep step = m_Progress.Current;
            m_View.SetMessage(step.Message);
            if (step.Kind == TutorialStepKind.TapTube)
            {
                m_View.SetHand(step.TubeIndex);
            }
            else
            {
                m_View.ClearHand();
            }
        }

        private void ShowMarks(int sourceTube)
        {
            m_View.ClearMarks();
            for (int tubeId = 0; tubeId < m_Board.TubeCount; tubeId++)
            {
                if (tubeId != sourceTube)
                {
                    m_View.ShowMark(tubeId, m_Hints.CanDrop(sourceTube, tubeId));
                }
            }
        }
    }
}
