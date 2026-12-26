using System;
using UnityEngine;

public static class GlobalEffectStateRegistry
{
    public static IGlobalEffectState Current { get; private set; }

    public static event Action StateChanged;

    public static bool IsActive(GobalEffect effect)
    {
        IGlobalEffectState state = Current;
        return state != null && state.IsHaveThisEff(effect);
    }

    public static bool Register(IGlobalEffectState state)
    {
        if (state == null)
            return false;

        if (Current is UnityEngine.Object currentObject && currentObject == null)
            Current = null;

        if (Current != null && !ReferenceEquals(Current, state))
            return false;

        if (!ReferenceEquals(Current, state))
        {
            Current = state;
            StateChanged?.Invoke();
        }
        return true;
    }

    public static void Unregister(IGlobalEffectState state)
    {
        if (ReferenceEquals(Current, state))
        {
            Current = null;
            StateChanged?.Invoke();
        }
    }

    public static void RefreshFromWeather(IWeatherStateProvider weatherState)
    {
        IGlobalEffectStateUpdater updater = Current as IGlobalEffectStateUpdater;
        updater?.RefreshFromWeather(weatherState);
    }

    public static void NotifyStateChanged(IGlobalEffectState state)
    {
        if (ReferenceEquals(Current, state))
            StateChanged?.Invoke();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetForSubsystemRegistration()
    {
        Current = null;
        StateChanged = null;
    }
}
