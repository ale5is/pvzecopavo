using UnityEngine;

public class OverPanel : MonoBehaviour
{
	public void Over()
	{
		base.gameObject.SetActive(value: true);
		Animator animator = GetComponent<Animator>();
		if (animator != null)
			animator.Play("OverPanel", 0, 0f);
	}

	public void AnimtionOver()
	{
		if (LVManager.Instance != null)
			LVManager.Instance.OverPanelEvent();
	}
}
