using UnityEngine;

/// <summary>
/// Optional presentation work performed when the camera focuses another map.
/// </summary>
public interface IMapFocusPresentation
{
    void UpdateFocusedMap(MapBase map);
}

/// <summary>
/// World-state consequences of changing the focused map.
/// </summary>
public interface IMapFocusWorldState
{
    void OnFocusedMapChanged();
}

/// <summary>
/// Lifecycle-aware boundary between camera navigation, map presentation and
/// world-state updates. The camera does not depend on Canvas or SkyManager.
/// </summary>
public static class MapFocusRegistry
{
    private static IMapFocusPresentation presentation;
    private static IMapFocusWorldState worldState;

    public static MapBase FocusedMap { get; private set; }

    public static void SetFocusedMap(MapBase map)
    {
        FocusedMap = map;
    }

    public static void RegisterPresentation(IMapFocusPresentation candidate)
    {
        if (candidate != null)
            presentation = candidate;
    }

    public static void UnregisterPresentation(IMapFocusPresentation candidate)
    {
        if (ReferenceEquals(presentation, candidate))
            presentation = null;
    }

    public static void RegisterWorldState(IMapFocusWorldState candidate)
    {
        if (candidate != null)
            worldState = candidate;
    }

    public static void UnregisterWorldState(IMapFocusWorldState candidate)
    {
        if (ReferenceEquals(worldState, candidate))
            worldState = null;
    }

    public static void NotifyMapFocused(MapBase map)
    {
        FocusedMap = map;
        presentation?.UpdateFocusedMap(map);
        worldState?.OnFocusedMapChanged();
    }

    public static void NotifyTemperatureChanged(MapBase map)
    {
        if (map != null && ReferenceEquals(FocusedMap, map))
            presentation?.UpdateFocusedMap(map);
    }

    public static void RefreshFocusedMapPresentation()
    {
        if (FocusedMap != null)
            presentation?.UpdateFocusedMap(FocusedMap);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetForSubsystemRegistration()
    {
        presentation = null;
        worldState = null;
        FocusedMap = null;
    }
}
