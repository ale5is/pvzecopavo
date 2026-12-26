using System.Collections.Generic;
using SocketSave;

/// <summary>
/// SeedBank operations required by network server/client message handlers.
/// Placement methods preserve server authority; receive methods only apply
/// state already authorized by the existing message protocol.
/// </summary>
public interface ISeedBankNetworkContext : IPlantPlacementContext, IZombiePlacementContext
{
    bool IsNoCooldown { get; set; }

    void AddCards(List<CardType> cardTypes, bool canAddSlot);
    bool CheckPlant(PlantBase plant, Grid grid, int needSun, string playerName);
    bool PlantConfirm(PlantBase plant, Grid grid, int needSun, int spCode, string playerName);
    void PlaceLikeColumn(Grid grid, PlantType plantType, ZombieType zombieType,
        int spCode, string playerName, bool isRat);
    bool CheckZombie(ZombieType type, Grid grid, int needMoon, string playerName);
    bool ZombieConfirm(ZombieType type, ZombieBase zombie, Grid grid, int needMoon,
        string playerName, bool isRat);
    void PlantFailClearCD(int cardId);
    void ClientSpawnCard(CardSpawn cardSpawn);
    void SynDropCard(SynItem syn);
}
