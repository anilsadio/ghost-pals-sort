using System.Collections.Generic;
using GhostPalsSort.Config;
using GhostPalsSort.Logic.Session;
using GhostPalsSort.Logic.Tutorial;
using GhostPalsSort.Presentation.Tutorial;
using GhostPalsSort.Tests.Support;
using GhostPalsSort.Logic.Events;
using GhostPalsSort.Logic.Model;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace GhostPalsSort.Presentation.Tests
{
    public sealed class TutorialDirectorTests
    {
        private sealed class FakeView : ITutorialView
        {
            public string Message = string.Empty;
            public int HandTube = -1;
            public bool Hidden;
            public readonly Dictionary<int, bool> Marks = new Dictionary<int, bool>();

            public void SetMessage(string message)
            {
                Message = message;
                Hidden = false;
            }

            public void SetHand(int tubeId) => HandTube = tubeId;
            public void ClearHand() => HandTube = -1;
            public void ShowMark(int tubeId, bool valid) => Marks[tubeId] = valid;
            public void ClearMarks() => Marks.Clear();

            public void HideAll()
            {
                Message = string.Empty;
                HandTube = -1;
                Hidden = true;
                Marks.Clear();
            }
        }

        private TutorialConfig m_Config;
        private FakeView m_View;
        private GameSession m_Session;
        private TutorialDirector m_Director;

        [SetUp]
        public void SetUp()
        {
            m_Config = ScriptableObject.CreateInstance<TutorialConfig>();
            var so = new SerializedObject(m_Config);
            SerializedProperty levels = so.FindProperty("m_Levels");
            levels.arraySize = 2;
            FillLevel(levels.GetArrayElementAtIndex(0), 1,
                (TutorialStepKind.TapTube, 0, "pick"), (TutorialStepKind.TapTube, 1, "drop"));
            FillLevel(levels.GetArrayElementAtIndex(1), 2, (TutorialStepKind.ValidityMarks, 0, "same color"));
            so.ApplyModifiedPropertiesWithoutUndo();

            m_View = new FakeView();
            m_Session = new GameSession(new RecordingEventSink(), new FakeInventoryService(0, 0));
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(m_Config);
        }

        private static void FillLevel(SerializedProperty entry, int number, params (TutorialStepKind kind, int tube, string text)[] steps)
        {
            entry.FindPropertyRelative("LevelNumber").intValue = number;
            SerializedProperty array = entry.FindPropertyRelative("Steps");
            array.arraySize = steps.Length;
            for (int index = 0; index < steps.Length; index++)
            {
                SerializedProperty step = array.GetArrayElementAtIndex(index);
                step.FindPropertyRelative("Kind").enumValueIndex = (int)steps[index].kind;
                step.FindPropertyRelative("TubeIndex").intValue = steps[index].tube;
                step.FindPropertyRelative("Message").stringValue = steps[index].text;
            }
        }

        private void StartLevel(string dsl, int levelIndex)
        {
            m_Session.Start(LevelDataFactory.Parse(dsl), levelIndex, true);
            m_Director = new TutorialDirector(m_Config, m_View, m_Session, m_Session.Board);
            m_Director.OnLevelStarted(levelIndex);
        }

        [Test]
        public void LevelOne_ShowsHandOnTheLeftTube_AndRestrictsTaps()
        {
            StartLevel("T4:RRR|T4:R", 0);

            Assert.That(m_View.Message, Is.EqualTo("pick"));
            Assert.That(m_View.HandTube, Is.EqualTo(0));
            Assert.That(m_Director.Allows(0), Is.True);
            Assert.That(m_Director.Allows(1), Is.False);
        }

        [Test]
        public void LevelOne_LiftMovesTheHandToTheRightTube_AndTheMoveEndsIt()
        {
            StartLevel("T4:RRR|T4:R", 0);

            m_Director.OnGroupLifted(0);
            Assert.That(m_View.Message, Is.EqualTo("drop"));
            Assert.That(m_View.HandTube, Is.EqualTo(1));
            Assert.That(m_Director.Allows(0), Is.False);
            Assert.That(m_Director.Allows(1), Is.True);

            m_Director.OnPalsMoved(1, false);
            Assert.That(m_View.Hidden, Is.True);
            Assert.That(m_Director.IsActive, Is.False);
            Assert.That(m_Director.Allows(0), Is.True);
        }

        [Test]
        public void LevelTwo_ShowsNoHand_AndAllowsEveryTap()
        {
            StartLevel("T3:RR|T3:R|T3:G|T3:", 1);

            Assert.That(m_View.Message, Is.EqualTo("same color"));
            Assert.That(m_View.HandTube, Is.EqualTo(-1));
            Assert.That(m_Director.Allows(2), Is.True);
        }

        [Test]
        public void LevelTwo_LiftMarksEveryOtherTube_AndDropClearsThem()
        {
            StartLevel("T3:RR|T3:R|T3:G|T3:", 1);

            m_Session.Tap(0);
            m_Director.OnGroupLifted(0);

            Assert.That(m_View.Marks.Count, Is.EqualTo(3));
            Assert.That(m_View.Marks[1], Is.True);
            Assert.That(m_View.Marks[2], Is.False);
            Assert.That(m_View.Marks[3], Is.True);

            m_Director.OnGroupDropped();
            Assert.That(m_View.Marks, Is.Empty);
        }

        [Test]
        public void LevelTwo_MoveClearsMarks_ButKeepsTheMessage()
        {
            StartLevel("T3:RR|T3:R|T3:G|T3:", 1);
            m_Director.OnGroupLifted(0);

            m_Director.OnPalsMoved(1, false);

            Assert.That(m_View.Marks, Is.Empty);
            Assert.That(m_View.Message, Is.EqualTo("same color"));
        }

        [TestCase(2)]
        [TestCase(7)]
        [TestCase(-1)]
        public void OtherLevels_AndThePinnedTestLevel_HaveNoTutorial(int levelIndex)
        {
            StartLevel("T3:RR|T3:R", levelIndex);

            Assert.That(m_Director.IsActive, Is.False);
            Assert.That(m_View.Hidden, Is.True);
            Assert.That(m_Director.Allows(1), Is.True);

            m_Director.OnGroupLifted(0);
            Assert.That(m_View.Marks, Is.Empty);
        }

        [Test]
        public void RestartingTheLevel_ShowsTheTutorialAgain()
        {
            StartLevel("T4:RRR|T4:R", 0);
            m_Director.OnGroupLifted(0);
            m_Director.OnPalsMoved(1, false);

            m_Director.OnLevelStarted(0);

            Assert.That(m_View.HandTube, Is.EqualTo(0));
            Assert.That(m_Director.Allows(1), Is.False);
        }

        [Test]
        public void Win_HidesTheOverlay()
        {
            StartLevel("T4:RRR|T4:R", 0);

            m_Director.OnLevelWon();

            Assert.That(m_View.Hidden, Is.True);
            Assert.That(m_Director.Allows(1), Is.True);
        }
    }
}
