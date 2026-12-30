using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class PvPSelectorPresentationAdapter : MonoBehaviour, IPvPSelectorView
{
    [SerializeField] private Image skySunImg;
    [SerializeField] private Image skyMoonImg;
    [SerializeField] private Image leftImg;
    [SerializeField] private Image rightImg;
    [SerializeField] private Sprite plant;
    [SerializeField] private Sprite zombie;
    [SerializeField] private Sprite plantAndZombie;
    [SerializeField] private Transform startPage;
    [SerializeField] private Transform settingPage;
    [SerializeField] private Transform startBtnTr;
    [SerializeField] private Transform settingBtnTr;
    [SerializeField] private InputField timeInput;
    [SerializeField] private InputField sunNumInput;
    [SerializeField] private List<Text> modeTexts = new List<Text>();
    [SerializeField] private List<Text> redNameTexts = new List<Text>();
    [SerializeField] private List<Text> blueNameTexts = new List<Text>();
    [SerializeField] private Text cardNumText;

    public Image SkySunImg => skySunImg;
    public Image SkyMoonImg => skyMoonImg;
    public Image LeftImg => leftImg;
    public Image RightImg => rightImg;
    public Sprite Plant => plant;
    public Sprite Zombie => zombie;
    public Sprite PlantAndZombie => plantAndZombie;
    public Transform StartPage => startPage;
    public Transform SettingPage => settingPage;
    public Transform StartBtnTr => startBtnTr;
    public Transform SettingBtnTr => settingBtnTr;
    public InputField TimeInput => timeInput;
    public InputField SunNumInput => sunNumInput;
    public List<Text> ModeTexts => modeTexts;
    public List<Text> RedNameTexts => redNameTexts;
    public List<Text> BlueNameTexts => blueNameTexts;
    public Text CardNumText => cardNumText;
}
