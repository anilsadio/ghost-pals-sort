using System;
using GhostPalsSort.Presentation.Layout;
using NUnit.Framework;
using UnityEngine;

namespace GhostPalsSort.Presentation.Tests
{
    [TestFixture]
    public sealed class BoardLayoutTests
    {
        private const float k_Eps = 0.0001f;
        private const float k_SafeHalfHeight = 5f;
        private const float k_HudTop = 1f;
        private const float k_HudBottom = 1.5f;

        private static readonly LayoutMetrics s_Metrics = new LayoutMetrics(1f, 0.5f, 0.2f, 0.1f, 0.3f);

        private static Rect SafeRect(float aspect)
        {
            float height = k_SafeHalfHeight * 2f;
            float width = height * aspect;
            return new Rect(-width * 0.5f, -k_SafeHalfHeight, width, height);
        }

        private static Rect SixTubeBoard()
        {
            var positions = new Vector2[6];
            var capacities = new int[6];
            for (int tubeIndex = 0; tubeIndex < 6; tubeIndex++)
            {
                positions[tubeIndex] = new Vector2(tubeIndex * 1.5f, 0f);
                capacities[tubeIndex] = 4;
            }

            return Bounds(positions, capacities);
        }

        private static Rect Bounds(Vector2[] positions, int[] capacities, Vector2[] shelves = null, float shelfWidthRatio = 1f)
        {
            var shapes = new ITubeShape[positions.Length];
            Array.Fill(shapes, StandardTubeShape.Instance);
            return Bounds(positions, capacities, shapes, shelves, shelfWidthRatio);
        }

        private static Rect Bounds(Vector2[] positions, int[] capacities, ITubeShape[] shapes, Vector2[] shelves = null,
            float shelfWidthRatio = 1f)
        {
            return BoardLayout.BoardBounds(positions, capacities, shapes, s_Metrics, shelves ?? Array.Empty<Vector2>(), shelfWidthRatio);
        }

        // TubeHeight

        [Test]
        public void TubeHeight_FourSlots_SumsBaseSlotsAndRim()
        {
            float height = BoardLayout.TubeHeight(4, 0.5f, 0.2f, 0.1f);

            Assert.That(height, Is.EqualTo(2.3f).Within(k_Eps));
        }

        [Test]
        public void TubeHeight_NegativeCapacity_TreatedAsZeroSlots()
        {
            float height = BoardLayout.TubeHeight(-3, 0.5f, 0.2f, 0.1f);

            Assert.That(height, Is.EqualTo(0.3f).Within(k_Eps));
        }

        // BoardBounds of one tube

        [Test]
        public void BoardBounds_OneTube_HeightIncludesHoverHeadroom()
        {
            Rect bounds = Bounds(new[] { Vector2.zero }, new[] { 4 });

            Assert.That(bounds.height, Is.EqualTo(2.6f).Within(k_Eps));
        }

        [Test]
        public void BoardBounds_OneTube_IsCenteredOnPositionX()
        {
            Rect bounds = Bounds(new[] { new Vector2(3f, 1f) }, new[] { 4 });

            Assert.That(bounds.center.x, Is.EqualTo(3f).Within(k_Eps));
        }

        [Test]
        public void BoardBounds_OneTube_StartsAtPositionY()
        {
            Rect bounds = Bounds(new[] { new Vector2(3f, 1f) }, new[] { 4 });

            Assert.That(bounds.yMin, Is.EqualTo(1f).Within(k_Eps));
        }

        [Test]
        public void BoardBounds_OneTube_WidthEqualsTubeWidth()
        {
            Rect bounds = Bounds(new[] { Vector2.zero }, new[] { 4 });

            Assert.That(bounds.width, Is.EqualTo(s_Metrics.TubeWidth).Within(k_Eps));
        }

        [Test]
        public void BoardBounds_ShapesShorterThanPositions_UsesShortestCount()
        {
            var positions = new[] { new Vector2(0f, 0f), new Vector2(50f, 0f) };
            var capacities = new[] { 4, 4 };

            Rect bounds = Bounds(positions, capacities, new ITubeShape[] { StandardTubeShape.Instance });

            Assert.That(bounds.xMax, Is.EqualTo(0.5f).Within(k_Eps));
        }

        [Test]
        public void BoardBounds_NoTubesButShelves_ReturnsRectZero()
        {
            Rect bounds = Bounds(new Vector2[0], new int[0], new[] { new Vector2(1f, 1f) });

            Assert.That(bounds, Is.EqualTo(Rect.zero));
        }

        // BoardBounds

