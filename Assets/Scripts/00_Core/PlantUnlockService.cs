using SaveClass;

/// <summary>Applies the profile's plant-unlock eligibility and duplicate rules without presentation or saving.</summary>
public static class PlantUnlockService
{
    public static PlantUnlockResult TryUnlock(UserSave save, PlantType plantType)
    {
        if (save == null)
            return new PlantUnlockResult(false, 0);

        if (save.UnlockedPlants == null)
            save.UnlockedPlants = new System.Collections.Generic.List<PlantType>();

        if (plantType == PlantType.Nope ||
            plantType == PlantType.MoonTombStone ||
            plantType == PlantType.RepeaterReverse ||
            plantType == PlantType.ExplodeNut ||
            plantType == PlantType.HugeNut ||
            save.UnlockedPlants.Contains(plantType))
        {
            return new PlantUnlockResult(false, save.UnlockedPlants.Count);
        }

        save.UnlockedPlants.Add(plantType);
        return new PlantUnlockResult(true, save.UnlockedPlants.Count);
    }
}

public struct PlantUnlockResult
{
    public bool Unlocked { get; }
    public int UnlockedCount { get; }

    public PlantUnlockResult(bool unlocked, int unlockedCount)
    {
        Unlocked = unlocked;
        UnlockedCount = unlockedCount;
    }
}
