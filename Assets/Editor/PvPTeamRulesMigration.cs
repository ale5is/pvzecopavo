using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

public static class PvPTeamRulesMigration
{
    public static void ValidateCurrentProject()
    {
        Require(!typeof(MonoBehaviour).IsAssignableFrom(typeof(PvPTeamRules)), "PvPTeamRules must remain a pure non-Unity service.");
        Require(typeof(PvPTeamRules).IsAbstract && typeof(PvPTeamRules).IsSealed, "PvPTeamRules must remain static.");
        Require(typeof(PvPTeamRules).GetMethod("GetSeedBankType", BindingFlags.Public | BindingFlags.Static) != null &&
                typeof(PvPTeamRules).GetMethod("AreSameTeam", BindingFlags.Public | BindingFlags.Static) != null &&
                typeof(PvPTeamRules).GetMethod("TryJoinTeam", BindingFlags.Public | BindingFlags.Static) != null,
            "PvPTeamRules must expose mode, membership and join-capacity rules.");

        string selectorPath = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "Scripts/03_Multiplayer/PvPSelector.cs"));
        string selector = System.IO.File.ReadAllText(selectorPath);
        Require(selector.Contains("PvPTeamRules.GetSeedBankType(CurrMode, LocalIsRedTeam)"), "PvPSelector must preserve its public seed-bank mode facade.");
        Require(selector.Contains("PvPTeamRules.AreSameTeam("), "PvPSelector must preserve its public two-player team comparison facade.");
        Require(selector.Contains("PvPTeamRules.TryJoinTeam(playerName, RedTeamNames, BlueTeamNames)"), "Red team joins must preserve the pure capacity/move rule.");
        Require(selector.Contains("PvPTeamRules.TryJoinTeam(playerName, BlueTeamNames, RedTeamNames)"), "Blue team joins must preserve the pure capacity/move rule.");
        Require(selector.Contains("public bool IsSameTeam(string PlayerName)"), "The spectator/host-aware one-player team resolver must remain on PvPSelector.");
        Require(selector.Contains("public List<string> RedTeamNames") && selector.Contains("public List<string> BlueTeamNames"),
            "Serialized team lists must remain on the original PvPSelector component.");

        foreach (PvPMode mode in Enum.GetValues(typeof(PvPMode)))
            foreach (bool isRed in new[] { false, true })
                Require(PvPTeamRules.GetSeedBankType(mode, isRed) == LegacySeedBankType(mode, isRed),
                    "Seed-bank mode mapping changed for " + mode + ".");

        string[] names = { "redA", "redB", "blueA", "blueB", "none" };
        for (int redMask = 0; redMask < 32; redMask++)
            for (int blueMask = 0; blueMask < 32; blueMask++)
            {
                List<string> red = BuildNames(names, redMask);
                List<string> blue = BuildNames(names, blueMask);
                foreach (string first in names)
                    foreach (string second in names)
                        Require(PvPTeamRules.AreSameTeam(first, second, red, blue) == LegacySameTeam(first, second, red, blue),
                            "Two-player team membership changed for " + first + " / " + second + ".");
            }

        for (int count = 0; count <= 4; count++)
        {
            List<string> target = new List<string>();
            for (int i = 0; i < count; i++) target.Add("target" + i);
            List<string> other = new List<string> { "joiner" };
            bool expected = count <= 2;
            bool joined = PvPTeamRules.TryJoinTeam("joiner", target, other);
            Require(joined == expected, "Team capacity precondition changed at count " + count + ".");
            Require(target.Contains("joiner") == expected && other.Contains("joiner") == !expected, "Team move semantics changed at count " + count + ".");
        }
        List<string> full = new List<string> { "a", "b", "c" };
        List<string> otherTeam = new List<string>();
        Require(!PvPTeamRules.TryJoinTeam("d", full, otherTeam) && full.Count == 3, "A fourth team member must remain rejected.");
        Require(!PvPTeamRules.TryJoinTeam("a", full, otherTeam) && full.Count == 3, "Duplicate membership must remain rejected.");

        Debug.Log("[PvPTeamRulesMigration] PASS: pure PvP team/mode service matches legacy rules across exhaustive membership masks and capacity boundaries.");
    }

    private static SeedBankType LegacySeedBankType(PvPMode mode, bool localIsRedTeam)
    {
        SeedBankType result = SeedBankType.SunBank;
        switch (mode)
        {
            case PvPMode.PlantVsPlant: result = SeedBankType.SunBank; break;
            case PvPMode.PlantVsZomibe: result = (!localIsRedTeam) ? SeedBankType.MoonBank : SeedBankType.SunBank; break;
            case PvPMode.ZombieVsZombie: result = SeedBankType.MoonBank; break;
            case PvPMode.PlZomVsPlZom: result = SeedBankType.SunAndMoonBank; break;
        }
        return result;
    }

    private static bool LegacySameTeam(string first, string second, IList<string> red, IList<string> blue)
    {
        if (red.Contains(first) && red.Contains(second)) return true;
        if (blue.Contains(first) && blue.Contains(second)) return true;
        return false;
    }

    private static List<string> BuildNames(string[] names, int mask)
    {
        List<string> result = new List<string>();
        for (int i = 0; i < names.Length; i++) if ((mask & (1 << i)) != 0) result.Add(names[i]);
        return result;
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