        [Test]
        public void BoardBounds_TwoTubes_SpansBothHorizontally()
        {
            var positions = new[] { new Vector2(0f, 0f), new Vector2(2f, 0f) };
            var capacities = new[] { 4, 2 };

            Rect bounds = Bounds(positions, capacities);

            Assert.That((bounds.xMin, bounds.xMax), Is.EqualTo((-0.5f, 2.5f)));
        }

        [Test]
        public void BoardBounds_DifferentCapacities_UsesTallestTube()
        {
            var positions = new[] { new Vector2(0f, 0f), new Vector2(2f, 0f) };
            var capacities = new[] { 4, 2 };

            Rect bounds = Bounds(positions, capacities);

            Assert.That(bounds.yMax, Is.EqualTo(2.6f).Within(k_Eps));
        }

        [Test]
        public void BoardBounds_TubesAtDifferentY_SpansLowestStart()
        {
            var positions = new[] { new Vector2(0f, -1f), new Vector2(2f, 1f) };
            var capacities = new[] { 2, 2 };

            Rect bounds = Bounds(positions, capacities);

            Assert.That(bounds.yMin, Is.EqualTo(-1f).Within(k_Eps));
        }

        [Test]
        public void BoardBounds_NoTubes_ReturnsRectZero()
        {
            Rect bounds = Bounds(new Vector2[0], new int[0]);

            Assert.That(bounds, Is.EqualTo(Rect.zero));
        }

        [Test]
        public void BoardBounds_MismatchedLengths_UsesShorterCount()
        {
            var positions = new[] { new Vector2(0f, 0f), new Vector2(50f, 0f) };
            var capacities = new[] { 4 };

            Rect bounds = Bounds(positions, capacities);

            Assert.That(bounds.xMax, Is.EqualTo(0.5f).Within(k_Eps));
        }

        // ShelfBounds

        [Test]
        public void ShelfBounds_Width_IsTubeWidthTimesRatio()
        {
            Rect bounds = BoardLayout.ShelfBounds(Vector2.zero, s_Metrics, 2f);

            Assert.That(bounds.width, Is.EqualTo(2f).Within(k_Eps));
        }

        [Test]
        public void ShelfBounds_Height_KeepsShelfAspect()
        {
            Rect bounds = BoardLayout.ShelfBounds(Vector2.zero, s_Metrics, 2f);

            Assert.That(bounds.height, Is.EqualTo(2f * 154f / 366f).Within(k_Eps));
        }

        [Test]
        public void ShelfBounds_IsCenteredOnPositionX()
        {
            Rect bounds = BoardLayout.ShelfBounds(new Vector2(3f, 4f), s_Metrics, 2f);

            Assert.That(bounds.center.x, Is.EqualTo(3f).Within(k_Eps));
        }

        [Test]
        public void ShelfBounds_HangsDownFromPositionY()
        {
            Rect bounds = BoardLayout.ShelfBounds(new Vector2(3f, 4f), s_Metrics, 2f);

            Assert.That(bounds.yMax, Is.EqualTo(4f).Within(k_Eps));
        }

        [Test]
        public void ShelfBounds_WiderFactor_GrowsWidthKeepsHeightAndCenter()
        {
            Rect natural = BoardLayout.ShelfBounds(new Vector2(3f, 4f), s_Metrics, 2f);
            Rect wide = BoardLayout.ShelfBounds(new Vector2(3f, 4f), s_Metrics, 2f, 3f);

            Assert.That(wide.width, Is.EqualTo(natural.width * 3f).Within(1e-4f));
            Assert.That(wide.height, Is.EqualTo(natural.height).Within(1e-4f));
            Assert.That(wide.center.x, Is.EqualTo(3f).Within(1e-4f));
            Assert.That(wide.yMax, Is.EqualTo(4f).Within(1e-4f));
        }

        [Test]
        public void ShelfBounds_FactorIsClampedToOneAndFour()
        {
            Rect natural = BoardLayout.ShelfBounds(Vector2.zero, s_Metrics, 2f);

            Assert.That(BoardLayout.ShelfBounds(Vector2.zero, s_Metrics, 2f, 0.2f).width, Is.EqualTo(natural.width).Within(1e-4f));
            Assert.That(BoardLayout.ShelfBounds(Vector2.zero, s_Metrics, 2f, 10f).width, Is.EqualTo(natural.width * 4f).Within(1e-4f));
        }

        // BoardBounds with shelves

