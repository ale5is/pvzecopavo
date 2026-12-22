using UnityEngine;

/// <summary>
/// Scene-owned profile-selection presentation endpoint discovered by startup.
/// </summary>
public static class ProfileSelectionPresentationRegistry
{
    public static IProfileSelectionPresentation Current { get; private set; }

    public static void Register(IProfileSelectionPresentation presentation)
    {
        if (presentation != null)
            Current = presentation;
    }

    public static void Unregister(IProfileSelectionPresentation presentation)
    {
        if (ReferenceEquals(Current, presentation))
            Current = null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetForSubsystemRegistration()
    {
        Current = null;
    }
}
