using UnityEngine;
using UnityEngine.UI;

public interface ICustomMapPanelView
{
    Transform ListContent { get; }
    Text MapNameText { get; }
    Text ThemeText { get; }
    Text HorizontalText { get; }
    Text VerticalText { get; }
    Text NotesText { get; }
    GameObject OptionPrefab { get; }
}
