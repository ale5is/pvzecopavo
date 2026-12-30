using System;

/// <summary>
/// Presentation capability for the existing confirmation/log panel.
/// </summary>
public interface ILogPanelPresentation
{
    void DisplayLog(string logContent, Action confirmAction);
    void Confirm();
    void CancelConfirm();
    void Close();
    void SetButtonText(string text);
    void SetButtonVisible(bool visible);
}
