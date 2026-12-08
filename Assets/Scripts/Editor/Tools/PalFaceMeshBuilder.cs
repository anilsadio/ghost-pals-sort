using System.Collections.Generic;
using System.IO;
using System.Text;
using GhostPalsSort.Logic.Model;
using UnityEditor;
using UnityEngine;

namespace GhostPalsSort.Editor.Tools
{
    // Turns each per-color source FBX into a standalone face mesh asset on the Ghost.fbx rig
    // (Assets/Art/Pals/Faces/PalFace_<PalColor>.asset): body submesh first, body aligned with Ghost.fbx's body in its
    // bind space, face on Ghost.fbx's face side (a face modelled on the rig's back is turned half a turn about the vertical axis), body wound
    // outward, Ghost.fbx's bindposes. Re-running updates the assets in place (same GUIDs).
    public static class PalFaceMeshBuilder
    {
        internal const string k_FacesFolder = "Assets/Art/Pals/Faces";
        private const string k_GhostPath = "Assets/Art/Pals/Ghost/Ghost.fbx";
        private const int k_AlignBone = 0;
        private const int k_FaceSubmeshCount = 2;

        // Source file name → the color whose face it holds.
        private static readonly (string File, PalColor Color)[] s_Sources =
        {
            ("Red", PalColor.Red),
            ("Orange", PalColor.Orange),
            ("Yellow", PalColor.Yellow),
            ("LightGreen", PalColor.Green),
            ("DarkGreen", PalColor.Teal),
            ("Blue", PalColor.Blue),
            ("Purple", PalColor.Purple),
            ("Pink", PalColor.Pink),
            ("White", PalColor.White),
            ("Black", PalColor.Black),
            ("Brown", PalColor.Brown)
        };

        internal readonly struct Result
        {
            public readonly PalColor Color;
            public readonly string AssetPath;
            public readonly int SourceEyesSlot;
            public readonly bool SubmeshesSwapped;
            public readonly bool HalfTurned;
            public readonly bool WindingFlipped;
            public readonly bool NormalsFlipped;
            public readonly Vector3 BindSpaceOffset;
            public readonly float BodyBoundsError;

            public Result(PalColor color, string assetPath, int sourceEyesSlot, bool submeshesSwapped,
                bool halfTurned, bool windingFlipped, bool normalsFlipped, Vector3 bindSpaceOffset, float bodyBoundsError)
            {
                Color = color;
                AssetPath = assetPath;
                SourceEyesSlot = sourceEyesSlot;
                SubmeshesSwapped = submeshesSwapped;
                HalfTurned = halfTurned;
                WindingFlipped = windingFlipped;
                NormalsFlipped = normalsFlipped;
                BindSpaceOffset = bindSpaceOffset;
                BodyBoundsError = bodyBoundsError;
            }

            public override string ToString()
            {
                return $"{Color}: {AssetPath} eyesSlot={SourceEyesSlot} swapped={SubmeshesSwapped} halfTurned={HalfTurned} " +
                       $"windingFlipped={WindingFlipped} normalsFlipped={NormalsFlipped} " +
                       $"offset(bind)={BindSpaceOffset.ToString("F4")} bodyBoundsError(bind)={BodyBoundsError:F6}";
            }
        }

        [MenuItem("GhostPalsSort/Art/Build Pal Face Meshes")]
        public static void BuildFromMenu()
        {
            List<Result> results = Build();
            var report = new StringBuilder(
                $"PalFaceMeshBuilder: {results.Count} of {s_Sources.Length} face meshes written (see errors for any skipped).");
            for (int resultIndex = 0; resultIndex < results.Count; resultIndex++)
            {
                report.Append('\n').Append(results[resultIndex]);
            }

            Debug.Log(report.ToString());
        }

