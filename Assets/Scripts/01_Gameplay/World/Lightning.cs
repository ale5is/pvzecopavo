using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Lightning : MonoBehaviour
{
	public ParticleSystem MainLightning;

	public ParticleSystem SubLightning;

	public GameObject MainSpotLight;

	public GameObject AllLight;

	public void LightGrid(Grid grid, PlantBase plant)
	{
		if (grid == null || MapManager.Instance == null ||
			MainSpotLight == null || MainLightning == null ||
			SubLightning == null || AllLight == null)
		{
			Debug.LogWarning("[Lightning] Cannot strike without a grid, map manager and light components.");
			return;
		}

		MapBase currMap = MapManager.Instance.GetCurrMap(grid.Position);
		if (currMap == null)
			return;

		transform.position = grid.Position;
		MainSpotLight.transform.position = grid.Position + new Vector2(0f, 11f);
		if (!PerformanceMode.IsMaximumPerformance)
		{
			MainLightning.Play();
			SubLightning.Play();
		}
		AllLight.SetActive(false);

		if (AudioManager.Instance != null &&
			GameManager.Instance != null &&
			GameManager.Instance.AudioConf != null)
		{
			AudioClip[] clips =
			{
				GameManager.Instance.AudioConf.Thunder,
				GameManager.Instance.AudioConf.Thunder1,
				GameManager.Instance.AudioConf.Thunder2
			};
			AudioClip clip = clips[Random.Range(0, clips.Length)];
			if (clip != null)
				AudioManager.Instance.PlayEFAudio(clip, transform.position, isAll: true);
		}

		SubLightning.transform.position = new Vector3(
			grid.Position.x,
			currMap.transform.position.y + currMap.MapHalfLengthWidth.y
		);
		StartCoroutine(waitLight(grid, plant));
	}

	private IEnumerator waitLight(Grid grid, PlantBase plant)
	{
		yield return new WaitForSeconds(0.3f);
		if (AllLight != null && !PerformanceMode.IsMaximumPerformance)
			AllLight.SetActive(true);
		yield return new WaitForSeconds(0.3f);
		if (grid == null)
			yield break;

		bool flag = false;
		if (GameManager.Instance != null &&
			GameManager.Instance.isClient &&
			grid.CurrPlantBase != null)
		{
			if (grid.CurrPlantBase is Clematis || grid.CurrPlantBase is Umbrellaleaf)
			{
				flag = true;
			}
			else if (grid.CurrPlantBase.CarryPlant is Clematis || grid.CurrPlantBase.CarryPlant is Umbrellaleaf)
			{
				flag = true;
			}
		}
		if (!plant && !flag)
		{
			List<Grid> aroundGrid = MapManager.Instance != null
				? MapManager.Instance.GetAroundGrid(grid, 1)
				: null;
			for (int i = 0; aroundGrid != null && i < aroundGrid.Count; i++)
			{
				if (aroundGrid[i] != null && aroundGrid[i].CurrPlantBase != null)
					aroundGrid[i].CurrPlantBase.Hurt(300f, Vector2.zero, null);
			}
			List<ZombieBase> zombies = ZombieManager.Instance != null
				? ZombieManager.Instance.GetZombies(grid.Position, 2.6f, getHyp: true, needCapsule: false)
				: null;
			for (int j = 0; zombies != null && j < zombies.Count; j++)
				if (zombies[j] != null) zombies[j].BoomHurt(600);

			List<ZombieBase> zombies2 = ZombieManager.Instance != null
				? ZombieManager.Instance.GetZombies(grid.Position, 2.6f, getHyp: false, needCapsule: false)
				: null;
			for (int k = 0; zombies2 != null && k < zombies2.Count; k++)
				if (zombies2[k] != null) zombies2[k].BoomHurt(600);
			if (((zombies != null && zombies.Count > 0) ||
				(zombies2 != null && zombies2.Count > 0)) &&
				AudioManager.Instance != null &&
				GameManager.Instance != null &&
				GameManager.Instance.AudioConf != null)
			{
				AudioClip clip = Random.Range(0, 2) == 0
					? GameManager.Instance.AudioConf.bilibili1
					: GameManager.Instance.AudioConf.bilibili2;
				if (clip != null)
					AudioManager.Instance.PlayEFAudio(clip, transform.position);
			}
		}
		else if (plant != null)
		{
			if (plant is Clematis)
			{
				((Clematis)plant).StruckThis();
			}
			else if (plant is Umbrellaleaf)
			{
				((Umbrellaleaf)plant).StruckThis();
			}
		}
		yield return new WaitForSeconds(0.1f);
		if (AllLight != null)
			AllLight.SetActive(false);
		gameObject.SetActive(false);
	}
}
