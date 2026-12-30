using System.Collections.Generic;
using UnityEngine;

public class MapCloud : MonoBehaviour
{
	public List<Sprite> CloudSprites = new List<Sprite>();

	private SpriteRenderer REnderer;

	private float BaseSpeed;

	public MapBase CurrMap { get; private set; }

	private bool isShadow;

	private void Update()
	{
		if (CurrMap == null)
		{
			Object.Destroy(base.gameObject);
			return;
		}
		if (SkyManager.Instance == null)
			return;

		int direction = SkyManager.Instance.WindTowardRight ? 1 : -1;
		if (CurrMap.IsFacingLeft)
			direction *= -1;

		base.transform.position +=
			new Vector3(direction, 0f) *
			BaseSpeed *
			Time.deltaTime *
			(1f + (float)SkyManager.Instance.WindScale * 0.1f);

		if (base.transform.position.x > 17.5f ||
			base.transform.position.x < -17.5f)
		{
			CurrMap.MapCloudClear(this);
			Object.Destroy(base.gameObject);
		}
	}

	public void CreateInit(bool isShadow, MapBase map)
	{
		if (CloudSprites == null || CloudSprites.Count == 0 || map == null)
		{
			Debug.LogWarning("[MapCloud] Cannot initialize a cloud without a map and sprites.");
			Object.Destroy(base.gameObject);
			return;
		}

		int spriteId = Random.Range(0, CloudSprites.Count);
		ClientInit(isShadow, map, Random.Range(0.3f, 1f), spriteId);
	}

	public void ClientInit(bool isShadow, MapBase map, float speed, int spriteId)
	{
		CurrMap = null;
		if (map == null || CloudSprites == null ||
			spriteId < 0 || spriteId >= CloudSprites.Count)
		{
			Debug.LogWarning("[MapCloud] Ignored cloud initialization with invalid map or sprite index.");
			Object.Destroy(base.gameObject);
			return;
		}

		REnderer = GetComponent<SpriteRenderer>();
		if (REnderer == null || SkyManager.Instance == null)
		{
			Debug.LogWarning("[MapCloud] Cloud prefab is missing SpriteRenderer or SkyManager.");
			Object.Destroy(base.gameObject);
			return;
		}

		this.isShadow = isShadow;
		CurrMap = map;
		base.transform.SetParent(map.transform);
		BaseSpeed = Mathf.Max(0f, speed);
		REnderer.sprite = CloudSprites[spriteId];
		int rainScale = SkyManager.Instance.RainScale;
		REnderer.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
		if (isShadow)
		{
			REnderer.sortingOrder = 1900;
			float num = Random.Range(0.5f, 1.5f) + (float)rainScale * 0.05f;
			base.transform.localScale = new Vector3(num, num);
			REnderer.color = new Color(0f, 0f, 0f, 0.12f - (float)rainScale * 0.01f);
		}
		else
		{
			REnderer.color = Color.white;
		}
	}

	public float GetBaseSpeed()
	{
		return BaseSpeed;
	}

	public int GetSpriteId()
	{
		return REnderer != null && CloudSprites != null
			? CloudSprites.IndexOf(REnderer.sprite)
			: -1;
	}

	public void SetTimeColor(Color color)
	{
		if (!isShadow && REnderer != null)
			REnderer.color = new Color(color.r, color.g, color.b, 1f);
	}
}
