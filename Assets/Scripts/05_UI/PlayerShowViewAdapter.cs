using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class PlayerShowViewAdapter : MonoBehaviour, IPlayerShowView
{
    [SerializeField] private Image state;
    [SerializeField] private Image mapSprite;
    [SerializeField] private Text nameText;

    public Image State
    {
        get => state;
        set => state = value;
    }

    public Image MapSprite
    {
        get => mapSprite;
        set => mapSprite = value;
    }

    public Text NameText
    {
        get => nameText;
        set => nameText = value;
    }
}
