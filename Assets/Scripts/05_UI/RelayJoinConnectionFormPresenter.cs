using TMPro;
using UnityEngine;

/// <summary>Passive view port for the existing RelayJoin form hierarchy.</summary>
[DisallowMultipleComponent]
public sealed class RelayJoinConnectionFormPresenter : MonoBehaviour
{
    [SerializeField] private GameObject root;
    [SerializeField] private TMP_InputField codeInput;
    [SerializeField] private TMP_InputField passwordInput;
    [SerializeField] private TMP_Text statusText;

    public GameObject Root => root;

    public void ResetInputs()
    {
        SetText(codeInput, "");
        SetText(passwordInput, "");
    }

    public void Show()
    {
        SetActive(true);
        SetText(codeInput, "");
        SetText(passwordInput, "");
        SetStatus("");
    }

    public void Hide() => SetActive(false);

    public RelayJoinConnectionInput Read()
    {
        return new RelayJoinConnectionInput
        {
            Code = ReadText(codeInput),
            Password = ReadText(passwordInput)
        };
    }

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
