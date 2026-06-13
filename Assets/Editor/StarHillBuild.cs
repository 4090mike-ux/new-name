using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;

public static class StarHillBuild
{
    public static void BuildWindows()
    {
        string projectRoot = Directory.GetCurrentDirectory();
        string buildDirectory = Path.Combine(projectRoot, "Builds", "StarHillDemo");
        string executablePath = Path.Combine(buildDirectory, "StarHillDemo.exe");

        Directory.CreateDirectory(buildDirectory);

        BuildPlayerOptions options = new BuildPlayerOptions
        {
            scenes = new[] { "Assets/Scenes/Main.unity" },
            locationPathName = executablePath,
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        };

        BuildReport report = BuildPipeline.BuildPlayer(options);
        BuildSummary summary = report.summary;

        if (summary.result != BuildResult.Succeeded)
        {
            throw new InvalidOperationException("Windows build failed: " + summary.result);
        }

        UnityEngine.Debug.Log("StarHillDemo build complete: " + executablePath);
    }
}
