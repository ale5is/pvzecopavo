using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Android owns the physical panel mode. The mobile resolution control therefore
/// changes URP's internal render scale (the game's effective render resolution)
/// while keeping the native display mode and 16:9 game framing unchanged. The
/// saved width/height fields store these reference render-resolution choices.
/// </summary>
public static class MobileDisplayResolution
{
    public const int ReferenceWidth = 1920;
    public const int ReferenceHeight = 1080;

    private static readonly Vector2Int[] options =
    {
        new Vector2Int(960, 540),
        new Vector2Int(1200, 675),
        new Vector2Int(1440, 810),
        new Vector2Int(1680, 945),
        new Vector2Int(1920, 1080)
    };

    public static void AppendOptions(List<Vector2Int> destination)
    {
        if (destination == null)
            return;

        for (int i = 0; i < options.Length; i++)
        {
            if (!destination.Contains(options[i]))
                destination.Add(options[i]);
        }
    }

    public static float GetRenderScale(int width, int height)
    {
        if (width <= 0 || height <= 0)
            return 1f;

        float widthScale = width / (float)ReferenceWidth;
        float heightScale = height / (float)ReferenceHeight;
        return Mathf.Clamp(Mathf.Min(widthScale, heightScale), 0.5f, 1f);
    }

    public static string FormatLabel(float scale)
    {
        float percent = Mathf.Round(Mathf.Clamp(scale, 0.5f, 1f) * 1000f) / 10f;
        return percent.ToString("0.#", CultureInfo.InvariantCulture) + "%";
    }

    public static bool TryApply(int width, int height, out string error)
    {
        UniversalRenderPipelineAsset pipeline =
            GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;

        if (pipeline == null)
        {
            error = "No hay un Universal Render Pipeline activo; no se pudo aplicar la escala de renderizado móvil.";
            return false;
        }

        pipeline.renderScale = GetRenderScale(width, height);
        error = null;
        return true;
    }
}
