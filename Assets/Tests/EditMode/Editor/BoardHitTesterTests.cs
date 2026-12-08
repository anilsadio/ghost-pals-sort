using System.Collections.Generic;
using GhostPalsSort.Editor.LevelEditor;
using NUnit.Framework;
using UnityEngine;

namespace GhostPalsSort.Editor.Tests
{
    public sealed class BoardHitTesterTests
    {
        private sealed class FakeGeometry : IBoardGeometry
        {
            public readonly List<Rect> Tubes = new();
            public readonly List<Rect> Shelves = new();
            public int Slots = 2;

            public int TubeCount => Tubes.Count;
            public int ShelfCount => Shelves.Count;
            public Rect ExtraArea { get; set; } = new Rect(500f, 0f, 40f, 100f);
            public Vector2 ExtraMarker { get; set; } = new Vector2(520f, 100f);

            public Rect TubeRect(int tubeIndex)
            {
                return Tubes[tubeIndex];
            }

            public int SlotCount(int tubeIndex)
            {
                return Slots;
            }

            // Slots stack upward from the tube's bottom: 20 x 20 points each.
            public Rect SlotRect(int tubeIndex, int slot)
            {
                Rect tube = Tubes[tubeIndex];
                return new Rect(tube.center.x - 10f, tube.yMax - 20f * (slot + 1), 20f, 20f);
            }

            public Rect ShelfRect(int shelfIndex)
            {
                return Shelves[shelfIndex];
            }
        }

        private FakeGeometry m_Geometry;
        private BoardHitTester m_Tester;

        [SetUp]
        public void SetUp()
        {
            m_Geometry = new FakeGeometry();
            m_Tester = new BoardHitTester(m_Geometry);
        }

        [Test]
        public void Test_EmptyBoardPoint_HitsNothing()
        {
            m_Geometry.Tubes.Add(new Rect(0f, 0f, 40f, 100f));

            Assert.That(m_Tester.Test(new Vector2(300f, 300f)).Kind, Is.EqualTo(BoardHitKind.None));
        }

        [Test]
        public void Test_InsideTubeOnSlot_HitsTubeWithSlot()
        {
            m_Geometry.Tubes.Add(new Rect(0f, 0f, 40f, 100f));

            BoardHit hit = m_Tester.Test(new Vector2(20f, 90f));

            Assert.That(hit.Kind, Is.EqualTo(BoardHitKind.Tube));
            Assert.That(hit.Slot, Is.EqualTo(0));
        }

        [Test]
        public void Test_InsideTubeOnRim_HitsTubeWithoutSlot()
        {
            m_Geometry.Tubes.Add(new Rect(0f, 0f, 40f, 100f));

            Assert.That(m_Tester.Test(new Vector2(20f, 5f)).Slot, Is.EqualTo(-1));
        }

        [Test]
        public void Test_JustOutsideTubeWithinMargin_StillHitsTube()
        {
            m_Geometry.Tubes.Add(new Rect(0f, 0f, 40f, 100f));

            Assert.That(m_Tester.Test(new Vector2(-2f, 50f)).Kind, Is.EqualTo(BoardHitKind.Tube));
        }

        [Test]
        public void Test_OverlappingTubes_LaterTubeWins()
        {
            m_Geometry.Tubes.Add(new Rect(0f, 0f, 40f, 100f));
            m_Geometry.Tubes.Add(new Rect(20f, 0f, 40f, 100f));

            Assert.That(m_Tester.Test(new Vector2(30f, 50f)).TubeIndex, Is.EqualTo(1));
        }

        [Test]
        public void Test_TubeOverShelf_TubeWins()
        {
            m_Geometry.Tubes.Add(new Rect(0f, 0f, 40f, 100f));
            m_Geometry.Shelves.Add(new Rect(-20f, 80f, 100f, 40f));

            Assert.That(m_Tester.Test(new Vector2(20f, 90f)).Kind, Is.EqualTo(BoardHitKind.Tube));
        }

        [Test]
        public void Test_ShelfOutsideTubes_HitsShelf()
        {
            m_Geometry.Tubes.Add(new Rect(0f, 0f, 40f, 100f));
            m_Geometry.Shelves.Add(new Rect(100f, 200f, 100f, 40f));

            BoardHit hit = m_Tester.Test(new Vector2(120f, 210f));

            Assert.That(hit.Kind, Is.EqualTo(BoardHitKind.Shelf));
            Assert.That(hit.ShelfIndex, Is.EqualTo(0));
        }

        [Test]
        public void Test_OverlappingShelves_LaterShelfWins()
        {
            m_Geometry.Shelves.Add(new Rect(100f, 200f, 100f, 40f));
            m_Geometry.Shelves.Add(new Rect(150f, 200f, 100f, 40f));

            Assert.That(m_Tester.Test(new Vector2(170f, 210f)).ShelfIndex, Is.EqualTo(1));
        }

        [Test]
        public void Test_ExtraSpotOverShelf_ExtraSpotWins()
        {
            m_Geometry.Shelves.Add(new Rect(480f, 40f, 100f, 40f));

            Assert.That(m_Tester.Test(new Vector2(510f, 60f)).Kind, Is.EqualTo(BoardHitKind.ExtraSpot));
        }

        [Test]
        public void Test_NearExtraMarker_HitsExtraSpot()
        {
            m_Geometry.ExtraArea = new Rect(500f, 0f, 40f, 100f);
            m_Geometry.ExtraMarker = new Vector2(520f, 160f);

            Assert.That(m_Tester.Test(new Vector2(520f, 165f)).Kind, Is.EqualTo(BoardHitKind.ExtraSpot));
        }

        [Test]
        public void FindSlot_BetweenSlotDiscs_ReturnsNoSlot()
        {
            m_Geometry.Tubes.Add(new Rect(0f, 0f, 40f, 100f));
            m_Geometry.Slots = 1;

            Assert.That(m_Tester.FindSlot(0, new Vector2(2f, 90f)), Is.EqualTo(-1));
        }
    }
}
