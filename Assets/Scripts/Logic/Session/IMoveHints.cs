namespace GhostPalsSort.Logic.Session
{
    // Read-only answer to "may the top group of one tube go onto another right now" (the tutorial's check and cross).
    public interface IMoveHints
    {
        bool CanDrop(int sourceTube, int targetTube);
    }
}
