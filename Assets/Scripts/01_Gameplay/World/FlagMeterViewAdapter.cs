using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Owns the original FlagMeter UI references on Canvas/Battle/FlagMeter.
/// The LVFlag prefab remains owned by the gameplay controller.
/// </summary>
public sealed class FlagMeterViewAdapter : MonoBehaviour, IFlagMeterView
{
    [SerializeField] private Image head;
    [SerializeField] private Image maskImg;
    [SerializeField] private RectTransform sizeMark1;
    [SerializeField] private RectTransform sizeMark2;
    [SerializeField] private RectTransform sizeMark3;
    [SerializeField] private Text name1;
    [SerializeField] private Text name2;
    [SerializeField] private Text name3;
    [SerializeField] private Text lvSpText1;
    [SerializeField] private Text lvSpText2;
    [SerializeField] private Text lvSpText3;
    [SerializeField] private Text nextSubLvText;

    Image IFlagMeterView.Head => head;
    Image IFlagMeterView.MaskImg => maskImg;
    RectTransform IFlagMeterView.SizeMark1 => sizeMark1;
    RectTransform IFlagMeterView.SizeMark2 => sizeMark2;
    RectTransform IFlagMeterView.SizeMark3 => sizeMark3;
    Text IFlagMeterView.Name1 => name1;
    Text IFlagMeterView.Name2 => name2;
    Text IFlagMeterView.Name3 => name3;
    Text IFlagMeterView.LvSpText1 => lvSpText1;
    Text IFlagMeterView.LvSpText2 => lvSpText2;
    Text IFlagMeterView.LvSpText3 => lvSpText3;
    Text IFlagMeterView.NextSubLvText => nextSubLvText;
}
