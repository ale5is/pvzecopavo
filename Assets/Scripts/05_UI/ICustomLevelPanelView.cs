using UnityEngine;
using UnityEngine.UI;

public interface ICustomLevelPanelView
{
    Transform ListContent { get; }
    Transform MapList { get; }
    Transform MapListContent { get; }
    Text LvNameText { get; }
    Text ThemeText { get; }
    Text MapText1 { get; }
    Text MapText2 { get; }
    Text MapText3 { get; }
    Text LvTypeText { get; }
    Text BriefText { get; }
    Image MapPreview { get; }
    GameObject OptionPrefab { get; }
}
