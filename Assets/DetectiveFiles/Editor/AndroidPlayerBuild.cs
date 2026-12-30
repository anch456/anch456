using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace DetectiveFiles.Editor
{
    public static class AndroidPlayerBuild
    {
        public static void PerformBuild()
        {
            var output = "Builds/DetectiveFiles-HiddenTruth.apk";
            var args = Environment.GetCommandLineArgs();
            for (var i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == "-buildOutput" || args[i] == "-androidOutput")
                    output = args[i + 1];
            }

            Directory.CreateDirectory(Path.GetDirectoryName(output) ?? "Builds");
            MobileAssetOptimizer.Optimize();
            EditorUserBuildSettings.buildAppBundle = false;
            EditorUserBuildSettings.androidBuildSystem = AndroidBuildSystem.Gradle;
            PlayerSettings.Android.useCustomKeystore = false;
            PlayerSettings.Android.bundleVersionCode = Math.Max(1, PlayerSettings.Android.bundleVersionCode) + 1;

            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { "Assets/DetectiveFiles/Scenes/Boot.unity" },
                locationPathName = output,
                target = BuildTarget.Android,
                options = BuildOptions.None
            });

            var ok = report.summary.result == BuildResult.Succeeded;
            Debug.Log(ok ? "Android build succeeded: " + output : "Android build failed: " + report.summary.result);
            EditorApplication.Exit(ok ? 0 : 1);
        }
    }
}
