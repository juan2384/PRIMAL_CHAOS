using System;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class PrimalChaosBuildCI
{
    public static void BuildAndroid()
    {
        // Generate the project's scenes, avatar prefab and Quest/OpenXR settings.
        PrimalChaosBuild.PreExport();

        var options = new BuildPlayerOptions
        {
            scenes = Array.ConvertAll(EditorBuildSettings.scenes, scene => scene.path),
            locationPathName = "Build/Android/PRIMAL_CHAOS.apk",
            target = BuildTarget.Android,
            options = BuildOptions.None
        };

        BuildReport report = BuildPipeline.BuildPlayer(options);
        if (report.summary.result != BuildResult.Succeeded)
        {
            throw new Exception("Android APK build failed: " + report.summary.result +
                                " (" + report.summary.totalErrors + " errors).");
        }

        Debug.Log("PRIMAL CHAOS APK created at: " + options.locationPathName);
    }
}
