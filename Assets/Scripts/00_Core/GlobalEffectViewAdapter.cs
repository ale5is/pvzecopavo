using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Owns the six original icon Image targets displayed by GobalEffManager.
/// </summary>
public sealed class GlobalEffectViewAdapter : MonoBehaviour, IGlobalEffectView
{
    [SerializeField] private List<Image> effImages = new List<Image>();

    IReadOnlyList<Image> IGlobalEffectView.EffImages => effImages;
}
