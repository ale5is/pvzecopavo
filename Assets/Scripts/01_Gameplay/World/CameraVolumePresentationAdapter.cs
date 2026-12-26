using UnityEngine;
using UnityEngine.Rendering;

[DisallowMultipleComponent]
public sealed class CameraVolumePresentationAdapter : MonoBehaviour, ICameraVolumePresentation
{
    [SerializeField] private Volume volume;

    public Volume Volume => volume;
    public bool IsReady => volume != null && volume.sharedProfile != null;

    private void OnEnable()
    {
        if (!CameraVolumePresentationRegistry.Register(this))
        {
            Debug.LogError("A second CameraVolumePresentationAdapter was enabled. Only one camera Volume provider may be active.", this);
            enabled = false;
        }
    }

    private void OnDisable()
    {
        CameraVolumePresentationRegistry.Unregister(this);
    }

    private void OnDestroy()
    {
        CameraVolumePresentationRegistry.Unregister(this);
    }
}
