using System;
using System.IO;
using System.Reflection;
using UnityEngine;

public static class ZombieFactoryMigration
{
    public static void ValidateCurrentProject()
    {
        string managerPath = Path.GetFullPath(Path.Combine(Application.dataPath, "Scripts/00_Core/ZombieManager.cs"));
        string spawningPath = Path.GetFullPath(Path.Combine(Application.dataPath, "Scripts/00_Core/ZombieManager.Spawning.cs"));
        string factoryPath = Path.GetFullPath(Path.Combine(Application.dataPath, "Scripts/00_Core/ZombieFactory.cs"));
        string managerSource = File.ReadAllText(managerPath);
        string spawningSource = File.ReadAllText(spawningPath);
        string managerFacadeSource = managerSource + spawningSource;
        string factorySource = File.ReadAllText(factoryPath);

        Require(managerSource.Contains("public partial class ZombieManager : MonoBehaviour") &&
            spawningSource.Contains("public partial class ZombieManager"),
            "ZombieManager must retain one MonoBehaviour identity across its partial source files.");
        Require(spawningSource.Contains("return ZombieFactory.Create("),
            "ZombieManager.GetSummonZombie must remain a compatibility facade to ZombieFactory.");
        Require(spawningSource.Split(new[] { "ZombieFactory.CreateFromPrefab(PoolManager.Instance, prefab)" }, StringSplitOptions.None).Length - 1 == 2,
            "Both ZombieManager.CreateOneZombie overloads must share the prefab factory path.");
        Require(managerFacadeSource.Contains("GameManager.Instance,") &&
            managerFacadeSource.Contains("LVManager.Instance,") &&
            managerFacadeSource.Contains("MapManager.Instance,") &&
            managerFacadeSource.Contains("PoolManager.Instance,") &&
            managerFacadeSource.Contains("RuntimeObjectsRoot,"),
            "ZombieManager must pass the existing runtime dependencies and parent to ZombieFactory.");
        Require(factorySource.Contains("ZombieCatalog.GetPrefab(gameManager.GameConf, Type)") &&
            factorySource.Contains("ZombieCatalog.GetComponentType(Type)"),
            "ZombieFactory must use the validated zombie catalog mappings.");
        Require(factorySource.Contains("zombieBase.SummonInit()") &&
            factorySource.Contains("zombieBase.PlacePlayer = null") &&
            factorySource.Contains("zombieBase.zombieType = Type") &&
            factorySource.Contains("zombieBase.transform.SetParent(runtimeObjectsRoot)"),
            "ZombieFactory must preserve final pooled-instance initialization and parenting.");
        Require(factorySource.Contains("poolManager.GetRuntimeObj(prefab)") &&
            factorySource.Contains("zombieObject.GetComponent<ZombieBase>()"),
            "ZombieFactory.CreateFromPrefab must preserve pooled acquisition and ZombieBase validation.");
        Require(!factorySource.Contains("GameManager.Instance") &&
            !factorySource.Contains("LVManager.Instance") &&
            !factorySource.Contains("MapManager.Instance") &&
            !factorySource.Contains("PoolManager.Instance"),
            "ZombieFactory must use the supplied dependencies instead of global singletons.");

        MethodInfo create = typeof(ZombieFactory).GetMethod("Create", BindingFlags.Public | BindingFlags.Static);
        Require(create != null && create.ReturnType == typeof(ZombieBase),
            "ZombieFactory.Create must expose the ZombieBase result contract.");

        int updateLine = 17;
        ZombieBase missingDependencies = ZombieFactory.Create(
            null, null, null, null, null, ZombieType.NormalZombie, Vector2.zero, false, ref updateLine);
        Require(missingDependencies == null && updateLine == 17,
            "Missing factory dependencies must fail closed without mutating the update line.");
        Require(ZombieFactory.CreateFromPrefab(null, null) == null,
            "Missing prefab-factory dependencies must fail closed.");

        Debug.Log("[ZombieFactoryMigration] PASS: manager facade, catalog mappings, singleton-free dependencies, pooled initialization and fail-closed fixture.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
