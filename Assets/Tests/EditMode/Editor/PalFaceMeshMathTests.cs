using System.Collections.Generic;
using GhostPalsSort.Editor.Tools;
using NUnit.Framework;
using UnityEngine;

namespace GhostPalsSort.Editor.Tests
{
    [TestFixture]
    public sealed class PalFaceMeshMathTests
    {
        // Cube corners 0-7 ("body", side 2 around the origin), then a small cube 8-15 ("eyes", side 0.2 at z = -1).
        private static readonly int[] s_OutwardCube =
        {
            0, 2, 1, 0, 3, 2, // -z
            4, 5, 6, 4, 6, 7, // +z
            0, 1, 5, 0, 5, 4, // -y
            3, 7, 6, 3, 6, 2, // +y
            0, 4, 7, 0, 7, 3, // -x
            1, 2, 6, 1, 6, 5  // +x
        };

        private readonly List<Object> m_Created = new();

        [TearDown]
        public void TearDown()
        {
            for (int objectIndex = 0; objectIndex < m_Created.Count; objectIndex++)
            {
                Object.DestroyImmediate(m_Created[objectIndex]);
            }

            m_Created.Clear();
        }

        // Eyes submesh

        [Test]
        public void FindEyesSubmesh_EyesMaterialName_WinsOverSize()
        {
            Mesh mesh = CreateBodyAndEyes(false);

            int eyes = PalFaceMeshMath.FindEyesSubmesh(mesh, new[] { "EyesDark", "Material.001" });

            Assert.That(eyes, Is.EqualTo(0));
        }

        [Test]
        public void FindEyesSubmesh_NoNames_PicksSmallestSubmesh()
        {
            Mesh mesh = CreateBodyAndEyes(true);

            Assert.That(PalFaceMeshMath.FindEyesSubmesh(mesh, new[] { "Lit", "Lit" }), Is.EqualTo(0));
            Assert.That(PalFaceMeshMath.FindEyesSubmesh(mesh, null), Is.EqualTo(0));
        }

        [Test]
        public void FindEyesSubmesh_SingleSubmesh_ReturnsMinusOne()
        {
            Mesh mesh = Track(new Mesh());
            mesh.vertices = CubeVertices(Vector3.zero, 1f);
            mesh.triangles = s_OutwardCube;

            Assert.That(PalFaceMeshMath.FindEyesSubmesh(mesh, null), Is.EqualTo(-1));
        }

        // Submesh order

        [Test]
        public void PutBodyFirst_EyesFirst_SwapsSubmeshes()
        {
            Mesh mesh = CreateBodyAndEyes(true);
            int[] body = mesh.GetTriangles(1);
            int[] eyes = mesh.GetTriangles(0);

            bool swapped = PalFaceMeshMath.PutBodyFirst(mesh, 0);

            Assert.That(swapped, Is.True);
            Assert.That(mesh.GetTriangles(0), Is.EqualTo(body));
            Assert.That(mesh.GetTriangles(1), Is.EqualTo(eyes));
        }

        [Test]
        public void PutBodyFirst_BodyAlreadyFirst_LeavesOrder()
        {
            Mesh mesh = CreateBodyAndEyes(false);
            int[] body = mesh.GetTriangles(0);

            bool swapped = PalFaceMeshMath.PutBodyFirst(mesh, 1);

            Assert.That(swapped, Is.False);
            Assert.That(mesh.GetTriangles(0), Is.EqualTo(body));
        }

        // Winding and normals

        [Test]
        public void IsWoundInward_OutwardCube_IsFalse()
        {
            Assert.That(PalFaceMeshMath.IsWoundInward(CubeVertices(new Vector3(5f, 1f, 0f), 2f), s_OutwardCube), Is.False);
        }

        [Test]
        public void IsWoundInward_ReversedCube_IsTrue()
        {
            Assert.That(PalFaceMeshMath.IsWoundInward(CubeVertices(new Vector3(5f, 1f, 0f), 2f), Reversed(s_OutwardCube)),
                Is.True);
        }

        [Test]
        public void FlipWinding_InwardBody_BecomesOutward_EyesUntouched()
        {
            Mesh mesh = Track(new Mesh());
            var vertices = new List<Vector3>(CubeVertices(Vector3.zero, 2f));
            vertices.AddRange(CubeVertices(new Vector3(0f, 0f, -1f), 0.2f));
            mesh.SetVertices(vertices);
            mesh.subMeshCount = 2;
            mesh.SetTriangles(Reversed(s_OutwardCube), 0);
            int[] eyes = Offset(s_OutwardCube, 8);
            mesh.SetTriangles(eyes, 1);

            PalFaceMeshMath.FlipWinding(mesh, 0);

            Assert.That(PalFaceMeshMath.IsWoundInward(mesh.vertices, mesh.GetTriangles(0)), Is.False);
            Assert.That(mesh.GetTriangles(1), Is.EqualTo(eyes));
        }

