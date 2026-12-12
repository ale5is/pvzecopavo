using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public class Portal : MonoBehaviour
{
	private PortalController Controller;

	public Grid CurrGrid;

	private bool CanTp;

	private Animator animator;

	private SortingGroup Sorting;

	private Collider2D collider2;

	public void InitThis(Grid grid, PortalController controller)
	{
		if (grid == null || controller == null)
		{
			Debug.LogWarning("[Portal] Cannot initialize without a grid and controller.");
			return;
		}

		Controller = controller;
		animator = GetComponent<Animator>();
		Sorting = GetComponent<SortingGroup>();
		collider2 = GetComponent<Collider2D>();
		CanTp = false;
		if (collider2 != null)
			collider2.enabled = false;
		else
			Debug.LogWarning("[Portal] Missing Collider2D; portal will remain non-interactive.");

		CurrGrid = grid;
		if (Sorting != null)
			Sorting.sortingOrder = CurrGrid.Point.y * 200 + 198;
		transform.position = grid.Position + new Vector2(0.6f, 0.1f);

		if (AudioManager.Instance != null &&
			GameManager.Instance != null &&
			GameManager.Instance.AudioConf != null &&
			GameManager.Instance.AudioConf.Portal != null)
		{
			AudioManager.Instance.PlayEFAudio(
				GameManager.Instance.AudioConf.Portal,
				transform.position
			);
		}
	}

	public void ResetThis(Grid grid)
	{
		if (grid == null)
			return;

		CanTp = false;
		if (collider2 != null)
			collider2.enabled = false;
		CurrGrid = grid;
		if (animator != null)
			animator.Play("Anim3");
		if (Sorting != null)
			Sorting.sortingOrder = CurrGrid.Point.y * 200 + 192;
		transform.position = CurrGrid.Position + new Vector2(0.6f, 0.1f);
	}

	public void OpenOver()
	{
		if (CurrGrid == null || collider2 == null)
			return;
		CanTp = true;
		collider2.enabled = true;
		if (animator != null)
			animator.Play("Anim2");
	}

	public void CloseOver()
	{
		CanTp = false;
		if (collider2 != null)
			collider2.enabled = false;
		if (CurrGrid != null)
			transform.position = CurrGrid.Position + new Vector2(0.7f, 0.1f);
		if (animator != null)
			animator.Play("Anim1");

		if (AudioManager.Instance != null &&
			GameManager.Instance != null &&
			GameManager.Instance.AudioConf != null &&
			GameManager.Instance.AudioConf.Portal != null)
		{
			AudioManager.Instance.PlayEFAudio(
				GameManager.Instance.AudioConf.Portal,
				transform.position
			);
		}
	}

	public Portal GetNextPortal()
	{
		return Controller != null
			? Controller.GetNextPortal(this)
			: null;
	}

	private void FixedUpdate()
	{
		if (!CanTp || CurrGrid == null ||
			Controller == null || ZombieManager.Instance == null)
		{
			return;
		}

		List<ZombieBase> zombiesByLine = ZombieManager.Instance.GetZombiesByLine(
			CurrGrid.Point.y,
			transform.position,
			0.5f,
			needCapsule: false
		);
		if (zombiesByLine == null)
			return;

		Portal nextPortal = Controller.GetNextPortal(this);
		if (nextPortal == null || nextPortal.CurrGrid == null)
			return;

		for (int i = 0; i < zombiesByLine.Count; i++)
		{
			ZombieBase zombie = zombiesByLine[i];
			if (zombie == null || zombie.dontChangeState)
				continue;

			if (zombie.IsFacingLeft && zombie.transform.position.x > transform.position.x)
			{
				zombie.TeleportTo(new Vector2(nextPortal.transform.position.x - 0.2f, nextPortal.CurrGrid.Position.y));
			}
			else if (!zombie.IsFacingLeft && zombie.transform.position.x <= transform.position.x)
			{
				zombie.TeleportTo(new Vector2(nextPortal.transform.position.x + 0.2f, nextPortal.CurrGrid.Position.y));
			}
		}
	}
}
