using UnityEngine;
using UnityEngine.Rendering;

public abstract class CharredZombie : MonoBehaviour
{
	protected Animator animator;

	protected abstract GameObject Prefab { get; }

	public void CreateInit(Vector2 pos, Vector2 offset, int sort, bool isLeft, Vector3 scale, int SpCode = 0)
	{
		PoolManager.AttachToRuntimeRoot(base.gameObject);
		animator = base.transform.Find("Animation").GetComponent<Animator>();
		base.transform.localScale = scale;
		base.transform.localScale = new Vector2(Mathf.Abs(base.transform.localScale.x), base.transform.localScale.y);
		if (!isLeft)
		{
			base.transform.localScale = new Vector2(0f - base.transform.localScale.x, base.transform.localScale.y);
		}
		if (!isLeft)
		{
			base.transform.position = pos + MyTool.ReverseX(offset);
		}
		else
		{
			base.transform.position = pos + offset;
		}
		animator.GetComponent<SortingGroup>().sortingOrder = sort;
		OwnerInit(SpCode);
	}

	protected virtual void OwnerInit(int SpCode)
	{
	}

	private void ReturnToPool()
	{
		GameObject prefab = GameManager.Instance != null && GameManager.Instance.GameConf != null ? Prefab : null;
		if (prefab != null && PoolManager.Instance != null)
		{
			PoolManager.Instance.PushObj(prefab, base.gameObject);
			return;
		}
		Debug.LogError("[CharredZombie] Its configured prefab is unavailable; destroying the finished effect.");
		base.gameObject.SetActive(false);
		Object.Destroy(base.gameObject);
	}

	private void Update()
	{
		if (animator != null && animator.GetCurrentAnimatorStateInfo(0).normalizedTime >= 1f)
			ReturnToPool();
	}
}