        [Test]
        public void AreNormalsInward_DetectsAndFlipNormalsFixesBodyOnly()
        {
            Mesh mesh = CreateBodyAndEyes(false);
            Vector3[] vertices = mesh.vertices;
            var normals = new Vector3[vertices.Length];
            for (int vertexIndex = 0; vertexIndex < 8; vertexIndex++)
            {
                normals[vertexIndex] = -vertices[vertexIndex].normalized;
            }

            for (int vertexIndex = 8; vertexIndex < 16; vertexIndex++)
            {
                normals[vertexIndex] = Vector3.forward;
            }

            mesh.normals = normals;
            int[] body = mesh.GetTriangles(0);

            Assert.That(PalFaceMeshMath.AreNormalsInward(vertices, mesh.normals, body), Is.True);

            PalFaceMeshMath.FlipNormals(mesh, 0);

            Assert.That(PalFaceMeshMath.AreNormalsInward(vertices, mesh.normals, body), Is.False);
            Assert.That(mesh.normals[8], Is.EqualTo(Vector3.forward));
        }

        // Face side and half turn

        [Test]
        public void FaceSide_EyesBehindBody_IsMinusOne_InFront_IsPlusOne()
        {
            Mesh back = CreateBodyAndEyes(false);
            Mesh front = CreateBodyAndEyes(false);
            PalFaceMeshMath.RotateHalfTurn(front, Vector3.zero);

            Assert.That(PalFaceMeshMath.FaceSide(back.vertices, back.GetTriangles(0), back.GetTriangles(1)), Is.EqualTo(-1));
            Assert.That(PalFaceMeshMath.FaceSide(front.vertices, front.GetTriangles(0), front.GetTriangles(1)), Is.EqualTo(1));
        }

        [TestCase(-1, 1, true)]
        [TestCase(1, -1, true)]
        [TestCase(1, 1, false)]
        [TestCase(-1, -1, false)]
        [TestCase(0, 1, false)]
        public void IsFaceOnOppositeSide_ComparesSides(int faceSide, int referenceSide, bool expected)
        {
            Assert.That(PalFaceMeshMath.IsFaceOnOppositeSide(faceSide, referenceSide), Is.EqualTo(expected));
        }

        [Test]
        public void RotateHalfTurn_NegatesXAndZAboutPivot_KeepsY()
        {
            Mesh mesh = CreateBodyAndEyes(false);
            Vector3 eye = mesh.vertices[8];

            PalFaceMeshMath.RotateHalfTurn(mesh, new Vector3(0.25f, 9f, 0.5f));

            AssertClose(mesh.vertices[8], new Vector3(0.5f - eye.x, eye.y, 1f - eye.z));
            Bounds body = PalFaceMeshMath.SubmeshBounds(mesh.vertices, mesh.GetTriangles(0));
            AssertClose(body.center, new Vector3(0.5f, 0f, 1f));
            AssertClose(body.size, new Vector3(2f, 2f, 2f));
        }

        [Test]
        public void RotateHalfTurn_KeepsWindingAndEveryTriangleFrontFacing()
        {
            Mesh mesh = CreateBodyAndEyes(false);
            mesh.RecalculateNormals();
            var tangents = new Vector4[mesh.vertexCount];
            for (int vertexIndex = 0; vertexIndex < tangents.Length; vertexIndex++)
            {
                tangents[vertexIndex] = new Vector4(0f, 0.6f, 0.8f, -1f);
            }

            mesh.tangents = tangents;
            int[] bodyBefore = mesh.GetTriangles(0);

            PalFaceMeshMath.RotateHalfTurn(mesh, Vector3.zero);

            Assert.That(mesh.GetTriangles(0), Is.EqualTo(bodyBefore));

            Vector3[] vertices = mesh.vertices;
            Vector3[] normals = mesh.normals;
            for (int submesh = 0; submesh < 2; submesh++)
            {
                int[] triangles = mesh.GetTriangles(submesh);
                Assert.That(PalFaceMeshMath.IsWoundInward(vertices, triangles), Is.False);
                for (int index = 0; index < triangles.Length; index += 3)
                {
                    Vector3 a = vertices[triangles[index]];
                    Vector3 faceNormal = Vector3.Cross(vertices[triangles[index + 1]] - a, vertices[triangles[index + 2]] - a);
                    Assert.That(Vector3.Dot(faceNormal, normals[triangles[index]]), Is.GreaterThan(0f));
                }
            }

            Assert.That(mesh.tangents[0], Is.EqualTo(new Vector4(0f, 0.6f, -0.8f, -1f)));
        }

