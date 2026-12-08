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
    public sealed class LevelDataConverterTests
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

        private SerializedProperty AddTube(TubeKind kind, int capacity, Vector2 position)
        {
            SerializedProperty tubes = m_Serialized.FindProperty("m_Tubes");
            tubes.InsertArrayElementAtIndex(tubes.arraySize);
            SerializedProperty tube = tubes.GetArrayElementAtIndex(tubes.arraySize - 1);
            tube.FindPropertyRelative("m_Kind").intValue = (int)kind;
            tube.FindPropertyRelative("m_Capacity").intValue = capacity;
            tube.FindPropertyRelative("m_Position").vector2Value = position;
            tube.FindPropertyRelative("m_BoundColor").intValue = (int)PalColor.None;
            tube.FindPropertyRelative("m_CoverColor").intValue = (int)PalColor.None;
            tube.FindPropertyRelative("m_GiverVisibleSlots").intValue = 0;
            tube.FindPropertyRelative("m_Contents").ClearArray();
            tube.FindPropertyRelative("m_GiverQueue").ClearArray();
            return tube;
        }

        private static void AddPal(SerializedProperty list, PalColor color, bool mystery)
        {
            list.InsertArrayElementAtIndex(list.arraySize);
            SerializedProperty pal = list.GetArrayElementAtIndex(list.arraySize - 1);
            pal.FindPropertyRelative("m_Color").intValue = (int)color;
            pal.FindPropertyRelative("m_IsMystery").boolValue = mystery;
        }

        private LevelData Convert()
        {
            m_Serialized.ApplyModifiedProperties();
            return LevelDataConverter.Convert(m_Definition);
        }

        [Test]
        public void Convert_NullDefinition_Throws()
        {
            Assert.Throws<System.ArgumentNullException>(() => LevelDataConverter.Convert(null));
        }

        [Test]
        public void Convert_Difficulty_IsMapped()
        {
            m_Serialized.FindProperty("m_Difficulty").enumValueIndex = (int)LevelDifficulty.Hard;

            LevelData level = Convert();

            Assert.That(level.Difficulty, Is.EqualTo(LevelDifficulty.Hard));
        }

        [Test]
        public void Convert_DifficultyUnset_IsNormal()
        {
            Assert.That(Convert().Difficulty, Is.EqualTo(LevelDifficulty.Normal));
        }

        [Test]
        public void Convert_LevelId_IsMapped()
        {
            m_Serialized.FindProperty("m_Id").stringValue = "lvl";

            LevelData level = Convert();

            Assert.That(level.Id, Is.EqualTo("lvl"));
        }

        [Test]
        public void Convert_ExtraTubeCapacity_IsMapped()
        {
            m_Serialized.FindProperty("m_TargetCapacity").intValue = 6;

            LevelData level = Convert();

            Assert.That(level.ExtraTubeCapacity, Is.EqualTo(6));
        }

        [Test]
        public void Convert_ExtraTubeSpot_MapsToXAndY()
        {
            m_Serialized.FindProperty("m_ExtraTubeSpot").vector2Value = new Vector2(3.5f, -1.25f);

            LevelData level = Convert();

            Assert.That(level.ExtraTubeSpotX, Is.EqualTo(3.5f));
            Assert.That(level.ExtraTubeSpotY, Is.EqualTo(-1.25f));
        }

        [Test]
        public void Convert_TubePosition_MapsToXAndY()
        {
            AddTube(TubeKind.Target, 4, new Vector2(2f, 7.5f));

            LevelData level = Convert();

            Assert.That(level.Tubes[0].X, Is.EqualTo(2f));
            Assert.That(level.Tubes[0].Y, Is.EqualTo(7.5f));
        }

        [Test]
        public void Convert_TubeKindAndCapacity_AreMapped()
        {
            AddTube(TubeKind.Reserve, 2, Vector2.zero);

            LevelData level = Convert();

            Assert.That(level.Tubes[0].Kind, Is.EqualTo(TubeKind.Reserve));
            Assert.That(level.Tubes[0].Capacity, Is.EqualTo(2));
        }

        [Test]
        public void Convert_Contents_PreserveOrder()
        {
            SerializedProperty tube = AddTube(TubeKind.Target, 4, Vector2.zero);
            SerializedProperty contents = tube.FindPropertyRelative("m_Contents");
            AddPal(contents, PalColor.Red, false);
            AddPal(contents, PalColor.Blue, false);
            AddPal(contents, PalColor.Green, false);

            LevelData level = Convert();

            Assert.That(level.Tubes[0].Contents.Count, Is.EqualTo(3));
            Assert.That(level.Tubes[0].Contents[0].Color, Is.EqualTo(PalColor.Red));
            Assert.That(level.Tubes[0].Contents[1].Color, Is.EqualTo(PalColor.Blue));
            Assert.That(level.Tubes[0].Contents[2].Color, Is.EqualTo(PalColor.Green));
        }

        [Test]
        public void Convert_MysteryPal_MapsMysteryFlag()
        {
            SerializedProperty tube = AddTube(TubeKind.Target, 4, Vector2.zero);
            SerializedProperty contents = tube.FindPropertyRelative("m_Contents");
            AddPal(contents, PalColor.Red, true);
            AddPal(contents, PalColor.Blue, false);

            LevelData level = Convert();

            Assert.That(level.Tubes[0].Contents[0].IsMystery, Is.True);
            Assert.That(level.Tubes[0].Contents[1].IsMystery, Is.False);
        }

        [Test]
        public void Convert_BoundAndCoverColors_AreMapped()
        {
            SerializedProperty tube = AddTube(TubeKind.Target, 4, Vector2.zero);
            tube.FindPropertyRelative("m_BoundColor").intValue = (int)PalColor.Teal;
            tube.FindPropertyRelative("m_CoverColor").intValue = (int)PalColor.Pink;

            LevelData level = Convert();

            Assert.That(level.Tubes[0].BoundColor, Is.EqualTo(PalColor.Teal));
            Assert.That(level.Tubes[0].CoverColor, Is.EqualTo(PalColor.Pink));
        }

        [Test]
        public void Convert_GiverQueue_PreservesOrderAndSlots()
        {
            SerializedProperty tube = AddTube(TubeKind.Giver, 2, Vector2.zero);
            tube.FindPropertyRelative("m_GiverVisibleSlots").intValue = 2;
            SerializedProperty queue = tube.FindPropertyRelative("m_GiverQueue");
            AddPal(queue, PalColor.Orange, false);
            AddPal(queue, PalColor.Purple, false);

            LevelData level = Convert();

            Assert.That(level.Tubes[0].GiverVisibleSlots, Is.EqualTo(2));
            Assert.That(level.Tubes[0].GiverQueue.Count, Is.EqualTo(2));
            Assert.That(level.Tubes[0].GiverQueue[0].Color, Is.EqualTo(PalColor.Orange));
            Assert.That(level.Tubes[0].GiverQueue[1].Color, Is.EqualTo(PalColor.Purple));
        }

        [Test]
        public void Convert_TubeWithoutPals_ProducesEmptyLists()
        {
            AddTube(TubeKind.Target, 4, Vector2.zero);

            LevelData level = Convert();

            Assert.That(level.Tubes[0].Contents, Is.Empty);
            Assert.That(level.Tubes[0].GiverQueue, Is.Empty);
        }

        [Test]
        public void Convert_NoTubes_ProducesEmptyTubeList()
        {
            LevelData level = Convert();

            Assert.That(level.Tubes, Is.Empty);
        }

        [Test]
        public void Convert_MultipleTubes_PreserveOrder()
        {
            AddTube(TubeKind.Target, 4, new Vector2(0f, 0f));
            AddTube(TubeKind.Reserve, 2, new Vector2(1f, 0f));

            LevelData level = Convert();

            Assert.That(level.Tubes.Count, Is.EqualTo(2));
            Assert.That(level.Tubes[0].Kind, Is.EqualTo(TubeKind.Target));
            Assert.That(level.Tubes[1].Kind, Is.EqualTo(TubeKind.Reserve));
        }
    }
}
