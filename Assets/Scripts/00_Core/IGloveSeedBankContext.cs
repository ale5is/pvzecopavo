/// <summary>
/// SeedBank operations required by the Glove tool's cancellation and
/// authoritative plant/zombie destination validation.
/// </summary>
public interface IGloveSeedBankContext : ISeedBankCardPlacementCancellationContext
{
    bool CheckPlant(PlantBase plant, Grid grid, int needSun, string playerName);
    bool CheckZombie(ZombieType type, Grid grid, int needMoon, string playerName);
}
