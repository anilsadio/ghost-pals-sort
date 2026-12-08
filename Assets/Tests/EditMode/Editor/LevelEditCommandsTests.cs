using GhostPalsSort.Config.Levels;
using GhostPalsSort.Editor.LevelEditor;
using GhostPalsSort.Logic.Model;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace GhostPalsSort.Editor.Tests
{
    public sealed class LevelEditCommandsTests
    {
        private LevelDefinition m_Level;
        private LevelEditorState m_State;
        private LevelEditCommands m_Commands;

        [SetUp]
        public void SetUp()
        {
            m_Level = ScriptableObject.CreateInstance<LevelDefinition>();
            m_State = new LevelEditorState
            {
                LevelSO = new SerializedObject(m_Level),
                SnapEnabled = false
            };
            m_Commands = new LevelEditCommands(m_State);
        }

        [TearDown]
        public void TearDown()
        {
            Undo.ClearUndo(m_Level);
            Object.DestroyImmediate(m_Level);
        }

        private SerializedTube AddTubeOfKind(TubeKind kind)
        {
            m_Commands.AddTube(kind);
            return m_State.GetTube(m_State.TubeCount - 1);
        }

        private static void Fill(SerializedProperty entries, params int[] colors)
        {
            entries.arraySize = colors.Length;
            for (int entryIndex = 0; entryIndex < colors.Length; entryIndex++)
            {
                entries.GetArrayElementAtIndex(entryIndex).FindPropertyRelative(LevelSchema.k_EntryColor).intValue = colors[entryIndex];
            }
        }

        private static int ColorAt(SerializedProperty entries, int index)
        {
            return entries.GetArrayElementAtIndex(index).FindPropertyRelative(LevelSchema.k_EntryColor).intValue;
        }

        [Test]
        public void AddTube_Target_StartsAtExtraTubeCapacity()
        {
            SerializedTube tube = AddTubeOfKind(TubeKind.Target);

            Assert.That(tube.Capacity, Is.EqualTo(m_State.ExtraTubeCapacity));
        }

        [Test]
        public void AddTube_SecondTube_IsPlacedRightOfFirst()
        {
            SerializedTube first = AddTubeOfKind(TubeKind.Target);

            SerializedTube second = AddTubeOfKind(TubeKind.Target);

            Assert.That(second.Position.x, Is.GreaterThan(first.Position.x));
        }

        [Test]
        public void AddTube_SelectsNewTube()
        {
            AddTubeOfKind(TubeKind.Target);
            AddTubeOfKind(TubeKind.Reserve);

            Assert.That(m_State.SelectedTube, Is.EqualTo(1));
        }

        [Test]
        public void AddTube_SetsUndoGroupName()
        {
            AddTubeOfKind(TubeKind.Target);

            Assert.That(Undo.GetCurrentGroupName(), Is.EqualTo("Add Tube"));
        }

        [Test]
        public void AddEntry_SetsUndoGroupName()
        {
            AddTubeOfKind(TubeKind.Reserve);

            m_Commands.AddEntry(0, PalColor.Red);

            Assert.That(Undo.GetCurrentGroupName(), Is.EqualTo("Add Ghost"));
        }

        [Test]
        public void AddEntry_AppendsColorOnTop()
        {
            AddTubeOfKind(TubeKind.Reserve);

            int index = m_Commands.AddEntry(0, PalColor.Blue);

            Assert.That(index, Is.EqualTo(0));
            Assert.That(m_State.GetTube(0).EntryAt(0).Color, Is.EqualTo(PalColor.Blue));
        }

        [Test]
        public void RemoveEntry_DropsTheEntryAndKeepsOrder()
        {
            AddTubeOfKind(TubeKind.Reserve);
            Fill(m_State.GetTube(0).Contents, 1, 2, 3);

            m_Commands.RemoveEntry(0, 1);

            Assert.That(m_State.GetTube(0).Contents.arraySize, Is.EqualTo(2));
            Assert.That(ColorAt(m_State.GetTube(0).Contents, 1), Is.EqualTo(3));
        }

        [Test]
        public void RemoveEntry_SetsUndoGroupName()
        {
            AddTubeOfKind(TubeKind.Reserve);
            Fill(m_State.GetTube(0).Contents, 1);

            m_Commands.RemoveEntry(0, 0);

            Assert.That(Undo.GetCurrentGroupName(), Is.EqualTo("Remove Ghost"));
        }

        [Test]
        public void PaintEntry_SameColor_DoesNotMarkModified()
        {
            AddTubeOfKind(TubeKind.Reserve);
            m_Commands.AddEntry(0, PalColor.Red);
            int version = m_State.Version;

            m_Commands.PaintEntry(0, 0, PalColor.Red);

            Assert.That(m_State.Version, Is.EqualTo(version));
        }

        [Test]
        public void MoveTube_WritesPositionWithoutAffectingContent()
        {
            AddTubeOfKind(TubeKind.Target);
            int content = m_State.ContentVersion;

            m_Commands.MoveTube(0, new Vector2(3f, 4f));

            Assert.That(m_State.GetTube(0).Position, Is.EqualTo(new Vector2(3f, 4f)));
            Assert.That(m_State.ContentVersion, Is.EqualTo(content));
        }

        [Test]
        public void MoveTube_SetsUndoGroupName()
        {
            AddTubeOfKind(TubeKind.Target);

            m_Commands.MoveTube(0, new Vector2(3f, 4f));

            Assert.That(Undo.GetCurrentGroupName(), Is.EqualTo("Move Tube"));
        }

        [Test]
        public void SetExtraTubeCapacity_SetsOnlyTheField()
        {
            AddTubeOfKind(TubeKind.Target);
            int before = m_State.GetTube(0).Capacity;

            m_Commands.SetExtraTubeCapacity(7);

            Assert.That(m_State.ExtraTubeCapacity, Is.EqualTo(7));
            Assert.That(m_State.GetTube(0).Capacity, Is.EqualTo(before));
        }

        [Test]
        public void SetCapacity_Target_ResizesThatTubeInOneUndoGroup()
        {
            AddTubeOfKind(TubeKind.Target);

            m_Commands.SetCapacity(0, 9);

            Assert.That(m_State.GetTube(0).Capacity, Is.EqualTo(9));
            Assert.That(Undo.GetCurrentGroupName(), Is.EqualTo("Set Tube Capacity"));
        }

        [Test]
        public void SetKind_TargetToGiver_MovesContentsIntoQueue()
        {
            AddTubeOfKind(TubeKind.Target);
            Fill(m_State.GetTube(0).Contents, 1, 2);

            m_Commands.SetKind(0, TubeKind.Giver);

            Assert.That(m_State.GetTube(0).GiverQueue.arraySize, Is.EqualTo(2));
            Assert.That(m_State.GetTube(0).Contents.arraySize, Is.EqualTo(0));
        }

        [Test]
        public void SetKind_GiverWithLongQueueToReserve_KeepsEveryPal()
        {
            AddTubeOfKind(TubeKind.Giver);
            Fill(m_State.GetTube(0).GiverQueue, 1, 2, 3, 4, 5);

            m_Commands.SetKind(0, TubeKind.Reserve);

            SerializedTube tube = m_State.GetTube(0);
            Assert.That(tube.Contents.arraySize + tube.GiverQueue.arraySize, Is.EqualTo(5));
        }

        [Test]
        public void SetKind_SameKind_ChangesNothing()
        {
            AddTubeOfKind(TubeKind.Reserve);
            int version = m_State.Version;

            m_Commands.SetKind(0, TubeKind.Reserve);

            Assert.That(m_State.Version, Is.EqualTo(version));
        }

        [Test]
        public void SetCapacity_ShrinkingTrimsContents()
        {
            AddTubeOfKind(TubeKind.Reserve);
            m_Commands.SetCapacity(0, 3);
            Fill(m_State.GetTube(0).Contents, 1, 2, 3);

            m_Commands.SetCapacity(0, 2);

            Assert.That(m_State.GetTube(0).Contents.arraySize, Is.EqualTo(2));
        }

        [Test]
        public void DeleteTube_RemovesIt()
        {
            AddTubeOfKind(TubeKind.Target);
            AddTubeOfKind(TubeKind.Target);

            m_Commands.DeleteTube(0);

            Assert.That(m_State.TubeCount, Is.EqualTo(1));
        }

        [Test]
        public void AddShelf_SelectsTheShelf()
        {
            m_Commands.AddShelf(new Vector2(1f, 2f));

            Assert.That(m_State.SelectedShelf, Is.EqualTo(0));
            Assert.That(m_State.GetShelf(0).vector2Value, Is.EqualTo(new Vector2(1f, 2f)));
        }

        private int ShelfWidthCount()
        {
            return m_State.LevelSO.FindProperty(LevelSchema.k_ShelfWidths).arraySize;
        }

        [Test]
        public void AddShelf_AddsNaturalWidthInStep()
        {
            m_Commands.AddShelf(new Vector2(1f, 2f));
            m_Commands.AddShelf(new Vector2(3f, 2f));

            Assert.That(m_State.ShelfCount, Is.EqualTo(2));
            Assert.That(ShelfWidthCount(), Is.EqualTo(2));
            Assert.That(m_State.GetShelfWidth(1), Is.EqualTo(1f));
        }

        [Test]
        public void SetShelfWidth_StoresAndClamps()
        {
            m_Commands.AddShelf(Vector2.zero);

            m_Commands.SetShelfWidth(0, 2.5f);
            Assert.That(m_State.GetShelfWidth(0), Is.EqualTo(2.5f));

            m_Commands.SetShelfWidth(0, 9f);
            Assert.That(m_State.GetShelfWidth(0), Is.EqualTo(4f));
        }

        [Test]
        public void RemoveShelf_RemovesItsWidthOnly()
        {
            m_Commands.AddShelf(new Vector2(0f, 0f));
            m_Commands.AddShelf(new Vector2(1f, 0f));
            m_Commands.SetShelfWidth(0, 2f);
            m_Commands.SetShelfWidth(1, 3f);

            m_Commands.RemoveShelf(0);

            Assert.That(m_State.ShelfCount, Is.EqualTo(1));
            Assert.That(ShelfWidthCount(), Is.EqualTo(1));
            Assert.That(m_State.GetShelfWidth(0), Is.EqualTo(3f));
        }

        [Test]
        public void SetShelfWidth_OnAssetWithoutWidths_PadsTheList()
        {
            m_Commands.AddShelf(new Vector2(0f, 0f));
            m_Commands.AddShelf(new Vector2(1f, 0f));
            m_State.LevelSO.FindProperty(LevelSchema.k_ShelfWidths).arraySize = 0;
            m_State.LevelSO.ApplyModifiedProperties();

            m_Commands.SetShelfWidth(1, 2f);

            Assert.That(ShelfWidthCount(), Is.EqualTo(2));
            Assert.That(m_State.GetShelfWidth(0), Is.EqualTo(1f));
            Assert.That(m_State.GetShelfWidth(1), Is.EqualTo(2f));
        }

        [Test]
        public void TopRightShelfPosition_ShelfLiesInsideBandTopRight()
        {
            var band = new Rect(-2.1f, 5.3f, 4.2f, 1.1f);
            var shelfAtOrigin = new Rect(-0.8f, -0.4f, 1.6f, 0.4f);

            Vector2 position = LevelCanvasDrawer.TopRightShelfPosition(band, shelfAtOrigin, LevelEditorState.k_SnapStep);

            var shelf = new Rect(position.x + shelfAtOrigin.x, position.y + shelfAtOrigin.y, shelfAtOrigin.width, shelfAtOrigin.height);
            Assert.That(shelf.xMax, Is.LessThanOrEqualTo(band.xMax));
            Assert.That(shelf.xMax, Is.GreaterThan(band.xMax - LevelEditorState.k_SnapStep - 1e-4f));
            Assert.That(shelf.yMax, Is.LessThanOrEqualTo(band.yMax));
            Assert.That(shelf.yMin, Is.GreaterThanOrEqualTo(band.yMin));
        }

        [Test]
        public void UndoAddRemoveAndSetShelfWidth_RestoresBothLists()
        {
            Undo.IncrementCurrentGroup();
            m_Commands.AddShelf(new Vector2(0f, 0f));
            Undo.IncrementCurrentGroup();
            m_Commands.SetShelfWidth(0, 3f);
            Undo.IncrementCurrentGroup();
            m_Commands.AddShelf(new Vector2(1f, 0f));
            Undo.IncrementCurrentGroup();
            m_Commands.RemoveShelf(0);
            Assert.That((m_State.ShelfCount, ShelfWidthCount()), Is.EqualTo((1, 1)));

            Undo.PerformUndo();
            m_State.LevelSO.Update();
            Assert.That((m_State.ShelfCount, ShelfWidthCount()), Is.EqualTo((2, 2)));
            Assert.That(m_State.GetShelfWidth(0), Is.EqualTo(3f));

            Undo.PerformUndo();
            m_State.LevelSO.Update();
            Assert.That((m_State.ShelfCount, ShelfWidthCount()), Is.EqualTo((1, 1)));

            Undo.PerformUndo();
            m_State.LevelSO.Update();
            Assert.That(m_State.GetShelfWidth(0), Is.EqualTo(1f));

            Undo.PerformUndo();
            m_State.LevelSO.Update();
            Assert.That((m_State.ShelfCount, ShelfWidthCount()), Is.EqualTo((0, 0)));
        }

        [Test]
        public void ClearEntries_EmptiesTubeAndDeselectsSlot()
        {
            AddTubeOfKind(TubeKind.Reserve);
            Fill(m_State.GetTube(0).Contents, 1);
            m_State.SelectTube(0, 0);

            m_Commands.ClearEntries(0);

            Assert.That(m_State.GetTube(0).EntryCount, Is.EqualTo(0));
            Assert.That(m_State.SelectedSlot, Is.EqualTo(-1));
        }

        [Test]
        public void MoveEntriesForKindChange_GiverToReserve_QueueLongerThanCapacity_KeepsOverflowInQueue()
        {
            SerializedTube tube = AddTubeOfKind(TubeKind.Giver);
            Fill(tube.GiverQueue, 1, 2, 3, 4, 5);

            LevelEditCommands.MoveEntriesForKindChange(tube, TubeKind.Giver, TubeKind.Reserve, 3);

            Assert.That(tube.Contents.arraySize, Is.EqualTo(3));
            Assert.That(ColorAt(tube.Contents, 0), Is.EqualTo(1));
            Assert.That(tube.GiverQueue.arraySize, Is.EqualTo(2));
            Assert.That(ColorAt(tube.GiverQueue, 0), Is.EqualTo(4));
        }

        [Test]
        public void MoveEntriesForKindChange_GiverToTarget_QueueFits_MovesAllAndEmptiesQueue()
        {
            SerializedTube tube = AddTubeOfKind(TubeKind.Giver);
            Fill(tube.GiverQueue, 1, 2);

            LevelEditCommands.MoveEntriesForKindChange(tube, TubeKind.Giver, TubeKind.Target, 6);

            Assert.That(tube.Contents.arraySize, Is.EqualTo(2));
            Assert.That(tube.GiverQueue.arraySize, Is.EqualTo(0));
        }

        [Test]
        public void MoveEntriesForKindChange_ReserveToGiver_ContentsJoinFrontOfQueue()
        {
            SerializedTube tube = AddTubeOfKind(TubeKind.Reserve);
            Fill(tube.Contents, 1, 2);
            Fill(tube.GiverQueue, 9);

            LevelEditCommands.MoveEntriesForKindChange(tube, TubeKind.Reserve, TubeKind.Giver, 1);

            Assert.That(tube.Contents.arraySize, Is.EqualTo(0));
            Assert.That(tube.GiverQueue.arraySize, Is.EqualTo(3));
            Assert.That(ColorAt(tube.GiverQueue, 0), Is.EqualTo(1));
            Assert.That(ColorAt(tube.GiverQueue, 2), Is.EqualTo(9));
        }
    }
}
