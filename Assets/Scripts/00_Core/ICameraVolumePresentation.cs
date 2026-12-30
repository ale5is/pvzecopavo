using UnityEngine.Rendering;

/// <summary>
/// Camera-owned post-processing volume exposed independently from weather visuals.
/// </summary>
public interface ICameraVolumePresentation
{
    Volume Volume { get; }
    bool IsReady { get; }
}
