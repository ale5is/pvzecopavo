using UnityEngine;

/// <summary>
/// Fills the complete mobile display while preserving the reference horizontal
/// gameplay coverage. Wider screens reveal additional world width; narrower
/// screens expand the orthographic height instead of cropping the playfield or
/// adding black bars. The original camera size is restored on desktop.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Camera))]
public sealed class MobileAspectCamera : MonoBehaviour
{
    public const float TargetAspect = 16f / 9f;

    private Camera targetCamera;
    private int lastWidth = -1;
    private int lastHeight = -1;
    private float referenceOrthographicSize;
    private bool hasReferenceOrthographicSize;

    private void Awake()
    {
        targetCamera = GetComponent<Camera>();
        CaptureReferenceCameraSize();
        ApplyViewport();
    }

    private void OnEnable()
    {
        if (targetCamera == null)
            targetCamera = GetComponent<Camera>();
        CaptureReferenceCameraSize();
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
            if (hasReferenceOrthographicSize && targetCamera.orthographic)
                targetCamera.orthographicSize = referenceOrthographicSize;
            return;
        }

        float screenAspect = lastWidth / (float)lastHeight;
        targetCamera.rect = new Rect(0f, 0f, 1f, 1f);
        if (hasReferenceOrthographicSize && targetCamera.orthographic)
            targetCamera.orthographicSize = CalculateOrthographicSize(
                referenceOrthographicSize, screenAspect, TargetAspect);
    }

    private void CaptureReferenceCameraSize()
    {
        if (targetCamera == null || !targetCamera.orthographic || hasReferenceOrthographicSize)
            return;

        referenceOrthographicSize = targetCamera.orthographicSize;
        hasReferenceOrthographicSize = true;
    }

    public static float CalculateOrthographicSize(float referenceSize, float screenAspect, float targetAspect)
    {
        if (float.IsNaN(referenceSize) || float.IsInfinity(referenceSize) || referenceSize <= 0f ||
            float.IsNaN(screenAspect) || float.IsInfinity(screenAspect) || screenAspect <= 0f ||
            float.IsNaN(targetAspect) || float.IsInfinity(targetAspect) || targetAspect <= 0f)
        {
            return referenceSize;
        }

        return screenAspect < targetAspect
            ? referenceSize * targetAspect / screenAspect
            : referenceSize;
    }
}
