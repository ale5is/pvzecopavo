using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class FpsDisplayViewAdapter : MonoBehaviour, IFpsDisplayView, IFrameDisplayVisibility
{
    public Text TextComponent { get; private set; }

    public bool HasText => TextComponent != null;

    public void ResolveText()
    {
        if (TextComponent == null)
            TextComponent = GetComponent<Text>();
    }

    public void SetText(string value)
    {
        ResolveText();
        if (TextComponent != null)
            TextComponent.text = value;
    }

    public void SetVisible(bool visible)
    {
        gameObject.SetActive(visible);
    }
}
