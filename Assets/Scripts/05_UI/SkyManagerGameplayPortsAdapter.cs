using UnityEngine;

/// <summary>
/// Canvas-owned adapter between the world simulation and its global-effect/PvP presenters.
/// </summary>
[DisallowMultipleComponent]
public sealed class SkyManagerGameplayPortsAdapter : MonoBehaviour,
    IGlobalEffectPresentation,
    IPvpTeamResolver
{
    [SerializeField] private GobalEffManager globalEffectManager;
    [SerializeField] private PvPSelector pvpSelector;

    public bool IsReady => pvpSelector != null;

    public void RefreshEffect(IWeatherStateProvider weatherState)
    {
        globalEffectManager?.RefreshEffect(weatherState);
    }

    public bool IsSameTeam(string playerName)
    {
        return pvpSelector != null && pvpSelector.IsSameTeam(playerName);
    }

    public bool IsSameTeam(string playerName, string otherPlayerName)
    {
        return pvpSelector != null && pvpSelector.IsSameTeam(playerName, otherPlayerName);
    }
}
