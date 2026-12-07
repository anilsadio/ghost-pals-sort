using GhostPalsSort.App.Flow;
using GhostPalsSort.Config.Levels;
using NUnit.Framework;
using UnityEditor;

namespace GhostPalsSort.Editor.Tests
{
    public sealed class LevelOverrideTests
    {
        private const string k_TestLevelPath = "Assets/Data/Levels/Level_001.asset";

        [SetUp]
        public void SetUp()
        {
            EditorPrefs.DeleteKey(LevelOverrideKeys.Index);
            EditorPrefs.DeleteKey(LevelOverrideKeys.Asset);
        }

        [TearDown]
        public void TearDown()
        {
            EditorPrefs.DeleteKey(LevelOverrideKeys.Index);
            EditorPrefs.DeleteKey(LevelOverrideKeys.Asset);
        }

        [Test]
        public void TryGetAsset_WithoutKey_ReturnsFalse()
        {
            Assert.That(LevelOverride.TryGetAsset(out LevelDefinition level), Is.False);
            Assert.That(level == null, Is.True);
        }

        [Test]
        public void TryGetAsset_WithPinnedPath_LoadsAssetAndDeletesKey()
        {
            EditorPrefs.SetString(LevelOverrideKeys.Asset, k_TestLevelPath);

            Assert.That(LevelOverride.TryGetAsset(out LevelDefinition level), Is.True);
            Assert.That(level != null, Is.True);
            Assert.That(EditorPrefs.HasKey(LevelOverrideKeys.Asset), Is.False);
        }

        [Test]
        public void TryGetAsset_WithMissingAsset_ReturnsFalseAndDeletesKey()
        {
            EditorPrefs.SetString(LevelOverrideKeys.Asset, "Assets/Data/Levels/DoesNotExist.asset");

            Assert.That(LevelOverride.TryGetAsset(out LevelDefinition level), Is.False);
            Assert.That(level == null, Is.True);
            Assert.That(EditorPrefs.HasKey(LevelOverrideKeys.Asset), Is.False);
        }

        [Test]
        public void TryGet_LeavesPinnedAssetKey()
        {
            EditorPrefs.SetString(LevelOverrideKeys.Asset, k_TestLevelPath);
            EditorPrefs.SetInt(LevelOverrideKeys.Index, 3);

            Assert.That(LevelOverride.TryGet(out int index), Is.True);
            Assert.That(index, Is.EqualTo(3));
            Assert.That(EditorPrefs.HasKey(LevelOverrideKeys.Asset), Is.True);
        }
    }
}
