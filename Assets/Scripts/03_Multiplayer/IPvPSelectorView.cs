using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public interface IPvPSelectorView
{
    Image SkySunImg { get; }
    Image SkyMoonImg { get; }
    Image LeftImg { get; }
    Image RightImg { get; }
    Sprite Plant { get; }
    Sprite Zombie { get; }
    Sprite PlantAndZombie { get; }
    Transform StartPage { get; }
    Transform SettingPage { get; }
    Transform StartBtnTr { get; }
    Transform SettingBtnTr { get; }
    InputField TimeInput { get; }
    InputField SunNumInput { get; }
    List<Text> ModeTexts { get; }
    List<Text> RedNameTexts { get; }
    List<Text> BlueNameTexts { get; }
    Text CardNumText { get; }
}
