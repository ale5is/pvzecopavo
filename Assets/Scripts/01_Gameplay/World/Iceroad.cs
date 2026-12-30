using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Iceroad : MonoBehaviour
{
	public int CurrLine;

	private Transform Mask;

	private Transform Icecap;

	private float lastX = float.MaxValue;

	private float lastX2 = float.MinValue;

	private Grid LastGrid;

	private MapBase CurrMap;

	private List<Grid> barrierGrid = new List<Grid>();

	private Coroutine disappearCoroutine;

	private bool isDead;

	public void CreateInit(Vector3 pos, int line, bool isFacingLeft, float scaleY)
	{
		if (MapManager.Instance == null)
		{
			Debug.LogWarning("[Iceroad] Cannot initialize without MapManager.");
			Object.Destroy(base.gameObject);
			return;
		}

		CurrLine = line;
		CurrMap = MapManager.Instance.GetNearestMap(pos);
		Mask = transform.Find("Mask");
		Icecap = transform.Find("ice_cap");
		if (CurrMap == null || Mask == null || Icecap == null)
		{
			Debug.LogWarning("[Iceroad] Prefab is missing its map, Mask or ice_cap reference.");
			Object.Destroy(base.gameObject);
			return;
		}
		base.transform.SetParent(CurrMap.transform);

		Icecap.localPosition = new Vector3(5.3f, Icecap.localPosition.y);
		Mask.localScale = new Vector3(0f, Mask.localScale.y);
		if (isFacingLeft)
		{
			transform.position = new Vector3(pos.x - 6.6f, pos.y - 0.3f);
			transform.localScale = new Vector3(transform.localScale.x, 1.4f * scaleY, transform.localScale.z);
		}
		else
		{
			transform.position = new Vector3(pos.x + 6.6f, pos.y - 0.3f);
			transform.localScale = new Vector3(0f - transform.localScale.x, 1.4f * scaleY, transform.localScale.z);
		}

		if (MapManager.Instance.iceroads == null)
			MapManager.Instance.iceroads = new List<Iceroad>();
		MapManager.Instance.iceroads.Add(this);
		isDead = false;
	}

	public void startDisappear()
	{
		if (isDead || disappearCoroutine != null)
			return;
		disappearCoroutine = StartCoroutine(Disappear());
	}

	private IEnumerator Disappear()
	{
		int i = 15;
		while (i > 0 && !isDead)
		{
			yield return new WaitForSeconds(2f);
			if (SkyManager.Instance == null || CurrMap == null)
			{
				Dead();
				yield break;
			}
			if (SkyManager.Instance.SnowScale <= 0 && CurrMap.CurrTempt > 0f)
				i -= 2;
		}
		Dead();
	}

	public void Dead()
	{
		if (isDead)
			return;
		isDead = true;

		if (disappearCoroutine != null)
		{
			StopCoroutine(disappearCoroutine);
			disappearCoroutine = null;
		}

		if (barrierGrid != null)
		{
			for (int i = 0; i < barrierGrid.Count; i++)
			{
				if (barrierGrid[i] != null)
					barrierGrid[i].IceRoadNum = Mathf.Max(0, barrierGrid[i].IceRoadNum - 1);
			}
			barrierGrid.Clear();
		}

		if (MapManager.Instance != null && MapManager.Instance.iceroads != null)
			MapManager.Instance.iceroads.Remove(this);

		Object.Destroy(base.gameObject);
	}

	public void ChangeLong(float x)
	{
		if (isDead || Mask == null || Icecap == null || CurrMap == null || MapManager.Instance == null)
			return;

		float num = 0f;
		if (base.transform.localScale.x > 0f)
		{
			if (x > lastX)
			{
				return;
			}
			lastX = x;
			if (x - base.transform.position.x != 6.6f)
			{
				num = Mathf.Abs(x - base.transform.position.x - 6.6f) / 15.8f;
			}
			Icecap.localPosition = new Vector3(5.3f - 10.6f * num, Icecap.localPosition.y);
		}
		else
		{
			if (x < lastX2)
			{
				return;
			}
			lastX2 = x;
			if (x - base.transform.position.x != 6.6f)
			{
				num = Mathf.Abs(base.transform.position.x - x - 6.6f) / 15.8f;
			}
			Icecap.localPosition = new Vector3(5.3f - 10.6f * num, Icecap.localPosition.y);
		}
		Mask.localScale = new Vector3(num, Mask.localScale.y);
		Grid gridByWorldPos = MapManager.Instance.GetGridByWorldPos(Icecap.transform.position, CurrLine);
		if (gridByWorldPos != null &&
			gridByWorldPos != LastGrid &&
			Mathf.Abs(gridByWorldPos.Position.x - x) < 0.7f)
		{
			LastGrid = gridByWorldPos;
			if (!barrierGrid.Contains(gridByWorldPos))
			{
				barrierGrid.Add(gridByWorldPos);
				gridByWorldPos.IceRoadNum++;
			}
		}
	}
}
