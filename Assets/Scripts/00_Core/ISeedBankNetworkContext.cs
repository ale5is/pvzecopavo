using SocketSave;

/// <summary>
/// Server-side SeedBank operations required for authoritative placement,
/// replicated drop-card synchronization and command-state snapshots.
/// </summary>
public interface ISeedBankNetworkContext : IPlantPlacementContext, IZombiePlacementContext
{
    bool IsNoCooldown { get; }

    bool CheckPlant(PlantBase plant, Grid grid, int needSun, string playerName);
    bool PlantConfirm(PlantBase plant, Grid grid, int needSun, int spCode, string playerName);
    void PlaceLikeColumn(Grid grid, PlantType plantType, ZombieType zombieType,
        int spCode, string playerName, bool isRat);
    bool CheckZombie(ZombieType type, Grid grid, int needMoon, string playerName);
    bool ZombieConfirm(ZombieType type, ZombieBase zombie, Grid grid, int needMoon,
        string playerName, bool isRat);
    void SynDropCard(SynItem syn);
}
