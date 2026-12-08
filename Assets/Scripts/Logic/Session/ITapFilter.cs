namespace GhostPalsSort.Logic.Session
{
    // Asked by the input before a tap reaches the session; a tutorial step can restrict taps to one tube.
    public interface ITapFilter
    {
        bool Allows(int tubeId);
    }
}
