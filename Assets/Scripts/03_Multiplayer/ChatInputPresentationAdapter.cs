using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Owns the original InputField binding on the ChatInput view object.
/// </summary>
public sealed class ChatInputPresentationAdapter : MonoBehaviour, IChatInputPresentation
{
    [SerializeField] private InputField inputField;

    InputField IChatInputPresentation.InputField => inputField;
}
