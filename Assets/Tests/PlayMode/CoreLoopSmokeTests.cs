using System.Collections;
using System.Collections.Generic;
using GhostPalsSort.App.Services;
using GhostPalsSort.Logic.Model;
using GhostPalsSort.Logic.Solving;
using GhostPalsSort.Presentation.Ui.Popups;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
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

            m_Helpers.TapAll(solution);
            yield return PlayModeTestHelpers.WaitForPopupShown<LevelCompletePopup>(k_PopupTimeout);
            CanvasGroup popup = PlayModeTestHelpers.GetPopupCanvasGroup<LevelCompletePopup>();

            Assert.That(popup.alpha, Is.GreaterThanOrEqualTo(0.99f));
        }

        [UnityTest]
        public IEnumerator NextAfterWin_LoadsLevelTwo()
        {
            yield return m_Helpers.Boot();
            SolverResult solution = m_Helpers.SolveLevel(0);
            m_Helpers.TapAll(solution);
            yield return PlayModeTestHelpers.WaitForPopupShown<LevelCompletePopup>(k_PopupTimeout);
            CanvasGroup popup = PlayModeTestHelpers.GetPopupCanvasGroup<LevelCompletePopup>();

            m_Helpers.Flow.Next();
            yield return null;
            yield return null;

            Assert.That(PlayerPrefs.GetInt(PlayerPrefsSaveService.LevelIndexKey, -1), Is.EqualTo(1), "The win must save the next level index");
            Assert.That(m_Helpers.Session.IsFinished, Is.False);
            Assert.That(PlayModeTestHelpers.HasLabel("Level 2"), Is.True);
            Assert.That(popup.alpha, Is.EqualTo(0f));
        }

        [UnityTest]
        public IEnumerator TapsThroughInputView_MoveAGroupBetweenTubes()
        {
            yield return m_Helpers.Boot();
            SolverMove move = m_Helpers.SolveLevel(0).Moves[0];
            int fromBefore = m_Helpers.Reader.GetCount(move.From);
            int toBefore = m_Helpers.Reader.GetCount(move.To);
            Mouse mouse = m_Helpers.AddVirtualMouse();

            yield return PlayModeTestHelpers.Click(mouse, m_Helpers.TubeScreenPoint(move.From));
            yield return PlayModeTestHelpers.Click(mouse, m_Helpers.TubeScreenPoint(move.To));
            m_Helpers.RemoveVirtualMouse();
            yield return m_Helpers.WaitForBoardIdle();

            Assert.That(m_Helpers.Reader.GetCount(move.From), Is.LessThan(fromBefore));
            Assert.That(m_Helpers.Reader.GetCount(move.To), Is.GreaterThan(toBefore));
        }

        [UnityTest]
        public IEnumerator StuckLevel_ShowsNoMovesPopup()
        {
            yield return m_Helpers.Boot();

            m_Helpers.Session.Start(BuildStuckLevel(), 0, true);
            yield return PlayModeTestHelpers.WaitForPopupShown<NoMovesPopup>(k_PopupTimeout);
            CanvasGroup popup = PlayModeTestHelpers.GetPopupCanvasGroup<NoMovesPopup>();

            Assert.That(popup.alpha, Is.GreaterThanOrEqualTo(0.99f));
        }

        [UnityTest]
        public IEnumerator RestartAfterNoMoves_HidesPopup()
        {
            yield return m_Helpers.Boot();
            m_Helpers.Session.Start(BuildStuckLevel(), 0, true);
            yield return PlayModeTestHelpers.WaitForPopupShown<NoMovesPopup>(k_PopupTimeout);
            CanvasGroup popup = PlayModeTestHelpers.GetPopupCanvasGroup<NoMovesPopup>();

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
            return new TubeData(TubeKind.Target, 2, x, 0f) { Contents = contents };
        }
    }
}
