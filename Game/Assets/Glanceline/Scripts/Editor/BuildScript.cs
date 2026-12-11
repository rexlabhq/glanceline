using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Glanceline.EditorTools
{
    /// <summary>
    /// Batch build entry points. Example:
    /// Unity -batchmode -projectPath Game -executeMethod Glanceline.EditorTools.BuildScript.BuildWindows -quit
    /// Output goes to ../Builds/Windows (outside the Unity project, ignored by git).
    /// </summary>
    public static class BuildScript
    {
        [MenuItem("Glanceline/Build Windows")]
        public static void BuildWindows()
        {
            string outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "Builds", "Windows"));
            Directory.CreateDirectory(outDir);
            var options = new BuildPlayerOptions
            {
                scenes = new[] { ProjectSetup.ScenePath },
                locationPathName = Path.Combine(outDir, "Glanceline.exe"),
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };
            var report = BuildPipeline.BuildPlayer(options);
            var summary = report.summary;
            Debug.Log($"Build {summary.result}: {summary.totalSize / 1048576.0:0.0} MB, {summary.totalErrors} errors, {summary.totalTime}");
            if (summary.result != BuildResult.Succeeded && Application.isBatchMode)
            {
                EditorApplication.Exit(1);
            }
        }
    }
}
