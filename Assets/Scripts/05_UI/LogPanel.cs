using UnityEngine;
using System;
using System.Linq;

public class LogPanel : MonoBehaviour, ILogPanelPresentation
{
    private ILogPanelView view;

    private ILogPanelView View => view != null ? view : ResolveView();

    private void Awake()
    {
        ResolveView();
    }

    private ILogPanelView ResolveView()
    {
        ILogPanelView[] providers = GetComponents<MonoBehaviour>()
            .OfType<ILogPanelView>().ToArray();
        if (providers.Length == 1)
            view = providers[0];
        else if (providers.Length != 0 || view == null)
            Debug.LogError("[LogPanel] Expected exactly one same-object view provider.", this);
        return view;
    }

    private Action action;

    public void DisplayLog(string logContent, Action confirmAction)
	{
		base.gameObject.SetActive(value: true);
        ILogPanelView currentView = View;
		if (currentView?.Button != null)
			currentView.Button.gameObject.SetActive(true);
		if (currentView?.LogText != null)
			currentView.LogText.text = logContent;
		if (currentView?.ButtonText != null)
			currentView.ButtonText.text = "SI";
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
        if (View?.Button != null)
            View.Button.gameObject.SetActive(value: false);
	}

	public void Close()
	{
		action = null;
		base.gameObject.SetActive(value: false);
	}

    public void SetButtonText(string text)
    {
        if (View?.ButtonText != null)
            View.ButtonText.text = text ?? string.Empty;
    }

    public void SetButtonVisible(bool visible)
    {
        if (View?.Button != null)
            View.Button.gameObject.SetActive(visible);
    }
}
