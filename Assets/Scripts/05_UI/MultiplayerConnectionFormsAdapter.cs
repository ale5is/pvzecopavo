using TMPro;
using UnityEngine;

/// <summary>
/// Scene-owned view adapter for LAN and Relay connection forms.
/// Keep each form's serialized controls grouped here rather than on MultiplayerUI.
/// </summary>
[DisallowMultipleComponent]
public sealed class MultiplayerConnectionFormsAdapter : MonoBehaviour, IMultiplayerConnectionForms
{
    [Header("Local host form")]
    [SerializeField] private GameObject localHostRoot;
    [SerializeField] private TMP_InputField localHostAddressInput;
    [SerializeField] private TMP_InputField localHostPortInput;
    [SerializeField] private TMP_InputField localHostPasswordInput;
    [SerializeField] private TMP_Text localHostStatusText;

    [Header("Local join form")]
    [SerializeField] private GameObject localJoinRoot;
    [SerializeField] private TMP_InputField localJoinAddressInput;
    [SerializeField] private TMP_InputField localJoinPortInput;
    [SerializeField] private TMP_InputField localJoinPasswordInput;
    [SerializeField] private TMP_Text localJoinStatusText;

    [Header("Relay host form")]
    [SerializeField] private GameObject relayHostRoot;
    [SerializeField] private TMP_InputField relayHostPasswordInput;
    [SerializeField] private TMP_Text relayHostStatusText;

    [Header("Relay join form")]
    [SerializeField] private GameObject relayJoinRoot;
    [SerializeField] private TMP_InputField relayJoinCodeInput;
    [SerializeField] private TMP_InputField relayJoinPasswordInput;
    [SerializeField] private TMP_Text relayJoinStatusText;

    [Header("Connection defaults")]
    [SerializeField] private int defaultPort = 7777;

    public int DefaultPort => Mathf.Clamp(defaultPort, 1, 65535);

    public void Initialize()
    {
        SetText(localHostAddressInput, "");
        SetText(localHostPortInput, DefaultPort.ToString());
        SetText(localHostPasswordInput, "");
        SetText(localJoinAddressInput, "");
        SetText(localJoinPortInput, DefaultPort.ToString());
        SetText(localJoinPasswordInput, "");
        SetText(relayHostPasswordInput, "");
        SetText(relayJoinCodeInput, "");
        SetText(relayJoinPasswordInput, "");

        SetStatus(MultiplayerConnectionForm.LocalHost, "");
        SetStatus(MultiplayerConnectionForm.LocalJoin, "");
        SetStatus(MultiplayerConnectionForm.RelayHost, "");
        SetStatus(MultiplayerConnectionForm.RelayJoin, "");
        HideAll();
    }

    public void Show(MultiplayerConnectionForm form)
    {
        HideAll();

        switch (form)
        {
            case MultiplayerConnectionForm.LocalHost:
                SetActive(localHostRoot, true);
                EnsurePort(localHostPortInput);
                break;
            case MultiplayerConnectionForm.LocalJoin:
                SetActive(localJoinRoot, true);
                SetText(localJoinAddressInput, "");
                SetText(localJoinPortInput, DefaultPort.ToString());
                SetText(localJoinPasswordInput, "");
                SetStatus(form, "");
                break;
            case MultiplayerConnectionForm.RelayHost:
                SetActive(relayHostRoot, true);
                SetStatus(form, "");
                break;
            case MultiplayerConnectionForm.RelayJoin:
                SetActive(relayJoinRoot, true);
                SetText(relayJoinCodeInput, "");
                SetText(relayJoinPasswordInput, "");
                SetStatus(form, "");
                break;
            default:
                throw new System.ArgumentOutOfRangeException(nameof(form), form, "Unknown multiplayer connection form.");
        }
    }

    public void Hide(MultiplayerConnectionForm form)
    {
        SetActive(GetRoot(form), false);
    }

