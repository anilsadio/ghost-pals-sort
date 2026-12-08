using System.Collections;
using GhostPalsSort.Logic.Solving;
using GhostPalsSort.Presentation.Ui.Popups;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace GhostPalsSort.PlayMode.Tests
{
    [TestFixture]
    [Timeout(60000)]
    public sealed class RapidTapTests
    {
        private const float k_PopupTimeout = 6f;
        private const int k_UndoRepeats = 5;

        private PlayModeTestHelpers m_Helpers;

        [SetUp]
        public void SetUp()
        {
            m_Helpers = new PlayModeTestHelpers();
            m_Helpers.SaveAndResetProgress();
        }

        [TearDown]
        public void TearDown()
        {
            m_Helpers.RestoreProgress();
        }

        [UnityTearDown]
        public IEnumerator UnityTearDown()
        {
            yield return m_Helpers.Cleanup();
        }

        [UnityTest]
        public IEnumerator AllSolutionTapsInOneFrame_MirrorMatchesModelAfterAnimation()
        {
            yield return m_Helpers.Boot();
            SolverResult solution = m_Helpers.SolveLevel(0);

            m_Helpers.TapAll(solution);
            yield return m_Helpers.WaitForBoardIdle();

            AssertMirrorMatchesModel();
        }

        [UnityTest]
        public IEnumerator AllSolutionTapsInOneFrame_ShowsLevelCompletePopup()
        {
            yield return m_Helpers.Boot();
            SolverResult solution = m_Helpers.SolveLevel(0);

            m_Helpers.TapAll(solution);
            yield return PlayModeTestHelpers.WaitForPopupShown<LevelCompletePopup>(k_PopupTimeout);
            CanvasGroup popup = PlayModeTestHelpers.GetPopupCanvasGroup<LevelCompletePopup>();

            Assert.That(popup.alpha, Is.GreaterThanOrEqualTo(0.99f));
        }

        [UnityTest]
        public IEnumerator UndoSpamInOneFrame_MirrorMatchesModelAfterAnimation()
        {
            yield return m_Helpers.Boot();
            SolverResult solution = m_Helpers.SolveLevel(0);
            Assume.That(solution.Moves.Count, Is.GreaterThan(0));

            for (int repeat = 0; repeat < k_UndoRepeats; repeat++)
            {
                m_Helpers.TapMove(solution.Moves[0]);
                m_Helpers.Session.Undo();
            }

            yield return m_Helpers.WaitForBoardIdle();

            AssertMirrorMatchesModel();
        }

        [UnityTest]
        public IEnumerator UndoSpamBetweenSolutionMoves_MirrorMatchesModelAfterAnimation()
        {
            yield return m_Helpers.Boot();
            SolverResult solution = m_Helpers.SolveLevel(0);
            int limit = Mathf.Min(solution.Moves.Count, k_UndoRepeats);

            for (int moveIndex = 0; moveIndex < limit; moveIndex++)
            {
                m_Helpers.TapMove(solution.Moves[moveIndex]);
                m_Helpers.Session.Undo();
                m_Helpers.TapMove(solution.Moves[moveIndex]);
            }

            yield return m_Helpers.WaitForBoardIdle();

            AssertMirrorMatchesModel();
        }

        private void AssertMirrorMatchesModel()
        {
            for (int tubeId = 0; tubeId < m_Helpers.Reader.TubeCount; tubeId++)
            {
                Assert.That(
                    m_Helpers.CountActivePals(tubeId),
                    Is.EqualTo(m_Helpers.Reader.GetCount(tubeId)),
                    "Tube " + tubeId + " pal views differ from the model");
            }
        }
    }
}
