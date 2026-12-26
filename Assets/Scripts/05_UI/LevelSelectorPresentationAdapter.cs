using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class LevelSelectorPresentationAdapter : MonoBehaviour, ILevelSelectorPresentation
{
    [SerializeField] private Text title;
    [SerializeField] private Text weatherContent;
    [SerializeField] private Text passNumContent;
    [SerializeField] private Text passTimeContent;
    [SerializeField] private Text difficulty;
    [SerializeField] private Transform iconGroup;
    [SerializeField] private Image adventureButton;
    [SerializeField] private Image miniGameButton;
    [SerializeField] private Image puzzleButton;
    [SerializeField] private GameObject iconPrefab;

    public GameObject IconPrefab
    {
        get => iconPrefab;
        set => iconPrefab = value;
    }

    public void InitializeCategoryMaterials()
    {
        if (adventureButton != null && adventureButton.material != null)
            adventureButton.material = new Material(adventureButton.material);
        if (miniGameButton != null && miniGameButton.material != null)
            miniGameButton.material = new Material(miniGameButton.material);
        if (puzzleButton != null && puzzleButton.material != null)
            puzzleButton.material = new Material(puzzleButton.material);
    }

    public void SetDifficulty(bool isEasy)
    {
        if (difficulty == null) return;
        difficulty.text = isEasy ? "简单" : "困难";
        difficulty.color = isEasy ? new Color32(101, 244, 36, 255) : new Color32(244, 36, 39, 255);
    }

    public void ResetCategoryButtons()
    {
        SetBrightness(adventureButton, 1f);
        SetBrightness(miniGameButton, 1f);
        SetBrightness(puzzleButton, 1f);
    }

    public void HighlightCategory(int category)
    {
        Image target = category == 0 ? adventureButton : category == 1 ? miniGameButton : category == 2 ? puzzleButton : null;
        SetBrightness(target, 1.4f);
    }

    public void SetLevelSummary(string levelTitle, string passCount, string passTime)
    {
        if (title != null) title.text = levelTitle ?? string.Empty;
        if (passNumContent != null) passNumContent.text = passCount ?? string.Empty;
        if (passTimeContent != null) passTimeContent.text = passTime ?? string.Empty;
    }

    public void SetWeatherText(string value)
    {
        if (weatherContent != null) weatherContent.text = value ?? string.Empty;
    }

    public void ClearMapIcons()
    {
        if (iconGroup == null) return;
        MapInfoIcon[] icons = iconGroup.GetComponentsInChildren<MapInfoIcon>(true);
        for (int i = 0; i < icons.Length; i++)
            if (icons[i] != null) Destroy(icons[i].gameObject);
    }

    public void CreateMapIcon(Sprite mapSprite)
    {
        if (iconGroup == null || iconPrefab == null) return;
        GameObject iconObject = Instantiate(iconPrefab);
        MapInfoIcon icon = iconObject != null ? iconObject.GetComponent<MapInfoIcon>() : null;
        if (icon == null)
        {
            if (iconObject != null) Destroy(iconObject);
            Debug.LogWarning("[LevelSelectorPresentationAdapter] Map info icon prefab is missing MapInfoIcon.");
            return;
        }
        icon.CreateInit(mapSprite, isYes: true);
        icon.transform.SetParent(iconGroup, false);
        icon.transform.localScale = Vector3.one;
    }

    private static void SetBrightness(Image button, float value)
    {
        if (button != null && button.material != null)
            button.material.SetFloat("_Brightness", value);
    }
}
