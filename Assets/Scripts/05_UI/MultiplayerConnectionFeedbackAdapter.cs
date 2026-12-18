using System;
using UnityEngine;

/// <summary>
/// Bridges network connection feedback to the existing global LogPanel without
/// making OnlineNetworkClient depend on UIManager or MultiplayerUI.
/// </summary>
[DisallowMultipleComponent]
public sealed class MultiplayerConnectionFeedbackAdapter : MonoBehaviour, IMultiplayerConnectionFeedback
{
    public event Action ReconnectRequested;

    public void ShowMessage(string message, bool reconnectOnConfirm)
    {
        ILogPanelPresentation panel = UIManager.Instance != null ? UIManager.Instance.LogPanel : null;
        if (panel == null)
        {
            Debug.LogWarning("[MultiplayerConnectionFeedbackAdapter] LogPanel is unavailable.", this);
            return;
        }

        panel.DisplayLog(message ?? "", reconnectOnConfirm ? HandleReconnectConfirmed : null);
    }

    public void Confirm()
    {
        UIManager.Instance?.LogPanel?.Confirm();
    }

    private void HandleReconnectConfirmed()
    {
        ReconnectRequested?.Invoke();
    }
}
