using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace GhostPalsSort.Editor.Build
{
    /// <summary>
    /// One-click release builds (menu GhostPalsSort > Build, or -executeMethod from the command line). Scenes come from
    /// EditorBuildSettings (Boot first); every build applies the same size settings.
    /// </summary>
    public static class PlayerBuilder
    {
        private const string k_OutputFolder = "Builds";
        private const string k_ProductFileName = "GhostPalsSort";

        [MenuItem("GhostPalsSort/Build/Android APK")]
        public static void BuildAndroidApk()
        {
            EditorUserBuildSettings.buildAppBundle = false;
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            Build(BuildTarget.Android, NamedBuildTarget.Android,
                Path.Combine(k_OutputFolder, "Android", $"{k_ProductFileName}-{PlayerSettings.bundleVersion}.apk"));
        }

        [MenuItem("GhostPalsSort/Build/iOS Xcode Project")]
        public static void BuildIosXcodeProject()
        {
            Build(BuildTarget.iOS, NamedBuildTarget.iOS, Path.Combine(k_OutputFolder, "iOS"));
        }

        private static void Build(BuildTarget target, NamedBuildTarget namedTarget, string outputPath)
        {
            ApplyReleaseSettings(namedTarget);
            string[] scenes = CollectEnabledScenes();
            if (scenes.Length == 0)
            {
                Debug.LogError("Build aborted: no enabled scenes in Build Settings.");
                return;
            }

            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = outputPath,
                target = target,
                options = BuildOptions.CompressWithLz4HC
            };

            BuildSummary summary = BuildPipeline.BuildPlayer(options).summary;
            if (summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"{target} build succeeded in {summary.totalTime}: {outputPath}");
            }
            else
            {
                Debug.LogError($"{target} build {summary.result} with {summary.totalErrors} errors.");
            }
        }

        // Managed stripping stays Low because VContainer builds objects through reflection. Textures default to ASTC
        // (the iOS default is ASTC in Player Settings; Android is set here), and the player data is LZ4HC-compressed.
        private static void ApplyReleaseSettings(NamedBuildTarget namedTarget)
        {
            if (namedTarget == NamedBuildTarget.Android)
            {
                PlayerSettings.Android.textureCompressionFormats = new[] { TextureCompressionFormat.ASTC };
            }

            PlayerSettings.SetScriptingBackend(namedTarget, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetIl2CppCodeGeneration(namedTarget, Il2CppCodeGeneration.OptimizeSize);
            PlayerSettings.SetIl2CppCompilerConfiguration(namedTarget, Il2CppCompilerConfiguration.Release);
            PlayerSettings.SetManagedStrippingLevel(namedTarget, ManagedStrippingLevel.Low);
            PlayerSettings.stripEngineCode = true;
        }

        private static string[] CollectEnabledScenes()
        {
            var scenePaths = new List<string>();
            EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes;
            for (int sceneIndex = 0; sceneIndex < scenes.Length; sceneIndex++)
            {
                if (scenes[sceneIndex].enabled)
                {
                    scenePaths.Add(scenes[sceneIndex].path);
                }
            }

            return scenePaths.ToArray();
        }
    }
}
