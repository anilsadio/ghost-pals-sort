using GhostPalsSort.Config.Levels;

namespace GhostPalsSort.Editor.LevelEditor
{
    // Where a level sits in the play order (LevelSequence), for panels that only need to ask.
    public interface IRosterQuery
    {
        // The level's position in the roster, or -1 when it is not listed.
        int IndexOf(LevelDefinition level);
    }
}
