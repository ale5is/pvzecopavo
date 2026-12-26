using SocketSave;
using UnityEngine;

/// <summary>Serializes and sends server-authoritative zombie spawn packets.</summary>
public static class ZombieNetworkAdapter
{
    public static void SendSpawn(
        GameManager gameManager,
        LV level,
        PvPSelector pvpSelector,
        OnlineNetworkServer server,
        ZombieBase zombie,
        ZombieType zombieType,
        Vector2 position,
        int updateLine,
        int[] spawnCode)
    {
        if (gameManager == null || !gameManager.isServer || server == null ||
            zombie == null || spawnCode == null || level == null)
            return;

        if (level.CurrLVType == LVType.PvP && pvpSelector == null)
        {
            Debug.LogError("[ZombieNetworkAdapter] PvP selector is missing; zombie spawn cannot be synchronized safely.");
            return;
        }

        ZombieSpawn spawn = new ZombieSpawn();
        spawn.SpawnPos = position;
        spawn.SpCode = spawnCode;
        if (level.CurrLVType == LVType.PvP && !pvpSelector.IsSameTeam(zombie.PlacePlayer))
            spawn.SpawnPos = new Vector2(0f - spawn.SpawnPos.x, spawn.SpawnPos.y);

        for (int i = 0; i < zombie.OnlineIdNum; i++)
            spawn.OnlineId = server.ItemId;

        zombie.OnlineId = spawn.OnlineId;
        spawn.PlacePlayer = zombie.PlacePlayer;
        spawn.Type = zombieType;
        spawn.UpdateLine = updateLine;
        server.SpawnZombie(spawn);
        zombie.ServerInitInfo();
    }
}
