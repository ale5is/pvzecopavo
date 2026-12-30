using System.Collections.Generic;
using UnityEngine;

public enum ChooserPanelControl
{
    ChangeChooser,
    Call,
    LookGround
}

/// <summary>
/// Serialized page and control view port shared by the plant and zombie choosers.
/// </summary>
public interface IChooserPanelView
{
    List<Transform> Pages { get; set; }
    int PageCount { get; }
    UIPlantCardNC ForGetSizeNc { get; set; }
    Transform ChangeChooserButton { get; set; }
    Transform CallButton { get; set; }
    Transform LookGroundButton { get; set; }

    Transform GetControl(ChooserPanelControl control);
    UIPlantCardNC[] GetPageCards(int pageIndex);
    void SetPageActive(int pageIndex, bool active);
    void SetControlActive(ChooserPanelControl control, bool active);
}
