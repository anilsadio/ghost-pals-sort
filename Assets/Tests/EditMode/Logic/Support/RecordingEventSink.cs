using System.Collections.Generic;
using GhostPalsSort.Logic.Events;
using NUnit.Framework;

namespace GhostPalsSort.Logic.Tests.Support
{
    // Records every sink call in order. Payloads are boxed message structs (test-only code).
    public sealed class RecordingEventSink : IGameEventSink
    {
        private readonly List<RecordedEvent> m_Events = new List<RecordedEvent>();
        private readonly List<EventKind> m_Kinds = new List<EventKind>();

        public int Count => m_Events.Count;

        public IReadOnlyList<EventKind> Kinds => m_Kinds;

        public IReadOnlyList<RecordedEvent> Events => m_Events;

        public void Clear()
        {
            m_Events.Clear();
            m_Kinds.Clear();
        }

        public int CountOf(EventKind kind)
        {
            int count = 0;
            for (int index = 0; index < m_Kinds.Count; index++)
            {
                if (m_Kinds[index] == kind)
                {
                    count++;
                }
            }

            return count;
        }

        // Returns all recorded payloads of the given message type, in order.
        public List<TMessage> OfType<TMessage>() where TMessage : struct
        {
            var result = new List<TMessage>();
            for (int index = 0; index < m_Events.Count; index++)
            {
                if (m_Events[index].Payload is TMessage message)
                {
                    result.Add(message);
                }
            }

            return result;
        }

        // Returns the most recent payload of the given message type; fails the test if none was recorded.
        public TMessage Last<TMessage>() where TMessage : struct
        {
            for (int index = m_Events.Count - 1; index >= 0; index--)
            {
                if (m_Events[index].Payload is TMessage message)
                {
                    return message;
                }
            }

            Assert.Fail($"No recorded event of type {typeof(TMessage).Name}.");
            return default;
        }

        // Asserts the recorded kinds equal the expected kinds exactly.
        public void AssertSequence(params EventKind[] expected)
        {
            Assert.That(m_Kinds, Is.EqualTo(expected), "Recorded event sequence differs.");
        }

        // Asserts the expected kinds occur in order, other events may be interleaved.
        public void AssertContainsInOrder(params EventKind[] expected)
        {
            int next = 0;
            for (int index = 0; index < m_Kinds.Count && next < expected.Length; index++)
            {
                if (m_Kinds[index] == expected[next])
                {
                    next++;
                }
            }

            Assert.That(next, Is.EqualTo(expected.Length),
                $"Expected subsequence not found. Matched {next}/{expected.Length}; first missing: "
                + (next < expected.Length ? expected[next].ToString() : "none")
                + $". Recorded: [{string.Join(", ", m_Kinds)}]");
        }

        public void OnLevelStarted(in LevelStartedMessage message) => Record(EventKind.LevelStarted, message);

        public void OnGroupLifted(in GroupLiftedMessage message) => Record(EventKind.GroupLifted, message);

        public void OnGroupDropped(in GroupDroppedMessage message) => Record(EventKind.GroupDropped, message);

        public void OnPalsMoved(in PalsMovedMessage message) => Record(EventKind.PalsMoved, message);

        public void OnPalRevealed(in PalRevealedMessage message) => Record(EventKind.PalRevealed, message);

        public void OnTubeLocked(in TubeLockedMessage message) => Record(EventKind.TubeLocked, message);

        public void OnCoverOpened(in CoverOpenedMessage message) => Record(EventKind.CoverOpened, message);

        public void OnGiverRefilled(in GiverRefilledMessage message) => Record(EventKind.GiverRefilled, message);

        public void OnGiverClosed(in GiverClosedMessage message) => Record(EventKind.GiverClosed, message);

        public void OnExtraTubeAdded(in ExtraTubeAddedMessage message) => Record(EventKind.ExtraTubeAdded, message);

        public void OnBoosterStateChanged(in BoosterStateChangedMessage message) => Record(EventKind.BoosterStateChanged, message);

        public void OnNoMoves(in NoMovesMessage message) => Record(EventKind.NoMoves, message);

        public void OnMovesRestored(in MovesRestoredMessage message) => Record(EventKind.MovesRestored, message);

        public void OnLevelWon(in LevelWonMessage message) => Record(EventKind.LevelWon, message);

        private void Record(EventKind kind, object payload)
        {
            m_Events.Add(new RecordedEvent(kind, payload));
            m_Kinds.Add(kind);
        }
    }
}
