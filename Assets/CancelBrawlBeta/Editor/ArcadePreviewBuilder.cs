using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace CancelBrawl.Beta.Editor
{
    /// <summary>Build the UI preview separately from the versioned production releases.</summary>
    public static class ArcadePreviewBuilder
    {
        public const string Output = "Builds/Funados/Arcade-2026-12-01/Windows/FUNADOS.exe";
        [MenuItem("FUNADOS/Generar vista previa Arcade")]
        public static void BuildWindows()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Output));
            Directory.CreateDirectory("Evidence/Arcade-2026-12-01");
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { FunadosProjectBuilder.MainScene, FunadosProjectBuilder.LabScene, FunadosProjectBuilder.BetaScene },
                locationPathName = Output,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            });
            File.WriteAllText("Evidence/Arcade-2026-12-01/build.txt",
                $"result={report.summary.result}\nerrors={report.summary.totalErrors}\nwarnings={report.summary.totalWarnings}\nbytes={report.summary.totalSize}\nseconds={report.summary.totalTime.TotalSeconds}\n");
            if (report.summary.result != BuildResult.Succeeded) throw new InvalidOperationException("Arcade build: " + report.summary.result);
            Debug.Log("FUNADOS_ARCADE_BUILD_SUCCEEDED");
        }
    }
}
