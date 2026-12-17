/// <summary>
/// Small UI-owned context required by the gameplay placement transaction.
/// Card lookup and the legacy render-order counter remain outside gameplay.
/// </summary>
public interface IPlantPlacementContext
{
    int CurrentOrderNum { get; }

    int? ResolvePlantCost(PlantType plantType);

    void AdvanceOrder();
}
