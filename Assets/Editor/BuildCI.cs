#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace PavoPvZ.Editor
{
    /// <summary>
    /// Reproducible CI entry points for non-release validation builds.
    /// Uses the exact enabled scenes from EditorBuildSettings and does not
    /// alter project settings or publish releases.
    /// </summary>
    public static class BuildCI
    {
        private static string[] GetEnabledScenes()
        {
            var scenes = EditorBuildSettings.scenes
                .Where(scene => scene.enabled)
                .Select(scene => scene.path)
                .ToArray();

            if (scenes.Length == 0)
                throw new InvalidOperationException("No enabled scenes are configured in EditorBuildSettings.");

            foreach (var scene in scenes)
            {
                if (!File.Exists(scene))
                    throw new FileNotFoundException("An enabled build scene is missing.", scene);
            }

            return scenes;
        }

        private static void Build(BuildTarget target, string outputPath)
        {
            var directory = Path.GetDirectoryName(outputPath);
            if (string.IsNullOrEmpty(directory))
                throw new InvalidOperationException("Build output directory is invalid: " + outputPath);

            Directory.CreateDirectory(directory);

            var options = new BuildPlayerOptions
            {
                scenes = GetEnabledScenes(),
                locationPathName = outputPath,
                target = target,
                options = BuildOptions.None
            };

            Debug.Log("[PvZ CI] Starting " + target + " validation build: " + outputPath);
            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;

            Debug.Log("[PvZ CI] Build result: " + summary.result +
                      "; errors=" + summary.totalErrors +
                      "; warnings=" + summary.totalWarnings +
                      "; size=" + summary.totalSize + " bytes");

            if (summary.result != BuildResult.Succeeded || summary.totalErrors > 0)
                throw new BuildFailedException("PvZ " + target + " validation build failed. See Unity build log.");
        }

        public static void BuildWindows()
        {
            Build(BuildTarget.StandaloneWindows64, "Builds/Windows/PAVOPVZ.exe");
        }

        public static void BuildAndroid()
        {
            Build(BuildTarget.Android, "Builds/Android/PAVOPVZ.apk");
        }
    }
}
#endif