        [Test]
        public void BoardBounds_EmptyShelves_EqualsTubeOnlyBounds()
        {
            var positions = new[] { new Vector2(0f, 0f), new Vector2(2f, 0f) };
            var capacities = new[] { 4, 2 };

            Rect withShelves = Bounds(positions, capacities, new Vector2[0], 0.5f);

            Assert.That(withShelves, Is.EqualTo(Bounds(positions, capacities)));
        }

        [Test]
        public void BoardBounds_ShelfOutsideTubes_WidensBoundsToShelf()
        {
            var positions = new[] { new Vector2(0f, 0f), new Vector2(2f, 0f) };
            var capacities = new[] { 4, 2 };
            var shelves = new[] { new Vector2(10f, 0f) };

            Rect bounds = Bounds(positions, capacities, shelves,1f);

            Assert.That(bounds.xMax, Is.EqualTo(10.5f).Within(k_Eps));
        }

        [Test]
        public void BoardBounds_ShelfBelowTubes_ExtendsYMin()
        {
            var positions = new[] { new Vector2(0f, 0f), new Vector2(2f, 0f) };
            var capacities = new[] { 4, 2 };
            var shelves = new[] { new Vector2(0f, -5f) };

            Rect bounds = Bounds(positions, capacities, shelves,1f);

            Assert.That(bounds.yMin, Is.EqualTo(-5f - 154f / 366f).Within(k_Eps));
        }

        [Test]
        public void BoardBounds_ShelfInsideTubes_LeavesBoundsUnchanged()
        {
            var positions = new[] { new Vector2(0f, 0f), new Vector2(2f, 0f) };
            var capacities = new[] { 4, 2 };
            var shelves = new[] { new Vector2(0.5f, 1f) };

            Rect bounds = Bounds(positions, capacities, shelves,0.5f);

            Assert.That(bounds, Is.EqualTo(Bounds(positions, capacities)));
        }

        // Fit

        [TestCase(9f / 19.5f)]
        [TestCase(9f / 16f)]
        [TestCase(3f / 4f)]
        public void Fit_BoardInsideSafeRectMinusHud_ScaledBoardStaysInsideHorizontally(float aspect)
        {
            Rect board = SixTubeBoard();
            Rect safe = SafeRect(aspect);

            FitResult fit = BoardLayout.Fit(board, safe, k_HudTop, k_HudBottom, 0f);

            float minX = board.xMin * fit.Scale + fit.Offset.x;
            float maxX = board.xMax * fit.Scale + fit.Offset.x;
            Assert.That(minX >= safe.xMin - k_Eps && maxX <= safe.xMax + k_Eps, Is.True);
        }

        [TestCase(9f / 19.5f)]
        [TestCase(9f / 16f)]
        [TestCase(3f / 4f)]
        public void Fit_BoardInsideSafeRectMinusHud_ScaledBoardStaysInsideVertically(float aspect)
        {
            Rect board = SixTubeBoard();
            Rect safe = SafeRect(aspect);

            FitResult fit = BoardLayout.Fit(board, safe, k_HudTop, k_HudBottom, 0f);

            float minY = board.yMin * fit.Scale + fit.Offset.y;
            float maxY = board.yMax * fit.Scale + fit.Offset.y;
            Assert.That(minY >= safe.yMin + k_HudBottom - k_Eps && maxY <= safe.yMax - k_HudTop + k_Eps, Is.True);
        }

        [TestCase(9f / 19.5f)]
        [TestCase(9f / 16f)]
        [TestCase(3f / 4f)]
        public void Fit_NoMaxScale_BoardTouchesAtLeastOneAvailableEdge(float aspect)
        {
            Rect board = SixTubeBoard();
            Rect safe = SafeRect(aspect);

            FitResult fit = BoardLayout.Fit(board, safe, k_HudTop, k_HudBottom, 0f);

            float scaledWidth = board.width * fit.Scale;
            float scaledHeight = board.height * fit.Scale;
            float availableHeight = safe.height - k_HudTop - k_HudBottom;
            bool touchesWidth = Mathf.Abs(scaledWidth - safe.width) < k_Eps;
            bool touchesHeight = Mathf.Abs(scaledHeight - availableHeight) < k_Eps;
            Assert.That(touchesWidth || touchesHeight, Is.True);
        }

        [Test]
        public void Fit_Board_IsCenteredInAvailableArea()
        {
            Rect board = SixTubeBoard();
            Rect safe = SafeRect(9f / 16f);

            FitResult fit = BoardLayout.Fit(board, safe, k_HudTop, k_HudBottom, 0f);

            float centerY = board.center.y * fit.Scale + fit.Offset.y;
            float expectedY = safe.yMin + k_HudBottom + (safe.height - k_HudTop - k_HudBottom) * 0.5f;
            Assert.That(centerY, Is.EqualTo(expectedY).Within(k_Eps));
        }

