using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace MagnetMayhem.EditorTools
{
    // Batch mode: Unity -batchmode -quit -buildTarget WebGL
    //   -executeMethod MagnetMayhem.EditorTools.PlayableBuilder.BuildFromCommandLine
    public static class PlayableBuilder
    {
        public const string WebGLOutput = "Builds/WebGL";
        public const string PlayableOutput = "Builds/Playable";

        [MenuItem("Magnet Mayhem/1. Build WebGL + Single-file Playables", priority = 2)]
        public static void BuildFromMenu()
        {
            if (Build(out var message)) EditorUtility.RevealInFinder(PlayableOutput);
            EditorUtility.DisplayDialog("Magnet Mayhem", message, "OK");
        }

        [MenuItem("Magnet Mayhem/2. Re-export Single-file Playables from last build", priority = 3)]
        public static void ExportFromMenu()
        {
            var report = SingleFileExporter.ExportAll(WebGLOutput, PlayableOutput);
            Debug.Log(report);
            EditorUtility.DisplayDialog("Magnet Mayhem", report, "OK");
        }

        public static void BuildFromCommandLine()
        {
            var ok = Build(out var message);
            Debug.Log(message);
            EditorApplication.Exit(ok ? 0 : 1);
        }

        public static bool Build(out string message)
        {
            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();

            if (Directory.Exists(WebGLOutput)) Directory.Delete(WebGLOutput, true);
            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = WebGLOutput,
                target = BuildTarget.WebGL,
                targetGroup = BuildTargetGroup.WebGL,
                options = BuildOptions.None
            };

            var report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
            {
                message = "WebGL build failed: " + report.summary.result + " (" + report.summary.totalErrors +
                          " errors). See the console.";
                return false;
            }

            try
            {
                message = "WebGL build OK (" + Kb(report.summary.totalSize) + ").\n" +
                          SingleFileExporter.ExportAll(WebGLOutput, PlayableOutput);
                return true;
            }
            catch (Exception e)
            {
                message = "Build succeeded but export failed: " + e;
                return false;
            }
        }

        internal static string Kb(ulong bytes) => (bytes / 1024f).ToString("0") + " KB";
    }
}
