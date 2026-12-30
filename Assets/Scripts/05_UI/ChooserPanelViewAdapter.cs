using System;
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class ChooserPanelViewAdapter : MonoBehaviour, IChooserPanelView
{
    [SerializeField] private List<Transform> pages = new List<Transform>();
    [SerializeField] private UIPlantCardNC forGetSizeNc;
    [SerializeField] private Transform changeChooserButton;
    [SerializeField] private Transform callButton;
    [SerializeField] private Transform lookGroundButton;

    public List<Transform> Pages
    {
        get => pages;
        set => pages = value ?? new List<Transform>();
    }

    public int PageCount => pages != null ? pages.Count : 0;
    public UIPlantCardNC ForGetSizeNc
    {
        get => forGetSizeNc;
        set => forGetSizeNc = value;
    }

    public Transform ChangeChooserButton
    {
        get => changeChooserButton;
        set => changeChooserButton = value;
    }

    public Transform CallButton
    {
        get => callButton;
        set => callButton = value;
    }

    public Transform LookGroundButton
    {
        get => lookGroundButton;
        set => lookGroundButton = value;
    }

    public Transform GetControl(ChooserPanelControl control)
    {
        switch (control)
        {
            case ChooserPanelControl.ChangeChooser:
                return ChangeChooserButton;
            case ChooserPanelControl.Call:
                return CallButton;
            case ChooserPanelControl.LookGround:
                return LookGroundButton;
            default:
                return null;
        }
    }

    public UIPlantCardNC[] GetPageCards(int pageIndex)
    {
        if (pages == null || pageIndex < 0 || pageIndex >= pages.Count || pages[pageIndex] == null)
            return Array.Empty<UIPlantCardNC>();

        return pages[pageIndex].GetComponentsInChildren<UIPlantCardNC>(true);
    }

    public void SetPageActive(int pageIndex, bool active)
    {
        if (pages == null || pageIndex < 0 || pageIndex >= pages.Count || pages[pageIndex] == null)
            return;

        pages[pageIndex].gameObject.SetActive(active);
    }

    public void SetControlActive(ChooserPanelControl control, bool active)
    {
        Transform target = GetControl(control);
        if (target != null)
            target.gameObject.SetActive(active);
    }
}
