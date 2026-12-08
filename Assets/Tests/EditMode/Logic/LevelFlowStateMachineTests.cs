using System;
using GhostPalsSort.Logic.Flow;
using NUnit.Framework;

namespace GhostPalsSort.Logic.Tests
{
    [TestFixture]
    public sealed class LevelFlowStateMachineTests
    {
        // Drives a fresh machine to the given state along legal transitions only.
        private static LevelFlowStateMachine MachineIn(LevelFlowState state)
        {
            var machine = new LevelFlowStateMachine();
            LevelFlowState[] path = state switch
            {
                LevelFlowState.Loading => Array.Empty<LevelFlowState>(),
                LevelFlowState.Playing => new[] { LevelFlowState.Playing },
                LevelFlowState.FailGrace => new[] { LevelFlowState.Playing, LevelFlowState.FailGrace },
                LevelFlowState.FailPopup => new[] { LevelFlowState.Playing, LevelFlowState.FailGrace, LevelFlowState.FailPopup },
                LevelFlowState.WinPresenting => new[] { LevelFlowState.Playing, LevelFlowState.WinPresenting },
                _ => new[] { LevelFlowState.Playing, LevelFlowState.WinPresenting, LevelFlowState.WinPopup }
            };

            for (int step = 0; step < path.Length; step++)
            {
                Assert.That(machine.TryEnter(path[step]), Is.True, $"setup step to {path[step]}");
            }

            return machine;
        }

        [Test]
        public void State_New_IsLoading()
        {
            Assert.That(new LevelFlowStateMachine().State, Is.EqualTo(LevelFlowState.Loading));
        }

        [TestCase(LevelFlowState.Loading, LevelFlowState.Playing)]
        [TestCase(LevelFlowState.Playing, LevelFlowState.FailGrace)]
        [TestCase(LevelFlowState.Playing, LevelFlowState.WinPresenting)]
        [TestCase(LevelFlowState.FailGrace, LevelFlowState.Playing)]
        [TestCase(LevelFlowState.FailGrace, LevelFlowState.FailPopup)]
        [TestCase(LevelFlowState.WinPresenting, LevelFlowState.WinPopup)]
        [TestCase(LevelFlowState.Loading, LevelFlowState.Loading)]
        [TestCase(LevelFlowState.Playing, LevelFlowState.Loading)]
        [TestCase(LevelFlowState.FailGrace, LevelFlowState.Loading)]
        [TestCase(LevelFlowState.FailPopup, LevelFlowState.Loading)]
        [TestCase(LevelFlowState.WinPresenting, LevelFlowState.Loading)]
        [TestCase(LevelFlowState.WinPopup, LevelFlowState.Loading)]
        public void TryEnter_LegalTransition_ReturnsTrue(LevelFlowState from, LevelFlowState to)
        {
            LevelFlowStateMachine machine = MachineIn(from);

            Assert.That(machine.TryEnter(to), Is.True);
        }

        [TestCase(LevelFlowState.Loading, LevelFlowState.Playing)]
        [TestCase(LevelFlowState.Playing, LevelFlowState.WinPresenting)]
        [TestCase(LevelFlowState.FailGrace, LevelFlowState.FailPopup)]
        [TestCase(LevelFlowState.WinPopup, LevelFlowState.Loading)]
        public void TryEnter_LegalTransition_MovesToTarget(LevelFlowState from, LevelFlowState to)
        {
            LevelFlowStateMachine machine = MachineIn(from);

            machine.TryEnter(to);

            Assert.That(machine.State, Is.EqualTo(to));
        }

        [TestCase(LevelFlowState.Loading, LevelFlowState.FailGrace)]
        [TestCase(LevelFlowState.Loading, LevelFlowState.WinPopup)]
        [TestCase(LevelFlowState.Playing, LevelFlowState.Playing)]
        [TestCase(LevelFlowState.Playing, LevelFlowState.FailPopup)]
        [TestCase(LevelFlowState.Playing, LevelFlowState.WinPopup)]
        [TestCase(LevelFlowState.FailGrace, LevelFlowState.WinPresenting)]
        [TestCase(LevelFlowState.FailPopup, LevelFlowState.Playing)]
        [TestCase(LevelFlowState.WinPresenting, LevelFlowState.Playing)]
        [TestCase(LevelFlowState.WinPresenting, LevelFlowState.FailGrace)]
        [TestCase(LevelFlowState.WinPopup, LevelFlowState.Playing)]
        public void TryEnter_IllegalTransition_ReturnsFalse(LevelFlowState from, LevelFlowState to)
        {
            LevelFlowStateMachine machine = MachineIn(from);

            Assert.That(machine.TryEnter(to), Is.False);
        }

        [TestCase(LevelFlowState.Loading, LevelFlowState.WinPopup)]
        [TestCase(LevelFlowState.Playing, LevelFlowState.FailPopup)]
        [TestCase(LevelFlowState.WinPresenting, LevelFlowState.Playing)]
        public void TryEnter_IllegalTransition_KeepsState(LevelFlowState from, LevelFlowState to)
        {
            LevelFlowStateMachine machine = MachineIn(from);

            machine.TryEnter(to);

            Assert.That(machine.State, Is.EqualTo(from));
        }

        [TestCase(LevelFlowState.Loading, false)]
        [TestCase(LevelFlowState.Playing, false)]
        [TestCase(LevelFlowState.FailGrace, false)]
        [TestCase(LevelFlowState.FailPopup, true)]
        [TestCase(LevelFlowState.WinPresenting, true)]
        [TestCase(LevelFlowState.WinPopup, true)]
        public void IsLevelOver_InState_MatchesWhetherTheLevelEnded(LevelFlowState state, bool expected)
        {
            Assert.That(MachineIn(state).IsLevelOver, Is.EqualTo(expected));
        }
    }
}
