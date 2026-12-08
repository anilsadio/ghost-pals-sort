using UnityEngine;

namespace GhostPalsSort.Editor.Tools
{
    // Pure mesh math behind PalFaceMeshBuilder: which submesh holds the eyes, body-first submesh order,
    // inward winding / normals detection and flip, and the matrix that puts a face mesh on the reference rig.
    // Works on readable meshes; no asset access.
    internal static class PalFaceMeshMath
    {
        internal const int k_BodySubmesh = 0;
        internal const int k_EyesSubmesh = 1;
        private const string k_EyesMaterialPrefix = "Eyes";

        // The eyes submesh: the one whose material name starts with "Eyes"; without such a name, the submesh with the
        // smallest bounds (the eyes sit on the face, the body encloses them). -1 when the mesh has no two submeshes.
        internal static int FindEyesSubmesh(Mesh mesh, string[] materialNames)
        {
            if (mesh.subMeshCount < 2)
            {
                return -1;
            }

            if (materialNames != null)
            {
                for (int slot = 0; slot < materialNames.Length && slot < mesh.subMeshCount; slot++)
                {
                    string name = materialNames[slot];
                    if (name != null && name.StartsWith(k_EyesMaterialPrefix, System.StringComparison.Ordinal))
                    {
                        return slot;
                    }
                }
            }

            Vector3[] vertices = mesh.vertices;
            int smallest = -1;
            float smallestVolume = float.MaxValue;
            for (int submesh = 0; submesh < mesh.subMeshCount; submesh++)
            {
                Vector3 size = SubmeshBounds(vertices, mesh.GetTriangles(submesh)).size;
                float volume = size.x * size.y * size.z;
                if (volume < smallestVolume)
                {
                    smallestVolume = volume;
                    smallest = submesh;
                }
            }

            return smallest;
        }

        // Swaps submeshes so the body is 0 and the eyes 1. Returns true when it had to swap.
        internal static bool PutBodyFirst(Mesh mesh, int eyesSubmesh)
        {
            if (eyesSubmesh != k_BodySubmesh || mesh.subMeshCount != 2)
            {
                return false;
            }

            int[] eyes = mesh.GetTriangles(k_BodySubmesh);
            int[] body = mesh.GetTriangles(k_EyesSubmesh);
            mesh.SetTriangles(body, k_BodySubmesh, false);
            mesh.SetTriangles(eyes, k_EyesSubmesh, false);
            return true;
        }

        // True when the triangles face inward: their summed signed volume about the bounds centre is negative
        // (Unity's front face is clockwise, its normal Cross(b - a, c - a)).
        internal static bool IsWoundInward(Vector3[] vertices, int[] triangles)
        {
            Vector3 centre = SubmeshBounds(vertices, triangles).center;
            double volume = 0d;
            for (int index = 0; index + 2 < triangles.Length; index += 3)
            {
                Vector3 a = vertices[triangles[index]] - centre;
                Vector3 b = vertices[triangles[index + 1]] - centre;
                Vector3 c = vertices[triangles[index + 2]] - centre;
                volume += Vector3.Dot(a, Vector3.Cross(b, c));
            }

            return volume < 0d;
        }

        // True when the normals of the vertices the triangles use mostly point toward the bounds centre.
        internal static bool AreNormalsInward(Vector3[] vertices, Vector3[] normals, int[] triangles)
        {
            if (normals == null || normals.Length != vertices.Length)
            {
                return false;
            }

            Vector3 centre = SubmeshBounds(vertices, triangles).center;
            bool[] used = UsedVertices(vertices.Length, triangles);
            double sum = 0d;
            for (int vertexIndex = 0; vertexIndex < vertices.Length; vertexIndex++)
            {
                if (used[vertexIndex])
                {
                    sum += Vector3.Dot(normals[vertexIndex], vertices[vertexIndex] - centre);
                }
            }

            return sum < 0d;
        }

        // Reverses the winding of one submesh.
        internal static void FlipWinding(Mesh mesh, int submesh)
        {
            int[] triangles = mesh.GetTriangles(submesh);
            for (int index = 0; index + 2 < triangles.Length; index += 3)
            {
                (triangles[index + 1], triangles[index + 2]) = (triangles[index + 2], triangles[index + 1]);
            }

            mesh.SetTriangles(triangles, submesh, false);
        }

        // Negates the normals of the vertices one submesh uses.
        internal static void FlipNormals(Mesh mesh, int submesh)
        {
            Vector3[] normals = mesh.normals;
            if (normals.Length != mesh.vertexCount)
            {
                return;
            }

            bool[] used = UsedVertices(normals.Length, mesh.GetTriangles(submesh));
            for (int vertexIndex = 0; vertexIndex < normals.Length; vertexIndex++)
            {
                if (used[vertexIndex])
                {
                    normals[vertexIndex] = -normals[vertexIndex];
                }
            }

            mesh.normals = normals;
        }

        // Which depth side of the body the face is on: +1 when the eyes' bounds centre has a larger z than the body's,
        // -1 when smaller, 0 when level.
        internal static int FaceSide(Vector3[] vertices, int[] bodyTriangles, int[] eyesTriangles)
        {
            float bodyZ = SubmeshBounds(vertices, bodyTriangles).center.z;
            float eyesZ = SubmeshBounds(vertices, eyesTriangles).center.z;
            return eyesZ > bodyZ ? 1 : eyesZ < bodyZ ? -1 : 0;
        }