        internal static List<Result> Build()
        {
            var results = new List<Result>();
            SkinnedMeshRenderer ghost = LoadRenderer(k_GhostPath);
            if (ghost == null || ghost.sharedMesh == null)
            {
                Debug.LogError($"PalFaceMeshBuilder: no skinned mesh in {k_GhostPath}.");
                return results;
            }

            Mesh ghostMesh = ghost.sharedMesh;
            if (ghostMesh.subMeshCount != k_FaceSubmeshCount || ghostMesh.bindposes.Length <= k_AlignBone)
            {
                Debug.LogError($"PalFaceMeshBuilder: {k_GhostPath} needs a body and an eyes submesh and its bindposes.");
                return results;
            }

            Vector3[] ghostVertices = ghostMesh.vertices;
            int[] ghostBody = ghostMesh.GetTriangles(PalFaceMeshMath.k_BodySubmesh);
            Matrix4x4[] ghostBindposes = ghostMesh.bindposes;
            Matrix4x4 ghostBind = ghostBindposes[k_AlignBone];
            Bounds ghostBodyBounds = PalFaceMeshMath.SubmeshBounds(ghostVertices, ghostBody);
            Bounds ghostBodyBind = PalFaceMeshMath.SubmeshBounds(ghostVertices, ghostBody, ghostBind);
            int ghostFaceSide = PalFaceMeshMath.FaceSide(ghostVertices, ghostBody,
                ghostMesh.GetTriangles(PalFaceMeshMath.k_EyesSubmesh));

            if (!AssetDatabase.IsValidFolder(k_FacesFolder))
            {
                AssetDatabase.CreateFolder(Path.GetDirectoryName(k_FacesFolder), Path.GetFileName(k_FacesFolder));
            }

            for (int sourceIndex = 0; sourceIndex < s_Sources.Length; sourceIndex++)
            {
                (string file, PalColor color) = s_Sources[sourceIndex];
                string sourcePath = $"{PalSourceModelPostprocessor.k_SourceFolder}{file}.fbx";
                SkinnedMeshRenderer source = LoadRenderer(sourcePath);
                if (source == null || source.sharedMesh == null)
                {
                    Debug.LogError($"PalFaceMeshBuilder: no skinned mesh in {sourcePath}.");
                    continue;
                }

                if (!SameBones(source, ghost))
                {
                    Debug.LogError($"PalFaceMeshBuilder: {sourcePath} bones differ from {k_GhostPath}; skipped.");
                    continue;
                }

                if (source.sharedMesh.subMeshCount != k_FaceSubmeshCount)
                {
                    Debug.LogError($"PalFaceMeshBuilder: {sourcePath} has {source.sharedMesh.subMeshCount} submeshes " +
                                   $"(needs a body and an eyes submesh); skipped.");
                    continue;
                }

                Mesh face = Object.Instantiate(source.sharedMesh);
                face.name = $"PalFace_{color}";

                int eyesSlot = PalFaceMeshMath.FindEyesSubmesh(face, MaterialNames(source));
                if (eyesSlot < 0)
                {
                    Debug.LogError($"PalFaceMeshBuilder: no eyes submesh found in {sourcePath}; skipped.");
                    Object.DestroyImmediate(face);
                    continue;
                }

                bool swapped = PalFaceMeshMath.PutBodyFirst(face, eyesSlot);

                Vector3 sourceBodyCentre = PalFaceMeshMath
                    .SubmeshBounds(face.vertices, face.GetTriangles(PalFaceMeshMath.k_BodySubmesh)).center;
                Matrix4x4 align = PalFaceMeshMath.AlignmentMatrix(face.bindposes[k_AlignBone], ghostBind,
                    sourceBodyCentre, ghostBodyBounds.center);
                // How far the body sat from where the rig alone puts it (Ghost bind space).
                Matrix4x4 throughBone = ghostBind.inverse * face.bindposes[k_AlignBone];
                Vector3 offset = ghostBind.MultiplyVector(align.GetColumn(3) - throughBone.GetColumn(3));
                PalFaceMeshMath.ApplyMatrix(face, align);
                face.bindposes = ghostBindposes;

                // A face modelled on the rig's back: turn the body half a turn about the (already aligned) body centre.
                int faceSide = PalFaceMeshMath.FaceSide(face.vertices,
                    face.GetTriangles(PalFaceMeshMath.k_BodySubmesh), face.GetTriangles(PalFaceMeshMath.k_EyesSubmesh));
                bool turned = PalFaceMeshMath.IsFaceOnOppositeSide(faceSide, ghostFaceSide);
                if (turned)
                {
                    PalFaceMeshMath.RotateHalfTurn(face, ghostBodyBounds.center);
                }

                Vector3[] vertices = face.vertices;
                int[] body = face.GetTriangles(PalFaceMeshMath.k_BodySubmesh);
                bool windingFlipped = PalFaceMeshMath.IsWoundInward(vertices, body);
                if (windingFlipped)
                {
                    PalFaceMeshMath.FlipWinding(face, PalFaceMeshMath.k_BodySubmesh);
                }

                bool normalsFlipped = PalFaceMeshMath.AreNormalsInward(vertices, face.normals, body);
                if (normalsFlipped)
                {
                    PalFaceMeshMath.FlipNormals(face, PalFaceMeshMath.k_BodySubmesh);
                }

                face.RecalculateBounds();

                Bounds bodyBind = PalFaceMeshMath.SubmeshBounds(vertices, body, ghostBind);
                float error = Mathf.Max((bodyBind.min - ghostBodyBind.min).magnitude,
                    (bodyBind.max - ghostBodyBind.max).magnitude);

                string assetPath = $"{k_FacesFolder}/PalFace_{color}.asset";
                Save(face, assetPath);
                results.Add(new Result(color, assetPath, eyesSlot, swapped, turned, windingFlipped, normalsFlipped, offset, error));
            }

            AssetDatabase.SaveAssets();

            // A mesh rewritten in place keeps stale skinning data in memory (its body stops rendering until the
            // editor restarts): unload each one so the next use loads it fresh from disk.
            foreach (Result result in results)
            {
                var written = AssetDatabase.LoadAssetAtPath<Mesh>(result.AssetPath);
                if (written != null)
                {
                    Resources.UnloadAsset(written);
                }
            }

            return results;
        }

