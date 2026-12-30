using System.IO;
using UnityEngine;

public static class MobileDisplayMigration
{
    public static void ValidateCurrentProject()
    {
        string boot = File.ReadAllText("Assets/Scenes/Boot.unity");
        string gameplay = File.ReadAllText("Assets/Scenes/GameplayUI.unity");
        string cameraScene = File.ReadAllText("Assets/Scenes/CameraPresentation.unity");
        string playerSettings = File.ReadAllText("ProjectSettings/ProjectSettings.asset");
        string canvasPolicySource = File.ReadAllText("Assets/Scripts/00_Core/MobileCanvasScalerPolicy.cs");
        string aspectCameraSource = File.ReadAllText("Assets/Scripts/00_Core/MobileAspectCamera.cs");
        string resolutionSource = File.ReadAllText("Assets/Scripts/00_Core/MobileDisplayResolution.cs");
        string setPanelSource = File.ReadAllText("Assets/Scripts/05_UI/SetPanel.cs") +
            File.ReadAllText("Assets/Scripts/05_UI/SetPanel.DisplaySettings.cs");
        string canvasPolicyGuid = ReadGuid("Assets/Scripts/00_Core/MobileCanvasScalerPolicy.cs.meta");
        string aspectCameraGuid = ReadGuid("Assets/Scripts/00_Core/MobileAspectCamera.cs.meta");

        Require(boot.Contains("m_ScreenMatchMode: 2") && gameplay.Contains("m_ScreenMatchMode: 2") &&
            boot.Contains("guid: " + canvasPolicyGuid) && gameplay.Contains("guid: " + canvasPolicyGuid),
            "Boot and GameplayUI must serialize Shrink and include MobileCanvasScalerPolicy.");
        Require(boot.Contains("guid: " + aspectCameraGuid) && cameraScene.Contains("guid: " + aspectCameraGuid),
            "Boot and CameraPresentation must include MobileAspectCamera.");
        Require(canvasPolicySource.Contains("CanvasScaler.ScreenMatchMode.Shrink") &&
            canvasPolicySource.Contains("CanvasScaler.ScreenMatchMode.Expand"),
            "Canvas policy must use Shrink on mobile and preserve Expand on desktop.");
        Require(aspectCameraSource.Contains("16f / 9f") &&
            aspectCameraSource.Contains("CalculateOrthographicSize") &&
            aspectCameraSource.Contains("targetCamera.rect = new Rect(0f, 0f, 1f, 1f)"),
            "Mobile camera must fill the viewport and preserve horizontal gameplay coverage by expanding vertical framing on narrower screens.");
        Require(resolutionSource.Contains("UniversalRenderPipelineAsset") && resolutionSource.Contains("renderScale"),
            "Mobile resolution selection must apply URP render scale rather than unsupported window modes.");
        Require(setPanelSource.Contains("MobileDisplayResolution.TryApply") &&
            setPanelSource.Contains("FullScreen.gameObject.SetActive(false)") &&
            !setPanelSource.Contains("GrapNoAndroid.SetActive(false)"),
            "SetPanel must expose mobile render scale and hide the desktop fullscreen toggle, not the resolution selector.");
        Require(playerSettings.Contains("androidRenderOutsideSafeArea: 0") &&
            playerSettings.Contains("ForceInternetPermission: 1") &&
            playerSettings.Contains("AndroidTVCompatibility: 1"),
            "Android must respect safe area, request Internet permission and declare Android TV compatibility.");

        Debug.Log("[MobileDisplayMigration] PASS: mobile aspect, CanvasScaler, render scale, safe area, TV and Internet settings.");
    }

    private static string ReadGuid(string metaPath)
    {
        string[] lines = File.ReadAllLines(metaPath);
        for (int i = 0; i < lines.Length; i++)
        {
            if (lines[i].StartsWith("guid: "))
                return lines[i].Substring("guid: ".Length).Trim();
        }

        throw new System.InvalidOperationException("No GUID found in " + metaPath);
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new System.InvalidOperationException(message);
    }

}
