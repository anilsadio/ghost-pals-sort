#if UNITY_IOS
using System.IO;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEditor.iOS.Xcode;

namespace GhostPalsSort.Editor.Build
{
    /// <summary>Lets ProMotion iPhones run above 60 FPS: iOS holds an app to 60 Hz unless its Info.plist sets this key.</summary>
    public static class IosRefreshRatePostprocessor
    {
        private const string k_DisableMinimumFrameDurationKey = "CADisableMinimumFrameDurationOnPhone";

        [PostProcessBuild]
        public static void OnPostprocessBuild(BuildTarget target, string buildPath)
        {
            if (target != BuildTarget.iOS)
            {
                return;
            }

            string plistPath = Path.Combine(buildPath, "Info.plist");
            var plist = new PlistDocument();
            plist.ReadFromFile(plistPath);
            plist.root.SetBoolean(k_DisableMinimumFrameDurationKey, true);
            plist.WriteToFile(plistPath);
        }
    }
}
#endif
