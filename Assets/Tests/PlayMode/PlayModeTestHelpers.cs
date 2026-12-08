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
using GhostPalsSort.Presentation.Ui.Popups;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using VContainer;
using VContainer.Unity;

namespace GhostPalsSort.PlayMode.Tests
{
    // Shared setup for the PlayMode smoke tests: boots the real Boot + Game scenes and exposes the Game scope services.
    public sealed class PlayModeTestHelpers
    {
        private const float k_BootTimeoutSeconds = 10f;
        private const float k_IdleTimeoutSeconds = 10f;
        private const int k_SolverBudget = 2000000;

        private const string k_BootScene = "Boot";

        private bool m_HadKey;
        private string m_SavedInventory;
        private int m_SavedIndex;
        private Mouse m_VirtualMouse;
        private InputSettings.EditorInputBehaviorInPlayMode m_PreviousInputBehavior;
        private InputSettings.BackgroundBehavior m_PreviousBackgroundBehavior;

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

            // A fresh inventory grant per test; boosters spent here must not drain the developer's real stock.
            m_SavedInventory = PlayerPrefs.GetString(PlayerPrefsInventoryService.SaveKey, null);
            PlayerPrefs.DeleteKey(PlayerPrefsInventoryService.SaveKey);
        }

        public void RestoreProgress()
        {
            if (m_SavedInventory != null)
            {
                PlayerPrefs.SetString(PlayerPrefsInventoryService.SaveKey, m_SavedInventory);
            }
            else
            {
                PlayerPrefs.DeleteKey(PlayerPrefsInventoryService.SaveKey);
            }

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

        // Waits until the animated board has caught up with the model, failing the test on timeout.
        public IEnumerator WaitForBoardIdle()
        {
            float deadline = Time.realtimeSinceStartup + k_IdleTimeoutSeconds;
            yield return null;
            while (!Board.IsIdle)
            {
                if (Time.realtimeSinceStartup > deadline)
                {
                    Assert.Fail("The board did not settle within " + k_IdleTimeoutSeconds + "s.");
                }

                yield return null;
            }
        }

        // Where a tap on the tube lands on screen (the middle of its Pal column).
        public Vector2 TubeScreenPoint(int tubeId)
        {
            Vector3 world = Board.Tubes[tubeId].PalAnchor.position;
            return Camera.main.WorldToScreenPoint(world);
        }

        // A virtual mouse whose events always reach the game, even when the Game view is unfocused (batch or MCP runs).
        public Mouse AddVirtualMouse()
        {
            m_PreviousInputBehavior = InputSystem.settings.editorInputBehaviorInPlayMode;
            m_PreviousBackgroundBehavior = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode =
                InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            m_VirtualMouse = InputSystem.AddDevice<Mouse>();
            return m_VirtualMouse;
        }

        // Also runs from Cleanup(), so a test that fails mid-way never leaks the device or the changed input settings.
        public void RemoveVirtualMouse()
        {
            if (m_VirtualMouse == null)
            {
                return;
            }

            InputSystem.RemoveDevice(m_VirtualMouse);
            m_VirtualMouse = null;
            InputSystem.settings.editorInputBehaviorInPlayMode = m_PreviousInputBehavior;
            InputSystem.settings.backgroundBehavior = m_PreviousBackgroundBehavior;
        }

        // A press and release of the mouse at a screen point; InputView reads it as a tap.
        public static IEnumerator Click(Mouse mouse, Vector2 screenPoint)
        {
            InputSystem.QueueStateEvent(mouse, new MouseState { position = screenPoint }.WithButton(MouseButton.Left));
            yield return null;
            InputSystem.QueueStateEvent(mouse, new MouseState { position = screenPoint });
            yield return null;
        }

        // The next test's Boot() loads Boot in single mode, which replaces every game scene.
        public IEnumerator Cleanup()
        {
            RemoveVirtualMouse();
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

        // Popups are created on their first show: waits until popup T exists, then until its alpha reaches 1 (or the timeout passes).
        public static IEnumerator WaitForPopupShown<T>(float timeoutSeconds) where T : Popup
        {
            float deadline = Time.realtimeSinceStartup + timeoutSeconds;
            T popup = Object.FindFirstObjectByType<T>(FindObjectsInactive.Include);
            while (popup == null && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
                popup = Object.FindFirstObjectByType<T>(FindObjectsInactive.Include);
            }

            if (popup == null)
            {
                yield break;
            }

            yield return WaitForAlpha(GetCanvasGroup(popup), deadline - Time.realtimeSinceStartup);
        }

        public static CanvasGroup GetPopupCanvasGroup<T>() where T : Popup
        {
            T popup = Object.FindFirstObjectByType<T>(FindObjectsInactive.Include);
            Assert.That(popup, Is.Not.Null, typeof(T).Name + " was never created.");
            return GetCanvasGroup(popup);
        }

        private static CanvasGroup GetCanvasGroup(Popup popup)
        {
            return popup.GetComponent<CanvasGroup>();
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
