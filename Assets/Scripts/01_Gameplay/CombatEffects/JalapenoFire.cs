using UnityEngine;
using UnityEngine.Rendering;

public class JalapenoFire : MonoBehaviour
{
	private Animator animator;
	private bool hasSavedAnimatorState;
	private bool originalAnimatorEnabled;

	public void SetMaximumPerformance(bool enabled)
	{
		if (animator == null)
			animator = GetComponent<Animator>();

		if (animator == null)
			return;

		if (enabled)
		{
			if (!hasSavedAnimatorState)
			{
				originalAnimatorEnabled = animator.enabled;
				hasSavedAnimatorState = true;
			}
			animator.enabled = false;
		}
		else if (hasSavedAnimatorState)
		{
			animator.enabled = originalAnimatorEnabled;
			hasSavedAnimatorState = false;
		}
	}

	public void CreateInit(Vector2 pos, int sort)
	{
		if (animator == null)
		{
			animator = GetComponent<Animator>();
		}
		animator.GetComponent<SortingGroup>().sortingOrder = sort;
		base.transform.position = pos + new Vector2(0.6f, 0f);
		animator.Play("anim_flame", 0, 0f);
		animator.SetInteger("Change", 0);
	}

	public void DisAppear()
	{
		animator.SetInteger("Change", 1);
	}
}
