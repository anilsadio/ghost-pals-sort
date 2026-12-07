using System.Collections;
using System.Collections.Generic;
using GhostPalsSort.Logic.Model;
using GhostPalsSort.Logic.Solving;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace GhostPalsSort.PlayMode.Tests
{
    [TestFixture]
    [Timeout(60000)]
    public sealed class CoreLoopSmokeTests
    {
        private const float k_PopupTimeout = 6f;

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
        public IEnumerator Boot_LoadsGameWithLevelOneBoard()
        {
            yield return m_Helpers.Boot();

            Assert.That(m_Helpers.Board.Tubes.Count, Is.GreaterThan(0));
            Assert.That(m_Helpers.Reader.TubeCount, Is.EqualTo(m_Helpers.Board.Tubes.Count));
        }

        [UnityTest]
        public IEnumerator Boot_ShowsLevelOneLabel()
        {
            yield return m_Helpers.Boot();
            yield return null;

            Assert.That(PlayModeTestHelpers.HasLabel("Level 1"), Is.True);
        }

        [UnityTest]
        public IEnumerator SolvingLevelOne_FinishesSession()
        {
            yield return m_Helpers.Boot();
            SolverResult solution = m_Helpers.SolveLevel(0);

            for (int moveIndex = 0; moveIndex < solution.Moves.Count; moveIndex++)
            {
                m_Helpers.TapMove(solution.Moves[moveIndex]);
                yield return null;
            }

            Assert.That(m_Helpers.Session.IsFinished, Is.True);
        }

        [UnityTest]
        public IEnumerator SolvingLevelOne_ShowsLevelCompletePopup()
        {
            yield return m_Helpers.Boot();
            SolverResult solution = m_Helpers.SolveLevel(0);
            CanvasGroup popup = m_Helpers.GetCompleteCanvasGroup();

            m_Helpers.TapAll(solution);
            yield return PlayModeTestHelpers.WaitForAlpha(popup, k_PopupTimeout);

            Assert.That(popup.alpha, Is.GreaterThanOrEqualTo(0.99f));
        }

        [UnityTest]
        public IEnumerator NextAfterWin_LoadsLevelTwo()
        {
            yield return m_Helpers.Boot();
            SolverResult solution = m_Helpers.SolveLevel(0);
            CanvasGroup popup = m_Helpers.GetCompleteCanvasGroup();
            m_Helpers.TapAll(solution);
            yield return PlayModeTestHelpers.WaitForAlpha(popup, k_PopupTimeout);

            m_Helpers.Flow.Next();
            yield return null;
            yield return null;

            Assert.That(m_Helpers.Session.IsFinished, Is.False);
            Assert.That(PlayModeTestHelpers.HasLabel("Level 2"), Is.True);
            Assert.That(popup.alpha, Is.EqualTo(0f));
        }

        [UnityTest]
        public IEnumerator StuckLevel_ShowsNoMovesPopup()
        {
            yield return m_Helpers.Boot();
            CanvasGroup popup = m_Helpers.GetNoMovesCanvasGroup();

            m_Helpers.Session.Start(BuildStuckLevel(), 0, true);
            yield return PlayModeTestHelpers.WaitForAlpha(popup, k_PopupTimeout);

            Assert.That(popup.alpha, Is.GreaterThanOrEqualTo(0.99f));
        }

        [UnityTest]
        public IEnumerator RestartAfterNoMoves_HidesPopup()
        {
            yield return m_Helpers.Boot();
            CanvasGroup popup = m_Helpers.GetNoMovesCanvasGroup();
            m_Helpers.Session.Start(BuildStuckLevel(), 0, true);
            yield return PlayModeTestHelpers.WaitForAlpha(popup, k_PopupTimeout);

            m_Helpers.Flow.Restart();
            yield return null;

            Assert.That(popup.alpha, Is.EqualTo(0f));
        }

        // Two full mixed tubes (RB / BR, capacity 2): no valid move exists.
        private static LevelData BuildStuckLevel()
        {
            var tubes = new List<TubeData>
            {
                BuildTube(0f, PalColor.Red, PalColor.Blue),
                BuildTube(1.5f, PalColor.Blue, PalColor.Red)
            };
            return new LevelData("stuck", 2, tubes, 3f, 0f);
        }

        private static TubeData BuildTube(float x, PalColor bottom, PalColor top)
        {
            var contents = new List<PalData> { new PalData(bottom, false), new PalData(top, false) };
            return new TubeData(TubeKind.Target, 2, x, 0f, PalColor.None, PalColor.None, contents, 0, new List<PalData>());
        }
    }
}
