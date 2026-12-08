namespace GhostPalsSort.Logic.Session
{
    /// <summary>Read-only view of the current board: layout plus visible state.</summary>
    public interface IBoardReader : IBoardLayout, IBoardState
    {
    }
}
