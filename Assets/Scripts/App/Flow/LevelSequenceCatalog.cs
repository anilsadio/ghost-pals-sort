using System;
using GhostPalsSort.Config.Levels;
using GhostPalsSort.Logic.Flow;
using GhostPalsSort.Logic.Model;

namespace GhostPalsSort.App.Flow
{
    /// <summary>The authored <see cref="LevelSequence"/> seen as pure level data.</summary>
    public sealed class LevelSequenceCatalog : ILevelCatalog
    {
        private readonly LevelSequence m_Sequence;

        public LevelSequenceCatalog(LevelSequence sequence)
        {
            if (sequence == null)
            {
                throw new ArgumentNullException(nameof(sequence));
            }

            if (sequence.Count == 0)
            {
                throw new InvalidOperationException(
                    $"LevelSequence '{sequence.name}' has no levels. Add at least one LevelDefinition to it.");
            }

            m_Sequence = sequence;
        }

        public int Count => m_Sequence.Count;

        public LevelData Get(int index)
        {
            if (index < 0 || index >= m_Sequence.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(index), index, $"Level index must be in [0, {m_Sequence.Count}).");
            }

            LevelDefinition definition = m_Sequence.Get(index);
            if (definition == null)
            {
                throw new InvalidOperationException($"LevelSequence '{m_Sequence.name}' has an empty slot at index {index}.");
            }

            return LevelDataConverter.Convert(definition);
        }

        public bool AreBoostersUnlocked(int index)
        {
            return m_Sequence.AreBoostersUnlocked(index);
        }
    }
}
