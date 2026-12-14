using UnityEngine;

/// <summary>
/// Gameplay rules and transaction for placing zombies. Card UI supplies only
/// the optional cost lookup through IZombiePlacementContext.
/// </summary>
public static class ZombiePlacementService
{
    public static bool CanPlaceZombie(
        ZombieType type,
        Grid grid,
        int needMoon,
        string placePlayer,
        IZombiePlacementContext placementContext)
    {
        if (grid == null || PlayerManager.Instance == null || LV.Instance == null)
            return false;

        if (needMoon == -1)
        {
            int? resolvedCost = placementContext != null
                ? placementContext.ResolveZombieCost(type)
                : null;
            if (!resolvedCost.HasValue)
                return false;

            needMoon = resolvedCost.Value;
        }

        if (PlayerManager.Instance.GetSunNum(false, placePlayer) < needMoon)
            return false;

        if (!grid.CanPlaceZombie && type != ZombieType.BungiZombie)
            return false;

        if (LV.Instance.CurrLVType == LVType.PvP && PvPSelector.Instance == null)
            return false;

        if (LV.Instance.CurrLVType == LVType.PvP &&
            grid.CurrGridType != TeamType.Normal &&
            placePlayer != null)
        {
            bool isRedTeam = PvPSelector.Instance.RedTeamNames.Contains(placePlayer);

            if (type == ZombieType.BungiZombie)
            {
                if (!isRedTeam && grid.CurrGridType == TeamType.BlueTeam)
                    return false;

                if (isRedTeam && grid.CurrGridType == TeamType.RedTeam)
                    return false;

                if (grid.CurrGridType == TeamType.AllTeam)
                    return false;
            }
            else
            {
                if (isRedTeam && grid.CurrGridType == TeamType.BlueTeam)
                    return false;

                if (!isRedTeam && grid.CurrGridType == TeamType.RedTeam)
                    return false;

                if (grid.CurrGridType == TeamType.AllTeam)
                    return false;
            }
        }

        return true;
    }

    public static bool TryPlaceZombie(
        ZombieType type,
        ZombieBase zombie,
        Grid grid,
        int needMoon,
        string placePlayer,
        bool ratZombie,
        IZombiePlacementContext placementContext)
    {
        if (zombie == null || grid == null || ZombieManager.Instance == null ||
            PlayerManager.Instance == null || LV.Instance == null ||
            (LV.Instance.CurrLVType == LVType.PvP && PvPSelector.Instance == null))
            return false;

        if (needMoon == -1)
        {
            int? resolvedCost = placementContext != null
                ? placementContext.ResolveZombieCost(type)
                : null;
            if (!resolvedCost.HasValue)
                return false;

            needMoon = resolvedCost.Value;
        }

        zombie.PlacePlayer = placePlayer;

        if (!ZombieManager.Instance.UpdateZombie(
                type,
                zombie,
                grid.Position,
                grid.Point.y))
        {
            Object.Destroy(zombie.gameObject);
            return false;
        }

        if (LV.Instance.CurrLVType == LVType.PvP)
        {
            if (PvPSelector.Instance == null)
                return false;

            if (PvPSelector.Instance.IsSameTeam(placePlayer))
                zombie.RatThis(true);
        }
        else if (ratZombie)
        {
            zombie.RatThis();
        }

        PlayerManager.Instance.AddSunNum(-needMoon, false, placePlayer);
        return true;
    }
}
