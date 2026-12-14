using UnityEngine;

public static class BattlePlayerRosterPresentationRegistry
{
    public static IBattlePlayerRosterPresentation Current { get; private set; }

    public static void Register(IBattlePlayerRosterPresentation presentation)
    {
        if (presentation == null)
            return;

        Current = presentation;
    }

    public static void Unregister(IBattlePlayerRosterPresentation presentation)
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
