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
    private void OnEnable()
    {
        if (!SkyManagerGameplayPortsRegistry.Register(this))
        {
            Debug.LogError("A second SkyManagerGameplayPortsAdapter was enabled. Only one active PvP team resolver is supported.", this);
            enabled = false;
        }
    }

    private void OnDisable()
    {
        SkyManagerGameplayPortsRegistry.Unregister(this);
    }

    private void OnDestroy()
    {
        SkyManagerGameplayPortsRegistry.Unregister(this);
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
