using UnityEngine.UI;

/// <summary>
/// Serialized text bindings for the confirmation dialog view.
/// </summary>
public interface IConfirmPanelView
{
    Text TitleText { get; }
    Text ContentText { get; }
    Text WarnText { get; }
}
