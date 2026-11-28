namespace GhostPalsSort.Logic.Session
{
    public interface ILevelFlow
    {
        void Next();
        void Restart();
        void Load(int index);
    }
}
