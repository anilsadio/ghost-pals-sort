using GhostPalsSort.Editor.LevelEditor;
using NUnit.Framework;
using UnityEngine;

namespace GhostPalsSort.Editor.Tests
{
    public sealed class CanvasTransformTests
    {
        private static readonly Vector2 s_View = new Vector2(400f, 300f);

        [Test]
        public void ToCanvas_BoardOrigin_IsViewCenterPlusPan()
        {
            var transform = new CanvasTransform(s_View, new Vector2(10f, -20f), 50f);

            Assert.That(transform.ToCanvas(Vector2.zero), Is.EqualTo(new Vector2(210f, 130f)));
        }

        [Test]
        public void ToCanvas_BoardUp_MovesUpOnScreen()
        {
            var transform = new CanvasTransform(s_View, Vector2.zero, 50f);

            Assert.That(transform.ToCanvas(new Vector2(0f, 1f)).y, Is.LessThan(transform.ToCanvas(Vector2.zero).y));
        }

        [Test]
        public void ToBoard_AfterToCanvas_ReturnsOriginalPoint()
        {
            var transform = new CanvasTransform(s_View, new Vector2(33f, 17f), 72f);
            var board = new Vector2(1.25f, -3.5f);

            Vector2 back = transform.ToBoard(transform.ToCanvas(board));

            Assert.That(Vector2.Distance(back, board), Is.LessThan(0.0001f));
        }

        [Test]
        public void ToCanvas_Rect_KeepsTopLeftAndScalesSize()
        {
            var transform = new CanvasTransform(s_View, Vector2.zero, 10f);

            Rect canvas = transform.ToCanvas(new Rect(-1f, 0f, 2f, 3f));

            Assert.That(canvas, Is.EqualTo(new Rect(190f, 120f, 20f, 30f)));
        }

        [Test]
        public void ZoomAt_KeepsBoardPointUnderMouse()
        {
            var transform = new CanvasTransform(s_View, new Vector2(15f, 25f), 40f);
            var mouse = new Vector2(120f, 80f);
            Vector2 before = transform.ToBoard(mouse);

            Vector2 after = transform.ZoomAt(mouse, 1.5f, 15f, 200f).ToBoard(mouse);

            Assert.That(Vector2.Distance(before, after), Is.LessThan(0.0001f));
        }

        [Test]
        public void ZoomAt_BeyondMax_ClampsZoom()
        {
            var transform = new CanvasTransform(s_View, Vector2.zero, 150f);

            Assert.That(transform.ZoomAt(Vector2.zero, 10f, 15f, 200f).Zoom, Is.EqualTo(200f));
        }

        [Test]
        public void Fit_Content_IsCenteredInView()
        {
            var content = new Rect(2f, 1f, 4f, 2f);

            CanvasTransform fitted = CanvasTransform.Fit(content, s_View, 0.85f, 15f, 200f);

            Vector2 center = fitted.ToCanvas(content.center);
            Assert.That(Vector2.Distance(center, s_View * 0.5f), Is.LessThan(0.001f));
        }

        [Test]
        public void Fit_WideContent_LimitedByWidth()
        {
            var content = new Rect(0f, 0f, 10f, 1f);

            CanvasTransform fitted = CanvasTransform.Fit(content, s_View, 0.85f, 15f, 200f);

            Assert.That(fitted.Zoom, Is.EqualTo(s_View.x * 0.85f / 10f).Within(0.0001f));
        }

        [Test]
        public void Fit_TinyContent_ClampsToMaxZoom()
        {
            CanvasTransform fitted = CanvasTransform.Fit(new Rect(0f, 0f, 0.1f, 0.1f), s_View, 0.85f, 15f, 200f);

            Assert.That(fitted.Zoom, Is.EqualTo(200f));
        }
    }
}
