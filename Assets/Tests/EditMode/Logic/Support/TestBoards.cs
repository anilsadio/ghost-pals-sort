using GhostPalsSort.Logic.Model;
using GhostPalsSort.Logic.Session;

namespace GhostPalsSort.Logic.Tests.Support
{
    public static class TestBoards
    {
        public static BoardModel Build(string dsl)
        {
            return LevelBuilder.Build(LevelDataFactory.Parse(dsl));
        }
    }
}