        // True when the face sits on the other depth side than the reference's (modelled on the rig's back).
        internal static bool IsFaceOnOppositeSide(int faceSide, int referenceFaceSide)
        {
            return faceSide != 0 && referenceFaceSide != 0 && faceSide != referenceFaceSide;
        }

        // Turns the mesh half a turn about the vertical axis through pivot (x' = 2 pivot.x - x, z' = 2 pivot.z - z;
        // normals and tangents negate x and z). A rotation keeps the winding and the tangent handedness. The artist's
        // sources are the reference body turned this way: each vertex keeps its own skin weights, which already name
        // the bone on the side the turn brings it to (a depth mirror would tie the left arm's vertices to the right).
        internal static void RotateHalfTurn(Mesh mesh, Vector3 pivot)
        {
            Vector3[] vertices = mesh.vertices;
            for (int vertexIndex = 0; vertexIndex < vertices.Length; vertexIndex++)
            {
                Vector3 vertex = vertices[vertexIndex];
                vertices[vertexIndex] = new Vector3(2f * pivot.x - vertex.x, vertex.y, 2f * pivot.z - vertex.z);
            }

            mesh.vertices = vertices;

            Vector3[] normals = mesh.normals;
            if (normals.Length == vertices.Length)
            {
                for (int vertexIndex = 0; vertexIndex < normals.Length; vertexIndex++)
                {
                    normals[vertexIndex].x = -normals[vertexIndex].x;
                    normals[vertexIndex].z = -normals[vertexIndex].z;
                }

                mesh.normals = normals;
            }

            Vector4[] tangents = mesh.tangents;
            if (tangents.Length == vertices.Length)
            {
                for (int vertexIndex = 0; vertexIndex < tangents.Length; vertexIndex++)
                {
                    tangents[vertexIndex].x = -tangents[vertexIndex].x;
                    tangents[vertexIndex].z = -tangents[vertexIndex].z;
                }

                mesh.tangents = tangents;
            }
        }

        // Maps a mesh from its own space into the reference mesh space: first through a shared bone
        // (reference bindpose^-1 * source bindpose), then by the translation that puts the source body bounds centre
        // on the reference body bounds centre.
        internal static Matrix4x4 AlignmentMatrix(Matrix4x4 sourceBindpose, Matrix4x4 referenceBindpose,
            Vector3 sourceBodyCentre, Vector3 referenceBodyCentre)
        {
            Matrix4x4 throughBone = referenceBindpose.inverse * sourceBindpose;
            Vector3 offset = referenceBodyCentre - throughBone.MultiplyPoint3x4(sourceBodyCentre);
            return Matrix4x4.Translate(offset) * throughBone;
        }

        // Applies a matrix to positions, normals and tangents (directions renormalized, tangent w kept).
        internal static void ApplyMatrix(Mesh mesh, Matrix4x4 matrix)
        {
            Vector3[] vertices = mesh.vertices;
            for (int vertexIndex = 0; vertexIndex < vertices.Length; vertexIndex++)
            {
                vertices[vertexIndex] = matrix.MultiplyPoint3x4(vertices[vertexIndex]);
            }

            mesh.vertices = vertices;

            Matrix4x4 normalMatrix = matrix.inverse.transpose;
            Vector3[] normals = mesh.normals;
            for (int vertexIndex = 0; vertexIndex < normals.Length; vertexIndex++)
            {
                normals[vertexIndex] = normalMatrix.MultiplyVector(normals[vertexIndex]).normalized;
            }

            if (normals.Length == vertices.Length)
            {
                mesh.normals = normals;
            }

            Vector4[] tangents = mesh.tangents;
            for (int vertexIndex = 0; vertexIndex < tangents.Length; vertexIndex++)
            {
                Vector4 tangent = tangents[vertexIndex];
                Vector3 direction = matrix.MultiplyVector(new Vector3(tangent.x, tangent.y, tangent.z)).normalized;
                tangents[vertexIndex] = new Vector4(direction.x, direction.y, direction.z, tangent.w);
            }

            if (tangents.Length == vertices.Length)
            {
                mesh.tangents = tangents;
            }
        }

        // Bounds of the vertices the triangles use, after mapping them through matrix.
        internal static Bounds SubmeshBounds(Vector3[] vertices, int[] triangles, Matrix4x4 matrix)
        {
            bool[] used = UsedVertices(vertices.Length, triangles);
            bool any = false;
            var bounds = new Bounds();
            for (int vertexIndex = 0; vertexIndex < vertices.Length; vertexIndex++)
            {
                if (!used[vertexIndex])
                {
                    continue;
                }

                Vector3 point = matrix.MultiplyPoint3x4(vertices[vertexIndex]);
                if (any)
                {
                    bounds.Encapsulate(point);
                }
                else
                {
                    bounds = new Bounds(point, Vector3.zero);
                    any = true;
                }
            }

            return bounds;
        }

        internal static Bounds SubmeshBounds(Vector3[] vertices, int[] triangles)
        {
            return SubmeshBounds(vertices, triangles, Matrix4x4.identity);
        }

        private static bool[] UsedVertices(int vertexCount, int[] triangles)
        {
            var used = new bool[vertexCount];
            for (int index = 0; index < triangles.Length; index++)
            {
                used[triangles[index]] = true;
            }

            return used;
        }
    }
}
