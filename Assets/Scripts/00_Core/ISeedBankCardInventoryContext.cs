/// <summary>
/// Card-inventory operation used when multiplayer player slots are returned to the local bank.
/// </summary>
public interface ISeedBankCardInventoryContext
{
    bool AllNoSunPlace();
    void AddCard(
        PlantType type,
        ZombieType type1,
        float CurrCd,
        bool CanUnChoose,
        bool canAddSlot);
}
