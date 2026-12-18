using UnityEngine;

public static class MultiplayerScenePresentationRegistry
{
    public static IMultiplayerScenePresentation Current { get; private set; }

    public static void Register(IMultiplayerScenePresentation presentation)
    {
        if (presentation != null)
            Current = presentation;
    }

    public static void Unregister(IMultiplayerScenePresentation presentation)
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
