using UnityEngine;

/// <summary>
/// Scene-lifetime registration for the SeedBank capabilities consumed by PlantManager.
/// </summary>
public static class PlantManagerSeedBankContextRegistry
{
    public static IPlantManagerSeedBankContext Current { get; private set; }

    public static void Register(IPlantManagerSeedBankContext context)
    {
        if (context != null)
            Current = context;
    }

    public static void Unregister(IPlantManagerSeedBankContext context)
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
