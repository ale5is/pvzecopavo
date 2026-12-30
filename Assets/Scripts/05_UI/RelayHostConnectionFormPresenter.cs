using TMPro;
using UnityEngine;

/// <summary>Passive view port for the existing RelayHost form hierarchy.</summary>
[DisallowMultipleComponent]
public sealed class RelayHostConnectionFormPresenter : MonoBehaviour
{
    [SerializeField] private GameObject root;
    [SerializeField] private TMP_InputField passwordInput;
    [SerializeField] private TMP_Text statusText;

    public GameObject Root => root;

    public void ResetInputs()
    {
        SetText(passwordInput, "");
    }

    public void Show()
    {
        SetActive(true);
        SetStatus("");
    }

    public void Hide() => SetActive(false);

    public string ReadPassword() => ReadText(passwordInput);

    public bool SetStatus(string message)
    {
        if (statusText == null)
            return false;
        statusText.text = message ?? "";
        return true;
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
