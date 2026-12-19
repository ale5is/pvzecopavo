using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class CustomMapPanelPresentationAdapter : MonoBehaviour, ICustomMapPanelView
{
    [SerializeField] private Transform listContent;
    [SerializeField] private Text mapNameText;
    [SerializeField] private Text themeText;
    [SerializeField] private Text horizontalText;
    [SerializeField] private Text verticalText;
    [SerializeField] private Text notesText;
    [SerializeField] private GameObject optionPrefab;

    public Transform ListContent => listContent;
    public Text MapNameText => mapNameText;
    public Text ThemeText => themeText;
    public Text HorizontalText => horizontalText;
    public Text VerticalText => verticalText;
    public Text NotesText => notesText;
    public GameObject OptionPrefab => optionPrefab;
}
