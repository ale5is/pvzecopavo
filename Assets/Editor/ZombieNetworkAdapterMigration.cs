using System;
using System.IO;
using System.Reflection;
using UnityEngine;

public static class ZombieNetworkAdapterMigration
{
    public static void ValidateCurrentProject()
    {
        string managerPath = Path.GetFullPath(Path.Combine(Application.dataPath, "Scripts/00_Core/ZombieManager.cs"));
        string spawningPath = Path.GetFullPath(Path.Combine(Application.dataPath, "Scripts/00_Core/ZombieManager.Spawning.cs"));
        string adapterPath = Path.GetFullPath(Path.Combine(Application.dataPath, "Scripts/00_Core/ZombieNetworkAdapter.cs"));
        string managerSource = File.ReadAllText(managerPath);
        string spawningSource = File.ReadAllText(spawningPath);
        string adapterSource = File.ReadAllText(adapterPath);

        Require(managerSource.Contains("public partial class ZombieManager : MonoBehaviour") &&
            spawningSource.Contains("public partial class ZombieManager") &&
            spawningSource.Contains("ZombieNetworkAdapter.SendSpawn("),
            "ZombieManager.ServerSendZombie must remain a compatibility facade to ZombieNetworkAdapter.");
        Require(spawningSource.Contains("GameManager.Instance,") && spawningSource.Contains("LV.Instance,") &&
            spawningSource.Contains("PvPSelector.Instance,") && spawningSource.Contains("OnlineNetworkServer.Instance,"),
            "ZombieManager must pass the current network/game context into ZombieNetworkAdapter.");
        Require(!adapterSource.Contains("GameManager.Instance") && !adapterSource.Contains("LV.Instance") &&
            !adapterSource.Contains("PvPSelector.Instance") && !adapterSource.Contains("OnlineNetworkServer.Instance"),
            "ZombieNetworkAdapter must not resolve global singletons.");
        Require(adapterSource.Contains("level.CurrLVType == LVType.PvP") &&
            adapterSource.Contains("!pvpSelector.IsSameTeam(zombie.PlacePlayer)") &&
            adapterSource.Contains("0f - spawn.SpawnPos.x"),
            "ZombieNetworkAdapter must preserve PvP team mirroring.");
        Require(adapterSource.Contains("for (int i = 0; i < zombie.OnlineIdNum; i++)") &&
            adapterSource.Contains("spawn.OnlineId = server.ItemId") &&
            adapterSource.Contains("zombie.OnlineId = spawn.OnlineId"),
            "ZombieNetworkAdapter must preserve composite zombie ID reservation.");
        Require(adapterSource.Contains("spawn.SpCode = spawnCode") &&
            adapterSource.Contains("spawn.PlacePlayer = zombie.PlacePlayer") &&
            adapterSource.Contains("spawn.Type = zombieType") &&
            adapterSource.Contains("spawn.UpdateLine = updateLine") &&
            adapterSource.Contains("server.SpawnZombie(spawn)") &&
            adapterSource.Contains("zombie.ServerInitInfo()"),
            "ZombieNetworkAdapter must preserve the complete spawn packet and post-send initialization.");

        MethodInfo send = typeof(ZombieNetworkAdapter).GetMethod("SendSpawn", BindingFlags.Public | BindingFlags.Static);
        Require(send != null && send.ReturnType == typeof(void),
            "ZombieNetworkAdapter.SendSpawn public contract is missing.");
        ZombieNetworkAdapter.SendSpawn(null, null, null, null, null, ZombieType.NormalZombie, Vector2.zero, 0, null);

        Debug.Log("[ZombieNetworkAdapterMigration] PASS: manager facade, singleton-free context, PvP mirroring, composite IDs and packet fields.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
