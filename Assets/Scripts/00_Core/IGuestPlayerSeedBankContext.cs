using System.Collections.Generic;

/// <summary>
/// SeedBank operations consumed by local guest-player card selection and placement.
/// </summary>
public interface IGuestPlayerSeedBankContext
{
    IReadOnlyList<PlantCard> SlotCards { get; }
    bool CheckPlant(PlantBase plant, Grid grid, int needSun, string playerName);
    bool PlantConfirm(PlantBase plant, Grid grid, int needSun, int spCode, string playerName);
    void RemoveDropCard(PlantCard card);
}
