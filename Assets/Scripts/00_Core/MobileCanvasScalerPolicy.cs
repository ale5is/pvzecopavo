using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Uses Shrink on phones/Android TV so the authored UI does not expand beyond
/// the reference layout. Desktop keeps the existing Expand behavior.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(CanvasScaler))]
public sealed class MobileCanvasScalerPolicy : MonoBehaviour
{
    private void Awake()
    {
        ApplyPolicy();
    }

    private void OnEnable()
    {
        ApplyPolicy();
    }

    public void ApplyPolicy()
    {
        CanvasScaler scaler = GetComponent<CanvasScaler>();
        if (scaler == null)
            return;

        scaler.screenMatchMode = Application.isMobilePlatform
            ? CanvasScaler.ScreenMatchMode.Shrink
            : CanvasScaler.ScreenMatchMode.Expand;
    }
}
