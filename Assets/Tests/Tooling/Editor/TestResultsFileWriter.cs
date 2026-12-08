using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;

namespace GhostPalsSort.Tests.Tooling
{
    [InitializeOnLoad]
    public static class TestResultsFileWriter
    {
        private const string k_RunningTestsKey = "GhostPalsSort.RunningPlayModeTests";
        private const string k_ResultsPath = "Temp/test-results.txt";
        private const string k_BootScenePath = "Assets/Scenes/Boot.unity";

        static TestResultsFileWriter()
        {
            var api = ScriptableObject.CreateInstance<TestRunnerApi>();
            api.RegisterCallbacks(new ResultsCallbacks());
        }

        [MenuItem("GhostPalsSort/Run PlayMode Tests")]
        public static void RunPlayMode()
        {
            // The game's play-mode start scene (Boot) would replace the test runner's init scene.
            SessionState.SetBool(k_RunningTestsKey, true);
            EditorSceneManager.playModeStartScene = null;
            File.WriteAllText(k_ResultsPath, "running");
            var api = ScriptableObject.CreateInstance<TestRunnerApi>();
            api.Execute(new ExecutionSettings(new Filter { testMode = TestMode.PlayMode }));
        }

        private sealed class ResultsCallbacks : ICallbacks
        {
            public void RunStarted(ITestAdaptor testsToRun)
            {
            }

            public void RunFinished(ITestResultAdaptor result)
            {
                SessionState.SetBool(k_RunningTestsKey, false);
                EditorApplication.delayCall += RestoreStartScene;
                var builder = new StringBuilder();
                builder.AppendLine("passed=" + result.PassCount + " failed=" + result.FailCount + " skipped=" + result.SkipCount);
                AppendFailures(result, builder);
                File.WriteAllText(k_ResultsPath, builder.ToString());
            }

            public void TestStarted(ITestAdaptor test)
            {
            }

            public void TestFinished(ITestResultAdaptor result)
            {
            }

            private static void RestoreStartScene()
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode)
                {
                    EditorApplication.delayCall += RestoreStartScene;
                    return;
                }

                EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(k_BootScenePath);
            }

            private static void AppendFailures(ITestResultAdaptor result, StringBuilder builder)
            {
                if (!result.HasChildren && result.TestStatus == TestStatus.Failed)
                {
                    builder.AppendLine("FAIL " + result.FullName);
                    builder.AppendLine("  " + result.Message);
                }

                foreach (ITestResultAdaptor child in result.Children)
                {
                    AppendFailures(child, builder);
                }
            }
        }
    }
}
