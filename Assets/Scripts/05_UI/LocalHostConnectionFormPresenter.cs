using TMPro;
using UnityEngine;

/// <summary>Passive view port for the existing LocalHost form hierarchy.</summary>
[DisallowMultipleComponent]
public sealed class LocalHostConnectionFormPresenter : MonoBehaviour
{
    [SerializeField] private GameObject root;
    [SerializeField] private TMP_InputField addressInput;
    [SerializeField] private TMP_InputField portInput;
    [SerializeField] private TMP_InputField passwordInput;
    [SerializeField] private TMP_Text statusText;

    public GameObject Root => root;
    public bool IsAddressEmpty => addressInput == null || string.IsNullOrWhiteSpace(addressInput.text);

    public void ResetInputs(int defaultPort)
    {
        SetText(addressInput, "");
        SetText(portInput, defaultPort.ToString());
        SetText(passwordInput, "");
    }

    public void Show(int defaultPort)
    {
        SetActive(true);
        EnsurePort(defaultPort);
    }

    public void Hide() => SetActive(false);

    public LocalHostConnectionInput Read()
    {
        return new LocalHostConnectionInput
        {
            Address = ReadText(addressInput),
            Port = ReadText(portInput),
            Password = ReadText(passwordInput)
        };
    }

    public bool TryGetPort(int defaultPort, out int port)
    {
        port = defaultPort;
        if (portInput == null)
            return false;

        if (string.IsNullOrWhiteSpace(portInput.text))
        {
            portInput.text = defaultPort.ToString();
            return true;
        }

        if (!int.TryParse(portInput.text, out port) || port < 1 || port > 65535)
        {
            port = defaultPort;
            return false;
        }

        return true;
    }

    public void SetAddressIfEmpty(string address)
    {
        if (addressInput != null && string.IsNullOrWhiteSpace(addressInput.text))
            addressInput.text = address ?? "";
    }

    public bool SetStatus(string message)
    {
        if (statusText == null)
            return false;
        statusText.text = message ?? "";
        return true;
    }

    private void EnsurePort(int defaultPort)
    {
        if (portInput != null && string.IsNullOrWhiteSpace(portInput.text))
            portInput.text = defaultPort.ToString();
    }

    private void SetActive(bool active)
    {
        if (root != null && root.activeSelf != active)
            root.SetActive(active);
    }

    private static string ReadText(TMP_InputField input) => input != null ? input.text ?? "" : "";

    private static void SetText(TMP_InputField input, string value)
    {
        if (input != null)
            input.text = value ?? "";
    }
}
