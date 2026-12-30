using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Serialized UI targets consumed by the FlagMeter gameplay controller.
/// </summary>
public interface IFlagMeterView
{
    Image Head { get; }
    Image MaskImg { get; }
    RectTransform SizeMark1 { get; }
    RectTransform SizeMark2 { get; }
    RectTransform SizeMark3 { get; }
    Text Name1 { get; }
    Text Name2 { get; }
    Text Name3 { get; }
    Text LvSpText1 { get; }
    Text LvSpText2 { get; }
    Text LvSpText3 { get; }
    Text NextSubLvText { get; }
}