        private static void Save(Mesh face, string assetPath)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
            Mesh target;
            if (existing == null)
            {
                AssetDatabase.CreateAsset(face, assetPath);
                target = face;
            }
            else
            {
                // Copy into the existing asset so its GUID (and every reference to it) stays.
                EditorUtility.CopySerialized(face, existing);
                Object.DestroyImmediate(face);
                target = existing;
            }

            // The game only renders the face; it never reads it on the CPU.
            var serialized = new SerializedObject(target);
            SerializedProperty readable = serialized.FindProperty("m_IsReadable");
            if (readable != null)
            {
                readable.boolValue = false;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }

            EditorUtility.SetDirty(target);
        }

        private static SkinnedMeshRenderer LoadRenderer(string path)
        {
            var root = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            return root == null ? null : root.GetComponentInChildren<SkinnedMeshRenderer>(true);
        }

        private static string[] MaterialNames(SkinnedMeshRenderer renderer)
        {
            Material[] materials = renderer.sharedMaterials;
            var names = new string[materials.Length];
            for (int slot = 0; slot < materials.Length; slot++)
            {
                names[slot] = materials[slot] == null ? null : materials[slot].name;
            }

            return names;
        }

        private static bool SameBones(SkinnedMeshRenderer source, SkinnedMeshRenderer reference)
        {
            Transform[] sourceBones = source.bones;
            Transform[] referenceBones = reference.bones;
            if (sourceBones.Length != referenceBones.Length
                || source.sharedMesh.bindposes.Length != reference.sharedMesh.bindposes.Length)
            {
                return false;
            }

            for (int boneIndex = 0; boneIndex < sourceBones.Length; boneIndex++)
            {
                if (sourceBones[boneIndex] == null || referenceBones[boneIndex] == null
                    || sourceBones[boneIndex].name != referenceBones[boneIndex].name)
                {
                    return false;
                }
            }

            return true;
        }
    }
}
