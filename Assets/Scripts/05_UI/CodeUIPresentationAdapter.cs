using TMPro;
using UnityEngine;

/// <summary>
/// Owns the original Relay join-code TMP view on the CodeButton object.
/// </summary>
[DisallowMultipleComponent]
public sealed class CodeUIPresentationAdapter : MonoBehaviour, ICodeUIPresentation
{
    [SerializeField] private TMP_Text codeText;

    public bool IsAvailable => codeText != null;

    public string Text
    {
        get => codeText != null ? codeText.text : string.Empty;
        set
        {
            if (codeText != null)
                codeText.text = value ?? string.Empty;
        }
    }
}
