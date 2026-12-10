using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public abstract class Allcoin : MonoBehaviour
{
	private bool isFlying;

	private Coroutine jumpCoroutine;

	private Coroutine flyCoroutine;

	private Animator animator;

	private SphereCollider sphereCollider;

	private List<SpriteRenderer> renderers = new List<SpriteRenderer>();

	protected abstract int money { get; }

	protected abstract AudioClip sound { get; }

	protected abstract AudioClip dropSound { get; }

	protected abstract GameObject Prefab { get; }

	public void OnMouseDown()
	{
		if (isFlying ||
			MyTool.IsPointerOverGameObject() ||
			PlayerManager.Instance == null)
		{
			return;
		}

		isFlying = true;
		StopJumpForFly();
		CancelInvoke(nameof(FadeDestroy));

		if (animator != null)
		{
			animator.speed = 0f;
			animator.Play("normal", 0, 0f);
		}

		Vector3 target = base.transform.position;
		if (Coinbank.Instance != null)
		{
			Coinbank.Instance.ShowCoinbank();
			Camera mainCamera = Camera.main;
			if (mainCamera != null)
			{
				target = mainCamera.ScreenToWorldPoint(
					Coinbank.Instance.GetCoinbankTextPos()
				);
			}
			else
			{
				Debug.LogWarning("[Allcoin] Main camera is unavailable; collecting the coin without its fly-to UI animation.");
			}
		}
		else
		{
			Debug.LogWarning("[Allcoin] Coin bank UI is unavailable; collecting the coin without its fly-to UI animation.");
		}

		if (GameManager.Instance != null &&
			GameManager.Instance.StatsManager != null)
		{
			GameManager.Instance.StatsManager.AddStatsNum(StatsEnum.ClickMoney);
		}

		FlyAnimation(new Vector3(target.x, target.y, 0f));

		if (AudioManager.Instance != null && sound != null)
			AudioManager.Instance.PlayEFAudio(sound, base.transform.position);
	}

	private void FlyAnimation(Vector3 pos)
	{
		flyCoroutine = StartCoroutine(DoFly(pos));
	}

	private void StopJumpForFly()
	{
		if (jumpCoroutine != null)
		{
			StopCoroutine(jumpCoroutine);
			jumpCoroutine = null;
		}

		if (sphereCollider != null)
			sphereCollider.enabled = false;
	}

	private IEnumerator DoFly(Vector3 pos)
	{
		Vector3 direction = (pos - base.transform.position).normalized;
		while (Vector3.Distance(pos, base.transform.position) > 0.5f)
		{
			yield return new WaitForSeconds(0.02f);
			base.transform.Translate(direction);
		}
		if (PlayerManager.Instance == null)
		{
			Destroy();
			yield break;
		}

		PlayerManager.Instance.Money += money;
		Destroy();
	}

	public void InitForItem(Vector2 pos)
	{
		isFlying = false;
		if (sphereCollider == null)
			sphereCollider = GetComponent<SphereCollider>();

		if (animator == null)
		{
			Transform animationTransform = base.transform.Find("Animation");
			if (animationTransform != null)
				animator = animationTransform.GetComponent<Animator>();
		}

		if (sphereCollider == null || animator == null)
		{
			Debug.LogError("[Allcoin] Coin prefab requires a SphereCollider and an Animation Animator.");
			UnityEngine.Object.Destroy(base.gameObject);
			return;
		}

		if (renderers.Count == 0)
		{
			SpriteRenderer[] componentsInChildren =
				base.transform.GetComponentsInChildren<SpriteRenderer>(true);
			renderers.AddRange(componentsInChildren);
		}

		if (renderers.Count == 0)
		{
			Debug.LogError("[Allcoin] Coin prefab has no SpriteRenderer.");
			UnityEngine.Object.Destroy(base.gameObject);
			return;
		}

		sphereCollider.enabled = true;
		animator.speed = 1f;
		SetAllColor(Color.white);
		base.transform.position = pos;
		jumpCoroutine = StartCoroutine(DoJump());
		Invoke(nameof(FadeDestroy), 10f);
	}

	private IEnumerator DoJump()
	{
		bool num = Random.Range(0, 2) == 0;
		Vector3 startPos = base.transform.position;
		float x = Random.Range(0.1f, 0.3f);
		if (num)
		{
			x = 0f - x;
		}
		Grid gridByWorldPos = MapManager.Instance != null
			? MapManager.Instance.GetGridByWorldPos(base.transform.position)
			: null;
		if (gridByWorldPos != null && Mathf.Abs(base.transform.position.x - gridByWorldPos.Position.x) > 1.4f)
		{
			x = ((!(gridByWorldPos.Position.x > base.transform.position.x)) ? (-0.5f) : 0.5f);
		}
		float speed = 0f;
		float scale = base.transform.localScale.y;
		base.transform.localScale = new Vector3(0.1f, 0.1f);
		sphereCollider.enabled = false;
		while (base.transform.localScale.y < scale)
		{
			yield return null;
			if (Time.timeScale > 0f)
			{
				base.transform.localScale += new Vector3(Time.deltaTime * 5f, Time.deltaTime * 5f);
				speed += 0.04f * Time.deltaTime;
				base.transform.Translate(new Vector3(x * Time.deltaTime, speed, 0f));
			}
		}
		base.transform.localScale = new Vector3(scale, scale);
		sphereCollider.enabled = true;
		while ((double)base.transform.position.y >= (double)startPos.y - 0.2)
		{
			yield return null;
			if (Time.timeScale > 0f)
			{
				speed -= 0.06f * Time.deltaTime;
				base.transform.Translate(new Vector3(x * Time.deltaTime, speed, 0f));
			}
		}
		if (AudioManager.Instance != null && dropSound != null)
			AudioManager.Instance.PlayEFAudio(dropSound, base.transform.position);

		jumpCoroutine = null;

		if (PlayerManager.Instance != null &&
			PlayerManager.Instance.Coins != null &&
			!PlayerManager.Instance.Coins.Contains(this))
		{
			PlayerManager.Instance.Coins.Add(this);
		}
	}

	public void DoFlytoMagnet(Vector3 pos)
	{
		if (!isFlying && PlayerManager.Instance != null)
		{
			isFlying = true;
			StopJumpForFly();
			CancelInvoke(nameof(FadeDestroy));
			flyCoroutine = StartCoroutine(Fly(pos));
		}
	}

	private IEnumerator Fly(Vector3 pos)
	{
		Vector3 velocity = default;
		while (Vector3.Distance(pos, base.transform.position) > 0.2f)
		{
			yield return null;
			if (Time.timeScale > 0f)
			{
				base.transform.position = Vector3.SmoothDamp(base.transform.position, pos, ref velocity, 0.4f);
			}
		}
		if (PlayerManager.Instance == null)
		{
			Destroy();
			yield break;
		}

		PlayerManager.Instance.Money += money;
		Destroy();
	}

	private void SetAllColor(Color color)
	{
		for (int i = 0; i < renderers.Count; i++)
		{
			if (renderers[i] != null)
				renderers[i].color = color;
		}
	}

	public void Destroy()
	{
		CancelInvoke();
		StopAllCoroutines();
		jumpCoroutine = null;
		flyCoroutine = null;

		if (PlayerManager.Instance != null &&
			PlayerManager.Instance.Coins != null)
		{
			PlayerManager.Instance.Coins.Remove(this);
		}

		GameObject prefab =
			GameManager.Instance != null &&
			GameManager.Instance.GameConf != null
				? Prefab
				: null;

		if (prefab != null && PoolManager.Instance != null)
			PoolManager.Instance.PushObj(prefab, base.gameObject);
		else
			UnityEngine.Object.Destroy(base.gameObject);
	}

	private void FadeDestroy()
	{
		StartCoroutine(DeadEffect());
	}

	private IEnumerator DeadEffect()
	{
		sphereCollider.enabled = false;
		if (PlayerManager.Instance != null &&
			PlayerManager.Instance.Coins != null)
		{
			PlayerManager.Instance.Coins.Remove(this);
		}

		SpriteRenderer firstRenderer = null;
		if (renderers != null)
		{
			for (int i = 0; i < renderers.Count; i++)
			{
				if (renderers[i] != null)
				{
					firstRenderer = renderers[i];
					break;
				}
			}
		}

		if (firstRenderer == null)
		{
			Destroy();
			yield break;
		}

		float currBright = firstRenderer.color.a;
		while (currBright > 0f)
		{
			yield return null;
			currBright -= 3f * Time.deltaTime;
			SetAllColor(new Color(1f, 1f, 1f, currBright));
		}
		Destroy();
	}
}
