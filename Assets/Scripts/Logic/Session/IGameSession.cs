using GhostPalsSort.Logic.Model;

namespace GhostPalsSort.Logic.Session
{
    public interface IGameSession
    {
        bool IsFinished { get; }

        void Start(LevelData level, int levelIndex);
        void Tap(int tubeId);
        void Undo();
        void UseExtraTube();
    }
}
