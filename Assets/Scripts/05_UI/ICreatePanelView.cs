using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public interface ICreatePanelView
{
    Transform OpenBtn { get; }
    Transform BtnPage { get; }
    Transform NormalPage { get; }
    Transform TimePage { get; }
    Transform MapPage { get; }
    Transform EntityPage { get; }
    Transform CustomBtnPage { get; }
    Transform InfoPage { get; }
    Transform TilePage { get; }
    Transform DecorationPage { get; }
    List<Image> NormalPageBoxList { get; }
    Image StopTimeBox { get; }
    Slider WeatherSlider { get; }
    Slider WindSlider { get; }
    Text WeatherScaleText { get; }
    Text WindScaleText { get; }
    List<Image> WeatherBoxList { get; }
    Text SelectedGridText { get; }
    Text SelectedPlantText { get; }
    Text SelectedZombieText { get; }
    Text EntityNameText { get; }
    Text EntityHpText { get; }
    InputField EntityHpInput { get; }
    Text EntitySpeedText { get; }
    Slider SpeedSlider { get; }
    Text EntityAttackText { get; }
    Slider AttackSlider { get; }
    InputField MapNameInput { get; }
    InputField MapBriefInput { get; }
    Text SelectedGridText2 { get; }
    Text HouseTypeText { get; }
    Text FenceTypeText { get; }
    Text FenceBackTypeText { get; }
}
