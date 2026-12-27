using System;
using System.Collections;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using SocketSave;
using UnityEngine;

public static class SeedBankDropCardsPartialMigration
{
    private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    public static void ValidateCurrentProject()
    {
        string uiPath = Path.Combine(Application.dataPath, "Scripts/05_UI");
        string mainSource = File.ReadAllText(Path.Combine(uiPath, "SeedBank.cs"));
        string partialSource = File.ReadAllText(Path.Combine(uiPath, "SeedBank.DropCards.cs"));
        string presentationSource = File.ReadAllText(Path.Combine(uiPath, "SeedBank.Presentation.cs"));

        Require(mainSource.Contains("public partial class SeedBank : MonoBehaviour") &&
            partialSource.Contains("public partial class SeedBank"),
            "Drop-card partial must retain the original SeedBank MonoBehaviour identity.");
        Require(mainSource.Contains("private readonly DropCardRegistryService dropCards") &&
            mainSource.Contains("private readonly DropCardSpawnService dropCardSpawns"),
            "SeedBank must retain ownership of the existing drop-card service instances.");

        ValidateDeclaration(mainSource, partialSource, "AllDropBox", 1);
        ValidateDeclaration(mainSource, partialSource, "SynDropCard", 1);
        ValidateDeclaration(mainSource, partialSource, "RainCardSpawner", 1);
        ValidateDeclaration(mainSource, partialSource, "ClientSpawnCard", 1);
        ValidateDeclaration(mainSource, partialSource, "RemoveDropCard", 1);
        ValidateDeclaration(mainSource, partialSource, "SpawnDropCard", 2);
        ValidateDeclaration(mainSource, partialSource, "SpawnSkyCard", 2);
        ValidateDeclaration(mainSource, partialSource, "SpawnBeltCard", 1);

        Require(typeof(SeedBank).GetMethod("AllDropBox", Flags, null, new[] { typeof(bool) }, null) != null &&
            typeof(SeedBank).GetMethod("SynDropCard", Flags, null, new[] { typeof(SynItem) }, null) != null &&
            typeof(SeedBank).GetMethod("ClientSpawnCard", Flags, null, new[] { typeof(CardSpawn) }, null) != null &&
            typeof(SeedBank).GetMethod("RemoveDropCard", Flags, null, new[] { typeof(PlantCard) }, null) != null &&
            typeof(SeedBank).GetMethod("SpawnDropCard", Flags, null,
                new[] { typeof(PlantType), typeof(ZombieType), typeof(Vector2) }, null) != null &&
            typeof(SeedBank).GetMethod("SpawnDropCard", Flags, null,
                new[] { typeof(PlantType), typeof(ZombieType), typeof(Vector2), typeof(bool), typeof(float) }, null) != null &&
            typeof(SeedBank).GetMethod("SpawnSkyCard", Flags, null,
                new[] { typeof(PlantType), typeof(ZombieType) }, null) != null &&
            typeof(SeedBank).GetMethod("SpawnSkyCard", Flags, null,
                new[] { typeof(PlantType), typeof(ZombieType), typeof(Vector3) }, null) != null &&
            typeof(SeedBank).GetMethod("SpawnBeltCard", Flags, null,
                new[] { typeof(PlantType), typeof(ZombieType), typeof(bool) }, null) != null &&
            typeof(SeedBank).GetMethod("RainCardSpawner", Flags, null, Type.EmptyTypes, null)?.ReturnType == typeof(IEnumerator),
            "Compiled SeedBank drop-card facade signatures changed.");

        ValidateReceiverInterface();

        Require(partialSource.Contains("dropCards.SetCollidersEnabled(enable)") &&
            partialSource.Contains("dropCards.Synchronize(syn)") &&
            partialSource.Contains("dropCardSpawns.Receive(cardSpawn, this)") &&
            partialSource.Contains("dropCards.Remove(card)") &&
            partialSource.Contains("dropCards.Register(card)") &&
            partialSource.Contains("dropCardSpawns.CreateDropSpawn(") &&
            partialSource.Contains("dropCardSpawns.CreateSkySpawn(") &&
            partialSource.Contains("dropCardSpawns.CreateConveyorSpawn(") &&
            partialSource.Contains("AuxiliaryPresentation?.RemoveConveyorCard(card)"),
            "Drop-card partial no longer delegates lifecycle and wire payloads to their existing services.");

        Require(presentationSource.Contains("StartCoroutine(RainCardSpawner())") &&
            mainSource.Contains("IPlantCardSeedBankContext.SetDropCardCollidersEnabled(bool enabled) => AllDropBox(enabled)") &&
            mainSource.Contains("ISeedBankNetworkContext.ClientSpawnCard(CardSpawn cardSpawn) => ClientSpawnCard(cardSpawn)"),
            "SeedBank callers and context bridges must continue to route through the partial facade.");

        Debug.Log("[SeedBankDropCardsPartialMigration] PASS: 13 drop-card declarations, compiled API overloads, receiver interface and service delegation remain intact.");
    }

    private static void ValidateDeclaration(string mainSource, string partialSource, string method, int expectedCount)
    {
        string pattern = @"(?m)^\s*(?:public|private)\s+[^\n]*\b" +
            Regex.Escape(method) + @"\s*\(";
        Require(Regex.Matches(mainSource, pattern).Count == 0,
            "SeedBank.cs still declares drop-card method " + method + ".");
        Require(Regex.Matches(partialSource, pattern).Count == expectedCount,
            "SeedBank.DropCards.cs must contain exactly " + expectedCount + " declarations of " + method + ".");
    }

    private static void ValidateReceiverInterface()
    {
        InterfaceMapping mapping = typeof(SeedBank).GetInterfaceMap(typeof(IDropCardSpawnReceiver));
        string[] expected = { "SpawnReplicatedDrop", "SpawnReplicatedSky", "SpawnReplicatedConveyor" };
        for (int i = 0; i < expected.Length; i++)
        {
            int matches = 0;
            for (int j = 0; j < mapping.InterfaceMethods.Length; j++)
            {
                if (mapping.InterfaceMethods[j].Name != expected[i])
                    continue;
                if (mapping.TargetMethods[j] == null || mapping.TargetMethods[j].DeclaringType != typeof(SeedBank))
                    throw new InvalidOperationException("SeedBank receiver target changed for " + expected[i] + ".");
                matches++;
            }
            Require(matches == 1, "SeedBank receiver interface must map exactly one " + expected[i] + " target.");
        }
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
