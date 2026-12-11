using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Traceback.EditorTools
{
    public static class BuildCommands
    {
        private const string OutputRelativePath = "Builds/Android/Traceback-dev.apk";

        [MenuItem("Traceback/Build Android APK (Development)")]
        public static void BuildAndroidDevelopment()
        {
            bool batch = Application.isBatchMode;

            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
            {
                const string message = "Traceback build: Android build support is not installed for this editor. Install the Android Build Support module in Unity Hub.";
                Debug.LogError(message);
                if (batch)
                {
                    EditorApplication.Exit(2);
                }
                else
                {
                    EditorUtility.DisplayDialog("Traceback", message, "OK");
                }

                return;
            }

            if (!ProjectSetup.IsComplete())
            {
                ProjectSetup.Run();
            }

            var scenes = new System.Collections.Generic.List<string>();
            foreach (EditorBuildSettingsScene scene in EditorBuildSettings.scenes)
            {
                if (scene.enabled)
                {
                    scenes.Add(scene.path);
                }
            }

            string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string apkPath = Path.GetFullPath(Path.Combine(projectRoot, OutputRelativePath));
            Directory.CreateDirectory(Path.GetDirectoryName(apkPath));

            // An APK is wanted, not an app bundle.
            if (EditorUserBuildSettings.buildAppBundle)
            {
                EditorUserBuildSettings.buildAppBundle = false;
            }

            var options = new BuildPlayerOptions
            {
                scenes = scenes.ToArray(),
                locationPathName = apkPath,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.Development
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result == BuildResult.Succeeded)
            {
                Debug.Log("Traceback build succeeded: " + apkPath);
                if (batch)
                {
                    EditorApplication.Exit(0);
                }

                return;
            }

            Debug.LogError("Traceback build failed: " + report.summary.result + " (" + report.summary.totalErrors + " errors)");
            if (batch)
            {
                EditorApplication.Exit(1);
            }
        }
    }
}
