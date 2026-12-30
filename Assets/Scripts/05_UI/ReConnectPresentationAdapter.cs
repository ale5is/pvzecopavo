using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Owns the original reconnect panel Text bindings without moving its UnityEvent target.
/// </summary>
public sealed class ReConnectPresentationAdapter : MonoBehaviour, IReConnectPresentation
{
    // Retain the original button label binding even though runtime code does not rewrite it.
    [SerializeField] private Text buttonText;
    [SerializeField] private Text nameText;
    [SerializeField] private Text animationText;

    public void ClearPlayerNames()
    {
        nameText.text = string.Empty;
    }

    public void AppendPlayerName(string name)
    {
        nameText.text += name + "\n";
    }

    public void SetAnimationVisible(bool visible)
    {
        animationText.gameObject.SetActive(visible);
    }
}
