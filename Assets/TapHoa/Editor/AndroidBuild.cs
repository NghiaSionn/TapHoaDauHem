using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace TapHoa.EditorTools
{
    /// <summary>
    /// Builds the development APK, which carries the self-check screen, to Builds/TapHoa.apk. After a failed build
    /// there is no APK there, so an old one is never installed by mistake. Main thread only.
    /// </summary>
    public static class AndroidBuild
    {
        private const string OutputFolder = "Builds";
        private const string OutputPath = OutputFolder + "/TapHoa.apk";
        private const string ShopScene = "Assets/TapHoa/Scenes/Shop.unity";
        private const string SceneArgument = "-buildScene";
        private const string BuildAfterSwitchKey = "TapHoa.AndroidBuild.BuildAfterSwitch";

        /// <summary>
        /// Builds the APK. Android must be the active platform. The scene is the shop, or the one given with
        /// -buildScene on the command line. Any failure throws, which makes Unity exit with code 1 in batch mode.
        /// </summary>
        /// <example><code>
        /// Unity -batchmode -quit -projectPath . -buildTarget Android
        ///     -executeMethod TapHoa.EditorTools.AndroidBuild.BuildApk -logFile -
        /// </code></example>
        public static void BuildApk()
        {
            DeleteApk();

            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            {
                throw new BuildFailedException("Android is not the active platform. Add -buildTarget Android.");
            }

            string[] scenes = { ReadScene() };
            Debug.Log("APK scenes: " + string.Join(", ", scenes));

            // Both change what BuildPlayer writes, whatever the options say: a bundle or a Gradle project.
            EditorUserBuildSettings.buildAppBundle = false;
            EditorUserBuildSettings.exportAsGoogleAndroidProject = false;

            BuildOrDeleteApk(scenes);
            Debug.Log("APK built: " + OutputPath);
        }

        private static void BuildOrDeleteApk(string[] scenes)
        {
            bool isBuilt = false;
            try
            {
                BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = scenes,
                    locationPathName = OutputPath,
                    target = BuildTarget.Android,
                    options = BuildOptions.Development,
                });

                // Null when BuildPlayer has caught and logged an error of its own.
                isBuilt = report != null && report.summary.result == BuildResult.Succeeded;
            }
            finally
            {
                // A step that fails late can leave a finished APK behind.
                if (!isBuilt)
                {
                    DeleteApk();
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
        private static void BuildFromMenu()
        {
            // Left over when the scripts did not compile for Android, which stops the reload after a switch.
            SessionState.EraseBool(BuildAfterSwitchKey);

            if (EditorUserBuildSettings.activeBuildTarget == BuildTarget.Android)
            {
                BuildApk();
                return;
            }

            DeleteApk();
            Debug.Log("Switching to Android. The APK build starts after that.");
            SessionState.SetBool(BuildAfterSwitchKey, true);
            if (!EditorUserBuildSettings.SwitchActiveBuildTargetAsync(BuildTargetGroup.Android, BuildTarget.Android))
            {
                SessionState.EraseBool(BuildAfterSwitchKey);
                throw new BuildFailedException("Could not switch to Android. Is Android Build Support installed?");
            }
        }

        [InitializeOnLoadMethod]
        private static void BuildAfterSwitch()
        {
            if (SessionState.GetBool(BuildAfterSwitchKey, false))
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
            SessionState.EraseBool(BuildAfterSwitchKey);
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            {
                Debug.LogWarning("APK build cancelled: Android is not the active platform. Use the menu again.");
                return;
            }

            Debug.Log("Switched to Android. Building the APK.");
            BuildApk();
        }

        private static void DeleteApk()
        {
            // File.Delete accepts a missing file but not a missing folder.
            Directory.CreateDirectory(OutputFolder);
            File.Delete(OutputPath);
        }

        private static string ReadScene()
        {
            string[] arguments = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(arguments, SceneArgument);
            return index < 0 ? ShopScene : arguments[index + 1];
        }
    }
}