        // Alignment

        [Test]
        public void AlignmentMatrix_SameBindpose_TranslatesBodyCentreOntoReference()
        {
            Matrix4x4 bind = Matrix4x4.TRS(new Vector3(0f, -1f, 0f), Quaternion.Euler(0f, 30f, 0f), Vector3.one * 2f);

            Matrix4x4 align = PalFaceMeshMath.AlignmentMatrix(bind, bind, new Vector3(1f, 2f, 3f), new Vector3(1f, 2f, 3.2f));

            AssertClose(align.MultiplyPoint3x4(new Vector3(1f, 2f, 3f)), new Vector3(1f, 2f, 3.2f));
            AssertClose(align.MultiplyPoint3x4(Vector3.zero), new Vector3(0f, 0f, 0.2f));
        }

        [Test]
        public void AlignmentMatrix_ScaledSourceSpace_MapsThroughBoneThenCentres()
        {
            // The source mesh space is 100x the reference's and offset; the bone sits at the same place in both rigs.
            Matrix4x4 reference = Matrix4x4.TRS(new Vector3(0f, -0.5f, 0f), Quaternion.identity, Vector3.one);
            Matrix4x4 source = reference * Matrix4x4.Scale(Vector3.one * 0.01f);
            Vector3 sourceCentre = new Vector3(100f, 0f, 0f);
            Vector3 referenceCentre = new Vector3(1f, 0f, 0.05f);

            Matrix4x4 align = PalFaceMeshMath.AlignmentMatrix(source, reference, sourceCentre, referenceCentre);

            AssertClose(align.MultiplyPoint3x4(sourceCentre), referenceCentre);
            AssertClose(align.MultiplyPoint3x4(new Vector3(200f, 0f, 0f)), new Vector3(2f, 0f, 0.05f));
        }

        [Test]
        public void ApplyMatrix_MovesBodyBoundsOntoReference()
        {
            Mesh mesh = CreateBodyAndEyes(false);
            Bounds before = PalFaceMeshMath.SubmeshBounds(mesh.vertices, mesh.GetTriangles(0));
            Vector3 target = new Vector3(0.3f, -0.1f, 0.2f);
            Matrix4x4 align = PalFaceMeshMath.AlignmentMatrix(Matrix4x4.identity, Matrix4x4.identity, before.center, target);

            PalFaceMeshMath.ApplyMatrix(mesh, align);

            Bounds after = PalFaceMeshMath.SubmeshBounds(mesh.vertices, mesh.GetTriangles(0));
            AssertClose(after.center, target);
            AssertClose(after.size, before.size);
        }

        private Mesh CreateBodyAndEyes(bool eyesFirst)
        {
            Mesh mesh = Track(new Mesh());
            var vertices = new List<Vector3>(CubeVertices(Vector3.zero, 2f));
            vertices.AddRange(CubeVertices(new Vector3(0f, 0f, -1f), 0.2f));
            mesh.SetVertices(vertices);
            mesh.subMeshCount = 2;
            mesh.SetTriangles(s_OutwardCube, eyesFirst ? 1 : 0);
            mesh.SetTriangles(Offset(s_OutwardCube, 8), eyesFirst ? 0 : 1);
            return mesh;
        }

        private static Vector3[] CubeVertices(Vector3 centre, float side)
        {
            float half = side * 0.5f;
            return new[]
            {
                centre + new Vector3(-half, -half, -half),
                centre + new Vector3(half, -half, -half),
                centre + new Vector3(half, half, -half),
                centre + new Vector3(-half, half, -half),
                centre + new Vector3(-half, -half, half),
                centre + new Vector3(half, -half, half),
                centre + new Vector3(half, half, half),
                centre + new Vector3(-half, half, half)
            };
        }

        private static int[] Reversed(int[] triangles)
        {
            var reversed = (int[])triangles.Clone();
            for (int index = 0; index < reversed.Length; index += 3)
            {
                (reversed[index + 1], reversed[index + 2]) = (reversed[index + 2], reversed[index + 1]);
            }

            return reversed;
        }

        private static int[] Offset(int[] triangles, int offset)
        {
            var shifted = new int[triangles.Length];
            for (int index = 0; index < triangles.Length; index++)
            {
                shifted[index] = triangles[index] + offset;
            }

            return shifted;
        }

        private static void AssertClose(Vector3 actual, Vector3 expected)
        {
            Assert.That((actual - expected).magnitude, Is.LessThan(1e-4f), $"{actual:F5} != {expected:F5}");
        }

        private Mesh Track(Mesh mesh)
        {
            m_Created.Add(mesh);
            return mesh;
        }
    }
}
