using System.Collections.Generic;

/// <summary>Maintains active and hypnotized zombie membership without owning the collections.</summary>
public static class ZombieRegistryService
{
    public enum RemovalResult
    {
        None,
        RemovedActive,
        RemovedHypnotized
    }

    public enum HypnoResult
    {
        None,
        MovedToHypno,
        RestoredToActive
    }

    public static bool Register(List<ZombieBase> zombies, ZombieBase zombie)
    {
        if (zombie == null || zombies.Contains(zombie))
            return false;
        zombies.Add(zombie);
        return true;
    }

    public static RemovalResult Remove(
        List<ZombieBase> zombies,
        List<ZombieBase> hypnoZombies,
        ZombieBase zombie)
    {
        if (zombie == null)
            return RemovalResult.None;

        if (zombie.isHypno)
        {
            return hypnoZombies.Remove(zombie)
                ? RemovalResult.RemovedHypnotized
                : RemovalResult.None;
        }

        return zombies.Remove(zombie)
            ? RemovalResult.RemovedActive
            : RemovalResult.None;
    }

    public static HypnoResult ToggleHypno(
        List<ZombieBase> zombies,
        List<ZombieBase> hypnoZombies,
        ZombieBase zombie)
    {
        if (zombie == null)
            return HypnoResult.None;

        if (zombies.Remove(zombie))
        {
            if (!hypnoZombies.Contains(zombie))
                hypnoZombies.Add(zombie);
            return HypnoResult.MovedToHypno;
        }

        if (hypnoZombies.Remove(zombie) && !zombies.Contains(zombie))
        {
            zombies.Add(zombie);
            return HypnoResult.RestoredToActive;
        }

        return HypnoResult.None;
    }
}
