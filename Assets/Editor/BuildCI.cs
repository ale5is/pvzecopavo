#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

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

        private static void Build(
            BuildTarget target,
            string outputPath,
            BuildOptions buildOptions = BuildOptions.None)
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
                options = buildOptions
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

        /// <summary>
        /// Builds the complete Android project for legacy OpenGL ES 2.0
        /// without persisting Android API or color-space changes to the project.
        /// Unity 2022.3 requires Gamma color space for its GLES2 backend.
        /// Desktop graphics APIs and the normal Android Vulkan/GLES3 setup
        /// are restored exactly after the validation build.
        /// </summary>
        public static void BuildAndroidGLES2()
        {
            BuildAndroidGLES2("Builds/Android/Validation/PAVOPVZ-GLES2-validation.apk");
        }

        /// <summary>
        /// Builds a 32-bit ARMv7-only GLES2 package for the Philips QM152E target.
        /// All temporary architecture, graphics API, and color-space settings are
        /// restored even if the build fails. The general multi-architecture GLES2
        /// validation entry point remains unchanged.
        /// </summary>
        public static void BuildAndroidGLES2Armv7()
        {
            BuildAndroidGLES2Armv7("Builds/Android/Validation/PAVOPVZ-PhilipsQM152E-ARMv7-GLES2-validation.apk");
        }

        public static void BuildAndroidGLES2Armv7FrontendRefactor()
        {
            BuildAndroidGLES2Armv7("Builds/Android/Validation/PAVOPVZ-FrontendMapSelection-ARMv7-GLES2-telemetry-ui-startup-validation.apk");
        }

        private static void BuildAndroidGLES2Armv7(string outputPath)
        {
            AndroidArchitecture originalArchitectures = PlayerSettings.Android.targetArchitectures;
            AndroidPreferredInstallLocation originalInstallLocation = PlayerSettings.Android.preferredInstallLocation;
            bool originalForceSDCardPermission = PlayerSettings.Android.forceSDCardPermission;
            try
            {
                PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARMv7;
                PlayerSettings.Android.preferredInstallLocation = AndroidPreferredInstallLocation.ForceInternal;
                PlayerSettings.Android.forceSDCardPermission = true;
                BuildAndroidGLES2(outputPath);
            }
            finally
            {
                PlayerSettings.Android.targetArchitectures = originalArchitectures;
                PlayerSettings.Android.preferredInstallLocation = originalInstallLocation;
                PlayerSettings.Android.forceSDCardPermission = originalForceSDCardPermission;
            }
        }

        private static void BuildAndroidGLES2(string outputPath)
        {
            const BuildTarget target = BuildTarget.Android;
            bool originalUseDefaultGraphicsApis = PlayerSettings.GetUseDefaultGraphicsAPIs(target);
            GraphicsDeviceType[] originalGraphicsApis = PlayerSettings.GetGraphicsAPIs(target);
            ColorSpace originalColorSpace = PlayerSettings.colorSpace;
            bool originalExportAsGoogleAndroidProject = EditorUserBuildSettings.exportAsGoogleAndroidProject;
            MobileTextureSubtarget originalTextureSubtarget = EditorUserBuildSettings.androidBuildSubtarget;
            AndroidETC2Fallback originalEtc2Fallback = EditorUserBuildSettings.androidETC2Fallback;

            try
            {
                PlayerSettings.SetUseDefaultGraphicsAPIs(target, false);
                PlayerSettings.SetGraphicsAPIs(target, new[] { GraphicsDeviceType.OpenGLES2 });
                PlayerSettings.colorSpace = ColorSpace.Gamma;
                EditorUserBuildSettings.exportAsGoogleAndroidProject = false;
                EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.ETC;
                EditorUserBuildSettings.androidETC2Fallback = AndroidETC2Fallback.Quality16Bit;

                Build(target, outputPath, BuildOptions.StrictMode);
            }
            finally
            {
                PlayerSettings.SetUseDefaultGraphicsAPIs(target, false);
                PlayerSettings.SetGraphicsAPIs(target, originalGraphicsApis);
                PlayerSettings.SetUseDefaultGraphicsAPIs(target, originalUseDefaultGraphicsApis);
                PlayerSettings.colorSpace = originalColorSpace;
                EditorUserBuildSettings.exportAsGoogleAndroidProject = originalExportAsGoogleAndroidProject;
                EditorUserBuildSettings.androidBuildSubtarget = originalTextureSubtarget;
                EditorUserBuildSettings.androidETC2Fallback = originalEtc2Fallback;
            }
        }
    }
}
#endif
