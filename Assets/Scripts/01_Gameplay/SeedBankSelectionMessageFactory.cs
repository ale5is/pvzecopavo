using SocketSave;

/// <summary>
/// Builds SelectCard wire DTOs while leaving authority checks and transport
/// with the existing UI/network owners.
/// </summary>
public static class SeedBankSelectionMessageFactory
{
    public static SelectCard CreateClientMessage(
        PlantType plantType,
        ZombieType zombieType,
        bool isBack,
        bool noAnim,
        int cardId)
    {
        return new SelectCard
        {
            plantType = plantType,
            zombieType = zombieType,
            isBack = isBack,
            noAnim = noAnim,
            cardId = cardId
        };
    }

    public static SelectCard CreateHostMessage(
        string playerName,
        PlantType plantType,
        ZombieType zombieType,
        bool isBack,
        bool noAnim,
        int cardId)
    {
        return new SelectCard
        {
            PlayerName = playerName,
            plantType = plantType,
            zombieType = zombieType,
            isBack = isBack,
            noAnim = noAnim,
            cardId = cardId
        };
    }
}
