using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class LevelDisplayPresentationAdapter : MonoBehaviour, ILevelDisplayPresentation
{
    [SerializeField] private Image mapImage;
    [SerializeField] private Text levelText;
    [SerializeField] private Image selectionRenderer;
    [SerializeField] private Image levelCard;
    [SerializeField] private Transform lockImage;

    public void SetLockVisible(bool visible)
    {
        if (lockImage != null) lockImage.localScale = visible ? Vector3.one : Vector3.zero;
    }

    public void SetCardColor(Color color)
    {
        if (levelCard != null) levelCard.color = color;
    }

    public void SetMapColor(Color color)
    {
        if (mapImage != null) mapImage.color = color;
    }

    public void SetLevelText(string value)
    {
        if (levelText != null) levelText.text = value ?? string.Empty;
    }

    public void SetMapSprite(Sprite sprite)
    {
        if (mapImage != null) mapImage.sprite = sprite;
    }

    public void SetCardSprite(Sprite sprite)
    {
        if (levelCard != null) levelCard.sprite = sprite;
    }

    public void SetCardVisible(bool visible)
    {
        if (levelCard != null) levelCard.transform.localScale = visible ? Vector3.one : Vector3.zero;
    }

    public void SetSelectionColor(Color color)
    {
        if (selectionRenderer != null) selectionRenderer.color = color;
    }
}
