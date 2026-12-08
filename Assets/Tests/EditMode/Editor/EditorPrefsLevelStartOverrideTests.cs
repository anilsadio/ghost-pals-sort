using GhostPalsSort.App.Flow;
using NUnit.Framework;
using UnityEditor;

namespace GhostPalsSort.Editor.Tests
{
    public sealed class EditorPrefsLevelStartOverrideTests
    {
        private const string k_TestLevelPath = "Assets/Data/Levels/Level_001.asset";

        private EditorPrefsLevelStartOverride m_Override;
        private int m_SavedIndex;
        private string m_SavedAsset;

        [SetUp]
        public void SetUp()
        {
            // The keys are the developer's real editor state: remember them, test from a clean slate, put them back.
            m_SavedIndex = EditorPrefs.GetInt(LevelOverrideKeys.Index, -1);
            m_SavedAsset = EditorPrefs.GetString(LevelOverrideKeys.Asset, string.Empty);
            EditorPrefs.DeleteKey(LevelOverrideKeys.Index);
            EditorPrefs.DeleteKey(LevelOverrideKeys.Asset);
            m_Override = new EditorPrefsLevelStartOverride();
        }

        [TearDown]
        public void TearDown()
        {
            Restore(LevelOverrideKeys.Index, m_SavedIndex >= 0, () => EditorPrefs.SetInt(LevelOverrideKeys.Index, m_SavedIndex));
            Restore(LevelOverrideKeys.Asset, m_SavedAsset.Length > 0, () => EditorPrefs.SetString(LevelOverrideKeys.Asset, m_SavedAsset));
        }

        private static void Restore(string key, bool hadValue, System.Action write)
        {
            EditorPrefs.DeleteKey(key);
            if (hadValue)
            {
                write();
            }
        }

        [Test]
        public void TryTake_WithoutKeys_ReturnsFalse()
        {
            Assert.That(m_Override.TryTake(out _), Is.False);
        }

        [Test]
        public void TryTake_WithIndexKey_ReturnsRosterRequestAndDeletesKey()
        {
            EditorPrefs.SetInt(LevelOverrideKeys.Index, 3);

            Assert.That(m_Override.TryTake(out LevelStartRequest request), Is.True);
            Assert.That(request.IsPinned, Is.False);
            Assert.That(request.RosterIndex, Is.EqualTo(3));
            Assert.That(EditorPrefs.HasKey(LevelOverrideKeys.Index), Is.False);
        }

        [Test]
        public void TryTake_WithPinnedPath_ReturnsPinnedRequestAndDeletesKey()
        {
            EditorPrefs.SetString(LevelOverrideKeys.Asset, k_TestLevelPath);

            Assert.That(m_Override.TryTake(out LevelStartRequest request), Is.True);
            Assert.That(request.IsPinned, Is.True);
            Assert.That(EditorPrefs.HasKey(LevelOverrideKeys.Asset), Is.False);
        }

        [Test]
        public void TryTake_WithMissingAsset_ReturnsFalseAndDeletesKey()
        {
            EditorPrefs.SetString(LevelOverrideKeys.Asset, "Assets/Data/Levels/DoesNotExist.asset");

            Assert.That(m_Override.TryTake(out _), Is.False);
            Assert.That(EditorPrefs.HasKey(LevelOverrideKeys.Asset), Is.False);
        }

        [Test]
        public void TryTake_WithBothKeys_PrefersThePinnedAssetAndLeavesTheIndexKey()
        {
            EditorPrefs.SetString(LevelOverrideKeys.Asset, k_TestLevelPath);
            EditorPrefs.SetInt(LevelOverrideKeys.Index, 3);

            Assert.That(m_Override.TryTake(out LevelStartRequest request), Is.True);
            Assert.That(request.IsPinned, Is.True);
            Assert.That(EditorPrefs.HasKey(LevelOverrideKeys.Index), Is.True);
        }
    }
}
