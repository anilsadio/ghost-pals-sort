using System.Collections.Generic;
using GhostPalsSort.Config;
using GhostPalsSort.Logic.Model;
using GhostPalsSort.Presentation.Pal;
using NUnit.Framework;
#if UNITY_EDITOR
using UnityEditor;
#endif
using UnityEngine;

namespace GhostPalsSort.Presentation.Tests
{
    // Editor-only assembly (see the asmdef): SerializedObject is always available here.
    [TestFixture]
    public sealed class PalLookTests
    {
        private readonly List<Object> m_Created = new();
        private SkinnedMeshRenderer m_Renderer;
        private PalCatalog m_Catalog;
        private PalMaterialSets m_Sets;
        private PalLook m_Look;

        [SetUp]
        public void SetUp()
        {
            var go = new GameObject("PalLookTest");
            m_Created.Add(go);
            m_Renderer = go.AddComponent<SkinnedMeshRenderer>();
            m_Catalog = CreateCatalog();
            m_Sets = new PalMaterialSets(m_Catalog);
            m_Look = new PalLook(m_Renderer);
            m_Look.Configure(m_Sets);
        }

        [TearDown]
        public void TearDown()
        {
            m_Look.Clear();
            for (int objectIndex = 0; objectIndex < m_Created.Count; objectIndex++)
            {
                Object.DestroyImmediate(m_Created[objectIndex]);
            }

            m_Created.Clear();
        }

        // Show

        [Test]
        public void Show_Hidden_EntersHiddenWithMysteryMaterials()
        {
            m_Look.Show(PalColor.Red, true);

            AssertLook(PalHiddenState.Instance, m_Sets.Mystery);
        }

        [Test]
        public void Show_Revealed_EntersRevealedWithColorMaterials()
        {
            m_Look.Show(PalColor.Red, false);

            AssertLook(PalRevealedState.Instance, m_Sets.Get(PalColor.Red, false));
        }

        // SetDimmed

        [Test]
        public void SetDimmed_Revealed_ShowsDimmedSet()
        {
            m_Look.Show(PalColor.Red, false);

            m_Look.SetDimmed(true);

            Assert.That(m_Renderer.sharedMaterials, Is.EqualTo(m_Sets.Get(PalColor.Red, true)));
        }

        [Test]
        public void SetDimmed_ColorWithoutDimmedMaterial_KeepsNormalSet()
        {
            m_Look.Show(PalColor.Blue, false);

            m_Look.SetDimmed(true);

            Assert.That(m_Renderer.sharedMaterials, Is.EqualTo(m_Sets.Get(PalColor.Blue, false)));
        }

        [Test]
        public void SetDimmed_Hidden_StaysHidden()
        {
            m_Look.Show(PalColor.Red, true);

            m_Look.SetDimmed(true);

            AssertLook(PalHiddenState.Instance, m_Sets.Mystery);
        }

        // Reveal

        [Test]
        public void Show_RevealedAfterHidden_SwapsToColorMaterialsAtOnce()
        {
            m_Look.Show(PalColor.Red, true);

            m_Look.Show(PalColor.Red, false);

            AssertLook(PalRevealedState.Instance, m_Sets.Get(PalColor.Red, false));
        }

        // Transitions

        [Test]
        public void TransitionTo_ExitsCurrentBeforeEnteringNext()
        {
            var log = new List<string>();
            var first = new RecordingState("first", log);
            var second = new RecordingState("second", log);
            m_Look.TransitionTo(first);

            m_Look.TransitionTo(second);

            Assert.That(log, Is.EqualTo(new[] { "first.Enter", "first.Exit", "second.Enter" }));
        }

        private void AssertLook(IPalLookState state, Material[] materials)
        {
            Assert.That(m_Look.State, Is.SameAs(state));
            Assert.That(m_Renderer.sharedMaterials, Is.EqualTo(materials));
        }

        private PalCatalog CreateCatalog()
        {
            var catalog = ScriptableObject.CreateInstance<PalCatalog>();
            m_Created.Add(catalog);
            var serialized = new SerializedObject(catalog);
            serialized.FindProperty("m_EyesMaterial").objectReferenceValue = CreateMaterial("Eyes");
            serialized.FindProperty("m_HiddenMaterial").objectReferenceValue = CreateMaterial("Hidden");
            SerializedProperty entries = serialized.FindProperty("m_Entries");
            AddEntry(entries, PalColor.Red, CreateMaterial("Red"), CreateMaterial("RedDimmed"));
            AddEntry(entries, PalColor.Blue, CreateMaterial("Blue"), null);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return catalog;
        }

        private static void AddEntry(SerializedProperty entries, PalColor color, Material material, Material dimmed)
        {
            entries.arraySize++;
            SerializedProperty entry = entries.GetArrayElementAtIndex(entries.arraySize - 1);
            entry.FindPropertyRelative("m_Color").intValue = (int)color;
            entry.FindPropertyRelative("m_Material").objectReferenceValue = material;
            entry.FindPropertyRelative("m_DimmedMaterial").objectReferenceValue = dimmed;
            entry.FindPropertyRelative("m_DisplayTint").colorValue = Color.white;
        }

        private Material CreateMaterial(string name)
        {
            var material = new Material(Shader.Find("Hidden/InternalErrorShader")) { name = name };
            m_Created.Add(material);
            return material;
        }

        private sealed class RecordingState : IPalLookState
        {
            private readonly string m_Name;
            private readonly List<string> m_Log;

            public RecordingState(string name, List<string> log)
            {
                m_Name = name;
                m_Log = log;
            }

            public void Enter(PalLook look)
            {
                m_Log.Add(m_Name + ".Enter");
            }

            public void Exit(PalLook look)
            {
                m_Log.Add(m_Name + ".Exit");
            }
        }
    }
}
