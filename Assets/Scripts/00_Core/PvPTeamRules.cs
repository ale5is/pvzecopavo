using System.Collections.Generic;

/// <summary>Pure team membership, seed-bank mode and team-capacity rules for PvP.</summary>
public static class PvPTeamRules
{
    public static SeedBankType GetSeedBankType(PvPMode currentMode, bool localIsRedTeam)
    {
        SeedBankType result = SeedBankType.SunBank;
        switch (currentMode)
        {
            case PvPMode.PlantVsPlant:
                result = SeedBankType.SunBank;
                break;
            case PvPMode.PlantVsZomibe:
                result = (!localIsRedTeam) ? SeedBankType.MoonBank : SeedBankType.SunBank;
                break;
            case PvPMode.ZombieVsZombie:
                result = SeedBankType.MoonBank;
                break;
            case PvPMode.PlZomVsPlZom:
                result = SeedBankType.SunAndMoonBank;
                break;
        }

        return result;
    }

    public static bool AreSameTeam(
        string playerName,
        string otherPlayerName,
        IList<string> redTeamNames,
        IList<string> blueTeamNames)
    {
        if (redTeamNames.Contains(playerName) && redTeamNames.Contains(otherPlayerName))
            return true;

        if (blueTeamNames.Contains(playerName) && blueTeamNames.Contains(otherPlayerName))
            return true;

        return false;
    }

    public static bool TryJoinTeam(
        string playerName,
        IList<string> targetTeam,
        IList<string> otherTeam)
    {
        // Preserve the original <= 2 precondition: a team may contain three players.
        if (!targetTeam.Contains(playerName) && targetTeam.Count <= 2)
        {
            otherTeam.Remove(playerName);
            targetTeam.Add(playerName);
            return true;
        }

        return false;
    }
}
