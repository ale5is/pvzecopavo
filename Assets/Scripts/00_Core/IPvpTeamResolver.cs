/// <summary>
/// Team-ownership query used by authoritative PvP gameplay systems.
/// </summary>
public interface IPvpTeamResolver
{
    bool IsSameTeam(string playerName);
    bool IsSameTeam(string playerName, string otherPlayerName);
}
