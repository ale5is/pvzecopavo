#if UNITY_EDITOR
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

public static class RelaySmokeBuildVariant
{
    public static void BuildClient()
    {
        string originalCompany = PlayerSettings.companyName;
        string originalProduct = PlayerSettings.productName;
        try
        {
            PlayerSettings.companyName = "PavoRelaySmoke";
            PlayerSettings.productName = "PAVOPVZ-RelayClient";
            string[] scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray();
            if (scenes.Length == 0 || scenes.Any(scene => !File.Exists(scene)))
                throw new BuildFailedException("Enabled build scenes are missing.");
            string output = "Builds/RelaySmokeClient/PAVOPVZ-RelayClient.exe";
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = output,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            });
            if (report.summary.result != BuildResult.Succeeded || report.summary.totalErrors != 0)
                throw new BuildFailedException("Relay smoke client identity build failed: " + report.summary.result);
            UnityEngine.Debug.Log("[PAVO_RELAY_SMOKE_BUILD] result=" + report.summary.result +
                " errors=" + report.summary.totalErrors + " warnings=" + report.summary.totalWarnings +
                " size=" + report.summary.totalSize + " company=" + PlayerSettings.companyName +
                " product=" + PlayerSettings.productName);
        }
        finally
        {
            PlayerSettings.companyName = originalCompany;
            PlayerSettings.productName = originalProduct;
        }
    }
}
#endif
