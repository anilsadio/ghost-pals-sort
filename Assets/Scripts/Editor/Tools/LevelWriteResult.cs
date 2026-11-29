using GhostPalsSort.Config.Levels;
using GhostPalsSort.Logic.Model;
using GhostPalsSort.Logic.Solving;

namespace GhostPalsSort.Editor.Tools
{
    public sealed class LevelWriteResult
    {
        public LevelWriteResult(bool success, string message, LevelData level, SolverResult solution, LevelDefinition definition)
        {
            Success = success;
            Message = message;
            Level = level;
            Solution = solution;
            Definition = definition;
        }

        public bool Success { get; }
        public string Message { get; }
        public LevelData Level { get; }
        public SolverResult Solution { get; }
        public LevelDefinition Definition { get; }
    }
}
