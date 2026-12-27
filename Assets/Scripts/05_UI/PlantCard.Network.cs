using SocketSave;
using UnityEngine;

public partial class PlantCard
{
    public void OnlineSyn(SynItem syn)
    {
        if (syn == null || syn.SynCode == null || syn.SynCode.Length < 4 ||
            syn.OnlineId <= 0 || syn.OnlineId != OnlineId ||
            seedBankContext == null)
        {
            return;
        }

        if (syn.SynCode[0] == 2)
        {
            // Removal is a server-originated lifecycle event. Clients must
            // still apply it, but a client request cannot remove another card.
            if (GameManager.Instance != null && GameManager.Instance.isClient &&
                !GameManager.Instance.isServer)
            {
                seedBankContext.RemoveDropCard(this);
            }
            return;
        }

        // A type-1 request is a pickup/use attempt, not an instruction that
        // clients may execute locally. The authoritative host also enforces
        // the same collider-ready state as normal pointer interaction.
        if (syn.SynCode[0] != 1 ||
            GameManager.Instance == null ||
            !GameManager.Instance.isServer ||
            !IsDropType ||
            boxCollider == null ||
            !boxCollider.enabled ||
            MapManager.Instance == null)
        {
            return;
        }

        Grid gridByWorldPos = MapManager.Instance.GetGridByWorldPos(syn.Twofloat);
        if (gridByWorldPos == null)
            return;

        bool placementSucceeded = false;

        if (CardPlantType != PlantType.Nope)
        {
            if (PlantManager.Instance == null)
                return;

            InstantiatePlantZombie();
            if (plant == null)
                return;

            if (!CanPlacePlant(
                    plant,
                    gridByWorldPos,
                    NeedSun,
                    syn.AName))
            {
                Object.Destroy(plant.gameObject);
                plant = null;
                return;
            }

            placementSucceeded = ConfirmPlant(
                plant,
                gridByWorldPos,
                NeedSun,
                isImitater ? 2 : 0,
                syn.AName);

            if (!placementSucceeded)
            {
                if (plant != null)
                    Object.Destroy(plant.gameObject);
                plant = null;
                return;
            }

            seedBankContext.PlaceLikeColumn(
                gridByWorldPos,
                CardPlantType,
                CardZombieType,
                NeedSun,
                syn.AName,
                IsRat);
        }
        else if (CardZombieType != ZombieType.Nope)
        {
            if (ZombieManager.Instance == null)
                return;

            InstantiatePlantZombie();
            if (zombie == null)
                return;

            if (!CanPlaceZombie(
                    CardZombieType,
                    gridByWorldPos,
                    NeedSun,
                    syn.AName))
            {
                Object.Destroy(zombie.gameObject);
                zombie = null;
                return;
            }

            placementSucceeded = ConfirmZombie(
                CardZombieType,
                zombie,
                gridByWorldPos,
                NeedSun,
                syn.AName,
                IsRat);

            if (!placementSucceeded)
            {
                if (zombie != null)
                    Object.Destroy(zombie.gameObject);
                zombie = null;
                return;
            }

            seedBankContext.PlaceLikeColumn(
                gridByWorldPos,
                CardPlantType,
                CardZombieType,
                NeedSun,
                syn.AName,
                IsRat);
        }
        else
        {
            return;
        }

        if (!placementSucceeded)
            return;

        plant = null;
        zombie = null;
        seedBankContext.RemoveDropCard(this);
    }
    private void UpdateOnlinePreview(Vector2 pos, PlantType type)
    {
        if (GameManager.Instance.isOnline)
        {
            PlantPreview plantPreview = new PlantPreview();
            plantPreview.plantType = type;
            plantPreview.GridPos = pos;
            plantPreview.PlayerName = GameManager.Instance.LocalPlayerSave.playerName;
            plantPreview.isImtor = isImitater;
            if (GameManager.Instance.isClient)
            {
                OnlineNetworkClient.Instance.ApplyPlacePreview(plantPreview);
            }
            if (GameManager.Instance.isServer)
            {
                OnlineNetworkServer.Instance.PlacePreview(plantPreview, null);
            }
        }
    }
    private void UpdateOnlinePreview(Vector2 pos, ZombieType type)
    {
        if (GameManager.Instance.isOnline)
        {
            ZombiePreview zombiePreview = new ZombiePreview();
            zombiePreview.zombieType = type;
            zombiePreview.GridPos = pos;
            zombiePreview.isRat = IsRat;
            zombiePreview.PlayerName = GameManager.Instance.LocalPlayerSave.playerName;
            if (GameManager.Instance.isClient)
            {
                OnlineNetworkClient.Instance.ApplyZombiePreview(zombiePreview);
            }
            if (GameManager.Instance.isServer)
            {
                OnlineNetworkServer.Instance.ZombiePreview(zombiePreview, null);
            }
        }
    }
    public void DestroyCardSlot()
    {
        if (GameManager.Instance != null &&
            GameManager.Instance.isServer &&
            IsDropType &&
            OnlineNetworkServer.Instance != null)
        {
            SynItem synItem = new SynItem();
            synItem.OnlineId = OnlineId;
            synItem.Type = SynItemType.Card;
            synItem.SynCode[0] = 2;
            OnlineNetworkServer.Instance.SendSynBag(synItem);
        }
        ClearInGrid();
        CancelPlace();
        if (CdCoroutine != null)
        {
            StopCoroutine(CdCoroutine);
        }
        Object.Destroy(base.gameObject);
    }
}
