using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class ConfirmPanel : MonoBehaviour, IConfirmPanelPresentation
{
	private UnityAction Action;

	public Text TitleText;

	public Text ContentText;

	public Text WarnText;

	public Transform focusOn;

	public void InitEvent(UnityAction action, string Title, string Content, string Warn, Transform focus = null)
	{
		focusOn = focus;
		Action = action;
		base.transform.localScale = Vector3.one;
		if (TitleText != null)
			TitleText.text = Title;
		if (ContentText != null)
			ContentText.text = Content;
		if (WarnText != null)
			WarnText.text = Warn;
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
