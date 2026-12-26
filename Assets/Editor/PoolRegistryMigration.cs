using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;

public static class PoolRegistryMigration
{
    public static void ValidateCurrentProject()
    {
        string managerPath = Path.Combine(Application.dataPath, "Scripts/01_Gameplay/World/PoolManager.cs");
        string managerSource = File.ReadAllText(managerPath);
        string registrySource = File.ReadAllText(Path.Combine(Application.dataPath, "Scripts/01_Gameplay/World/PoolRegistry.cs"));

        Require(managerSource.Contains("private readonly PoolRegistry poolRegistry;") &&
            managerSource.Contains("public Dictionary<GameObject, List<GameObject>> poolDataDic;") &&
            managerSource.Contains("poolDataDic = poolRegistry.PoolData;"),
            "PoolManager must retain its public dictionary compatibility field while delegating ownership to PoolRegistry.");
        Require(managerSource.Contains("return poolRegistry.GetObj(prefab, activeParent);") &&
            managerSource.Contains("poolRegistry.PushObj(prefab, obj);") &&
            managerSource.Contains("poolRegistry.ClearPool();"),
            "PoolManager must remain a compatibility facade for all pool lifecycle operations.");
        Require(registrySource.Contains("pendingPush.Contains(obj) || pooledInstances.Contains(obj)") &&
            registrySource.Contains("pooledObjects[lastIndex]") &&
            registrySource.Contains("PerformanceMode.ApplyTo(instanceObject)"),
            "PoolRegistry must preserve re-entrancy guards, LIFO retrieval and performance-mode application.");

        ValidateRuntimeFixtures();
        Debug.Log("[PoolRegistryMigration] PASS: facade compatibility, prefab identity, LIFO, duplicate returns, destroyed entries, scene parenting and clear.");
    }

    private static void ValidateRuntimeFixtures()
    {
        PoolRegistry registry = new PoolRegistry();
        GameObject prefab = new GameObject("PoolRegistryFixturePrefab");
        GameObject sameNamePrefab = new GameObject("PoolRegistryFixturePrefab");
        GameObject parent = new GameObject("PoolRegistryFixtureParent");
        List<GameObject> ownedObjects = new List<GameObject>();

        try
        {
            GameObject first = registry.GetObj(prefab);
            GameObject second = registry.GetObj(prefab);
            GameObject third = registry.GetObj(prefab);
            ownedObjects.Add(first);
            ownedObjects.Add(second);
            ownedObjects.Add(third);
            Require(first != null && second != null && third != null,
                "PoolRegistry must instantiate a fresh object when no pooled entry exists.");

            registry.PushObj(prefab, first);
            registry.PushObj(prefab, second);
            registry.PushObj(prefab, third);
            registry.PushObj(prefab, third);
            Require(registry.PoolData.TryGetValue(prefab, out List<GameObject> pooled) && pooled.Count == 3,
                "Duplicate returns must not create duplicate pool entries.");

            GameObject lastIn = registry.GetObj(prefab);
            GameObject secondIn = registry.GetObj(prefab);
            GameObject firstIn = registry.GetObj(prefab);
            Require(lastIn == third && secondIn == second && firstIn == first,
                "PoolRegistry must retain last-in-first-out retrieval.");

            registry.PushObj(prefab, lastIn);
            UnityEngine.Object.DestroyImmediate(lastIn);
            GameObject recovered = registry.GetObj(prefab);
            ownedObjects.Add(recovered);
            Require(recovered != null && recovered != secondIn && recovered != firstIn,
                "Destroyed pooled entries must be skipped and replaced with a fresh instance.");

            GameObject other = registry.GetObj(sameNamePrefab);
            ownedObjects.Add(other);
            registry.PushObj(sameNamePrefab, other);

            GameObject parented = registry.GetObj(prefab, parent.transform);
            ownedObjects.Add(parented);
            Require(parented != null && parented.activeSelf && parented.transform.parent == parent.transform,
                "A runtime object must be parented before it is returned active.");
            registry.PushObj(prefab, parented);
            Require(registry.PoolData.ContainsKey(prefab) && registry.PoolData.ContainsKey(sameNamePrefab) &&
                registry.PoolData[prefab].Count == 1 && registry.PoolData[sameNamePrefab].Count == 1,
                "Pool buckets must be keyed by prefab reference, not by name.");

            PoolManager facade = new PoolManager();
            GameObject facadeObject = facade.GetObj(prefab);
            Require(facadeObject != null, "PoolManager facade must delegate object acquisition.");
            facade.PushObj(prefab, facadeObject);
            Require(facade.poolDataDic.TryGetValue(prefab, out List<GameObject> facadePool) && facadePool.Count == 1,
                "PoolManager.poolDataDic must remain the exact live registry dictionary.");
            facade.ClearPool();

            foreach (KeyValuePair<GameObject, List<GameObject>> entry in registry.PoolData)
            {
                if (entry.Value == null) continue;
                for (int i = 0; i < entry.Value.Count; i++)
                {
                    if (entry.Value[i] != null)
                        UnityEngine.Object.DestroyImmediate(entry.Value[i]);
                }
            }
            registry.ClearPool();
            Require(registry.PoolData.Count == 0,
                "ClearPool must clear every prefab bucket and pooled-instance record.");
        }
        finally
        {
            registry.ClearPool();
            for (int i = 0; i < ownedObjects.Count; i++)
            {
                if (ownedObjects[i] != null)
                    UnityEngine.Object.DestroyImmediate(ownedObjects[i]);
            }
            if (prefab != null) UnityEngine.Object.DestroyImmediate(prefab);
            if (sameNamePrefab != null) UnityEngine.Object.DestroyImmediate(sameNamePrefab);
            if (parent != null) UnityEngine.Object.DestroyImmediate(parent);
        }
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
