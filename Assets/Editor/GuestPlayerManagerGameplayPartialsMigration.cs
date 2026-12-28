using System;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEngine;

namespace Pavo.EditorAudit
{
    public static class GuestPlayerManagerGameplayPartialsMigration
    {
        private static readonly string[] PlacementMethods = { "OnPlayerConfirm", "PlaceGuestPlant" };
        private static readonly string[] CollectionMethods = { "CollectObjectsForPlayer" };

        public static void ValidateCurrentProject()
        {
            string folder = Path.Combine(Application.dataPath, "Scripts/03_Multiplayer/local");
            string mainSource = File.ReadAllText(Path.Combine(folder, "GuestPlayerManager.cs"));
            string placementSource = File.ReadAllText(Path.Combine(folder, "GuestPlayerManager.Placement.cs"));
            string collectionSource = File.ReadAllText(Path.Combine(folder, "GuestPlayerManager.Collection.cs"));

            Require(mainSource.Contains("public partial class GuestPlayerManager : MonoBehaviour") &&
                placementSource.Contains("public partial class GuestPlayerManager") &&
                collectionSource.Contains("public partial class GuestPlayerManager") &&
                typeof(GuestPlayerManager).IsSubclassOf(typeof(MonoBehaviour)),
                "Guest gameplay partials must preserve the original GuestPlayerManager component identity.");

            ValidateMethods(mainSource, placementSource, PlacementMethods);
            ValidateMethods(mainSource, collectionSource, CollectionMethods);

            Require(mainSource.Contains("private void Update()") &&
                mainSource.Contains("CollectObjectsForPlayer(") &&
                mainSource.Contains("GetCellSize(") &&
                mainSource.Contains("[NonSerialized] private IGuestPlayerSeedBankContext seedBankContext") &&
                mainSource.Contains("beltCardSet") &&
                mainSource.Contains("collectColliderBuffer"),
                "Update orchestration, seed-bank context and collection state must remain on the original manager.");

            Require(placementSource.Contains("ConfirmRequested?.Invoke(") &&
                placementSource.Contains("PlaceGuestPlant(") &&
                placementSource.Contains("seedBankContext.CheckPlant(") &&
                placementSource.Contains("seedBankContext.PlantConfirm(") &&
                placementSource.Contains("seedBankContext.RemoveDropCard(") &&
                placementSource.Contains("card.isImitater") &&
                placementSource.Contains("beltCardSet.Remove(") &&
                placementSource.Contains("player.ClearSelectedCard()") &&
                placementSource.Contains("card.CanPlace = false"),
                "Guest placement must preserve validation, context confirmation, imitater code and conveyor cleanup.");

            Require(collectionSource.Contains("Physics.OverlapSphereNonAlloc(") &&
                collectionSource.Contains("includeTriggerColliders") &&
                collectionSource.Contains("collectRadius") &&
                collectionSource.Contains("sun.CanGet") &&
                collectionSource.Contains("sun.CollectSun()") &&
                collectionSource.Contains("coin.OnMouseDown()") &&
                Regex.IsMatch(collectionSource, @"collectColliderBuffer\[i\]\s*=\s*null\s*;"),
                "Guest collection must preserve non-alloc overlap, trigger policy, sun/coin dispatch and buffer clearing.");

            Debug.Log("[GuestPlayerManagerGameplayPartialsMigration] PASS: guest placement and object collection moved to partials; SeedBank context, conveyor cleanup, non-alloc collection and original component identity remain intact.");
        }

        private static void ValidateMethods(string mainSource, string partialSource, string[] methods)
        {
            MethodInfo[] compiled = typeof(GuestPlayerManager).GetMethods(
                BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            for (int i = 0; i < methods.Length; i++)
            {
                string name = methods[i];
                string pattern = @"(?m)^\s*(?:public|private|protected|internal)\s+[^\n]*\b" +
                    Regex.Escape(name) + @"\s*\(";
                Require(!Regex.IsMatch(mainSource, pattern),
                    "GuestPlayerManager.cs still declares moved gameplay method " + name + ".");
                Require(Regex.Matches(partialSource, pattern).Count == 1,
                    "GuestPlayerManager gameplay partial must declare " + name + " exactly once.");

                int count = 0;
                for (int j = 0; j < compiled.Length; j++)
                    if (compiled[j].Name == name)
                        count++;
                Require(count == 1, "Compiled GuestPlayerManager must expose exactly one " + name + ".");
            }
        }

        private static void Require(bool condition, string message)
        {
            if (!condition)
                throw new InvalidOperationException(message);
        }
    }
}
