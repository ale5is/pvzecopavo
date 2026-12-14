using UnityEngine;

public static class GlobalEffectStateRegistry
{
    public static IGlobalEffectState Current { get; private set; }

    public static bool IsActive(GobalEffect effect)
    {
        IGlobalEffectState state = Current;
        return state != null && state.IsHaveThisEff(effect);
    }

    public static void Register(IGlobalEffectState state)
    {
        if (state != null)
            Current = state;
    }

    public static void Unregister(IGlobalEffectState state)
    {
        if (ReferenceEquals(Current, state))
            Current = null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetForSubsystemRegistration()
    {
        Current = null;
    }
}
