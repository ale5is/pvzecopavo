/// <summary>
/// Card-inventory operation used when multiplayer player slots are returned to the local bank.
/// </summary>
public interface ISeedBankCardInventoryContext
{
    void AddCard(
        PlantType type,
        ZombieType type1,
        float CurrCd,
        bool CanUnChoose,
        bool canAddSlot);
}
