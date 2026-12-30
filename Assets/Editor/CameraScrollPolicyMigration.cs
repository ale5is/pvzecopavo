using System;
using UnityEngine;

public static class CameraScrollPolicyMigration
{
    public static void ValidateCurrentProject()
    {
        if (typeof(CameraScrollPolicy).IsAbstract == false || !typeof(CameraScrollPolicy).IsSealed ||
            typeof(MonoBehaviour).IsAssignableFrom(typeof(CameraScrollPolicy)))
            throw new InvalidOperationException("CameraScrollPolicy must remain a pure static service.");

        bool dragging = false;
        float lastY = 0f;
        Require(CameraScrollPolicy.ResolveScrollDelta(0.5f, false, 1, true, false, false, 100f, ref dragging, ref lastY) == 0.5f && !dragging && lastY == 0f, "Desktop wheel input must ignore touch flags.");
        Require(CameraScrollPolicy.ResolveScrollDelta(0.25f, true, 2, true, false, false, 100f, ref dragging, ref lastY) == 0.25f && !dragging, "Multi-touch input must preserve wheel fallback and not start dragging.");
        Require(CameraScrollPolicy.ResolveScrollDelta(0f, true, 1, true, false, false, 120f, ref dragging, ref lastY) == 0f && dragging && lastY == 120f, "Touch begin must capture Y and start dragging.");
        Require(Math.Abs(CameraScrollPolicy.ResolveScrollDelta(0.7f, true, 1, false, true, false, 170f, ref dragging, ref lastY) + 0.1f) < 0.000001f && lastY == 170f, "Touch move must override wheel delta using the original 0.002 scale.");
        Require(CameraScrollPolicy.ResolveScrollDelta(0.4f, true, 1, false, true, false, 180f, ref dragging, ref lastY) < 0f && lastY == 180f, "Consecutive touch moves must use the previous touch position.");
        Require(CameraScrollPolicy.ResolveScrollDelta(0.6f, true, 1, false, false, true, 180f, ref dragging, ref lastY) == 0.6f && !dragging, "Touch end/cancel must stop dragging without discarding wheel delta.");
        Require(CameraScrollPolicy.ResolveScrollDelta(0f, true, 1, false, true, false, 200f, ref dragging, ref lastY) == 0f && !dragging && lastY == 180f, "Move without an active drag must not create scroll movement.");

        Require(CameraScrollPolicy.ApplyScroll(-55f, 1f, 10f, -65f, -42f) == -45f, "Camera scroll must preserve target delta scaling.");
        Require(CameraScrollPolicy.ApplyScroll(-50f, -10f, 10f, -65f, -42f) == -65f, "Camera scroll must clamp at the minimum.");
        Require(CameraScrollPolicy.ApplyScroll(-50f, 10f, 10f, -65f, -42f) == -42f, "Camera scroll must clamp at the maximum.");
        Require(CameraScrollPolicy.ApplyScroll(-50f, 0f, 10f, -65f, -42f) == -50f, "Zero scroll must preserve the target.");

        string cameraPath = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "Scripts/00_Core/CameraControl.cs"));
        string camera = System.IO.File.ReadAllText(cameraPath);
        if (!camera.Contains("CameraScrollPolicy.ResolveScrollDelta(") ||
            !camera.Contains("CameraScrollPolicy.ApplyScroll(targetY, num, scrollSpeed, minY, maxY)") ||
            !camera.Contains("InputCompat.GetTouch(0)") ||
            !camera.Contains("InputCompat.GetAxis(\"Mouse ScrollWheel\")"))
            throw new InvalidOperationException("CameraControl must retain input acquisition and delegate only the pure scroll policy.");

        Debug.Log("[CameraScrollPolicyMigration] PASS: desktop wheel, mobile drag lifecycle, 0.002 touch scale and target clamps preserved.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
