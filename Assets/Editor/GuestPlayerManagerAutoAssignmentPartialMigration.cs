using System;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEngine;

namespace Pavo.EditorAudit
{
    public static class GuestPlayerManagerAutoAssignmentPartialMigration
    {
        private static readonly string[] Methods =
        {
            "UpdateAutoAssignment", "CleanupAssignments", "IsGuestSlotActive",
            "FindFreeGuestSlot", "ActivateKeyboardAssignment", "DeactivateKeyboardAssignment",
            "IsAssignedGamepad", "DeactivateSlot"
        };

        public static void ValidateCurrentProject()
        {
            string folder = Path.Combine(Application.dataPath, "Scripts/03_Multiplayer/local");
            string mainSource = File.ReadAllText(Path.Combine(folder, "GuestPlayerManager.cs"));
            string partialSource = File.ReadAllText(Path.Combine(folder, "GuestPlayerManager.AutoAssignment.cs"));

            Require(mainSource.Contains("public partial class GuestPlayerManager : MonoBehaviour") &&
                partialSource.Contains("public partial class GuestPlayerManager") &&
                typeof(GuestPlayerManager).IsSubclassOf(typeof(MonoBehaviour)),
                "Auto-assignment extraction must preserve the original GuestPlayerManager MonoBehaviour identity.");

            MethodInfo[] compiled = typeof(GuestPlayerManager).GetMethods(
                BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            for (int i = 0; i < Methods.Length; i++)
            {
                string methodName = Methods[i];
                string pattern = @"(?m)^\s*(?:public|private|protected|internal)\s+[^\n]*\b" +
                    Regex.Escape(methodName) + @"\s*\(";
                Require(!Regex.IsMatch(mainSource, pattern),
                    "GuestPlayerManager.cs still declares auto-assignment method " + methodName + ".");
                Require(Regex.Matches(partialSource, pattern).Count == 1,
                    "GuestPlayerManager.AutoAssignment.cs must declare " + methodName + " exactly once.");

                int count = 0;
                for (int j = 0; j < compiled.Length; j++)
                    if (compiled[j].Name == methodName)
                        count++;
                Require(count == 1,
                    "Compiled GuestPlayerManager must expose exactly one " + methodName + ".");
            }

            Require(mainSource.Contains("private int assignedWasdSlot = -1;") &&
                mainSource.Contains("private int assignedArrowsSlot = -1;") &&
                mainSource.Contains("private readonly Dictionary<string, int> assignedGamepadSlots") &&
                mainSource.Contains("public bool autoAssignGuests = true;") &&
                mainSource.Contains("UpdateAutoAssignment();"),
                "Auto-assignment runtime state, inspector settings and Update integration must remain intact.");

            Require(partialSource.Contains("CleanupAssignments();") &&
                partialSource.Contains("InputCompat.GetKeyDown(wasdBinding.activateKey)") &&
                partialSource.Contains("InputCompat.GetKeyDown(arrowsBinding.activateKey)") &&
                partialSource.Contains("GamepadGuestInput.Pads") &&
                partialSource.Contains("GamepadGuestInput.PadId(pad)") &&
                partialSource.Contains("GamepadGuestInput.SelectButtonPressed(pad)") &&
                partialSource.Contains("GamepadGuestInput.StartButtonPressed(pad)") &&
                partialSource.Contains("slot.controls.SetWASD()") &&
                partialSource.Contains("slot.controls.SetArrows()") &&
                partialSource.Contains("slot.controls.SetGamepad(") &&
                partialSource.Contains("assignedGamepadSlots.Remove(id)") &&
                partialSource.Contains("BuildPlayers();"),
                "Keyboard/gamepad join, disconnect cleanup, slot activation and player rebuild behavior must remain intact.");

            Debug.Log("[GuestPlayerManagerAutoAssignmentPartialMigration] PASS: eight keyboard/gamepad auto-assignment methods moved to a partial; serialized settings, runtime slot state, Update integration and compiled component identity remain intact.");
        }

        private static void Require(bool condition, string message)
        {
            if (!condition)
                throw new InvalidOperationException(message);
        }
    }
}
