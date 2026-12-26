using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class UIPlantCardNCViewAdapter : MonoBehaviour, IUIPlantCardNCView
{
    public Image CardImage { get; private set; }
    public Text NeedText { get; private set; }

    public bool HasCardImage => CardImage != null;
    public bool HasNeedText => NeedText != null;

    public void ResolveTargets()
    {
        if (CardImage == null)
            CardImage = GetComponent<Image>();

        if (NeedText == null)
            NeedText = GetComponentInChildren<Text>(true);
    }

    public Sprite CaptureOwnerSprite()
    {
        ResolveTargets();
        return CardImage != null ? CardImage.sprite : null;
    }

    public void SetCardColor(Color color)
    {
        ResolveTargets();
        if (CardImage != null)
            CardImage.color = color;
    }

    public void SetCardSprite(Sprite sprite)
    {
        ResolveTargets();
        if (CardImage != null)
            CardImage.sprite = sprite;
    }

    public void SetNeedText(string text)
    {
        ResolveTargets();
        if (NeedText != null)
            NeedText.text = text;
    }
}
