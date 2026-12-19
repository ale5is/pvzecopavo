using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Owns the two original Image references used by GoOtherMap.
/// </summary>
public sealed class GoOtherMapViewAdapter : MonoBehaviour, IGoOtherMapView
{
    [SerializeField] private Image gotoMap1;
    [SerializeField] private Image gotoMap2;

    Image IGoOtherMapView.GotoMap1 => gotoMap1;
    Image IGoOtherMapView.GotoMap2 => gotoMap2;
}
