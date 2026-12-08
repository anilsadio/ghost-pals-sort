using UnityEditor;

namespace GhostPalsSort.Editor.Tools
{
    // The per-color Pal FBXs are sources for PalFaceMeshBuilder only: nothing references them and they never ship.
    // Import them as bare skinned meshes (no animation, materials, blend shapes, cameras, lights or avatar),
    // readable so the builder can copy their data.
    public sealed class PalSourceModelPostprocessor : AssetPostprocessor
    {
        internal const string k_SourceFolder = "Assets/Art/Pals/Source/";
        private const uint k_Version = 1;

        // Bump when the import options change, so the sources re-import.
        public override uint GetVersion()
        {
            return k_Version;
        }

        private void OnPreprocessModel()
        {
            if (!assetPath.StartsWith(k_SourceFolder, System.StringComparison.Ordinal))
            {
                return;
            }

            var importer = (ModelImporter)assetImporter;
            importer.importAnimation = false;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.importBlendShapes = false;
            importer.importCameras = false;
            importer.importLights = false;
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
            importer.isReadable = true;
        }
    }
}
