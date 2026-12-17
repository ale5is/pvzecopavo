using UnityEngine;

/// <summary>
/// Canvas-owned adapter for the PvP team-selection view boundary.
/// </summary>
[DisallowMultipleComponent]
public sealed class SkyManagerGameplayPortsAdapter : MonoBehaviour,
    IPvpTeamResolver
{
    [SerializeField] private PvPSelector pvpSelector;

    public bool IsReady => pvpSelector != null;

    public bool IsSameTeam(string playerName)
    {
        return pvpSelector != null && pvpSelector.IsSameTeam(playerName);
    }

    public bool IsSameTeam(string playerName, string otherPlayerName)
    {
        return pvpSelector != null && pvpSelector.IsSameTeam(playerName, otherPlayerName);
    }
}
