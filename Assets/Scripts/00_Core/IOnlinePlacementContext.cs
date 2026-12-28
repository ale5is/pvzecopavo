/// <summary>Minimal card-cost/order context needed by authoritative plant and zombie placement.</summary>
public interface IOnlinePlacementContext : IPlantPlacementContext, IZombiePlacementContext
{
    void PlaceLikeColumn(
        Grid grid,
        PlantType plantType,
        ZombieType zombieType,
        int spCode,
        string playerName,
        bool isRat);
}
