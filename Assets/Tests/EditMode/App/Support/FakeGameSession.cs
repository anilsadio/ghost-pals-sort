using System;
using System.Collections.Generic;
using GhostPalsSort.Logic.Model;
using GhostPalsSort.Logic.Session;

namespace GhostPalsSort.App.Tests.Support
{
    public sealed class FakeGameSession : IGameSession
    {
        public readonly struct StartCall
        {
            public readonly LevelData Level;
            public readonly int Index;
            public readonly bool BoostersUnlocked;

            public StartCall(LevelData level, int index, bool boostersUnlocked)
            {
                Level = level;
                Index = index;
                BoostersUnlocked = boostersUnlocked;
            }
        }

        private readonly List<StartCall> m_Starts = new List<StartCall>();

        public IReadOnlyList<StartCall> Starts => m_Starts;

        public StartCall LastStart => m_Starts[m_Starts.Count - 1];

        /// <summary>Runs inside <see cref="Start"/>, like the events a real session publishes while starting.</summary>
        public Action WhileStarting { get; set; }

        public IBoardReader Board => throw new NotSupportedException();

        public bool IsFinished => false;

        public void Start(LevelData level, int levelIndex, bool boostersUnlocked)
        {
            m_Starts.Add(new StartCall(level, levelIndex, boostersUnlocked));
            WhileStarting?.Invoke();
        }

        public void Tap(int tubeId)
        {
        }

        public void Undo()
        {
        }

        public void UseExtraTube()
        {
        }

        public void RefreshBoosters()
        {
        }
    }
}