        [Test]
        public void Fit_MaxScaleBelowFitScale_ClampsScale()
        {
            Rect board = new Rect(0f, 0f, 1f, 1f);
            Rect safe = SafeRect(9f / 16f);

            FitResult fit = BoardLayout.Fit(board, safe, 0f, 0f, 2f);

            Assert.That(fit.Scale, Is.EqualTo(2f).Within(k_Eps));
        }

        [Test]
        public void Fit_ZeroMaxScale_DoesNotClamp()
        {
            Rect board = new Rect(0f, 0f, 1f, 1f);
            Rect safe = SafeRect(9f / 16f);

            FitResult fit = BoardLayout.Fit(board, safe, 0f, 0f, 0f);

            Assert.That(fit.Scale, Is.GreaterThan(2f));
        }

        [Test]
        public void Fit_ZeroSizeBoard_ReturnsIdentityScale()
        {
            FitResult fit = BoardLayout.Fit(Rect.zero, SafeRect(9f / 16f), k_HudTop, k_HudBottom, 0f);

            Assert.That(fit.Scale, Is.EqualTo(1f));
        }

        [Test]
        public void Fit_ZeroSizeBoard_ReturnsZeroOffset()
        {
            FitResult fit = BoardLayout.Fit(Rect.zero, SafeRect(9f / 16f), k_HudTop, k_HudBottom, 0f);

            Assert.That(fit.Offset, Is.EqualTo(Vector2.zero));
        }

        [Test]
        public void Fit_ZeroSizeSafeRect_ReturnsIdentity()
        {
            FitResult fit = BoardLayout.Fit(SixTubeBoard(), Rect.zero, 0f, 0f, 0f);

            Assert.That((fit.Scale, fit.Offset), Is.EqualTo((1f, Vector2.zero)));
        }

        [Test]
        public void Fit_HudConsumesWholeHeight_ReturnsIdentity()
        {
            Rect safe = SafeRect(9f / 16f);

            FitResult fit = BoardLayout.Fit(SixTubeBoard(), safe, safe.height, 1f, 0f);

            Assert.That((fit.Scale, fit.Offset), Is.EqualTo((1f, Vector2.zero)));
        }
    
        // FitBoard

        [Test]
        public void FitBoard_SmallBoard_CapsAtMaxBoardScale()
        {
            Rect board = new Rect(-0.5f, 0f, 1f, 1f);

            FitResult fit = BoardLayout.FitBoard(board, SafeRect(9f / 16f), 0f, 0f, 0f, 0.5f);

            Assert.That(fit.Scale, Is.EqualTo(BoardLayout.k_MaxBoardScale).Within(k_Eps));
        }

        [Test]
        public void FitBoard_WideBoard_FitsInsideSidePadding()
        {
            Rect safe = SafeRect(9f / 16f);
            Rect board = new Rect(-10f, 0f, 20f, 2f);
            const float k_Padding = 0.5f;

            FitResult fit = BoardLayout.FitBoard(board, safe, k_Padding, 0f, 0f, 0.01f);

            Assert.That(board.width * fit.Scale, Is.EqualTo(safe.width - 2f * k_Padding).Within(k_Eps));
        }

        [Test]
        public void FitBoard_HugeBoard_FloorsAtMinScale()
        {
            Rect board = new Rect(-50f, 0f, 100f, 2f);

            FitResult fit = BoardLayout.FitBoard(board, SafeRect(9f / 16f), 0f, 0f, 0f, 0.5f);

            Assert.That(fit.Scale, Is.EqualTo(0.5f).Within(k_Eps));
        }

        [Test]
        public void FitBoard_FlooredBoard_StaysCenteredBetweenWidthScaledHudBands()
        {
            Rect safe = SafeRect(9f / 16f);
            Rect board = new Rect(-50f, 3f, 100f, 2f);

            FitResult fit = BoardLayout.FitBoard(board, safe, 0f, 0.1f, 0.2f, 0.5f);

            float availableHeight = safe.height - safe.width * 0.1f - safe.width * 0.2f;
            float availableCenterY = safe.yMin + safe.width * 0.2f + availableHeight * 0.5f;
            Vector2 boardCenter = fit.Offset + board.center * fit.Scale;
            Assert.That(Vector2.Distance(boardCenter, new Vector2(safe.center.x, availableCenterY)), Is.LessThan(k_Eps));
        }

        // GiverBounds (v1.6 arch)

