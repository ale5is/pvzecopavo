using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Presentation capability for the existing confirmation dialog.
/// </summary>
public interface IConfirmPanelPresentation
{
    void InitEvent(UnityAction action, string title, string content, string warn, Transform focus = null);
    void Confirm();
    void Cancel();
}
