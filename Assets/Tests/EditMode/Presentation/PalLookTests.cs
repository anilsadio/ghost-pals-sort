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
        private RevealMaterialPool m_Pool;
        private PalLook m_Look;
        private Mesh m_NeutralMesh;
        private Mesh m_RedMesh;
        private Material m_RedEyes;

        [SetUp]
        public void SetUp()
        {
            var go = new GameObject("PalLookTest");
            m_Created.Add(go);
            m_Renderer = go.AddComponent<SkinnedMeshRenderer>();
            m_Catalog = CreateCatalog();
            m_Sets = new PalMaterialSets(m_Catalog);
            m_Pool = new RevealMaterialPool();
            m_Look = new PalLook(m_Renderer);
            m_Look.Configure(m_Sets);
        }

        [TearDown]
        public void TearDown()
        {
            m_Look.Clear();
            m_Pool.Dispose();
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

        // Reveal wipe

        [Test]
        public void PlayRevealWipe_PoolEmpty_RevealsAtOnce()
        {
            m_Look.Show(PalColor.Red, true);

            bool started = m_Look.PlayRevealWipe(PalColor.Red, 0.4f, m_Pool);

            Assert.That(started, Is.False);
            AssertLook(PalRevealedState.Instance, m_Sets.Get(PalColor.Red, false));
        }

        [Test]
        public void PlayRevealWipe_NoPool_RevealsAtOnce()
        {
            m_Look.Show(PalColor.Red, true);

            m_Look.PlayRevealWipe(PalColor.Red, 0.4f, null);

            Assert.That(m_Look.State, Is.SameAs(PalRevealedState.Instance));
        }

        [Test]
        public void PlayRevealWipe_CloneFree_BorrowsItAndShowsIt()
        {
            m_Pool.Warm(m_Catalog.HiddenMaterial, 2);
            m_Look.Show(PalColor.Red, true);

            bool started = m_Look.PlayRevealWipe(PalColor.Red, 0.4f, m_Pool);

            Assert.That(started, Is.True);
            Material shown = m_Renderer.sharedMaterials[0];
            Assert.That(m_Look.State, Is.SameAs(PalRevealingState.Instance));
            Assert.That(m_Pool.FreeCount, Is.EqualTo(1));
            Assert.That(shown, Is.Not.SameAs(m_Catalog.HiddenMaterial).And.Not.SameAs(m_Sets.Mystery[0]));
            Assert.That(m_Look.PalColor, Is.EqualTo(PalColor.Red));
        }

        [Test]
        public void PlayRevealWipe_CloneFree_KeepsTheColorSetEyes()
        {
            m_Pool.Warm(m_Catalog.HiddenMaterial, 1);
            m_Look.Show(PalColor.Red, true);

            m_Look.PlayRevealWipe(PalColor.Red, 0.4f, m_Pool);

            Assert.That(m_Renderer.sharedMaterials[1], Is.SameAs(m_Sets.Get(PalColor.Red, false)[1]));
        }

        [Test]
        public void SetDimmed_DuringWipe_FinishesSwapAndReturnsClone()
        {
            m_Pool.Warm(m_Catalog.HiddenMaterial, 1);
            m_Look.Show(PalColor.Red, true);
            m_Look.PlayRevealWipe(PalColor.Red, 0.4f, m_Pool);

            m_Look.SetDimmed(true);

            AssertLook(PalRevealedState.Instance, m_Sets.Get(PalColor.Red, true));
            Assert.That(m_Pool.FreeCount, Is.EqualTo(1));
        }

        [Test]
        public void Clear_DuringWipe_ReturnsClone()
        {
            m_Pool.Warm(m_Catalog.HiddenMaterial, 1);
            m_Look.Show(PalColor.Red, true);
            m_Look.PlayRevealWipe(PalColor.Red, 0.4f, m_Pool);

            m_Look.Clear();

            Assert.That(m_Look.State, Is.SameAs(PalRevealedState.Instance));
            Assert.That(m_Look.PalColor, Is.EqualTo(PalColor.None));
            Assert.That(m_Pool.FreeCount, Is.EqualTo(1));
        }

        [Test]
        public void PlayRevealWipe_AgainDuringWipe_KeepsOneCloneBorrowed()
        {
            m_Pool.Warm(m_Catalog.HiddenMaterial, 2);
            m_Look.Show(PalColor.Red, true);
            m_Look.PlayRevealWipe(PalColor.Red, 0.4f, m_Pool);

            m_Look.PlayRevealWipe(PalColor.Red, 0.4f, m_Pool);

            Assert.That(m_Pool.FreeCount, Is.EqualTo(1));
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

        [Test]
        public void FastForward_IsForwardedToTheCurrentState()
        {
            var log = new List<string>();
            m_Look.TransitionTo(new RecordingState("state", log));

            m_Look.FastForward(3f);

            Assert.That(log[log.Count - 1], Is.EqualTo("state.FastForward(3)"));
        }

        // Face mesh

        [Test]
        public void Show_Hidden_ShowsNeutralMesh()
        {
            m_Look.Show(PalColor.Red, false);

            m_Look.Show(PalColor.Red, true);

            Assert.That(m_Renderer.sharedMesh, Is.SameAs(m_NeutralMesh));
        }

        [Test]
        public void Show_Revealed_ShowsColorMesh()
        {
            m_Look.Show(PalColor.Red, false);

            Assert.That(m_Renderer.sharedMesh, Is.SameAs(m_RedMesh));
        }

        [Test]
        public void PlayRevealWipe_CloneFree_ShowsColorMeshAtWipeStart()
        {
            m_Pool.Warm(m_Catalog.HiddenMaterial, 1);
            m_Look.Show(PalColor.Red, true);

            m_Look.PlayRevealWipe(PalColor.Red, 0.4f, m_Pool);

            Assert.That(m_Look.State, Is.SameAs(PalRevealingState.Instance));
            Assert.That(m_Renderer.sharedMesh, Is.SameAs(m_RedMesh));
        }

        [Test]
        public void PlayRevealWipe_Instant_ShowsColorMesh()
        {
            m_Look.Show(PalColor.Red, true);

            m_Look.PlayRevealWipe(PalColor.Red, 0.4f, null);

            Assert.That(m_Renderer.sharedMesh, Is.SameAs(m_RedMesh));
        }

        [Test]
        public void SetDimmed_KeepsColorMesh()
        {
            m_Look.Show(PalColor.Red, false);

            m_Look.SetDimmed(true);

            Assert.That(m_Renderer.sharedMesh, Is.SameAs(m_RedMesh));
        }

        [Test]
        public void Clear_AfterReveal_RestoresNeutralMesh()
        {
            m_Look.Show(PalColor.Red, false);

            m_Look.Clear();

            Assert.That(m_Renderer.sharedMesh, Is.SameAs(m_NeutralMesh));
        }

        [Test]
        public void Show_ColorWithoutMesh_KeepsCurrentMesh()
        {
            m_Look.Show(PalColor.Red, false);

            m_Look.Show(PalColor.Blue, false);

            Assert.That(m_Renderer.sharedMesh, Is.SameAs(m_RedMesh));
        }

        [Test]
        public void Show_NoNeutralMesh_KeepsCurrentMesh()
        {
            var catalog = ScriptableObject.CreateInstance<PalCatalog>();
            m_Created.Add(catalog);
            var serialized = new SerializedObject(catalog);
            serialized.FindProperty("m_EyesMaterial").objectReferenceValue = CreateMaterial("Eyes");
            serialized.FindProperty("m_HiddenMaterial").objectReferenceValue = CreateMaterial("Hidden");
            serialized.ApplyModifiedPropertiesWithoutUndo();
            m_Look.Show(PalColor.Red, false);
            m_Look.Configure(new PalMaterialSets(catalog));

            m_Look.Show(PalColor.Red, true);

            Assert.That(m_Renderer.sharedMesh, Is.SameAs(m_RedMesh));
        }

        // Material sets

        [Test]
        public void MaterialSets_EntryEyes_OverrideCatalogEyes()
        {
            Assert.That(m_Sets.Get(PalColor.Red, false)[1], Is.SameAs(m_RedEyes));
            Assert.That(m_Sets.Get(PalColor.Red, true)[1], Is.SameAs(m_RedEyes));
            Assert.That(m_Sets.Get(PalColor.Blue, false)[1], Is.SameAs(m_Catalog.EyesMaterial));
            Assert.That(m_Sets.Mystery[1], Is.SameAs(m_Catalog.EyesMaterial));
        }

        [Test]
        public void MaterialSets_GetMesh_ReturnsEntryMeshOrNull()
        {
            Assert.That(m_Sets.GetMesh(PalColor.Red), Is.SameAs(m_RedMesh));
            Assert.That(m_Sets.GetMesh(PalColor.Blue), Is.Null);
            Assert.That(m_Sets.GetMesh(PalColor.Hidden), Is.Null);
            Assert.That(m_Sets.NeutralMesh, Is.SameAs(m_NeutralMesh));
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
            m_NeutralMesh = CreateMesh("Neutral");
            m_RedMesh = CreateMesh("RedFace");
            m_RedEyes = CreateMaterial("RedEyes");
            serialized.FindProperty("m_NeutralMesh").objectReferenceValue = m_NeutralMesh;
            SerializedProperty entries = serialized.FindProperty("m_Entries");
            AddEntry(entries, PalColor.Red, CreateMaterial("Red"), CreateMaterial("RedDimmed"), m_RedMesh, m_RedEyes);
            AddEntry(entries, PalColor.Blue, CreateMaterial("Blue"), null, null, null);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return catalog;
        }

        private static void AddEntry(SerializedProperty entries, PalColor color, Material material, Material dimmed,
            Mesh mesh, Material eyes)
        {
            entries.arraySize++;
            SerializedProperty entry = entries.GetArrayElementAtIndex(entries.arraySize - 1);
            entry.FindPropertyRelative("m_Color").intValue = (int)color;
            entry.FindPropertyRelative("m_Material").objectReferenceValue = material;
            entry.FindPropertyRelative("m_DimmedMaterial").objectReferenceValue = dimmed;
            entry.FindPropertyRelative("m_DisplayTint").colorValue = Color.white;
            entry.FindPropertyRelative("m_Mesh").objectReferenceValue = mesh;
            entry.FindPropertyRelative("m_EyesMaterial").objectReferenceValue = eyes;
        }

        private Mesh CreateMesh(string name)
        {
            var mesh = new Mesh { name = name };
            m_Created.Add(mesh);
            return mesh;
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

            public void FastForward(PalLook look, float multiplier)
            {
                m_Log.Add($"{m_Name}.FastForward({multiplier})");
            }
        }
    }
}
