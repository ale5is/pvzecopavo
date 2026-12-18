using UnityEngine;
using System;
using UnityEngine.UI;

public class LogPanel : MonoBehaviour, ILogPanelPresentation
{
	public Text logText;

	public Text ButtonText;

	public Button Button;

    private Action action;

    public void DisplayLog(string logContent, Action confirmAction)
	{
		base.gameObject.SetActive(value: true);
		if (Button != null)
			Button.gameObject.SetActive(true);
		if (logText != null)
			logText.text = logContent;
		if (ButtonText != null)
			ButtonText.text = "SI";
		action = confirmAction;
	}

	public void Confirm()
	{
		if (AudioManager.Instance != null &&
			GameManager.Instance != null &&
			GameManager.Instance.AudioConf != null)
		{
			AudioManager.Instance.PlayEFAudio(
				GameManager.Instance.AudioConf.GraveButton,
				base.transform.position,
				isAll: true
			);
		}

            Action callback = action;
		action = null;
		Close();
		callback?.Invoke();
	}

	public void CancelConfirm()
	{
		action = null;
		if (Button != null)
			Button.gameObject.SetActive(value: false);
	}

	public void Close()
	{
		action = null;
		base.gameObject.SetActive(value: false);
	}

    public void SetButtonText(string text)
    {
        if (ButtonText != null)
            ButtonText.text = text ?? string.Empty;
    }

    public void SetButtonVisible(bool visible)
    {
        if (Button != null)
            Button.gameObject.SetActive(visible);
    }
}
