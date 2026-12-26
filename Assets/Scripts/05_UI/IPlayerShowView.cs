using UnityEngine.UI;

public interface IPlayerShowView
{
    Image State { get; set; }
    Image MapSprite { get; set; }
    Text NameText { get; set; }
}
