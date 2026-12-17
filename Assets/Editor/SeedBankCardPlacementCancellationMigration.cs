using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class SeedBankCardPlacementCancellationMigration
{
    private const string ScenePath = "Assets/Scenes/level0.unity";

    private sealed class FakeContext : ISeedBankCardPlacementCancellationContext, ISeedBankResourceAnchorContext
    {
        public bool WasCancelled { get; private set; }
        public bool LastCancelSelection { get; private set; }
        public Transform SunAnchor { get; set; }
        public Transform MoonAnchor { get; set; }

        public void CancelAllCardPlacement(bool cancelSelection)
        {
            WasCancelled = true;
            LastCancelSelection = cancelSelection;
        }
    }

    public static void ValidateCurrentProject()
    {
        Scene scene = SceneManager.GetSceneByPath(ScenePath);
        bool closeAfterValidation = false;
        if (!scene.IsValid() || !scene.isLoaded)
        {
            bool hasOtherLoadedScene = false;
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene loaded = SceneManager.GetSceneAt(i);
                if (loaded.IsValid() && loaded.isLoaded && loaded.path != ScenePath)
                {
                    hasOtherLoadedScene = true;
                    break;
                }
            }

            scene = EditorSceneManager.OpenScene(
                ScenePath,
                hasOtherLoadedScene ? OpenSceneMode.Additive : OpenSceneMode.Single);
            closeAfterValidation = hasOtherLoadedScene;
        }

        try
        {
            SeedBank[] seedBanks = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<SeedBank>(true))
                .ToArray();
            Shovel[] shovels = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<Shovel>(true))
                .ToArray();
            ReConnect[] reconnects = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<ReConnect>(true))
                .ToArray();

            Require(seedBanks.Length == 1 && seedBanks[0] != null &&
                seedBanks[0] is ISeedBankCardPlacementCancellationContext,
                "Expected exactly one SeedBank cancellation-context provider.");
            Require(shovels.Length == 1 && shovels[0] != null,
                "Expected exactly one Shovel consumer.");
            Require(reconnects.Length == 2,
                "Expected the active ReConnect panel and its inactive HostPassword copy.");

            RequireLocalFileId(GlobalObjectId.GetGlobalObjectIdSlow(seedBanks[0]).ToString(), 5673, "SeedBank");
            RequireLocalFileId(GlobalObjectId.GetGlobalObjectIdSlow(seedBanks[0].gameObject).ToString(), 821, "SeedBank GameObject");
            RequireLocalFileId(GlobalObjectId.GetGlobalObjectIdSlow(shovels[0]).ToString(), 4912, "Shovel");
            RequireLocalFileId(GlobalObjectId.GetGlobalObjectIdSlow(shovels[0].gameObject).ToString(), 44, "Shovel GameObject");

            ReConnect activeReconnect = reconnects.SingleOrDefault(item => item.gameObject.activeInHierarchy);
            ReConnect inactiveReconnect = reconnects.SingleOrDefault(item => !item.gameObject.activeInHierarchy);
            Require(activeReconnect != null && inactiveReconnect != null,
                "Expected one active ReConnect panel and one inactive HostPassword copy.");
            RequireLocalFileId(GlobalObjectId.GetGlobalObjectIdSlow(activeReconnect).ToString(), 6263, "active ReConnect");
            RequireLocalFileId(GlobalObjectId.GetGlobalObjectIdSlow(inactiveReconnect).ToString(), 5271, "inactive HostPassword ReConnect");

            ValidateRegistryIdentity();
            ValidateResourceAnchorRegistryIdentity();
            Debug.Log("SeedBank placement cancellation registry: PASS");
            Debug.Log("SeedBank resource anchor registry: PASS");
        }
        finally
        {
            if (closeAfterValidation && scene.IsValid() && scene.isLoaded)
                EditorSceneManager.CloseScene(scene, true);
        }
    }

    private static void ValidateRegistryIdentity()
    {
        ISeedBankCardPlacementCancellationContext previous = SeedBankCardPlacementCancellationRegistry.Current;
        FakeContext first = new FakeContext();
        FakeContext second = new FakeContext();
        try
        {
            SeedBankCardPlacementCancellationRegistry.Register(first);
            Require(ReferenceEquals(SeedBankCardPlacementCancellationRegistry.Current, first),
                "SeedBank cancellation registry did not register the first context.");
            SeedBankCardPlacementCancellationRegistry.Register(second);
            Require(ReferenceEquals(SeedBankCardPlacementCancellationRegistry.Current, second),
                "SeedBank cancellation registry did not replace the current context.");
            SeedBankCardPlacementCancellationRegistry.Unregister(first);
            Require(ReferenceEquals(SeedBankCardPlacementCancellationRegistry.Current, second),
                "An old SeedBank context cleared a newer registration.");
            second.CancelAllCardPlacement(true);
            Require(second.WasCancelled && second.LastCancelSelection,
                "SeedBank cancellation command did not preserve cancelSelection=true.");
            SeedBankCardPlacementCancellationRegistry.Unregister(second);
            Require(SeedBankCardPlacementCancellationRegistry.Current == null,
                "SeedBank cancellation registry did not clear its owner by identity.");
        }
        finally
        {
            SeedBankCardPlacementCancellationRegistry.Unregister(first);
            SeedBankCardPlacementCancellationRegistry.Unregister(second);
            if (previous != null)
                SeedBankCardPlacementCancellationRegistry.Register(previous);
        }
    }

    private static void ValidateResourceAnchorRegistryIdentity()
    {
        ISeedBankResourceAnchorContext previous = SeedBankResourceAnchorRegistry.Current;
        GameObject sunAnchor = new GameObject("SeedBankAuditSunAnchor");
        GameObject moonAnchor = new GameObject("SeedBankAuditMoonAnchor");
        FakeContext first = new FakeContext();
        FakeContext second = new FakeContext
        {
            SunAnchor = sunAnchor.transform,
            MoonAnchor = moonAnchor.transform
        };

        try
        {
            SeedBankResourceAnchorRegistry.Register(first);
            Require(ReferenceEquals(SeedBankResourceAnchorRegistry.Current, first),
                "SeedBank resource anchor registry did not register the first context.");
            SeedBankResourceAnchorRegistry.Register(second);
            Require(ReferenceEquals(SeedBankResourceAnchorRegistry.Current, second),
                "SeedBank resource anchor registry did not replace the current context.");
            SeedBankResourceAnchorRegistry.Unregister(first);
            Require(ReferenceEquals(SeedBankResourceAnchorRegistry.Current, second),
                "An old SeedBank resource context cleared a newer registration.");
            Require(SeedBankResourceAnchorRegistry.Current.SunAnchor == sunAnchor.transform &&
                SeedBankResourceAnchorRegistry.Current.MoonAnchor == moonAnchor.transform,
                "SeedBank resource anchor registry did not preserve both anchor transforms.");
            SeedBankResourceAnchorRegistry.Unregister(second);
            Require(SeedBankResourceAnchorRegistry.Current == null,
                "SeedBank resource anchor registry did not clear its owner by identity.");
        }
        finally
        {
            SeedBankResourceAnchorRegistry.Unregister(first);
            SeedBankResourceAnchorRegistry.Unregister(second);
            if (previous != null)
                SeedBankResourceAnchorRegistry.Register(previous);
            UnityEngine.Object.DestroyImmediate(sunAnchor);
            UnityEngine.Object.DestroyImmediate(moonAnchor);
        }
    }

    private static void RequireLocalFileId(string globalObjectId, long expected, string label)
    {
        string suffix = "-" + expected + "-0";
        if (string.IsNullOrEmpty(globalObjectId) || !globalObjectId.EndsWith(suffix, StringComparison.Ordinal))
            throw new InvalidOperationException(label + " GlobalObjectId changed: " + globalObjectId);
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
