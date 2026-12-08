using GhostPalsSort.Logic.Model;

namespace GhostPalsSort.Logic.Session
{
    /// <summary>
    /// Facade over one level in play and the only mutator of the board. Every call applies synchronously and reports
    /// its consequences through <see cref="Events.IGameEventSink"/>; calls that are not allowed right now are ignored.
    /// </summary>
    public interface IGameSession
    {
        /// <summary>Stable read view of the current board; the same instance across restarts.</summary>
        IBoardReader Board { get; }

        /// <summary>True once the level is won; later taps, undo and boosters are ignored until the next Start.</summary>
        bool IsFinished { get; }

        void Start(LevelData level, int levelIndex, bool boostersUnlocked);

        /// <summary>Taps a tube; an id outside the board (for example a tap on empty space) drops any selection.</summary>
        void Tap(int tubeId);

        void Undo();
        void UseExtraTube();

        /// <summary>Re-emits the booster state, for stock that changed outside a move; ignored before Start.</summary>
        void RefreshBoosters();
    }
}
