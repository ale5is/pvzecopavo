using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class UIPlantCardViewAdapter : MonoBehaviour, IUIPlantCardView
{
    private Image image;
    private Image maskImage;
    private Text wantSunText;
    private Sprite originalSprite;

    public Image Image
    {
        get
        {
            if (image == null)
                image = GetComponent<Image>();
            return image;
        }
    }

    public Image MaskImage
    {
        get
        {
            if (maskImage == null)
            {
                Transform mask = transform.Find("mask");
                if (mask != null)
                    maskImage = mask.GetComponent<Image>();
            }
            return maskImage;
        }
    }

    public Text WantSunText
    {
        get
        {
            if (wantSunText == null)
            {
                Transform textTransform = transform.Find("CardSunNumText");
                if (textTransform != null)
                    wantSunText = textTransform.GetComponent<Text>();
            }
            return wantSunText;
        }
    }

    public void CaptureOriginalSprite()
    {
        if (Image != null)
            originalSprite = Image.sprite;
    }

    public void InitializeMaterials()
    {
        if (MaskImage != null && MaskImage.material != null)
            MaskImage.material = Instantiate(MaskImage.material);

        if (Image != null && Image.material != null)
            Image.material = Instantiate(Image.material);
    }

    public bool ApplyCardState(CardState state)
    {
        Image cardImage = Image;
        Image cardMask = MaskImage;
        if (cardImage == null || cardMask == null)
            return false;

        switch (state)
        {
            case CardState.CanPlace:
                cardMask.fillAmount = 0f;
                cardImage.color = Color.white;
                break;

            case CardState.NotCD:
                cardImage.color = new Color(0.75f, 0.75f, 0.75f);
                break;

            case CardState.NotSun:
                cardMask.fillAmount = 0f;
                cardImage.color = new Color(0.75f, 0.75f, 0.75f);
                break;

            case CardState.NotAll:
                cardImage.color = new Color(0.5f, 0.5f, 0.5f);
                break;
        }

        return true;
    }

    public void SetCooldownFill(float fillAmount)
    {
        if (MaskImage != null)
            MaskImage.fillAmount = fillAmount;
    }

    public void ReduceCooldownFill(float amount)
    {
        if (MaskImage != null)
            MaskImage.fillAmount -= amount;
    }

    public void SetGray(bool enabled)
    {
        int value = enabled ? 1 : 0;
        if (MaskImage != null && MaskImage.material != null)
            MaskImage.material.SetInt("_OpenGray", value);
        if (Image != null && Image.material != null)
            Image.material.SetInt("_OpenGray", value);
    }

    public void SetCardSprite(Sprite sprite)
    {
        if (Image != null)
            Image.sprite = sprite;
        if (MaskImage != null)
            MaskImage.sprite = sprite;
    }

    public void SetWantSunText(string text)
    {
        if (WantSunText != null)
            WantSunText.text = text;
    }

    public void RestoreOriginalSprite()
    {
        SetCardSprite(originalSprite);
    }
}
