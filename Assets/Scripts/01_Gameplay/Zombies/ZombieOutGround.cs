using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Rendering;

public class ZombieOutGround : MonoBehaviour
{
	public Animator HandUp;

	public SpriteMask Mask;

	public ParticleSystem DirtParticle;

	private Grid GoalGrid;

	private ZombieBase Goalzombie;

	private UnityAction overAction;

	private bool isStart;

	private void ReturnToPool()
	{
		GameObject prefab = GameManager.Instance != null && GameManager.Instance.GameConf != null ? GameManager.Instance.GameConf.ZombieOutGround : null;
		if (prefab != null && PoolManager.Instance != null)
		{
			PoolManager.Instance.PushObj(prefab, base.gameObject);
			return;
		}
		Debug.LogError("[ZombieOutGround] Its configured prefab is unavailable; destroying the finished effect.");
		base.gameObject.SetActive(false);
		Object.Destroy(base.gameObject);
	}

	private void Update()
	{
		if (!isStart)
			return;
		if (Goalzombie == null || GoalGrid == null)
		{
			Debug.LogWarning("[ZombieOutGround] The target zombie or grid disappeared during the emergence effect.");
			ReturnToPool();
			return;
		}
		if (Goalzombie.transform.position.y < GoalGrid.Position.y)
		{
			Goalzombie.transform.Translate(new Vector2(0f, 6f) * Time.deltaTime);
			return;
		}
		if (overAction != null)
			overAction();
		if (this != null)
			ReturnToPool();
	}

	public bool CreateInit(Grid grid, ZombieBase zombie, UnityAction action, bool needArm)
	{
		isStart = false;
		if (grid == null || zombie == null || Mask == null || HandUp == null || DirtParticle == null)
		{
			Debug.LogError("[ZombieOutGround] Cannot initialize: grid, zombie, mask, hand or dirt particle is missing.");
			Object.Destroy(base.gameObject);
			return false;
		}
		GoalGrid = grid;
		Goalzombie = zombie;
		overAction = action;
		SortingGroup handSorting = HandUp.GetComponent<SortingGroup>();
		SortingGroup dirtSorting = DirtParticle.GetComponent<SortingGroup>();
		if (handSorting == null || dirtSorting == null)
		{
			Debug.LogError("[ZombieOutGround] HandUp or DirtParticle is missing SortingGroup.");
			Object.Destroy(base.gameObject);
			return false;
		}
		Mask.backSortingOrder = grid.Point.y * 200 + 191;
		Mask.frontSortingOrder = grid.Point.y * 200 + 192;
		handSorting.sortingOrder = grid.Point.y * 200 + 191;
		dirtSorting.sortingOrder = grid.Point.y * 200 + 192;
		zombie.transform.position = new Vector3(base.transform.position.x, base.transform.position.y - 2.5f);
		if (GoalGrid.isNoIceWater)
		{
			StartCoroutine(ZombieOut(0.4f));
			HandUp.gameObject.SetActive(value: false);
			DirtParticle.gameObject.SetActive(value: false);
			return true;
		}
		DirtParticle.gameObject.SetActive(value: true);
		if (AudioManager.Instance != null && GameManager.Instance != null && GameManager.Instance.AudioConf != null)
			AudioManager.Instance.PlayEFAudio(GameManager.Instance.AudioConf.DirtRise, base.transform.position);
		if (needArm)
		{
			HandUp.gameObject.SetActive(value: true);
			StartCoroutine(ZombieOut(1f));
		}
		else
		{
			HandUp.gameObject.SetActive(value: false);
			StartCoroutine(ZombieOut(0.4f));
		}
		return true;
	}

	private IEnumerator ZombieOut(float time)
	{
		yield return new WaitForSeconds(time);
		isStart = true;
	}
}
