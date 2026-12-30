using System;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEngine;

namespace Pavo.EditorAudit
{
    public static class GuestPlayerManagerRosterPartialsMigration
    {
        private static readonly string[] SlotConfigurationMethods =
        {
            "CreatePlayer1", "CreatePlayer2", "CreatePlayer3", "CreatePlayer4",
            "EnsureFourSlots", "ResetControlsToDefaults", "SetPlayerKeyboard",
            "SetPlayerGamepad", "SetPlayerMouse", "DisablePlayer", "ApplyKeyboardPreset",
            "GetSlot", "IsPlayer1MouseMode", "ResolveControls"
        };

        private static readonly string[] RosterMethods =
        {
            "BuildPlayers", "RemovePlayerFromSlot", "ProfilesMatch"
        };

        public static void ValidateCurrentProject()
        {
            string folder = Path.Combine(Application.dataPath, "Scripts/03_Multiplayer/local");
            string mainSource = File.ReadAllText(Path.Combine(folder, "GuestPlayerManager.cs"));
            string slotSource = File.ReadAllText(Path.Combine(folder, "GuestPlayerManager.SlotConfiguration.cs"));
            string rosterSource = File.ReadAllText(Path.Combine(folder, "GuestPlayerManager.PlayerRoster.cs"));

            Require(mainSource.Contains("public partial class GuestPlayerManager : MonoBehaviour") &&
                slotSource.Contains("public partial class GuestPlayerManager") &&
                rosterSource.Contains("public partial class GuestPlayerManager") &&
                typeof(GuestPlayerManager).IsSubclassOf(typeof(MonoBehaviour)),
                "Guest roster partials must preserve the original GuestPlayerManager component identity.");

            ValidateMethods(mainSource, slotSource, SlotConfigurationMethods);
            ValidateMethods(mainSource, rosterSource, RosterMethods);

            Require(mainSource.Contains("public List<Slot> slots = new List<Slot>") &&
                mainSource.Contains("CreatePlayer1()") &&
                mainSource.Contains("CreatePlayer2()") &&
                mainSource.Contains("CreatePlayer3()") &&
                mainSource.Contains("CreatePlayer4()") &&
                mainSource.Contains("private void Awake()") &&
                mainSource.Contains("EnsureFourSlots();") &&
                mainSource.Contains("BuildPlayers();") &&
                mainSource.Contains("private void Update()"),
                "Serialized slot list defaults and original Awake/Update orchestration must remain on the manager.");

            Require(slotSource.Contains("\"Jugador 1\"") &&
                slotSource.Contains("\"Jugador 2\"") &&
                slotSource.Contains("\"Jugador 3\"") &&
                slotSource.Contains("\"Jugador 4\"") &&
                slotSource.Contains("slot.controls.SetMouse()") &&
                slotSource.Contains("slot.controls.SetWASD()") &&
                slotSource.Contains("slot.controls.SetArrows()") &&
                slotSource.Contains("slot.controls.SetGamepad(1)") &&
                slotSource.Contains("GuestControlMode.Disabled") &&
                slotSource.Contains("assignedGamepadSlots.Clear()"),
                "Default slot profiles, control modes and assignment reset behavior must remain intact.");

            Require(rosterSource.Contains("GuestInput.Create(profile)") &&
                rosterSource.Contains("player.ConfirmRequested +=") &&
                rosterSource.Contains("playersBySlot[i] = player") &&
                rosterSource.Contains("playerProfilesBySlot[i] = profile.Clone()") &&
                rosterSource.Contains("Players.Clear()") &&
                rosterSource.Contains("Players.AddRange(rebuiltPlayers)") &&
                rosterSource.Contains("player.Destroy()"),
                "Roster rebuilding must preserve input creation, confirmation callback, profile identity and teardown order.");

            Debug.Log("[GuestPlayerManagerRosterPartialsMigration] PASS: fourteen slot-configuration methods and three roster lifecycle methods moved to partials; serialized slot defaults, public APIs and original component identity remain intact.");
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
                    "GuestPlayerManager.cs still declares moved roster method " + name + ".");
                Require(Regex.Matches(partialSource, pattern).Count == 1,
                    "GuestPlayerManager roster partial must declare " + name + " exactly once.");

                int count = 0;
                for (int j = 0; j < compiled.Length; j++)
                    if (compiled[j].Name == name)
                        count++;
                Require(count == 1,
                    "Compiled GuestPlayerManager must expose exactly one " + name + ".");
            }
        }

        private static void Require(bool condition, string message)
        {
            if (!condition)
                throw new InvalidOperationException(message);
        }
    }
}
