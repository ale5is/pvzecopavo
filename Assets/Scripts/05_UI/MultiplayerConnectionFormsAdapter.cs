using UnityEngine;

/// <summary>
/// Compatibility facade and navigation coordinator for the four scene-owned
/// connection-form presenters. Keep its public interface stable for MultiplayerUI.
/// </summary>
[DisallowMultipleComponent]
public sealed class MultiplayerConnectionFormsAdapter : MonoBehaviour, IMultiplayerConnectionForms
{
    [Header("Connection form presenters")]
    [SerializeField] private LocalHostConnectionFormPresenter localHostPresenter;
    [SerializeField] private LocalJoinConnectionFormPresenter localJoinPresenter;
    [SerializeField] private RelayHostConnectionFormPresenter relayHostPresenter;
    [SerializeField] private RelayJoinConnectionFormPresenter relayJoinPresenter;

    [Header("Connection defaults")]
    [SerializeField] private int defaultPort = 7777;

    public int DefaultPort => Mathf.Clamp(defaultPort, 1, 65535);

    public void Initialize()
    {
        localHostPresenter?.ResetInputs(DefaultPort);
        localJoinPresenter?.ResetInputs(DefaultPort);
        relayHostPresenter?.ResetInputs();
        relayJoinPresenter?.ResetInputs();

        localHostPresenter?.SetStatus("");
        localJoinPresenter?.SetStatus("");
        relayHostPresenter?.SetStatus("");
        relayJoinPresenter?.SetStatus("");
        HideAll();
    }

    public void Show(MultiplayerConnectionForm form)
    {
        HideAll();

        switch (form)
        {
            case MultiplayerConnectionForm.LocalHost:
                localHostPresenter?.Show(DefaultPort);
                break;
            case MultiplayerConnectionForm.LocalJoin:
                localJoinPresenter?.Show(DefaultPort);
                break;
            case MultiplayerConnectionForm.RelayHost:
                relayHostPresenter?.Show();
                break;
            case MultiplayerConnectionForm.RelayJoin:
                relayJoinPresenter?.Show();
                break;
            default:
                throw new System.ArgumentOutOfRangeException(nameof(form), form, "Unknown multiplayer connection form.");
        }
    }

    public void Hide(MultiplayerConnectionForm form)
    {
        switch (form)
        {
            case MultiplayerConnectionForm.LocalHost:
                localHostPresenter?.Hide();
                break;
            case MultiplayerConnectionForm.LocalJoin:
                localJoinPresenter?.Hide();
                break;
            case MultiplayerConnectionForm.RelayHost:
                relayHostPresenter?.Hide();
                break;
            case MultiplayerConnectionForm.RelayJoin:
                relayJoinPresenter?.Hide();
                break;
            default:
                throw new System.ArgumentOutOfRangeException(nameof(form), form, "Unknown multiplayer connection form.");
        }
    }

    public LocalHostConnectionInput ReadLocalHost() =>
        localHostPresenter != null ? localHostPresenter.Read() : new LocalHostConnectionInput
        {
            Address = "",
            Port = "",
            Password = ""
        };

    public LocalJoinConnectionInput ReadLocalJoin() =>
        localJoinPresenter != null ? localJoinPresenter.Read() : new LocalJoinConnectionInput
        {
            Address = "",
            Port = "",
            Password = ""
        };

    public string ReadRelayHostPassword() => relayHostPresenter != null ? relayHostPresenter.ReadPassword() : "";

    public RelayJoinConnectionInput ReadRelayJoin() =>
        relayJoinPresenter != null ? relayJoinPresenter.Read() : new RelayJoinConnectionInput
        {
            Code = "",
            Password = ""
        };

    public bool TryGetPort(MultiplayerConnectionForm form, out int port)
    {
        port = DefaultPort;
        switch (form)
        {
            case MultiplayerConnectionForm.LocalHost:
                return localHostPresenter != null && localHostPresenter.TryGetPort(DefaultPort, out port);
            case MultiplayerConnectionForm.LocalJoin:
                return localJoinPresenter != null && localJoinPresenter.TryGetPort(DefaultPort, out port);
            default:
                return false;
        }
    }

    public bool IsLocalHostAddressEmpty => localHostPresenter == null || localHostPresenter.IsAddressEmpty;

    public void SetLocalHostAddressIfEmpty(string address)
    {
        localHostPresenter?.SetAddressIfEmpty(address);
    }

    public bool SetStatus(MultiplayerConnectionForm form, string message)
    {
        switch (form)
        {
            case MultiplayerConnectionForm.LocalHost:
                return localHostPresenter != null && localHostPresenter.SetStatus(message);
            case MultiplayerConnectionForm.LocalJoin:
                return localJoinPresenter != null && localJoinPresenter.SetStatus(message);
            case MultiplayerConnectionForm.RelayHost:
                return relayHostPresenter != null && relayHostPresenter.SetStatus(message);
            case MultiplayerConnectionForm.RelayJoin:
                return relayJoinPresenter != null && relayJoinPresenter.SetStatus(message);
            default:
                return false;
        }
    }

    private void HideAll()
    {
        localHostPresenter?.Hide();
        localJoinPresenter?.Hide();
        relayHostPresenter?.Hide();
        relayJoinPresenter?.Hide();
    }
}
