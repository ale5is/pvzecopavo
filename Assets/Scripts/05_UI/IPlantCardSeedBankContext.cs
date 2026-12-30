/// <summary>
/// UI-layer coordination boundary used by PlantCard for SeedBank-owned selection,
/// transient-card lifecycle and placement interaction operations.
/// </summary>
public interface IPlantCardSeedBankContext : IPlantPlacementContext, IZombiePlacementContext
{
    bool CardSelector { get; }
    bool IsNoCooldown { get; }
    bool IsCooldownDown { get; }
    bool IsCardClickEnabled { get; }

    void SetDropCardCollidersEnabled(bool enabled);
    void RemoveDropCard(PlantCard card);
    void CancelCardSelection();
    void PlaceLikeColumn(Grid grid, PlantType plantType, ZombieType zombieType,
        int spCode, string playerName, bool isRat);
    void CancelAllCardPlacement(bool cancelSelection);
    void SelectCard(PlantCard card);
    PlantCard GetPreviousCard(PlantCard card);
    UIPlantCardNC GetPlantCardInfo(PlantType type);
    void ClearCardChoice(UIPlantCardNC cardInfo, PlantCard card);
}
