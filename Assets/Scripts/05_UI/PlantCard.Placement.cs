using SocketSave;
using UnityEngine;

public partial class PlantCard
{
    private bool CanPlacePlant(PlantBase target, Grid grid, int needSun, string playerName)
    {
        return PlantPlacementService.CanPlacePlant(
            target, grid, needSun, playerName, plantPlacementContext);
    }
    private bool ConfirmPlant(PlantBase target, Grid grid, int needSun, int spCode, string playerName)
    {
        return PlantPlacementService.TryPlacePlant(
            target, grid, needSun, spCode, playerName, plantPlacementContext);
    }
    private bool CanPlaceZombie(ZombieType type, Grid grid, int needMoon, string playerName)
    {
        return ZombiePlacementService.CanPlaceZombie(
            type, grid, needMoon, playerName, zombiePlacementContext);
    }
    private bool ConfirmZombie(ZombieType type, ZombieBase target, Grid grid,
        int needMoon, string playerName, bool ratZombie)
    {
        return ZombiePlacementService.TryPlaceZombie(
            type, target, grid, needMoon, playerName, ratZombie, zombiePlacementContext);
    }
    private void GoCancelPlant()
    {
        if (WantPlace || SelectorSelected)
        {
            if (Random.Range(1, 3) == 1)
            {
                AudioManager.Instance.PlayEFAudio(GameManager.Instance.AudioConf.Tap, base.transform.position, isAll: true);
            }
            else
            {
                AudioManager.Instance.PlayEFAudio(GameManager.Instance.AudioConf.Tap2, base.transform.position, isAll: true);
            }
        }
        if (SelectorSelected)
        {
            SelectorSelected = false;
            seedBankContext.CancelCardSelection();
        }
        CancelPlace();
        if (DropNeedDes)
        {
            seedBankContext.RemoveDropCard(this);
        }
    }
    private void ClearInGrid()
    {
        if (plantInGrids.Count > 0)
        {
            for (int i = 0; i < plantInGrids.Count; i++)
            {
                if (plantInGrids[i].gameObject.activeSelf)
                {
                    plantInGrids[i].Dead(isFlat: false, 0f, synClient: true, deadRattle: false);
                }
                else
                {
                    Object.Destroy(plantInGrids[i].gameObject);
                }
            }
            plantInGrids.Clear();
            UpdateOnlinePreview(default, PlantType.Nope);
        }
        if (zombieInGrids.Count <= 0)
        {
            return;
        }
        for (int j = 0; j < zombieInGrids.Count; j++)
        {
            if (zombieInGrids[j].gameObject.activeSelf)
            {
                zombieInGrids[j].DirectDead(canDropItem: false, 0f, synClient: true);
            }
            else
            {
                Object.Destroy(zombieInGrids[j].gameObject);
            }
        }
        zombieInGrids.Clear();
        UpdateOnlinePreview(default, ZombieType.Nope);
    }
    private void planting(Grid grid)
    {
        if (plantInGrids.Count <= 0)
        {
            if (LV.Instance.LvSpStates.Contains(LVSpState.PlantLikeColumn))
            {
                InGridGrids = MapManager.Instance.GetColumnGrids(grid.Position);
                plantInGrids.Clear();
                for (int i = 0; i < InGridGrids.Count; i++)
                {
                    plantInGrids.Add(PlantManager.Instance.GetNewPlant(CardPlantType));
                    plantInGrids[i].InitForCreate(inGrid: true, InGridGrids[i], isImitater);
                    plantInGrids[i].gameObject.SetActive(CanPlacePlant(plantInGrids[i], InGridGrids[i], NeedSun, GameManager.Instance.LocalPlayerSave.playerName));
                }
            }
            else
            {
                InGridGrids.Clear();
                InGridGrids.Add(grid);
                plantInGrids.Clear();
                plantInGrids.Add(PlantManager.Instance.GetNewPlant(CardPlantType));
                plantInGrids[0].InitForCreate(inGrid: true, grid, isImitater);
            }
            UpdateOnlinePreview(grid.Position, CardPlantType);
        }
        else if (LV.Instance.LvSpStates.Contains(LVSpState.PlantLikeColumn))
        {
            if (grid.Point.x != InGridGrids[0].Point.x || Mathf.Abs(grid.Position.y - InGridGrids[0].Position.y) > 15f)
            {
                InGridGrids = MapManager.Instance.GetColumnGrids(grid.Position);
                for (int j = 0; j < InGridGrids.Count; j++)
                {
                    if (j < plantInGrids.Count)
                    {
                        plantInGrids[j].UpdateForCreate(InGridGrids[j]);
                        plantInGrids[j].gameObject.SetActive(CanPlacePlant(plantInGrids[j], InGridGrids[j], NeedSun, GameManager.Instance.LocalPlayerSave.playerName));
                    }
                    else
                    {
                        plantInGrids.Add(PlantManager.Instance.GetNewPlant(CardPlantType));
                        plantInGrids[j].InitForCreate(inGrid: true, InGridGrids[j], isImitater);
                        plantInGrids[j].gameObject.SetActive(CanPlacePlant(plantInGrids[j], InGridGrids[j], NeedSun, GameManager.Instance.LocalPlayerSave.playerName));
                    }
                }
                UpdateOnlinePreview(grid.Position, CardPlantType);
            }
        }
        else if (grid != InGridGrids[0])
        {
            InGridGrids[0] = grid;
            plantInGrids[0].UpdateForCreate(grid);
            UpdateOnlinePreview(grid.Position, CardPlantType);
        }
        if (!InputCompat.GetMouseButtonDown(0) && (!GameManager.Instance.isAndroid || seedBankContext.CardSelector || !InputCompat.GetMouseButtonUp(0) || IsDropType))
        {
            return;
        }
        dontSelect = true;
        WantPlace = false;
        CanPlace = false;
        if (GameManager.Instance.isClient)
        {
            if (IsDropType)
            {
                SynItem synItem = new SynItem();
                synItem.OnlineId = OnlineId;
                synItem.Type = SynItemType.Card;
                synItem.AName = GameManager.Instance.LocalPlayerSave.playerName;
                synItem.SynCode[0] = 1;
                synItem.Twofloat = grid.Position;
                OnlineNetworkClient.Instance.SendSynBag(synItem);
            }
            else
            {
                PlantSpawn plantSpawn = new PlantSpawn();
                plantSpawn.plantType = plant.GetPlantType();
                plantSpawn.GridPos = grid.Position;
                plantSpawn.CardId = CardId;
                plantSpawn.SPcode = (isImitater ? 2 : 0);
                OnlineNetworkClient.Instance.ApplyPlacePlant(plantSpawn);
            }
            plant.Dead(isFlat: false, 0f, synClient: true, deadRattle: false);
        }
        else
        {
            if (GameManager.Instance.isServer && !IsDropType)
            {
                OnlineNetworkServer.Instance.SendHostCD(CardId, isOK: false);
            }
            for (int k = 0; k < InGridGrids.Count; k++)
            {
                if (grid == InGridGrids[k])
                {
                    if (!ConfirmPlant(plant, grid, NeedSun, isImitater ? 2 : 0, GameManager.Instance.LocalPlayerSave.playerName))
                    {
                        if (plant != null)
                            Object.Destroy(plant.gameObject);
                        plant = null;
                    }
                }
                else if (CanPlacePlant(plantInGrids[k], InGridGrids[k], NeedSun, GameManager.Instance.LocalPlayerSave.playerName))
                {
                    PlantBase additionalPlant = PlantManager.Instance.GetNewPlant(CardPlantType);
                    if (additionalPlant != null && !ConfirmPlant(additionalPlant, InGridGrids[k], NeedSun, isImitater ? 2 : 0, GameManager.Instance.LocalPlayerSave.playerName))
                        Object.Destroy(additionalPlant.gameObject);
                }
            }
        }
        PlantOver();
    }
    private void Zombieing(Grid grid)
    {
        if (zombieInGrids.Count <= 0)
        {
            if (LV.Instance.LvSpStates.Contains(LVSpState.PlantLikeColumn))
            {
                InGridGrids = MapManager.Instance.GetColumnGrids(grid.Position);
                zombieInGrids.Clear();
                for (int i = 0; i < InGridGrids.Count; i++)
                {
                    zombieInGrids.Add(ZombieManager.Instance.GetNewZombie(CardZombieType));
                    zombieInGrids[i].CreateInit(inGrid: true, InGridGrids[i], IsRat);
                    zombieInGrids[i].gameObject.SetActive(CanPlaceZombie(CardZombieType, InGridGrids[i], NeedSun, GameManager.Instance.LocalPlayerSave.playerName));
                }
            }
            else
            {
                InGridGrids.Clear();
                InGridGrids.Add(grid);
                zombieInGrids.Clear();
                zombieInGrids.Add(ZombieManager.Instance.GetNewZombie(CardZombieType));
                zombieInGrids[0].CreateInit(inGrid: true, grid, IsRat);
            }
            UpdateOnlinePreview(grid.Position, CardZombieType);
        }
        else if (LV.Instance.LvSpStates.Contains(LVSpState.PlantLikeColumn))
        {
            if (grid.Point.x != InGridGrids[0].Point.x || Mathf.Abs(grid.Position.y - InGridGrids[0].Position.y) > 15f)
            {
                InGridGrids = MapManager.Instance.GetColumnGrids(grid.Position);
                for (int j = 0; j < InGridGrids.Count; j++)
                {
                    if (j < zombieInGrids.Count)
                    {
                        zombieInGrids[j].UpdateForCreate(InGridGrids[j]);
                        zombieInGrids[j].gameObject.SetActive(CanPlaceZombie(CardZombieType, InGridGrids[j], NeedSun, GameManager.Instance.LocalPlayerSave.playerName));
                    }
                    else
                    {
                        zombieInGrids.Add(ZombieManager.Instance.GetNewZombie(CardZombieType));
                        zombieInGrids[j].CreateInit(inGrid: true, InGridGrids[j], IsRat);
                        zombieInGrids[j].gameObject.SetActive(CanPlaceZombie(CardZombieType, InGridGrids[j], NeedSun, GameManager.Instance.LocalPlayerSave.playerName));
                    }
                }
                UpdateOnlinePreview(grid.Position, CardZombieType);
            }
        }
        else if (grid != InGridGrids[0])
        {
            InGridGrids[0] = grid;
            zombieInGrids[0].UpdateForCreate(grid);
            UpdateOnlinePreview(grid.Position, CardZombieType);
        }
        if (!InputCompat.GetMouseButtonDown(0) && (!GameManager.Instance.isAndroid || seedBankContext.CardSelector || !InputCompat.GetMouseButtonUp(0) || IsDropType))
        {
            return;
        }
        dontSelect = true;
        WantPlace = false;
        CanPlace = false;
        if (GameManager.Instance.isClient)
        {
            ZombieSpawnApply zombieSpawnApply = new ZombieSpawnApply();
            zombieSpawnApply.Type = CardZombieType;
            zombieSpawnApply.GridPos = grid.Position;
            zombieSpawnApply.CardId = CardId;
            zombieSpawnApply.isRat = IsRat;
            OnlineNetworkClient.Instance.ApplyPlaceZombie(zombieSpawnApply);
            zombie.DirectDead(canDropItem: false, 0f, synClient: true);
        }
        else
        {
            if (GameManager.Instance.isServer && !IsDropType)
            {
                OnlineNetworkServer.Instance.SendHostCD(CardId, isOK: false);
            }
            for (int k = 0; k < InGridGrids.Count; k++)
            {
                if (grid == InGridGrids[k])
                {
                    ConfirmZombie(CardZombieType, zombie, grid, NeedSun, GameManager.Instance.LocalPlayerSave.playerName, IsRat);
                }
                else if (CanPlaceZombie(CardZombieType, InGridGrids[k], NeedSun, GameManager.Instance.LocalPlayerSave.playerName))
                {
                    ConfirmZombie(CardZombieType, ZombieManager.Instance.GetNewZombie(CardZombieType), InGridGrids[k], NeedSun, GameManager.Instance.LocalPlayerSave.playerName, IsRat);
                }
            }
        }
        PlantOver();
    }
    private void PlantOver()
    {
        plant = null;
        zombie = null;
        if (!WantPlace)
        {
            ClearInGrid();
        }
        dontSelect = false;
        if (CardState == CardState.CanPlace && SelectorSelected)
        {
            WantPlaceThis();
        }
        if (IsDropType &&
            GameManager.Instance != null &&
            (!GameManager.Instance.isClient || GameManager.Instance.isServer))
        {
            // A remote client must wait for the host's type-2 removal event.
            // Optimistically deleting the local card makes rejected placements
            // look consumed even though the authoritative drop remains active.
            seedBankContext.RemoveDropCard(this);
        }
    }
    public void CancelPlace()
    {
        SelectorSelected = false;
        if (WantPlace)
        {
            if (plant != null && plant.BasePlant != PlantType.Nope)
            {
                MapManager.Instance.PlantnoFlash(plant.BasePlant);
            }
            WantPlace = false;
            CheckState();
            if (plant != null)
            {
                plant.Dead(isFlat: false, 0f, synClient: true, deadRattle: false);
                plant = null;
            }
            if (zombie != null)
            {
                zombie.DirectDead(canDropItem: false, 0f, synClient: true);
                zombie = null;
            }
            ClearInGrid();
        }
    }
}
