using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public static class ZombieRegistryServiceMigration
{
    public static void ValidateCurrentProject()
    {
        string path = Path.GetFullPath(Path.Combine(Application.dataPath, "Scripts/00_Core/ZombieManager.cs"));
        string source = File.ReadAllText(path);
        Require(source.Contains("ZombieRegistryService.Register(zombies, zombie)"),
            "ZombieManager.AddZombie must delegate membership registration.");
        Require(source.Contains("ZombieRegistryService.Remove(zombies, hypnoZombies, zombie)"),
            "ZombieManager.RemoveZombie must delegate membership removal.");
        Require(source.Contains("ZombieRegistryService.ToggleHypno(zombies, hypnoZombies, zombie)"),
            "ZombieManager.ZombieHypno must delegate active/hypno transfer.");
        Require(source.Contains("private List<ZombieBase> zombies = new List<ZombieBase>();") &&
            source.Contains("private List<ZombieBase> hypnoZombies = new List<ZombieBase>();"),
            "ZombieManager must retain both serialized collection owners.");

        List<GameObject> objects = new List<GameObject>();
        try
        {
            ZombieBase first = CreateZombie("ZombieRegistry-First", objects);
            ZombieBase second = CreateZombie("ZombieRegistry-Second", objects);
            List<ZombieBase> active = new List<ZombieBase>();
            List<ZombieBase> hypno = new List<ZombieBase>();

            Require(!ZombieRegistryService.Register(active, null), "Null zombies must not register.");
            Require(ZombieRegistryService.Register(active, first), "First zombie should register.");
            Require(ZombieRegistryService.Register(active, second), "Second zombie should register.");
            Require(!ZombieRegistryService.Register(active, first), "Duplicate zombie should not register twice.");
            Require(active.Count == 2 && active[0] == first && active[1] == second,
                "Registration must preserve insertion order.");

            Require(ZombieRegistryService.ToggleHypno(active, hypno, first) == ZombieRegistryService.HypnoResult.MovedToHypno,
                "Active zombie should move to hypno registry.");
            Require(active.Count == 1 && active[0] == second && hypno.Count == 1 && hypno[0] == first,
                "Hypno transfer must preserve the other active zombie and insertion order.");

            Require(ZombieRegistryService.ToggleHypno(active, hypno, first) == ZombieRegistryService.HypnoResult.RestoredToActive,
                "Hypnotized zombie should restore to the active registry.");
            Require(active.Count == 2 && active[1] == first && hypno.Count == 0,
                "Restoring a zombie must append it to the active registry.");
            Require(ZombieRegistryService.ToggleHypno(active, hypno, first) == ZombieRegistryService.HypnoResult.MovedToHypno,
                "Restored zombie should be eligible to move to hypno again.");

            first.isHypno = true;
            Require(ZombieRegistryService.Remove(active, hypno, first) == ZombieRegistryService.RemovalResult.RemovedHypnotized,
                "Hypnotized zombie removal must target the hypno registry.");
            Require(hypno.Count == 0 && active.Count == 1,
                "Hypnotized removal must not alter active membership.");

            second.isHypno = false;
            Require(ZombieRegistryService.Remove(active, hypno, second) == ZombieRegistryService.RemovalResult.RemovedActive,
                "Active zombie removal must report the active collection.");
            Require(active.Count == 0, "Active zombie should be removed.");
            Require(ZombieRegistryService.Remove(active, hypno, second) == ZombieRegistryService.RemovalResult.None,
                "Removing an absent zombie should report no change.");

        }
        finally
        {
            for (int i = objects.Count - 1; i >= 0; i--)
                if (objects[i] != null)
                    UnityEngine.Object.DestroyImmediate(objects[i]);
        }

        Debug.Log("[ZombieRegistryServiceMigration] PASS: registration, duplicates, order, active/hypno transfer and removal fixtures.");
    }

    private static ZombieBase CreateZombie(string name, List<GameObject> objects)
    {
        GameObject gameObject = new GameObject(name);
        gameObject.SetActive(false);
        objects.Add(gameObject);
        return gameObject.AddComponent<Zombie>();
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
