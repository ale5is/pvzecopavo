using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class CustomLevelPanelPresentationAdapter : MonoBehaviour, ICustomLevelPanelView
{
    [SerializeField] private Transform listContent;
    [SerializeField] private Transform mapList;
    [SerializeField] private Transform mapListContent;
    [SerializeField] private Text lvNameText;
    [SerializeField] private Text themeText;
    [SerializeField] private Text mapText1;
    [SerializeField] private Text mapText2;
    [SerializeField] private Text mapText3;
    [SerializeField] private Text lvTypeText;
    [SerializeField] private Text briefText;
    [SerializeField] private Image mapPreview;
    [SerializeField] private GameObject optionPrefab;

    public Transform ListContent => listContent;
    public Transform MapList => mapList;
    public Transform MapListContent => mapListContent;
    public Text LvNameText => lvNameText;
    public Text ThemeText => themeText;
    public Text MapText1 => mapText1;
    public Text MapText2 => mapText2;
    public Text MapText3 => mapText3;
    public Text LvTypeText => lvTypeText;
    public Text BriefText => briefText;
    public Image MapPreview => mapPreview;
    public GameObject OptionPrefab => optionPrefab;
}
