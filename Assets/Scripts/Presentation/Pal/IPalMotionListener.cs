namespace GhostPalsSort.Presentation.Pal
{
    public interface IPalMotionListener
    {
        void OnPalLanded(int tubeId);
        void OnPalSettled(int sourceTube, int targetTube);
        void OnTubeCompleted(int tubeId);
    }
}
