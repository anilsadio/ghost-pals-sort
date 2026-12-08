namespace GhostPalsSort.Logic.Services
{
    // Which "New Item Unlocked" popups the player has already seen, by milestone id.
    public interface IUnlockSeenStore
    {
        bool IsSeen(string id);

        void MarkSeen(string id);
    }
}