        [Test]
        public void GiverBounds_Default_WidthIsTubeWidthTimesRatio()
        {
            var metrics = new LayoutMetrics(1f, 0.5f, 0.2f, 0.1f, 0.3f, 1.2f);

            Rect bounds = BoardLayout.GiverBounds(Vector2.zero, 1, metrics);

            Assert.That(bounds.width, Is.EqualTo(1.2f).Within(k_Eps));
        }

        [Test]
        public void GiverBounds_Default_KeepsArchAspect()
        {
            var metrics = new LayoutMetrics(1f, 0.5f, 0.2f, 0.1f, 0.3f, 1.2f);

            Rect bounds = BoardLayout.GiverBounds(Vector2.zero, 1, metrics);

            Assert.That(bounds.height / bounds.width, Is.EqualTo(1530f / 1052f).Within(k_Eps));
        }

        [Test]
        public void GiverHeight_OneSlot_IsWidthTimesAspect()
        {
            var metrics = new LayoutMetrics(1f, 0.5f, 0.2f, 0.1f, 0.3f, 1.2f);

            Assert.That(BoardLayout.GiverHeight(1, metrics), Is.EqualTo(1.2f * 1530f / 1052f).Within(k_Eps));
        }

        [Test]
        public void GiverHeight_ThreeSlots_AddsTwoSlotHeights()
        {
            var metrics = new LayoutMetrics(1f, 0.5f, 0.2f, 0.1f, 0.3f, 1.2f);

            Assert.That(BoardLayout.GiverHeight(3, metrics), Is.EqualTo(1.2f * 1530f / 1052f + 2f * 0.5f).Within(k_Eps));
        }

        [Test]
        public void GiverHeight_ZeroSlots_CountsAsOne()
        {
            Assert.That(BoardLayout.GiverHeight(0, s_Metrics), Is.EqualTo(BoardLayout.GiverHeight(1, s_Metrics)).Within(k_Eps));
        }

        [Test]
        public void GiverBounds_MoreSlots_GrowsTallerWithSameWidth()
        {
            Rect one = BoardLayout.GiverBounds(Vector2.zero, 1, s_Metrics);
            Rect three = BoardLayout.GiverBounds(Vector2.zero, 3, s_Metrics);

            Assert.That(three.width, Is.EqualTo(one.width).Within(k_Eps));
            Assert.That(three.height, Is.EqualTo(one.height + 2f * s_Metrics.SlotHeight).Within(k_Eps));
        }

        [Test]
        public void GiverBounds_AtPosition_IsBottomCentered()
        {
            Rect bounds = BoardLayout.GiverBounds(new Vector2(3f, 2f), 1, s_Metrics);

            Assert.That((bounds.center.x, bounds.yMin), Is.EqualTo((3f, 2f)));
        }

        [Test]
        public void GiverBounds_IgnoresHoverHeadroom()
        {
            var noHeadroom = new LayoutMetrics(1f, 0.5f, 0.2f, 0.1f, 0f);
            var headroom = new LayoutMetrics(1f, 0.5f, 0.2f, 0.1f, 5f);

            Assert.That(BoardLayout.GiverBounds(Vector2.zero, 1, headroom), Is.EqualTo(BoardLayout.GiverBounds(Vector2.zero, 1, noHeadroom)));
        }

        [Test]
        public void BoardBounds_WithGiver_UsesArchWidthAndHeightPlusHeadroom()
        {
            var positions = new[] { new Vector2(0f, 0f), new Vector2(5f, 0f) };
            var capacities = new[] { 4, 1 };
            var shapes = new ITubeShape[] { StandardTubeShape.Instance, GiverArchShape.Instance };

            Rect bounds = Bounds(positions, capacities, shapes);

            Rect arch = BoardLayout.GiverBounds(positions[1], 1, s_Metrics);
            float tubeTop = Bounds(new[] { positions[0] }, new[] { 4 }).yMax;
            Assert.That((bounds.xMax, bounds.yMax), Is.EqualTo((arch.xMax, Mathf.Max(arch.yMax + 0.3f, tubeTop))));
        }

        [Test]
        public void BoardBounds_GiverOnly_EqualsArchRectPlusHeadroom()
        {
            var positions = new[] { new Vector2(1f, 1f) };
            var capacities = new[] { 1 };

            Rect bounds = Bounds(positions, capacities, new ITubeShape[] { GiverArchShape.Instance });

            Rect arch = BoardLayout.GiverBounds(positions[0], 1, s_Metrics);
            Assert.That(bounds.height, Is.EqualTo(arch.height + 0.3f).Within(k_Eps));
        }
    }
}
