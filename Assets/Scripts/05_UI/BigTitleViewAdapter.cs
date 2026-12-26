using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Owns the original title and shadow Text components for BigTitle.
/// </summary>
public sealed class BigTitleViewAdapter : MonoBehaviour, IBigTitleView
{
    [SerializeField] private Text titleText;
    [SerializeField] private Text blackText;

    Text IBigTitleView.TitleText => titleText;
    Text IBigTitleView.BlackText => blackText;
}
