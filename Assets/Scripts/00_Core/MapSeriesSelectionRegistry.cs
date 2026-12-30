using UnityEngine;

/// <summary>
/// Scene-lifetime registration for the map-series selection presenter.
/// </summary>
public static class MapSeriesSelectionRegistry
{
    public static IMapSeriesSelectionContext Current { get; private set; }

    public static void Register(IMapSeriesSelectionContext context)
    {
        if (context != null)
            Current = context;
    }

    public static void Unregister(IMapSeriesSelectionContext context)
    {
        if (ReferenceEquals(Current, context))
            Current = null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetForSubsystemRegistration()
    {
        Current = null;
    }
}
