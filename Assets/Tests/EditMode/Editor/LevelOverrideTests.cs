using GhostPalsSort.App.Flow;
using GhostPalsSort.Config.Levels;
using NUnit.Framework;
using UnityEditor;

namespace GhostPalsSort.Editor.Tests
{
    public sealed class LevelOverrideTests
    {
        private const string k_Key = "GhostPalsSort.PlayLevelOverride";
        private const string k_AssetKey = "GhostPalsSort.PlayLevelOverrideAsset";
        private const string k_TestLevelPath = "Assets/Data/Levels/Level_001.asset";

        [SetUp]
        public void SetUp()
        {
            EditorPrefs.DeleteKey(k_Key);
            EditorPrefs.DeleteKey(k_AssetKey);
        }

        [TearDown]
        public void TearDown()
        {
            EditorPrefs.DeleteKey(k_Key);
            EditorPrefs.DeleteKey(k_AssetKey);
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
            EditorPrefs.SetString(k_AssetKey, k_TestLevelPath);

            Assert.That(LevelOverride.TryGetAsset(out LevelDefinition level), Is.True);
            Assert.That(level != null, Is.True);
            Assert.That(EditorPrefs.HasKey(k_AssetKey), Is.False);
        }

        [Test]
        public void TryGetAsset_WithMissingAsset_ReturnsFalseAndDeletesKey()
        {
            EditorPrefs.SetString(k_AssetKey, "Assets/Data/Levels/DoesNotExist.asset");

            Assert.That(LevelOverride.TryGetAsset(out LevelDefinition level), Is.False);
            Assert.That(level == null, Is.True);
            Assert.That(EditorPrefs.HasKey(k_AssetKey), Is.False);
        }

        [Test]
        public void TryGet_ClearsPinnedAssetKey()
        {
            EditorPrefs.SetString(k_AssetKey, k_TestLevelPath);
            EditorPrefs.SetInt(k_Key, 3);

            Assert.That(LevelOverride.TryGet(out int index), Is.True);
            Assert.That(index, Is.EqualTo(3));
            Assert.That(EditorPrefs.HasKey(k_AssetKey), Is.False);
        }
    }
}
