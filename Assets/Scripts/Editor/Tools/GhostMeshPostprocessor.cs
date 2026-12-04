using UnityEditor;
using UnityEngine;

namespace GhostPalsSort.Editor.Tools
{
    // Ghost.fbx ships with the body submesh wound inward (Blender normals not recalculated outside),
    // so back-face culling hides it. This flips only the body submesh on import. Remove it once the
    // art is re-exported with outward normals.
    public sealed class GhostMeshPostprocessor : AssetPostprocessor
    {
        private const string k_GhostPath = "Assets/Art/Pals/Ghost/Ghost.fbx";
        private const int k_BodySubmesh = 0;

        private void OnPostprocessModel(GameObject root)
        {
            if (assetPath != k_GhostPath)
            {
                return;
            }

            SkinnedMeshRenderer[] renderers = root.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            for (int rendererIndex = 0; rendererIndex < renderers.Length; rendererIndex++)
            {
                FlipBody(renderers[rendererIndex].sharedMesh);
            }
        }

        private static void FlipBody(Mesh mesh)
        {
            if (mesh == null || mesh.subMeshCount <= k_BodySubmesh)
            {
                return;
            }

            int[] triangles = mesh.GetTriangles(k_BodySubmesh);
            var bodyVertices = new bool[mesh.vertexCount];
            for (int index = 0; index < triangles.Length; index += 3)
            {
                (triangles[index + 1], triangles[index + 2]) = (triangles[index + 2], triangles[index + 1]);
                bodyVertices[triangles[index]] = true;
                bodyVertices[triangles[index + 1]] = true;
                bodyVertices[triangles[index + 2]] = true;
            }

            mesh.SetTriangles(triangles, k_BodySubmesh);

            Vector3[] normals = mesh.normals;
            for (int vertexIndex = 0; vertexIndex < normals.Length; vertexIndex++)
            {
                if (bodyVertices[vertexIndex])
                {
                    normals[vertexIndex] = -normals[vertexIndex];
                }
            }

            mesh.normals = normals;
        }
    }
}
