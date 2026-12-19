using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Visual surface owned by a UIPlantCard instance.
/// </summary>
public interface IUIPlantCardView
{
    Image Image { get; }
    Image MaskImage { get; }
    Text WantSunText { get; }

    void CaptureOriginalSprite();
    void InitializeMaterials();
    bool ApplyCardState(CardState state);
    void SetCooldownFill(float fillAmount);
    void ReduceCooldownFill(float amount);
    void SetGray(bool enabled);
    void SetCardSprite(Sprite sprite);
    void SetWantSunText(string text);
    void RestoreOriginalSprite();
}
