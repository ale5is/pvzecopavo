using SocketSave;
using UnityEngine;

/// <summary>
/// Network identity carried by a card created from a replicated spawn message.
/// </summary>
public interface IDropCardSpawnedCard
{
    int OnlineId { get; set; }
}

/// <summary>
/// Existing gameplay/UI owner supplies the concrete card creation operations.
/// </summary>
public interface IDropCardSpawnReceiver
{
    IDropCardSpawnedCard SpawnReplicatedDrop(PlantType plantType, ZombieType zombieType,
        Vector2 position, bool isLeft, float jumpOffset);
    IDropCardSpawnedCard SpawnReplicatedSky(PlantType plantType, ZombieType zombieType,
        Vector2 position);
    IDropCardSpawnedCard SpawnReplicatedConveyor(PlantType plantType, ZombieType zombieType);
}

/// <summary>
/// Owns the CardSpawn wire contract and routes replicated card creation.
/// It deliberately does not own transport, authority, prefab instantiation or UI.
/// </summary>
public sealed class DropCardSpawnService
{
    public CardSpawn CreateDropSpawn(int onlineId, CardType cardType,
        Vector2 position, bool isLeft, float jumpOffset)
    {
        return new CardSpawn
        {
            OnlineId = onlineId,
            spawnType = SpawnCardType.Drop,
            cardType = cardType,
            SpaPos = position,
            TwoFloat = new Vector2(isLeft ? 0f : 1f, jumpOffset)
        };
    }

    public CardSpawn CreateSkySpawn(int onlineId, CardType cardType, Vector2 position)
    {
        return new CardSpawn
        {
            OnlineId = onlineId,
            spawnType = SpawnCardType.FromSky,
            cardType = cardType,
            SpaPos = position
        };
    }

    public CardSpawn CreateConveyorSpawn(int onlineId, CardType cardType)
    {
        return new CardSpawn
        {
            OnlineId = onlineId,
            spawnType = SpawnCardType.ConveyerBelt,
            cardType = cardType
        };
    }

    public bool Receive(CardSpawn spawn, IDropCardSpawnReceiver receiver)
    {
        if (spawn == null || spawn.cardType == null || receiver == null)
            return false;

        IDropCardSpawnedCard card;
        switch (spawn.spawnType)
        {
            case SpawnCardType.Drop:
                card = receiver.SpawnReplicatedDrop(
                    spawn.cardType.plantType,
                    spawn.cardType.zombieType,
                    spawn.SpaPos,
                    spawn.TwoFloat.x == 0f,
                    spawn.TwoFloat.y);
                break;
            case SpawnCardType.FromSky:
                card = receiver.SpawnReplicatedSky(
                    spawn.cardType.plantType,
                    spawn.cardType.zombieType,
                    spawn.SpaPos);
                break;
            case SpawnCardType.ConveyerBelt:
                card = receiver.SpawnReplicatedConveyor(
                    spawn.cardType.plantType,
                    spawn.cardType.zombieType);
                break;
            default:
                return false;
        }

        if (card == null)
            return false;

        card.OnlineId = spawn.OnlineId;
        return true;
    }
}
