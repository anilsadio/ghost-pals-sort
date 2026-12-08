using System;
using GhostPalsSort.Logic.Flow;
using GhostPalsSort.Logic.Model;

namespace GhostPalsSort.App.Flow
{
    /// <summary>A level of the authored roster: saves progress and continues with the next roster level.</summary>
    public sealed class RosterLevel : ICurrentLevel
    {
        private readonly ILevelCatalog m_Catalog;

        public RosterLevel(ILevelCatalog catalog, LevelLoop loop, int index)
        {
            m_Catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            if (loop == null)
            {
                throw new ArgumentNullException(nameof(loop));
            }

            Index = index;
            Slot = loop.SlotOf(index);
        }

        public LevelData Data => m_Catalog.Get(Slot);

        public int Index { get; }

        public int Slot { get; }

        public bool BoostersUnlocked => m_Catalog.AreBoostersUnlocked(Slot);

        public bool SavesProgress => true;

        public LevelStartRequest NextRequest(LevelProgressService progress)
        {
            return LevelStartRequest.Roster(progress.NextIndex);
        }
    }
}
