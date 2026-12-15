/// <summary>
/// SeedBank placement checks and confirmations required by plant transformations.
/// </summary>
public interface ISeedBankPlantTransformationContext : IPlantPlacementContext
{
    bool CheckPlant(PlantBase plant, Grid grid, int needSun, string playerName);
    bool PlantConfirm(PlantBase plant, Grid grid, int needSun, int spCode, string playerName);
    bool CheckZombie(ZombieType type, Grid grid, int needMoon, string playerName);
    bool ZombieConfirm(ZombieType type, ZombieBase zombie, Grid grid, int needMoon,
        string playerName, bool isRat);
}
