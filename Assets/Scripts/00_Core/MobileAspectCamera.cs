using UnityEngine;

/// <summary>
/// Keeps the game camera at its authored 16:9 framing on Android devices.
/// Wider screens get pillar bars and narrower screens get letter bars instead
/// of revealing additional world content outside the reference composition.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Camera))]
public sealed class MobileAspectCamera : MonoBehaviour
{
    public const float TargetAspect = 16f / 9f;

    private Camera targetCamera;
    private int lastWidth = -1;
    private int lastHeight = -1;

    private void Awake()
    {
        targetCamera = GetComponent<Camera>();
        ApplyViewport();
    }

    private void OnEnable()
    {
        if (targetCamera == null)
            targetCamera = GetComponent<Camera>();
        ApplyViewport();
    }

    private void LateUpdate()
    {
        if (targetCamera == null)
            return;

        if (lastWidth != Screen.width || lastHeight != Screen.height)
            ApplyViewport();
    }

    public void ApplyViewport()
    {
        if (targetCamera == null)
            targetCamera = GetComponent<Camera>();
        if (targetCamera == null)
            return;

        lastWidth = Screen.width;
        lastHeight = Screen.height;

        if (!Application.isMobilePlatform || lastWidth <= 0 || lastHeight <= 0)
        {
            targetCamera.rect = new Rect(0f, 0f, 1f, 1f);
            return;
        }

        float screenAspect = lastWidth / (float)lastHeight;
        Rect viewport = CalculateViewportRect(screenAspect, TargetAspect);
        targetCamera.rect = viewport;

        if (viewport.width < 0.9999f || viewport.height < 0.9999f)
        {
            targetCamera.clearFlags = CameraClearFlags.SolidColor;
            targetCamera.backgroundColor = Color.black;
        }
    }

    public static Rect CalculateViewportRect(float screenAspect, float targetAspect)
    {
        if (float.IsNaN(screenAspect) || float.IsInfinity(screenAspect) || screenAspect <= 0f ||
            float.IsNaN(targetAspect) || float.IsInfinity(targetAspect) || targetAspect <= 0f)
        {
            return new Rect(0f, 0f, 1f, 1f);
        }

        if (Mathf.Abs(screenAspect - targetAspect) <= 0.0001f)
            return new Rect(0f, 0f, 1f, 1f);

        if (screenAspect > targetAspect)
        {
            float width = targetAspect / screenAspect;
            return new Rect((1f - width) * 0.5f, 0f, width, 1f);
        }

        float height = screenAspect / targetAspect;
        return new Rect(0f, (1f - height) * 0.5f, 1f, height);
    }
}
