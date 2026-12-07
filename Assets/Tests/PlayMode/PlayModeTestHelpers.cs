using System.Collections;
using GhostPalsSort.App.Scopes;
using GhostPalsSort.App.Services;
using GhostPalsSort.Config.Levels;
using GhostPalsSort.Logic.Model;
using GhostPalsSort.Logic.Session;
using GhostPalsSort.Logic.Solving;
using GhostPalsSort.Presentation.Board;
using GhostPalsSort.Presentation.Pal;
using GhostPalsSort.Presentation.Tube;
using GhostPalsSort.Presentation.Ui;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using VContainer;
using VContainer.Unity;

namespace GhostPalsSort.PlayMode.Tests
{
    // Shared setup for the PlayMode smoke tests: boots the real Boot + Game scenes and exposes the Game scope services.
    public sealed class PlayModeTestHelpers
    {
        private const float k_BootTimeoutSeconds = 10f;
        private const int k_SolverBudget = 2000000;

        private const string k_BootScene = "Boot";

        private bool m_HadKey;
        private int m_SavedIndex;

        public GameLifetimeScope Scope { get; private set; }
        public IGameSession Session { get; private set; }
        public IBoardReader Reader { get; private set; }
        public ILevelFlow Flow { get; private set; }
        public LevelSequence Sequence { get; private set; }
        public BoardView Board { get; private set; }

        public void SaveAndResetProgress()
        {
            m_HadKey = PlayerPrefs.HasKey(PlayerPrefsSaveService.LevelIndexKey);
            m_SavedIndex = PlayerPrefs.GetInt(PlayerPrefsSaveService.LevelIndexKey, 0);
            PlayerPrefs.DeleteKey(PlayerPrefsSaveService.LevelIndexKey);
        }

        public void RestoreProgress()
        {
            if (m_HadKey)
            {
                PlayerPrefs.SetInt(PlayerPrefsSaveService.LevelIndexKey, m_SavedIndex);
            }
            else
            {
                PlayerPrefs.DeleteKey(PlayerPrefsSaveService.LevelIndexKey);
            }
        }

        // Loads Boot (which additively loads Game) and waits until the board shows tubes.
        public IEnumerator Boot()
        {
            SceneManager.LoadScene(k_BootScene);

            float deadline = Time.realtimeSinceStartup + k_BootTimeoutSeconds;
            while (Time.realtimeSinceStartup < deadline)
            {
                yield return null;
                if (TryBind())
                {
                    yield break;
                }
            }

            Assert.Fail("Game scope did not become ready within " + k_BootTimeoutSeconds + "s.");
        }

        // The next test's Boot() loads Boot in single mode, which replaces every game scene.
        public IEnumerator Cleanup()
        {
            Scope = null;
            Session = null;
            Reader = null;
            Flow = null;
            Sequence = null;
            Board = null;
            yield return null;
        }

        public SolverResult SolveLevel(int levelIndex)
        {
            LevelData data = LevelDataConverter.Convert(Sequence.Get(levelIndex));
            SolverResult result = Solver.Solve(data, k_SolverBudget);
            Assert.That(result.Status, Is.EqualTo(SolverStatus.Solvable), "Level " + (levelIndex + 1) + " must be solvable");
            return result;
        }

        public void TapMove(SolverMove move)
        {
            Session.Tap(move.From);
            Session.Tap(move.To);
        }

        public void TapAll(SolverResult solution)
        {
            for (int moveIndex = 0; moveIndex < solution.Moves.Count; moveIndex++)
            {
                TapMove(solution.Moves[moveIndex]);
            }
        }

        public CanvasGroup GetCompleteCanvasGroup()
        {
            return Object.FindFirstObjectByType<LevelCompletePopup>(FindObjectsInactive.Include)
                .GetComponentInChildren<PopupView>(true).GetComponent<CanvasGroup>();
        }

        public CanvasGroup GetNoMovesCanvasGroup()
        {
            return Object.FindFirstObjectByType<NoMovesPopup>(FindObjectsInactive.Include)
                .GetComponentInChildren<PopupView>(true).GetComponent<CanvasGroup>();
        }

        // Waits until the group's alpha reaches 1 (or the timeout passes). Returns the final alpha through the callback.
        public static IEnumerator WaitForAlpha(CanvasGroup group, float timeoutSeconds)
        {
            float deadline = Time.realtimeSinceStartup + timeoutSeconds;
            while (group.alpha < 0.99f && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }
        }

        public static bool HasLabel(string text)
        {
            TMP_Text[] labels = Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int labelIndex = 0; labelIndex < labels.Length; labelIndex++)
            {
                if (labels[labelIndex].text == text)
                {
                    return true;
                }
            }

            return false;
        }

        // Counts active PalViews under a tube's PalAnchor.
        public int CountActivePals(int tubeId)
        {
            TubeView tube = Board.Tubes[tubeId];
            PalView[] pals = tube.PalAnchor.GetComponentsInChildren<PalView>(false);
            return pals.Length;
        }

        private bool TryBind()
        {
            GameLifetimeScope scope = Object.FindFirstObjectByType<GameLifetimeScope>();
            if (scope == null || scope.Container == null)
            {
                return false;
            }

            BoardView board = Object.FindFirstObjectByType<BoardView>();
            if (board == null || board.Tubes == null || board.Tubes.Count == 0)
            {
                return false;
            }

            Scope = scope;
            Board = board;
            Session = scope.Container.Resolve<IGameSession>();
            Reader = scope.Container.Resolve<IBoardReader>();
            Flow = scope.Container.Resolve<ILevelFlow>();
            Sequence = scope.Container.Resolve<LevelSequence>();
            return true;
        }
    }
}
