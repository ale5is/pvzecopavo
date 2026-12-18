using UnityEngine;

/// <summary>
/// Scene-lifetime endpoint for the existing Canvas-owned LVStartEF presenter.
/// </summary>
public static class LVStartEffectPresentationRegistry
{
    private static ILVStartEffectPresentation current;

    public static ILVStartEffectPresentation Current
    {
        get
        {
            if (current is UnityEngine.Object currentObject && currentObject == null)
                current = null;
            return current;
        }
    }

    public static bool Register(ILVStartEffectPresentation presentation)
    {
        if (presentation == null)
            return false;
        if (current is UnityEngine.Object currentObject && currentObject == null)
            current = null;
        if (current != null && !ReferenceEquals(current, presentation))
            return false;
        current = presentation;
        return true;
    }

    public static void Unregister(ILVStartEffectPresentation presentation)
    {
        if (ReferenceEquals(current, presentation))
            current = null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetForSubsystemRegistration()
    {
        current = null;
    }
}
