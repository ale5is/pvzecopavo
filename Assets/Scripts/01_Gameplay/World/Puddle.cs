using System.Collections;
using System.Collections.Generic;
using SocketSave;
using UnityEngine;

public class Puddle : MonoBehaviour
{
	public int OnlineId;

	public SpriteRenderer spriteRenderer;

	public Sprite Puddle2;

	public Sprite Puddle3;

	private Coroutine HurtCoroutine;

	private Coroutine DisplayCoroutine;

	private List<Grid> GridList = new List<Grid>();

	private bool isDisappearing;

	public void CreateInit(List<Grid> gridList, Vector2 pos, int OnlineID)
	{
		if (gridList == null || gridList.Count == 0 || spriteRenderer == null ||
			MapManager.Instance == null)
		{
			Debug.LogWarning("[Puddle] Cannot initialize without grids, renderer and map manager.");
			Object.Destroy(base.gameObject);
			return;
		}

		GridList = new List<Grid>();
		for (int i = 0; i < gridList.Count; i++)
		{
			if (gridList[i] != null && !GridList.Contains(gridList[i]))
				GridList.Add(gridList[i]);
		}
		if (GridList.Count == 0)
		{
			Object.Destroy(base.gameObject);
			return;
		}

		OnlineId = OnlineID;
		base.transform.position = pos;
		MapBase map = MapManager.Instance.GetCurrMap(base.transform.position);
			if (map == null)
			{
				Debug.LogWarning("[Puddle] Cannot initialize puddle outside a live map.");
				Object.Destroy(base.gameObject);
				return;
			}
			base.transform.SetParent(map.transform);
			Color puddleColor = map.puddleColor;
		spriteRenderer.color = new Color(puddleColor.r, puddleColor.g, puddleColor.b, 0f);

		if (GridList.Count == 2)
			spriteRenderer.sprite = Puddle2;
		else if (GridList.Count >= 3)
			spriteRenderer.sprite = Puddle3;

		for (int i = 0; i < GridList.Count; i++)
			GridList[i].isHavePuddle = true;

		isDisappearing = false;
		DisplayCoroutine = StartCoroutine(StartDisplay());
	}

	private IEnumerator StartDisplay()
	{
		if (spriteRenderer == null)
			yield break;

		float a = 0f;
		while (a < 1f && !isDisappearing)
		{
			a += Time.deltaTime;
			yield return null;
			if (spriteRenderer != null)
				spriteRenderer.color = new Color(spriteRenderer.color.r, spriteRenderer.color.g, spriteRenderer.color.b, a);
		}
		DisplayCoroutine = null;
		if (!isDisappearing)
			HurtCoroutine = StartCoroutine(HurtPlant());
	}

	private IEnumerator HurtPlant()
	{
		while (!isDisappearing)
		{
			yield return new WaitForSeconds(1f);
			if (GridList == null)
				yield break;

			for (int i = 0; i < GridList.Count; i++)
			{
				Grid grid = GridList[i];
				PlantBase plant = grid != null ? grid.CurrPlantBase : null;
				if (plant != null && !plant.CanCarryOtherPlant &&
					plant.GetPlantType() != PlantType.CobCannon &&
					plant.GetPlantType() != PlantType.MoonTombStone &&
					!plant.CanPlaceOnWater && !plant.IsZombiePlant)
				{
					plant.Hurt(20f, Vector2.zero, null);
				}
			}
		}
	}

	public void StartDisappear()
	{
		if (isDisappearing)
			return;
		isDisappearing = true;

		if (MapManager.Instance != null && MapManager.Instance.puddles != null)
			MapManager.Instance.puddles.Remove(this);

		if (GameManager.Instance != null &&
			GameManager.Instance.isServer &&
			OnlineNetworkServer.Instance != null)
		{
			SynItem synItem = new SynItem();
			synItem.OnlineId = OnlineId;
			synItem.Type = SynItemType.Puddle;
			OnlineNetworkServer.Instance.SendSynBag(synItem);
		}

		if (DisplayCoroutine != null)
		{
			StopCoroutine(DisplayCoroutine);
			DisplayCoroutine = null;
		}
		if (HurtCoroutine != null)
		{
			StopCoroutine(HurtCoroutine);
			HurtCoroutine = null;
		}
		StartCoroutine(Disappear());
	}

	private IEnumerator Disappear()
	{
		if (spriteRenderer == null)
		{
			Destroy();
			yield break;
		}

		float a = 1f;
		spriteRenderer.color = new Color(spriteRenderer.color.r, spriteRenderer.color.g, spriteRenderer.color.b, 1f);
		while (a > 0f)
		{
			a -= Time.deltaTime;
			yield return null;
			spriteRenderer.color = new Color(spriteRenderer.color.r, spriteRenderer.color.g, spriteRenderer.color.b, a);
		}
		if (GridList != null)
			for (int i = 0; i < GridList.Count; i++)
				if (GridList[i] != null)
					GridList[i].isHavePuddle = false;
		Destroy();
	}

	public void Destroy()
	{
		isDisappearing = true;
		if (DisplayCoroutine != null)
		{
			StopCoroutine(DisplayCoroutine);
			DisplayCoroutine = null;
		}
		if (HurtCoroutine != null)
		{
			StopCoroutine(HurtCoroutine);
			HurtCoroutine = null;
		}
		Object.Destroy(base.gameObject);
	}
}
