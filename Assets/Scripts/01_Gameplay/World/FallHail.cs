using System.Collections.Generic;
using UnityEngine;

public class FallHail : MonoBehaviour
{
	public Sprite HailType1;

	public Sprite HailType2;

	public Sprite HailType3;

	private Grid CurrGrid;

	private float Scale;

	private bool CheckUmbrella;

	private bool isHitUmbrella;

	private void ReturnToPool()
	{
		CurrGrid = null;
		if (PoolManager.Instance != null &&
			GameManager.Instance != null &&
			GameManager.Instance.GameConf != null &&
			GameManager.Instance.GameConf.FallHail != null)
		{
			PoolManager.Instance.PushObj(
				GameManager.Instance.GameConf.FallHail,
				base.gameObject
			);
		}
		else
		{
			Object.Destroy(base.gameObject);
		}
	}

	private void SpawnImpactParticle()
	{
		if (PoolManager.Instance == null ||
			GameManager.Instance == null ||
			GameManager.Instance.GameConf == null ||
			GameManager.Instance.GameConf.BigHailParticle == null)
		{
			return;
		}

		GameObject particle = PoolManager.Instance.GetObj(GameManager.Instance.GameConf.BigHailParticle, base.transform.parent);
		if (particle != null)
		{
			particle.transform.SetParent(base.transform.parent);
			particle.transform.position = CurrGrid != null
				? CurrGrid.Position
				: base.transform.position;
		}
	}

	private void Update()
	{
		if (CurrGrid == null)
		{
			ReturnToPool();
			return;
		}

		base.transform.position = Vector2.MoveTowards(
			base.transform.position,
			CurrGrid.Position,
			15f * Time.deltaTime
		);

		if (!CheckUmbrella &&
			base.transform.position.y - CurrGrid.Position.y < 0.8f)
		{
			CheckUmbrella = true;
			if (MapManager.Instance != null)
			{
				List<Grid> aroundGrid = MapManager.Instance.GetAroundGrid(CurrGrid, 1);
				for (int i = 0; aroundGrid != null && i < aroundGrid.Count; i++)
				{
					Grid grid = aroundGrid[i];
					PlantBase plant = grid != null ? grid.CurrPlantBase : null;
					if (plant == null)
						continue;

					Umbrellaleaf umbrella = plant as Umbrellaleaf;
					if (umbrella == null)
						umbrella = plant.CarryPlant as Umbrellaleaf;

					if (umbrella != null && umbrella.Block(150f * Scale))
						isHitUmbrella = true;
				}
			}
		}

		// A successful umbrella block intercepts the hail before it can damage the impact tile.
		if (isHitUmbrella)
		{
			SpawnImpactParticle();
			ReturnToPool();
			return;
		}

		if (base.transform.position.y > CurrGrid.Position.y)
			return;

		if (CurrGrid.isNoIceWater)
		{
			if (PoolManager.Instance != null &&
				GameManager.Instance != null &&
				GameManager.Instance.GameConf != null &&
				GameManager.Instance.GameConf.Splash != null)
			{
				GameObject splashObject = PoolManager.Instance.GetObj(
					GameManager.Instance.GameConf.Splash
				);
				Splash splash = splashObject != null
					? splashObject.GetComponent<Splash>()
					: null;
				if (splash != null)
					splash.CreateInit(
						new Vector2(base.transform.position.x, CurrGrid.Position.y),
						CurrGrid.Point.y
					);
				else if (splashObject != null)
					Object.Destroy(splashObject);
			}

			if (AudioManager.Instance != null &&
				GameManager.Instance != null &&
				GameManager.Instance.AudioConf != null)
			{
				AudioClip clip = Random.Range(1, 3) == 1
					? GameManager.Instance.AudioConf.DropWater
					: GameManager.Instance.AudioConf.ZombieEnteringWater;
				if (clip != null)
					AudioManager.Instance.PlayEFAudio(clip, base.transform.position);
			}
		}
		else
		{
			SpawnImpactParticle();
		}

		PlantBase targetPlant = CurrGrid.CurrPlantBase;
		if (targetPlant != null)
		{
			targetPlant.Ice();
			targetPlant.Hurt(150f * Scale, Vector2.down, null);
		}

		if (ZombieManager.Instance != null)
		{
			ZombieBase zombie = ZombieManager.Instance.GetZombieByLineMinDisNoDir(
				CurrGrid.Point.y,
				base.transform.position,
				getHyp: false
			);
			if (zombie == null)
			{
				zombie = ZombieManager.Instance.GetZombieByLineMinDisNoDir(
					CurrGrid.Point.y,
					base.transform.position,
					getHyp: true
				);
			}

			if (zombie != null &&
				Mathf.Abs(base.transform.position.x - zombie.transform.position.x) < 0.4f)
			{
				zombie.Ice();
				zombie.Hurt((int)(300f * Scale), Vector2.down);
			}
		}

		ReturnToPool();
	}

	public void CreateInit(Grid grid, float scale, int type)
	{
		SpriteRenderer spriteRenderer = GetComponent<SpriteRenderer>();
		MapBase nearestMap = grid != null && MapManager.Instance != null
			? MapManager.Instance.GetNearestMap(grid.Position)
			: null;
		if (grid == null || nearestMap == null || spriteRenderer == null)
		{
			Debug.LogWarning("[FallHail] Cannot initialize hail without a grid, map and SpriteRenderer.");
			Object.Destroy(base.gameObject);
			return;
		}

		Scale = Mathf.Max(0f, scale);
		CurrGrid = grid;
		CheckUmbrella = false;
		isHitUmbrella = false;
		base.transform.localScale = new Vector3(0.2f, 0.2f) * Scale;
		PoolManager.AttachToMapRoot(base.gameObject, nearestMap);
		base.transform.position = new Vector3(
			grid.Position.x,
			nearestMap.transform.position.y + nearestMap.MapHalfLengthWidth.y
		);

		switch (type)
		{
			case 1: spriteRenderer.sprite = HailType1; break;
			case 2: spriteRenderer.sprite = HailType2; break;
			default: spriteRenderer.sprite = HailType3; break;
		}
	}
}
