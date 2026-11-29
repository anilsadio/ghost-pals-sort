using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GhostPalsSort.Editor.Build
{
    public sealed class StripDebugCanvas : IProcessSceneWithReport
    {
        private const string k_DebugCanvasName = "Canvas_Debug";

        public int callbackOrder => 0;

        public void OnProcessScene(Scene scene, BuildReport report)
        {
            if (!BuildPipeline.isBuildingPlayer || EditorUserBuildSettings.development)
            {
                return;
            }

            GameObject[] roots = scene.GetRootGameObjects();
            for (int rootIndex = 0; rootIndex < roots.Length; rootIndex++)
            {
                RemoveNamed(roots[rootIndex].transform);
            }
        }

        private static void RemoveNamed(Transform node)
        {
            for (int childIndex = node.childCount - 1; childIndex >= 0; childIndex--)
            {
                RemoveNamed(node.GetChild(childIndex));
            }

            if (node.name == k_DebugCanvasName)
            {
                Object.DestroyImmediate(node.gameObject);
            }
        }
    }
}
