using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class PrimalChaosBuildCI
{
    public static void BuildAndroid()
    {
        PrimalChaosBuild.PreExport();

        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            throw new Exception("El target activo de Unity no es Android. Configura Unity Build Automation para Android.");

        var enabledScenes = EditorBuildSettings.scenes;
        if (enabledScenes == null || enabledScenes.Length == 0)
            throw new Exception("No hay escenas configuradas para la compilación Android.");

        var scenePaths = new string[enabledScenes.Length];
        for (int i = 0; i < enabledScenes.Length; i++)
        {
            if (enabledScenes[i] == null || !enabledScenes[i].enabled ||
                string.IsNullOrEmpty(enabledScenes[i].path) ||
                !File.Exists(enabledScenes[i].path))
                throw new Exception("Escena inválida o deshabilitada en Build Settings, índice: " + i);

            scenePaths[i] = enabledScenes[i].path;
        }

        const string outputPath = "Build/Android/PRIMAL_CHAOS.apk";
        string outputDirectory = Path.GetDirectoryName(outputPath);
        if (!string.IsNullOrEmpty(outputDirectory))
            Directory.CreateDirectory(outputDirectory);

        EditorUserBuildSettings.buildAppBundle = false;

        var options = new BuildPlayerOptions
        {
            scenes = scenePaths,
            locationPathName = outputPath,
            target = BuildTarget.Android,
            options = BuildOptions.None
        };

        BuildReport report = BuildPipeline.BuildPlayer(options);
        if (report == null || report.summary.result != BuildResult.Succeeded)
        {
            string result = report == null ? "sin informe de compilación" : report.summary.result.ToString();
            int errors = report == null ? -1 : report.summary.totalErrors;
            throw new Exception("Android APK build failed: " + result + " (" + errors + " errors).");
        }

        if (!File.Exists(outputPath))
            throw new Exception("Unity indicó éxito, pero no se encontró el APK en: " + outputPath);

        Debug.Log("PRIMAL CHAOS APK created at: " + outputPath);
    }
}
