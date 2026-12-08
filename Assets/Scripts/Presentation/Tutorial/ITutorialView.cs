namespace GhostPalsSort.Presentation.Tutorial
{
    // What the tutorial director drives: one message, a hand over one tube, and check/cross marks above tubes.
    public interface ITutorialView
    {
        void SetMessage(string message);
        void SetHand(int tubeId);
        void ClearHand();
        void ShowMark(int tubeId, bool valid);
        void ClearMarks();
        void HideAll();
    }
}
