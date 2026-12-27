using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Pavo.EditorAudit
{
    public sealed class CreatePanelSeedBankContextTestView : MonoBehaviour, ICreatePanelView
    {
        public Transform OpenBtn => null;
        public Transform BtnPage => null;
        public Transform NormalPage => null;
        public Transform TimePage => null;
        public Transform MapPage => null;
        public Transform EntityPage => null;
        public Transform CustomBtnPage => null;
        public Transform InfoPage => null;
        public Transform TilePage => null;
        public Transform DecorationPage => null;
        public List<Image> NormalPageBoxList => null;
        public Image StopTimeBox => null;
        public Slider WeatherSlider => null;
        public Slider WindSlider => null;
        public Text WeatherScaleText => null;
        public Text WindScaleText => null;
        public List<Image> WeatherBoxList => null;
        public Text SelectedGridText => null;
        public Text SelectedPlantText => null;
        public Text SelectedZombieText => null;
        public Text EntityNameText => null;
        public Text EntityHpText => null;
        public InputField EntityHpInput => null;
        public Text EntitySpeedText => null;
        public Slider SpeedSlider => null;
        public Text EntityAttackText => null;
        public Slider AttackSlider => null;
        public InputField MapNameInput => null;
        public InputField MapBriefInput => null;
        public Text SelectedGridText2 => null;
        public Text HouseTypeText => null;
        public Text FenceTypeText => null;
        public Text FenceBackTypeText => null;
    }
}
