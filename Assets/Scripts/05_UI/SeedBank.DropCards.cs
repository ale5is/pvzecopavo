using System.Collections;
using System.Collections.Generic;
using SocketSave;
using UnityEngine;

public partial class SeedBank
{
    public void AllDropBox(bool enable)
    {
        dropCards.SetCollidersEnabled(enable);
    }
    public void SynDropCard(SynItem syn)
    {
        dropCards.Synchronize(syn);
    }
    private IEnumerator RainCardSpawner()
    {
        if (MapManager.Instance == null || MapManager.Instance.mapList == null ||
            LV.Instance == null || LV.Instance.GeneralCardPool == null ||
            LV.Instance.GeneralCardPool.Count == 0 || SkyManager.Instance == null ||
            LVManager.Instance == null)
            yield break;

        float pp = 12 - MapManager.Instance.mapList.Count * 2;
        if (pp < 6f) pp = 6f;

        do
        {
            if (LV.Instance == null || LV.Instance.GeneralCardPool == null ||
                LV.Instance.GeneralCardPool.Count == 0 ||
                SkyManager.Instance == null || LVManager.Instance == null)
            {
                yield break;
            }

            List<CardType> cards = new List<CardType>(LV.Instance.GeneralCardPool);
            int num = cards.Count / 5;
            for (int i = 0; i < num; i++)
                cards.Add(LV.Instance.GeneralCardPool[Random.Range(0, LV.Instance.GeneralCardPool.Count)]);

            cards.Shuffle();
            for (int j = 0; j < cards.Count; j++)
            {
                if (LV.Instance == null || LVManager.Instance == null ||
                    SkyManager.Instance == null)
                {
                    yield break;
                }

                float maxDelay = Mathf.Max(2f, pp - SkyManager.Instance.RainScale * 0.3f);
                yield return new WaitForSeconds(Random.Range(2f, maxDelay));

                if (LV.Instance == null || LV.Instance.GeneralCardPool == null ||
                    LVManager.Instance == null)
                {
                    yield break;
                }

                if (!LVManager.Instance.BootyIsAppeared &&
                    LV.Instance.GeneralCardPool.Count > 0)
                {
                    CardType cardType = LV.Instance.GeneralCardPool[
                        Random.Range(0, LV.Instance.GeneralCardPool.Count)];
                    SpawnSkyCard(cardType.plantType, cardType.zombieType);
                }
            }
        }
        while (LVManager.Instance != null && !LVManager.Instance.BootyIsAppeared);
    }
    public void ClientSpawnCard(CardSpawn cardSpawn)
    {
        dropCardSpawns.Receive(cardSpawn, this);
    }
    IDropCardSpawnedCard IDropCardSpawnReceiver.SpawnReplicatedDrop(
        PlantType plantType, ZombieType zombieType, Vector2 position,
        bool isLeft, float jumpOffset)
    {
        return SpawnDropCard(plantType, zombieType, position, isLeft, jumpOffset);
    }
    IDropCardSpawnedCard IDropCardSpawnReceiver.SpawnReplicatedSky(
        PlantType plantType, ZombieType zombieType, Vector2 position)
    {
        return SpawnSkyCard(plantType, zombieType, position);
    }
    IDropCardSpawnedCard IDropCardSpawnReceiver.SpawnReplicatedConveyor(
        PlantType plantType, ZombieType zombieType)
    {
        return SpawnBeltCard(plantType, zombieType, true);
    }
    public void RemoveDropCard(PlantCard card)
    {
        if (card == null) return;
        AuxiliaryPresentation?.RemoveConveyorCard(card);
        dropCards.Remove(card);
        card.DestroyCardSlot();
    }
    public void SpawnDropCard(
        PlantType type,
        ZombieType zombieType,
        Vector2 pos)
    {
        if (GameManager.Instance == null || GameManager.Instance.isClient ||
            GameManager.Instance.GameConf == null ||
            GameManager.Instance.GameConf.CardSlot == null)
            return;

        bool isLeft = Random.Range(0, 2) == 0;
        float x = Random.Range(0.2f, 0.8f);
        PlantCard card = SpawnDropCard(type, zombieType, pos, isLeft, x);
        if (card == null) return;

        if (GameManager.Instance.isServer && OnlineNetworkServer.Instance != null)
        {
            card.OnlineId = OnlineNetworkServer.Instance.ItemId;
            OnlineNetworkServer.Instance.SpawnDropCard(
                dropCardSpawns.CreateDropSpawn(card.OnlineId,
                    new CardType(type, zombieType), pos, isLeft, x));
        }
    }
    private PlantCard SpawnDropCard(
        PlantType type,
        ZombieType zombieType,
        Vector2 pos,
        bool isLeft,
        float x)
    {
        if (GameManager.Instance == null || GameManager.Instance.GameConf == null ||
            GameManager.Instance.GameConf.CardSlot == null)
            return null;

        GameObject cardObject = Object.Instantiate(GameManager.Instance.GameConf.CardSlot);
        PlantCard card = cardObject != null ? cardObject.GetComponent<PlantCard>() : null;
        if (card == null)
        {
            if (cardObject != null) Object.Destroy(cardObject);
            Debug.LogError("[SeedBank] CardSlot prefab is missing PlantCard.");
            return null;
        }

        card.BindSeedBankContext(this);

        UIPlantCardNC cardInfo = type != PlantType.Nope
            ? GetPlantNc(type)
            : GetZombieNc(zombieType);
        if (cardInfo == null)
        {
            Object.Destroy(card.gameObject);
            Debug.LogWarning("[SeedBank] Cannot spawn a drop card because its card data is missing.");
            return null;
        }

        card.InitForDrop(pos, isLeft, x);
        card.AddChoose(cardInfo);
        card.transform.position = new Vector3(pos.x, pos.y, -1f);
        dropCards.Register(card);
        return card;
    }
    public void SpawnSkyCard(
        PlantType type,
        ZombieType zombieType)
    {
        if (GameManager.Instance == null || GameManager.Instance.isClient ||
            GameManager.Instance.GameConf == null ||
            GameManager.Instance.GameConf.CardSlot == null ||
            MapManager.Instance == null)
            return;

        Grid randomGrid = MapManager.Instance.GetRandomGrid();
        if (randomGrid == null) return;

        Vector3 position = randomGrid.Position + new Vector2(
            Random.Range(-0.7f, 0.7f),
            Random.Range(-0.7f, 0f));

        PlantCard card = SpawnSkyCard(type, zombieType, position);
        if (card == null) return;

        if (GameManager.Instance.isServer && OnlineNetworkServer.Instance != null)
        {
            card.OnlineId = OnlineNetworkServer.Instance.ItemId;
            OnlineNetworkServer.Instance.SpawnDropCard(
                dropCardSpawns.CreateSkySpawn(card.OnlineId,
                    new CardType(type, zombieType), position));
        }
    }
    private PlantCard SpawnSkyCard(
        PlantType type,
        ZombieType zombieType,
        Vector3 gridPos)
    {
        if (GameManager.Instance == null || GameManager.Instance.GameConf == null ||
            GameManager.Instance.GameConf.CardSlot == null || MapManager.Instance == null)
            return null;

        GameObject cardObject = Object.Instantiate(GameManager.Instance.GameConf.CardSlot);
        PlantCard card = cardObject != null ? cardObject.GetComponent<PlantCard>() : null;
        if (card == null)
        {
            if (cardObject != null) Object.Destroy(cardObject);
            Debug.LogError("[SeedBank] CardSlot prefab is missing PlantCard.");
            return null;
        }

        card.BindSeedBankContext(this);

        UIPlantCardNC cardInfo = type != PlantType.Nope
            ? GetPlantNc(type)
            : GetZombieNc(zombieType);
        if (cardInfo == null)
        {
            Object.Destroy(card.gameObject);
            Debug.LogWarning("[SeedBank] Cannot spawn a sky card because its card data is missing.");
            return null;
        }

        card.InitForSky(gridPos.y,
            new Vector3(gridPos.x, MapManager.Instance.GetMapYHighest(gridPos)));
        card.AddChoose(cardInfo);
        dropCards.Register(card);
        return card;
    }
    public PlantCard SpawnBeltCard(
        PlantType type,
        ZombieType zombieType,
        bool synClient = false)
    {
        ISeedBankAuxiliaryPresentation presentation = AuxiliaryPresentation;
        if (GameManager.Instance == null ||
            (GameManager.Instance.isClient && !synClient) ||
            GameManager.Instance.GameConf == null ||
            GameManager.Instance.GameConf.CardSlot == null ||
            presentation == null || !presentation.HasConveyorBelt)
            return null;

        GameObject cardObject = Object.Instantiate(GameManager.Instance.GameConf.CardSlot);
        PlantCard card = cardObject != null ? cardObject.GetComponent<PlantCard>() : null;
        if (card == null)
        {
            if (cardObject != null) Object.Destroy(cardObject);
            Debug.LogError("[SeedBank] CardSlot prefab is missing PlantCard.");
            return null;
        }

        card.BindSeedBankContext(this);

        UIPlantCardNC cardInfo = type != PlantType.Nope
            ? GetPlantNc(type)
            : GetZombieNc(zombieType);
        if (cardInfo == null)
        {
            Object.Destroy(card.gameObject);
            Debug.LogWarning("[SeedBank] Cannot spawn a belt card because its card data is missing.");
            return null;
        }

        card.InitForBelt();
        card.AddChoose(cardInfo);
        dropCards.Register(card);
        presentation.AddConveyorCard(card);

        if (GameManager.Instance.isServer && OnlineNetworkServer.Instance != null)
        {
            card.OnlineId = OnlineNetworkServer.Instance.ItemId;
            OnlineNetworkServer.Instance.SpawnDropCard(
                dropCardSpawns.CreateConveyorSpawn(card.OnlineId,
                    new CardType(type, zombieType)));
        }

        return card;
    }
}
