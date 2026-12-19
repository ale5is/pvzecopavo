using UnityEngine;

public interface ILevelSelectorPresentation
{
    GameObject IconPrefab { get; set; }
    void InitializeCategoryMaterials();
    void SetDifficulty(bool isEasy);
    void ResetCategoryButtons();
    void HighlightCategory(int category);
    void SetLevelSummary(string title, string passCount, string passTime);
    void SetWeatherText(string value);
    void ClearMapIcons();
    void CreateMapIcon(Sprite mapSprite);
}
