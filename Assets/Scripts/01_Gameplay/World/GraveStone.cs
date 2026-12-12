using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public class GraveStone : MonoBehaviour
{
	public SpriteRenderer REnderer;

	public ParticleSystem DirtPs;

	public List<Sprite> StoneSprites = new List<Sprite>();

	public SpriteMask mask;

	public int TypeId;

	public void CreateInit(Grid grid)
	{
		SortingGroup dirtSorting = DirtPs != null
			? DirtPs.GetComponent<SortingGroup>()
			: null;
		if (grid == null || mask == null || DirtPs == null ||
			REnderer == null || dirtSorting == null ||
			StoneSprites == null || StoneSprites.Count == 0)
		{
			Debug.LogWarning("[GraveStone] Cannot initialize without grid and prefab assets.");
			Object.Destroy(base.gameObject);
			return;
		}

		mask.enabled = true;
		transform.position = grid.Position;
		DirtPs.Play();
		DirtPs.transform.localScale = Vector3.one;
		DirtPs.transform.position = grid.Position + new Vector2(0f, -0.7f);
		dirtSorting.sortingOrder = grid.Point.y * 200 + 101;
		REnderer.transform.position = grid.Position + new Vector2(0f, -1.5f);
		TypeId = Random.Range(0, StoneSprites.Count);
		REnderer.sprite = StoneSprites[TypeId];
		REnderer.sortingOrder = grid.Point.y * 200 + 100;
		mask.frontSortingOrder = REnderer.sortingOrder;
		mask.backSortingOrder = REnderer.sortingOrder - 1;

		if (AudioManager.Instance != null &&
			GameManager.Instance != null &&
			GameManager.Instance.AudioConf != null &&
			GameManager.Instance.AudioConf.DirtRise != null)
		{
			AudioManager.Instance.PlayEFAudio(
				GameManager.Instance.AudioConf.DirtRise,
				transform.position
			);
		}
		StartCoroutine(MoveUp(grid.Position.y - 0.1f));
	}

	private IEnumerator MoveUp(float Y)
	{
		if (REnderer == null || DirtPs == null || mask == null)
			yield break;

		while (REnderer != null && REnderer.transform.position.y < Y)
		{
			yield return null;
			REnderer.transform.Translate(new Vector2(0f, 3f) * Time.deltaTime);
		}
		DirtPs.gameObject.SetActive(value: false);
		mask.enabled = false;
	}

	public void ClientSynType(int type)
	{
		if (REnderer == null || StoneSprites == null ||
			type < 0 || type >= StoneSprites.Count)
			return;

		TypeId = type;
		REnderer.sprite = StoneSprites[TypeId];
	}

	public void DestoryThis()
	{
		if (DirtPs != null)
		{
			DirtPs.transform.SetParent(base.transform);
			DirtPs.gameObject.SetActive(false);
		}
		Object.Destroy(base.gameObject);
	}
}
