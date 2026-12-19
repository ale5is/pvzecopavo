using System.Linq;
using UnityEngine;
using UnityEngine.Events;

public class ConfirmPanel : MonoBehaviour, IConfirmPanelPresentation
{
	private UnityAction Action;
	private IConfirmPanelView view;
	[System.NonSerialized] private Transform focusOn;

	private IConfirmPanelView ResolveView()
	{
		if (view != null)
			return view;

		IConfirmPanelView[] providers = GetComponents<MonoBehaviour>()
			.OfType<IConfirmPanelView>().ToArray();
		if (providers.Length != 1)
		{
			Debug.LogError("[ConfirmPanel] Expected exactly one same-object ConfirmPanel view provider.", this);
			return null;
		}

		view = providers[0];
		return view;
	}

	public void InitEvent(UnityAction action, string Title, string Content, string Warn, Transform focus = null)
	{
		IConfirmPanelView panelView = ResolveView();
		focusOn = focus;
		Action = action;
		base.transform.localScale = Vector3.one;
		if (panelView != null && panelView.TitleText != null)
			panelView.TitleText.text = Title;
		if (panelView != null && panelView.ContentText != null)
			panelView.ContentText.text = Content;
		if (panelView != null && panelView.WarnText != null)
			panelView.WarnText.text = Warn;
		base.gameObject.SetActive(value: true);
	}

	public void Confirm()
	{
		UnityAction action = Action;
		Action = null;
		focusOn = null;
		base.transform.localScale = Vector3.zero;

		// Confirmation callbacks are one-shot. Clear the stored delegate before
		// invoking it so duplicate UI events cannot repeat purchases/deletions.
		action?.Invoke();
	}

	public void Cancel()
	{
		Action = null;
		base.transform.localScale = Vector3.zero;

		Transform previousFocus = focusOn;
		focusOn = null;
		if (previousFocus != null)
		{
			previousFocus.gameObject.SetActive(value: true);
		}
	}
}