    public LocalHostConnectionInput ReadLocalHost()
    {
        return new LocalHostConnectionInput
        {
            Address = ReadText(localHostAddressInput),
            Port = ReadText(localHostPortInput),
            Password = ReadText(localHostPasswordInput)
        };
    }

    public LocalJoinConnectionInput ReadLocalJoin()
    {
        return new LocalJoinConnectionInput
        {
            Address = ReadText(localJoinAddressInput),
            Port = ReadText(localJoinPortInput),
            Password = ReadText(localJoinPasswordInput)
        };
    }

    public string ReadRelayHostPassword()
    {
        return ReadText(relayHostPasswordInput);
    }

    public RelayJoinConnectionInput ReadRelayJoin()
    {
        return new RelayJoinConnectionInput
        {
            Code = ReadText(relayJoinCodeInput),
            Password = ReadText(relayJoinPasswordInput)
        };
    }

    public bool TryGetPort(MultiplayerConnectionForm form, out int port)
    {
        TMP_InputField input = form switch
        {
            MultiplayerConnectionForm.LocalHost => localHostPortInput,
            MultiplayerConnectionForm.LocalJoin => localJoinPortInput,
            _ => null
        };

        port = DefaultPort;
        if (input == null)
            return false;

        if (string.IsNullOrWhiteSpace(input.text))
        {
            input.text = DefaultPort.ToString();
            return true;
        }

        if (!int.TryParse(input.text, out port) || port < 1 || port > 65535)
        {
            port = DefaultPort;
            return false;
        }

        return true;
    }

    public bool IsLocalHostAddressEmpty =>
        localHostAddressInput == null || string.IsNullOrWhiteSpace(localHostAddressInput.text);

    public void SetLocalHostAddressIfEmpty(string address)
    {
        if (localHostAddressInput != null && string.IsNullOrWhiteSpace(localHostAddressInput.text))
            localHostAddressInput.text = address ?? "";
    }

    public bool SetStatus(MultiplayerConnectionForm form, string message)
    {
        // The current level0 form hierarchy has no status TMP objects. These
        // optional bindings remain null until a designed status view is added;
        // MultiplayerUI routes errors through the existing LogPanel meanwhile.
        TMP_Text target = form switch
        {
            MultiplayerConnectionForm.LocalHost => localHostStatusText,
            MultiplayerConnectionForm.LocalJoin => localJoinStatusText,
            MultiplayerConnectionForm.RelayHost => relayHostStatusText,
            MultiplayerConnectionForm.RelayJoin => relayJoinStatusText,
            _ => null
        };
        if (target == null)
            return false;

        target.text = message ?? "";
        return true;
    }

    private void HideAll()
    {
        SetActive(localHostRoot, false);
        SetActive(localJoinRoot, false);
        SetActive(relayHostRoot, false);
        SetActive(relayJoinRoot, false);
    }

    private GameObject GetRoot(MultiplayerConnectionForm form)
    {
        return form switch
        {
            MultiplayerConnectionForm.LocalHost => localHostRoot,
            MultiplayerConnectionForm.LocalJoin => localJoinRoot,
            MultiplayerConnectionForm.RelayHost => relayHostRoot,
            MultiplayerConnectionForm.RelayJoin => relayJoinRoot,
            _ => throw new System.ArgumentOutOfRangeException(nameof(form), form, "Unknown multiplayer connection form.")
        };
    }

    private void EnsurePort(TMP_InputField input)
    {
        if (input != null && string.IsNullOrWhiteSpace(input.text))
            input.text = DefaultPort.ToString();
    }

    private static string ReadText(TMP_InputField input)
    {
        return input != null ? input.text ?? "" : "";
    }

    private static void SetText(TMP_InputField input, string value)
    {
        if (input != null)
            input.text = value ?? "";
    }

    private static void SetActive(GameObject target, bool active)
    {
        if (target != null && target.activeSelf != active)
            target.SetActive(active);
    }
}
