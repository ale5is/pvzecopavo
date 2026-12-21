using System;
using UnityEngine;

public static class CameraVolumePresentationRegistry
{
    public static ICameraVolumePresentation Current { get; private set; }
    public static event Action Changed;

    public static bool Register(ICameraVolumePresentation presentation)
    {
        if (presentation == null)
            return false;
        if (Current is UnityEngine.Object currentObject && currentObject == null)
            Current = null;
        if (Current != null && !ReferenceEquals(Current, presentation))
            return false;
        Current = presentation;
        Changed?.Invoke();
        return true;
    }

    public static void Unregister(ICameraVolumePresentation presentation)
    {
        if (ReferenceEquals(Current, presentation))
        {
            Current = null;
            Changed?.Invoke();
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetForSubsystemRegistration()
    {
        Current = null;
        Changed = null;
    }
}
