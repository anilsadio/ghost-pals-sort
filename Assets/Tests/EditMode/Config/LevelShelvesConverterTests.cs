using GhostPalsSort.Config.Levels;
using GhostPalsSort.Logic.Model;
using NUnit.Framework;
#if UNITY_EDITOR
using UnityEditor;
#endif
using UnityEngine;

namespace GhostPalsSort.Config.Tests
{
    // Editor-only assembly (see the asmdef): SerializedObject is always available here.
    [TestFixture]
    public sealed class LevelShelvesConverterTests
    {
        private LevelDefinition m_Definition;
        private SerializedObject m_Serialized;

        [SetUp]
        public void SetUp()
        {
            m_Definition = ScriptableObject.CreateInstance<LevelDefinition>();
            m_Serialized = new SerializedObject(m_Definition);
        }

        [TearDown]
        public void TearDown()
        {
            m_Serialized.Dispose();
            Object.DestroyImmediate(m_Definition);
        }

        private void AddShelf(Vector2 position)
        {
            SerializedProperty shelves = m_Serialized.FindProperty("m_Shelves");
            shelves.InsertArrayElementAtIndex(shelves.arraySize);
            shelves.GetArrayElementAtIndex(shelves.arraySize - 1).vector2Value = position;
        }

        private LevelData Convert()
        {
            m_Serialized.ApplyModifiedProperties();
            return LevelDataConverter.Convert(m_Definition);
        }

        private void SetWidths(params float[] widths)
        {
            SerializedProperty property = m_Serialized.FindProperty("m_ShelfWidths");
            property.arraySize = widths.Length;
            for (int widthIndex = 0; widthIndex < widths.Length; widthIndex++)
            {
                property.GetArrayElementAtIndex(widthIndex).floatValue = widths[widthIndex];
            }
        }

        [Test]
        public void Convert_NoWidths_DefaultsToNaturalWidth()
        {
            AddShelf(new Vector2(1f, 2f));

            Assert.That(Convert().Shelves[0].Width, Is.EqualTo(1f));
        }

        [Test]
        public void Convert_ReadsWidths_MissingEntryIsOne_ClampsToRange()
        {
            AddShelf(Vector2.zero);
            AddShelf(Vector2.zero);
            AddShelf(Vector2.zero);
            SetWidths(2.5f, 9f);

            LevelData level = Convert();

            Assert.That(level.Shelves[0].Width, Is.EqualTo(2.5f));
            Assert.That(level.Shelves[1].Width, Is.EqualTo(4f));
            Assert.That(level.Shelves[2].Width, Is.EqualTo(1f));
        }

        [Test]
        public void Convert_NoShelves_ProducesZeroShelves()
        {
            LevelData level = Convert();

            Assert.That(level.Shelves.Count, Is.EqualTo(0));
        }

        [Test]
        public void Convert_ShelfCount_MatchesDefinition()
        {
            AddShelf(new Vector2(1f, -2f));
            AddShelf(new Vector2(3f, -4f));

            LevelData level = Convert();

            Assert.That(level.Shelves.Count, Is.EqualTo(2));
        }

        [Test]
        public void Convert_ShelfPosition_MapsToXAndY()
        {
            AddShelf(new Vector2(1.5f, -2.25f));

            LevelData level = Convert();

            Assert.That((level.Shelves[0].X, level.Shelves[0].Y), Is.EqualTo((1.5f, -2.25f)));
        }

        [Test]
        public void Convert_ShelfOrder_IsPreserved()
        {
            AddShelf(new Vector2(1f, 0f));
            AddShelf(new Vector2(2f, 0f));
            AddShelf(new Vector2(3f, 0f));

            LevelData level = Convert();

            Assert.That(
                new[] { level.Shelves[0].X, level.Shelves[1].X, level.Shelves[2].X },
                Is.EqualTo(new[] { 1f, 2f, 3f }));
        }
    }
}
