using System;
using GhostPalsSort.App.Flow;
using GhostPalsSort.Config.Levels;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace GhostPalsSort.App.Tests
{
    [TestFixture]
    public sealed class LevelSequenceCatalogTests
    {
        private const string k_SequencePath = "Assets/Data/Levels/LevelSequence.asset";

        private static LevelSequence LoadSequence()
        {
            var sequence = AssetDatabase.LoadAssetAtPath<LevelSequence>(k_SequencePath);
            Assert.That(sequence != null, Is.True, "Missing " + k_SequencePath);
            return sequence;
        }

        [Test]
        public void Constructor_WithAnEmptySequence_ThrowsAndNamesTheSequence()
        {
            var empty = ScriptableObject.CreateInstance<LevelSequence>();
            empty.name = "EmptyForTest";

            try
            {
                var exception = Assert.Throws<InvalidOperationException>(() => new LevelSequenceCatalog(empty));
                StringAssert.Contains("EmptyForTest", exception.Message);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(empty);
            }
        }

        [Test]
        public void Count_MatchesTheSequence()
        {
            LevelSequence sequence = LoadSequence();

            Assert.That(new LevelSequenceCatalog(sequence).Count, Is.EqualTo(sequence.Count));
        }

        [Test]
        public void Get_ReturnsTheConvertedLevel()
        {
            LevelSequence sequence = LoadSequence();

            var level = new LevelSequenceCatalog(sequence).Get(0);

            Assert.That(level.Id, Is.EqualTo(sequence.Get(0).Id));
        }

        [Test]
        public void Get_BelowZero_Throws()
        {
            var catalog = new LevelSequenceCatalog(LoadSequence());

            Assert.Throws<ArgumentOutOfRangeException>(() => catalog.Get(-1));
        }

        [Test]
        public void Get_PastTheEnd_Throws()
        {
            LevelSequence sequence = LoadSequence();
            var catalog = new LevelSequenceCatalog(sequence);

            Assert.Throws<ArgumentOutOfRangeException>(() => catalog.Get(sequence.Count));
        }

        [Test]
        public void AreBoostersUnlocked_FollowsTheSequence()
        {
            LevelSequence sequence = LoadSequence();
            var catalog = new LevelSequenceCatalog(sequence);

            for (int levelIndex = 0; levelIndex < sequence.Count; levelIndex++)
            {
                Assert.That(catalog.AreBoostersUnlocked(levelIndex), Is.EqualTo(sequence.AreBoostersUnlocked(levelIndex)));
            }
        }
    }
}
