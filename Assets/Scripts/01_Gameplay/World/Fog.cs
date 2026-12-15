using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Fog : MonoBehaviour
{
	private class SubFrog
	{
		public SpriteRenderer render;

		private int lightNum;

		public Grid grid;

		private Fog Fog2;

		private float alpha;

		private Coroutine coroutine;

		public int LightNum
		{
			get
			{
				return lightNum;
			}
			set
			{
				lightNum = value;
				if (value < 0)
				{
					lightNum = 0;
				}
				if (Fog2 == null || render == null)
					return;

				if (coroutine != null)
					Fog2.StopCor(coroutine);

				coroutine = Fog2.starcccc(Fade(isDis: lightNum > 0));
			}
		}

		public SubFrog(SpriteRenderer Render, Fog fog, Grid grid2)
		{
			alpha = Render.color.a;
			render = Render;
			Fog2 = fog;
			grid = grid2;
		}

		public void AllDisplay()
		{
			if (render == null)
				return;
			render.enabled = true;
			LightNum = 0;
			render.color = new Color(render.color.r, render.color.g, render.color.b, alpha);
		}

		public void Stop()
		{
			if (coroutine != null && Fog2 != null)
				Fog2.StopCor(coroutine);
			coroutine = null;
		}

		private IEnumerator Fade(bool isDis)
		{
			if (render == null || Fog2 == null)
				yield break;

			if (isDis)
			{
				while (render.color.a > 0f && Fog2.isNormalPos)
				{
					render.color = new Color(render.color.r, render.color.g, render.color.b, render.color.a - 2f * Time.deltaTime);
					yield return null;
				}
			}
			else
			{
				while (render.color.a < alpha && Fog2.isNormalPos)
				{
					render.color = new Color(render.color.r, render.color.g, render.color.b, render.color.a + 2f * Time.deltaTime);
					yield return null;
				}
			}
			if (!Fog2.isNormalPos)
			{
				if (isDis)
				{
					render.enabled = false;
				}
				else
				{
					render.enabled = true;
				}
			}
		}
	}

	public GameObject subFog;

	public MapBase currMap;

	public List<Sprite> sprites = new List<Sprite>();

	private bool isOpen;

	private Coroutine BackCoroutine;

	private bool isNormalPos;

	private float OutX;

	private float velocity;

	private Coroutine MoveCoroutine;

	private Dictionary<Vector2Int, SubFrog> pairs = new Dictionary<Vector2Int, SubFrog>();

	public bool IsOpen
	{
		get
		{
			return isOpen;
		}
		set
		{
			isOpen = value;
		}
	}

	private void Start()
	{
		Transform fogTransform = transform.Find("fog");
		SpriteRenderer fogRenderer = fogTransform != null
			? fogTransform.GetComponent<SpriteRenderer>()
			: null;
		if (fogRenderer != null)
			fogRenderer.sortingOrder = 1902;
	}

	public void CreateFog(int FogNum)
	{
		if (currMap == null && transform.parent != null)
			currMap = transform.parent.GetComponent<MapBase>();

		if (currMap == null || currMap.GridList == null ||
			subFog == null || sprites == null || sprites.Count == 0)
		{
			Debug.LogWarning("[Fog] Cannot create fog without a map, sub-fog prefab and sprites.");
			return;
		}

		if (MoveCoroutine != null)
		{
			StopCoroutine(MoveCoroutine);
			MoveCoroutine = null;
		}
		if (BackCoroutine != null)
		{
			StopCoroutine(BackCoroutine);
			BackCoroutine = null;
		}

		IsOpen = true;
		ClearFog();
		isNormalPos = false;
		transform.position = new Vector3(0f, currMap.transform.position.y);
		List<Grid> gridList = currMap.GridList;
		int num = currMap.MapGridNum.x - Mathf.Clamp(FogNum, 0, currMap.MapGridNum.x);
		OutX = transform.position.x;

		for (int i = 0; i < gridList.Count; i++)
		{
			Grid grid = gridList[i];
			if (grid == null || grid.Point.x < num || pairs.ContainsKey(grid.Point))
				continue;

			GameObject fogObject = Object.Instantiate(subFog);
			SpriteRenderer component = fogObject != null
				? fogObject.GetComponent<SpriteRenderer>()
				: null;
			if (component == null)
			{
				if (fogObject != null)
					Object.Destroy(fogObject);
				continue;
			}

			component.transform.position = grid.Position;
			component.sprite = sprites[Random.Range(0, sprites.Count)];
			component.sortingOrder = 1903;
			component.transform.SetParent(transform);
			component.color = new Color(1f, 1f, 1f, grid.Point.x == num ? 0.85f : 0.9f);

			if (pairs.Count == 0)
				OutX = 0f - grid.Position.x + 13.4f;
			pairs.Add(grid.Point, new SubFrog(component, this, grid));
		}

		transform.position = new Vector3(OutX, transform.position.y);
	}

	private void ClearFog()
	{
		if (pairs == null)
		{
			pairs = new Dictionary<Vector2Int, SubFrog>();
			return;
		}

		foreach (KeyValuePair<Vector2Int, SubFrog> pair in pairs)
		{
			if (pair.Value == null)
				continue;
			pair.Value.Stop();
			if (pair.Value.render != null)
				Object.Destroy(pair.Value.render.gameObject);
		}
		pairs.Clear();
	}

	public void LightFog(Vector2Int pos, int x, int y, bool isLight, bool noCorner, int lightNum)
	{
		if (pairs == null || x < 0 || y < 0 || lightNum <= 0)
			return;

		Vector2Int vector2Int = pos - new Vector2Int(x, y);
		int num = 2 * x + 1;
		int num2 = 2 * y + 1;
		for (int i = 0; i < num; i++)
		{
			for (int j = 0; j < num2; j++)
			{
				if (pairs.ContainsKey(vector2Int + new Vector2Int(i, j)) && (!noCorner || ((i != 0 || j != 0) && (i != 0 || j != num2 - 1) && (i != num - 1 || j != 0) && (i != num - 1 || j != num2 - 1))))
				{
					if (isLight)
					{
						pairs[vector2Int + new Vector2Int(i, j)].LightNum += lightNum;
					}
					else
					{
						pairs[vector2Int + new Vector2Int(i, j)].LightNum -= lightNum;
					}
				}
			}
		}
	}

	private void StopMovementCoroutines()
	{
		if (MoveCoroutine != null)
		{
			StopCoroutine(MoveCoroutine);
			MoveCoroutine = null;
		}
		if (BackCoroutine != null)
		{
			StopCoroutine(BackCoroutine);
			BackCoroutine = null;
		}
	}

	public void Blow()
	{
		if (isOpen)
		{
			StopMovementCoroutines();
			MoveCoroutine = StartCoroutine(MoveOut(8f));
		}
	}

	public void CloseFog()
	{
		if (IsOpen)
		{
			IsOpen = false;
			StopMovementCoroutines();
			MoveCoroutine = StartCoroutine(MoveOut(1f));
		}
	}

	private IEnumerator MoveOut(float speed)
	{
		isNormalPos = false;
		while (base.transform.position.x < OutX)
		{
			yield return null;
			base.transform.Translate(new Vector2(3f, 0f) * speed * Time.deltaTime);
		}
		if (IsOpen)
		{
			if (BackCoroutine != null)
			{
				StopCoroutine(BackCoroutine);
				BackCoroutine = null;
			}
			BackCoroutine = StartCoroutine(MoveBack(2f, 0.45f));
			{
				foreach (KeyValuePair<Vector2Int, SubFrog> pair in pairs)
				{
					if (pair.Value != null)
						pair.Value.AllDisplay();
				}
				yield break;
			}
		}
		ClearFog();
		MoveCoroutine = null;
	}

	public void MoveIn()
	{
		if (isOpen)
		{
			StopMovementCoroutines();
			MoveCoroutine = StartCoroutine(MoveBack(0f, 0.45f));
		}
	}

	private IEnumerator MoveBack(float delay, float speed)
	{
		yield return new WaitForSeconds(delay);
		if (pairs == null)
			yield break;
		while (base.transform.position.x > 1f)
		{
			yield return null;
			float x = Mathf.SmoothDamp(base.transform.position.x, 0f, ref velocity, speed);
			base.transform.position = new Vector3(x, base.transform.position.y, base.transform.position.z);
		}
		while (base.transform.position.x > 0f)
		{
			base.transform.Translate(new Vector2(-6f, 0f) * speed * Time.deltaTime);
			yield return null;
		}
		isNormalPos = true;
		foreach (KeyValuePair<Vector2Int, SubFrog> pair in pairs)
		{
			if (pair.Value != null && pair.Value.grid != null)
				pair.Value.LightNum = pair.Value.grid.LightNum;
		}
		BackCoroutine = null;
		MoveCoroutine = null;
	}

	private Coroutine starcccc(IEnumerator enumerator)
	{
		return StartCoroutine(enumerator);
	}

	private void StopCor(Coroutine enumerator)
	{
		if (enumerator != null)
			StopCoroutine(enumerator);
	}
}
