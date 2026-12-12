using System.Collections;
using UnityEngine;

public class Crater : MonoBehaviour
{
	public Sprite Crater1;

	public Sprite Crater2;

	public Sprite WaterCrater1;

	public Sprite WaterCrater2;

	public Sprite HardCrater1;

	public Sprite HardCrater2;

	private SpriteRenderer renderer1;

	private Grid currGrid;

	public void CreateInit(bool isWater, Grid grid)
	{
		currGrid = grid;
		renderer1 = GetComponent<SpriteRenderer>();
		if (currGrid == null || renderer1 == null)
		{
			Debug.LogWarning("[Crater] Cannot initialize crater without grid and SpriteRenderer.");
			Object.Destroy(base.gameObject);
			return;
		}
		if (isWater)
		{
			renderer1.sprite = WaterCrater1;
		}
		else if (grid.isHardGrid)
		{
			renderer1.sprite = HardCrater1;
		}
		else
		{
			renderer1.sprite = Crater1;
		}
		StartCoroutine(Fade());
	}

	private IEnumerator Fade()
	{
		if (renderer1 == null || currGrid == null)
			yield break;

		yield return new WaitForSeconds(90f);
		if (renderer1 == null || currGrid == null)
			yield break;

		if (renderer1.sprite == Crater1)
		{
			renderer1.sprite = Crater2;
		}
		else if (renderer1.sprite == WaterCrater1)
		{
			renderer1.sprite = WaterCrater2;
		}
		else
		{
			renderer1.sprite = HardCrater2;
		}
		yield return new WaitForSeconds(90f);
		if (currGrid != null)
			currGrid.HaveCrater = false;
	}

	public void DestoryThis()
	{
		StopAllCoroutines();
		Object.Destroy(base.gameObject);
	}
}
