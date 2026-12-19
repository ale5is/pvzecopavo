using UnityEngine;

public interface ILevelDisplayPresentation
{
    void SetLockVisible(bool visible);
    void SetCardColor(Color color);
    void SetMapColor(Color color);
    void SetLevelText(string value);
    void SetMapSprite(Sprite sprite);
    void SetCardSprite(Sprite sprite);
    void SetCardVisible(bool visible);
    void SetSelectionColor(Color color);
}
