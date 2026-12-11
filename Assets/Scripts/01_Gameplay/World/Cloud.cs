using System.Collections.Generic;
using UnityEngine;

public class Cloud : MonoBehaviour
{
	public Animator animator;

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

	public SpriteRenderer spriteRenderer;

	public SpriteRenderer spriteRenderer2;

	public List<Sprite> cloudSprites = new List<Sprite>();

	private void Start()
	{
		PlayOver();
	}

	public void PlayOver()
	{
		if (cloudSprites == null || cloudSprites.Count == 0 ||
			spriteRenderer == null || spriteRenderer2 == null)
		{
			Debug.LogWarning("[Cloud] Cloud prefab has no usable sprites or renderers.");
			return;
		}

		if (animator != null)
			animator.speed = Random.Range(0.4f, 1f);

		int firstIndex = Random.Range(0, cloudSprites.Count);
		int secondIndex = firstIndex;
		if (cloudSprites.Count > 1)
		{
			secondIndex = Random.Range(0, cloudSprites.Count - 1);
			if (secondIndex >= firstIndex)
				secondIndex++;
		}

		spriteRenderer.sprite = cloudSprites[firstIndex];
		spriteRenderer2.sprite = cloudSprites[secondIndex];
	}
}
