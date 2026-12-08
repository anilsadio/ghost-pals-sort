using GhostPalsSort.Presentation.Board;
using GhostPalsSort.Presentation.Layout;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace GhostPalsSort.Presentation.Tests
{
    [TestFixture]
    public sealed class ShelfViewTests
    {
        private const float k_Eps = 0.0001f;
        private const float k_Ratio = 2f;

        private static readonly LayoutMetrics s_Metrics = new LayoutMetrics(1f, 0.5f, 0.2f, 0.1f, 0.3f);

        private GameObject m_Object;
        private Texture2D m_Texture;
        private Sprite m_Sprite;
        private SpriteRenderer m_Renderer;
        private ShelfView m_View;

        [SetUp]
        public void SetUp()
        {
            m_Texture = new Texture2D(100, 40);
            m_Sprite = Sprite.Create(m_Texture, new Rect(0f, 0f, 100f, 40f), new Vector2(0.5f, 1f), 100f, 0, SpriteMeshType.FullRect, new Vector4(10f, 0f, 10f, 0f));
            m_Object = new GameObject("Shelf");
            m_Renderer = m_Object.AddComponent<SpriteRenderer>();
            m_Renderer.sprite = m_Sprite;
            m_View = m_Object.AddComponent<ShelfView>();
            using var serialized = new SerializedObject(m_View);
            serialized.FindProperty("m_Sprite").objectReferenceValue = m_Renderer;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(m_Object);
            Object.DestroyImmediate(m_Sprite);
            Object.DestroyImmediate(m_Texture);
        }

        [Test]
        [TestCase(1f)]
        [TestCase(2.5f)]
        [TestCase(9f)]
        public void Place_UsesUniformScaleAndStretchesSlicedWidth(float factor)
        {
            m_View.Place(new Vector2(1f, 2f), s_Metrics, k_Ratio, factor, 0.5f);

            Vector3 scale = m_Object.transform.localScale;
            float naturalWidth = BoardLayout.ShelfWidth(s_Metrics, k_Ratio);
            float clamped = Mathf.Clamp(factor, 1f, 4f);
            Assert.That(scale.x, Is.EqualTo(scale.y).Within(k_Eps));
            Assert.That(m_Renderer.drawMode, Is.EqualTo(SpriteDrawMode.Sliced));
            Assert.That(m_Renderer.size.x * scale.x, Is.EqualTo(naturalWidth * clamped).Within(k_Eps));
            Assert.That(m_Renderer.size.y * scale.y, Is.EqualTo(naturalWidth * BoardLayout.k_ShelfAspect).Within(k_Eps));
            Assert.That(m_Object.transform.localPosition, Is.EqualTo(new Vector3(1f, 2f, 0.5f)));
        }
    }
}
