using System.Collections;
using GhostPalsSort.Logic.Services;
using GhostPalsSort.Logic.Session;
using GhostPalsSort.Logic.Solving;
using GhostPalsSort.Presentation.Ui;
using GhostPalsSort.Presentation.Ui.Popups;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityEngine.UI;
using VContainer;

namespace GhostPalsSort.PlayMode.Tests
{
    [TestFixture]
    [Timeout(60000)]
    public sealed class SettingsPopupTests
    {
        private PlayModeTestHelpers m_Helpers;
        private IGameSettings m_Settings;
        private bool m_SoundOnBefore;

        [SetUp]
        public void SetUp()
        {
            m_Helpers = new PlayModeTestHelpers();
            m_Helpers.SaveAndResetProgress();
        }

        [TearDown]
        public void TearDown()
        {
            if (m_Settings != null)
            {
                m_Settings.SetSoundOn(m_SoundOnBefore);
                m_Settings = null;
            }

            m_Helpers.RestoreProgress();
        }

        [UnityTearDown]
        public IEnumerator UnityTearDown()
        {
            yield return m_Helpers.Cleanup();
        }

        [UnityTest]
        public IEnumerator SettingsPopup_TogglesSoundAndBlocksBoardTapsWhileOpen()
        {
            yield return m_Helpers.Boot();
            m_Settings = m_Helpers.Scope.Container.Resolve<IGameSettings>();
            m_SoundOnBefore = m_Settings.SoundOn;
            m_Settings.SetSoundOn(true);
            IInputGate gate = m_Helpers.Scope.Container.Resolve<IInputGate>();
            SolverMove move = m_Helpers.SolveLevel(0).Moves[0];
            int fromBefore = m_Helpers.Reader.GetCount(move.From);
            int toBefore = m_Helpers.Reader.GetCount(move.To);

            FindButton(Object.FindFirstObjectByType<HudView>().transform, "SettingsButton").onClick.Invoke();
            SettingsPopup popup = Object.FindFirstObjectByType<SettingsPopup>();
            Assert.That(popup, Is.Not.Null, "The gear must create the Settings popup.");
            FindButton(popup.transform, "SoundButton").onClick.Invoke();
            Mouse mouse = m_Helpers.AddVirtualMouse();
            yield return PlayModeTestHelpers.Click(mouse, m_Helpers.TubeScreenPoint(move.From));
            yield return PlayModeTestHelpers.Click(mouse, m_Helpers.TubeScreenPoint(move.To));
            m_Helpers.RemoveVirtualMouse();
            yield return m_Helpers.WaitForBoardIdle();

            Assert.That(popup.IsOpen, Is.True);
            Assert.That(m_Settings.SoundOn, Is.False);
            Assert.That(gate.IsBlocked, Is.True);
            Assert.That(m_Helpers.Reader.GetCount(move.From), Is.EqualTo(fromBefore));
            Assert.That(m_Helpers.Reader.GetCount(move.To), Is.EqualTo(toBefore));

            FindButton(popup.transform, "CloseButton").onClick.Invoke();
            yield return null;

            Assert.That(popup.IsOpen, Is.False);
            Assert.That(gate.IsBlocked, Is.False);
        }

        [UnityTest]
        public IEnumerator Restart_ClosesOpenSettingsAndFreesInput()
        {
            yield return m_Helpers.Boot();
            IInputGate gate = m_Helpers.Scope.Container.Resolve<IInputGate>();
            FindButton(Object.FindFirstObjectByType<HudView>().transform, "SettingsButton").onClick.Invoke();
            SettingsPopup popup = Object.FindFirstObjectByType<SettingsPopup>();
            Assert.That(popup, Is.Not.Null, "The gear must create the Settings popup.");
            Assert.That(popup.IsOpen, Is.True);

            m_Helpers.Flow.Restart();
            yield return null;

            Assert.That(popup.IsOpen, Is.False);
            Assert.That(gate.IsBlocked, Is.False);
        }

        private static Button FindButton(Transform root, string name)
        {
            Button[] buttons = root.GetComponentsInChildren<Button>(true);
            for (int buttonIndex = 0; buttonIndex < buttons.Length; buttonIndex++)
            {
                if (buttons[buttonIndex].name == name)
                {
                    return buttons[buttonIndex];
                }
            }

            Assert.Fail("Button '" + name + "' not found under " + root.name + ".");
            return null;
        }
    }
}
