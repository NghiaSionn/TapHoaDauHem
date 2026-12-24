using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace TapHoa.EditorTools
{
    /// <summary>
    /// Builds the development APK, which carries the self-check screen, to Builds/TapHoa.apk, and the release APK,
    /// which has no test screens, to Builds/TapHoa-release.apk. A build only touches its own file. After a failed
    /// build that file is gone, so an old one is never installed by mistake. Main thread only.
    /// </summary>
    public static class AndroidBuild
    {
        private const string OutputFolder = "Builds";
        private const string DevelopmentPath = OutputFolder + "/TapHoa.apk";
        private const string ReleasePath = OutputFolder + "/TapHoa-release.apk";
        private const string ShopScene = "Assets/TapHoa/Scenes/Shop.unity";
        private const string SceneArgument = "-buildScene";
        private const string BuildAfterSwitchKey = "TapHoa.AndroidBuild.BuildAfterSwitch";

        /// <summary>
        /// Builds the development APK. Android must be the active platform. The scene is the shop, or the one given with
        /// -buildScene on the command line. Any failure throws, which makes Unity exit with code 1 in batch mode.
        /// </summary>
        /// <example><code>
        /// Unity -batchmode -quit -projectPath . -buildTarget Android
        ///     -executeMethod TapHoa.EditorTools.AndroidBuild.BuildApk -logFile -
        /// </code></example>
        public static void BuildApk() => Build(DevelopmentPath);

        /// <summary>
        /// Builds the release APK, in the same way as <see cref="BuildApk"/>. It is signed with the debug key, so it
        /// is only for trying out on a phone and not for a store.
        /// </summary>
        /// <example><code>
        /// Unity -batchmode -quit -projectPath . -buildTarget Android
        ///     -executeMethod TapHoa.EditorTools.AndroidBuild.BuildReleaseApk -logFile -
        /// </code></example>
        public static void BuildReleaseApk() => Build(ReleasePath);

        private static void Build(string path)
        {
            DeleteApk(path);

            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            {
                throw new BuildFailedException("Android is not the active platform. Add -buildTarget Android.");
            }

            string[] scenes = { ReadScene() };
            Debug.Log("APK scenes: " + string.Join(", ", scenes));

            // Both change what BuildPlayer writes, whatever the options say: a bundle or a Gradle project.
            EditorUserBuildSettings.buildAppBundle = false;
            EditorUserBuildSettings.exportAsGoogleAndroidProject = false;

            BuildOrDeleteApk(scenes, path);
            Debug.Log("APK built: " + path);
        }

        private static void BuildOrDeleteApk(string[] scenes, string path)
        {
            bool isBuilt = false;
            try
            {
                BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = scenes,
                    locationPathName = path,
                    target = BuildTarget.Android,
                    options = path == DevelopmentPath ? BuildOptions.Development : BuildOptions.None,
                });

                // Null when BuildPlayer has caught and logged an error of its own.
                isBuilt = report != null && report.summary.result == BuildResult.Succeeded;
            }
            finally
            {
                // A step that fails late can leave a finished APK behind.
                if (!isBuilt)
                {
                    DeleteApk(path);
                }
            }

            if (!isBuilt)
            {
                throw new BuildFailedException("APK build failed. The errors are above in the log.");
            }
        }

        // Unity logs an exception from a menu item as an error and stays open.
        //
        // BuildPlayer does not switch platforms. With another one active it would compile the scripts with that
        // platform's symbols, so the switch comes first. The switch reloads the scripts, which ends this call.
        [MenuItem("TapHoa/Build APK")]
        private static void BuildFromMenu() => BuildFromMenu(DevelopmentPath);

        [MenuItem("TapHoa/Build APK (release)")]
        private static void BuildReleaseFromMenu() => BuildFromMenu(ReleasePath);

        private static void BuildFromMenu(string path)
        {
            // Left over when the scripts did not compile for Android, which stops the reload after a switch.
            SessionState.EraseString(BuildAfterSwitchKey);

            if (EditorUserBuildSettings.activeBuildTarget == BuildTarget.Android)
            {
                Build(path);
                return;
            }

            DeleteApk(path);
            Debug.Log("Switching to Android. The APK build starts after that.");
            SessionState.SetString(BuildAfterSwitchKey, path);
            if (!EditorUserBuildSettings.SwitchActiveBuildTargetAsync(BuildTargetGroup.Android, BuildTarget.Android))
            {
                SessionState.EraseString(BuildAfterSwitchKey);
                throw new BuildFailedException("Could not switch to Android. Is Android Build Support installed?");
            }
        }

        [InitializeOnLoadMethod]
        private static void BuildAfterSwitch()
        {
            if (SessionState.GetString(BuildAfterSwitchKey, "") != "")
            {
                // A build cannot start while the scripts are still loading. Not delayCall: Unity 6000.6
                // does not always call it after a reload.
                EditorApplication.update += BuildIfSwitched;
            }
        }

        // Runs after the first reload that follows the menu click, and uses the request up whatever the platform is.
        // If the scripts do not compile for Android, that reload only comes once they are fixed.
        private static void BuildIfSwitched()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                return;
            }

            EditorApplication.update -= BuildIfSwitched;
            string path = SessionState.GetString(BuildAfterSwitchKey, DevelopmentPath);
            SessionState.EraseString(BuildAfterSwitchKey);
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            {
                Debug.LogWarning("APK build cancelled: Android is not the active platform. Use the menu again.");
                return;
            }

            Debug.Log("Switched to Android. Building the APK.");
            Build(path);
        }

        private static void DeleteApk(string path)
        {
            // File.Delete accepts a missing file but not a missing folder.
            Directory.CreateDirectory(OutputFolder);
            File.Delete(path);
        }

        private static string ReadScene()
        {
            string[] arguments = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(arguments, SceneArgument);
            return index < 0 ? ShopScene : arguments[index + 1];
        }
    }
}
