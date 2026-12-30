using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Owns the three original text components displayed by ConfirmPanel.
/// </summary>
public sealed class ConfirmPanelViewAdapter : MonoBehaviour, IConfirmPanelView
{
    [SerializeField] private Text titleText;
    [SerializeField] private Text contentText;
    [SerializeField] private Text warnText;

    Text IConfirmPanelView.TitleText => titleText;
    Text IConfirmPanelView.ContentText => contentText;
    Text IConfirmPanelView.WarnText => warnText;
}
