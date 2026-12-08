using GhostPalsSort.Logic.Model;
using GhostPalsSort.Logic.Session;
using GhostPalsSort.Tests.Support;
using NUnit.Framework;

namespace GhostPalsSort.Logic.Tests
{
    // Shared setup for the GameSession fixtures (one fixture per feature).
    public abstract class GameSessionFixture
    {
        // Solvable two-color level: taps 0,2 | 1,0 locks Red | 2,1 locks Green and wins.
        protected const string k_WinLevel = "T2:RG|T2:GR|T2:";

        // Start has moves (tube 1 -> tube 0); after that move nothing is possible.
        protected const string k_StuckAfterMoveLevel = "T3:R|T3:GBR|T3:BGG";

        // Full and mixed: no move at start.
        protected const string k_StuckAtStartLevel = "T2:RG|T2:GR";

        protected RecordingEventSink m_Sink;
        protected FakeInventoryService m_Inventory;
        protected GameSession m_Session;

        [SetUp]
        public void SetUpSession()
        {
            m_Sink = new RecordingEventSink();
            m_Inventory = new FakeInventoryService(5, 3);
            m_Session = new GameSession(m_Sink, m_Inventory);
        }

        protected void Start(string dsl)
        {
            m_Session.Start(LevelDataFactory.Parse(dsl), 0, true);
        }

        protected void Taps(params int[] tubes)
        {
            for (int index = 0; index < tubes.Length; index++)
            {
                m_Session.Tap(tubes[index]);
            }
        }

        private protected BoardModel GetBoard()
        {
            return m_Session.CurrentBoard;
        }
    }
}
