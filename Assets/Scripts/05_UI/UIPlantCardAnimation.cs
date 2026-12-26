using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class UIPlantCardAnimation : MonoBehaviour
{
	private Text WantSunText;

	public Image image;

	public int NeedSun;

	private UIPlantCardNC uIPlantCardNC;

	private PlantCard PlantCard;

	private bool isPooled;

	[System.NonSerialized] private ISeedBankCardAnimationRegistry animationRegistry;

	private void Awake()
	{
		Transform sunText = transform.Find("CardSunNumText");
		WantSunText = sunText != null ? sunText.GetComponent<Text>() : null;
		image = GetComponent<Image>();
	}

	public void CreateInit(
		Vector2 initPos,
		UIPlantCardNC nC,
		PlantCard pC,
		ISeedBankCardAnimationRegistry registry)
	{
		isPooled = false;
		if (nC == null ||
			registry == null ||
			SeedChooser.Instance == null ||
			SeedChooser.Instance.ForGetSizeNc == null ||
			image == null)
		{
			Debug.LogWarning("[UIPlantCardAnimation] Cannot initialize card animation with missing references.");
			DestroyThis();
			return;
		}

		animationRegistry = registry;
		animationRegistry.RegisterCardAnimation(this);
		transform.position = initPos;
		transform.localScale = SeedChooser.Instance.ForGetSizeNc.transform.localScale;
		image.sprite = nC.OwnerSprite;
		if (WantSunText != null)
			WantSunText.text = nC.NeedNum.ToString();
		NeedSun = nC.NeedNum;
		uIPlantCardNC = nC;
		PlantCard = pC;
		transform.SetParent(SeedChooser.Instance.transform.parent);
	}

	public void PlayChooseAnimation(Vector3 target, UnityAction action = null)
	{
		if (!isPooled)
			StartCoroutine(ChooseAnimation(target, action));
	}

	public void PlayChooseAnimation(Vector3 target, bool isBack)
	{
		if (!isPooled)
			StartCoroutine(ChooseAnimation(target, isBack));
	}

	private IEnumerator ChooseAnimation(Vector3 target, bool isBack)
	{
		Vector2 dir = (target - base.transform.position).normalized;
		if (isBack)
		{
			while (target.y < base.transform.position.y)
			{
				yield return null;
				base.transform.Translate(dir * 2000f * Time.deltaTime);
			}
		}
		else
		{
			while (target.y > base.transform.position.y)
			{
				yield return null;
				base.transform.Translate(dir * 2000f * Time.deltaTime);
			}
		}
		if (isPooled)
			yield break;

		if (PlantCard != null)
		{
			if (isBack)
				PlantCard.ClearChooseOk();
			else if (uIPlantCardNC != null)
				PlantCard.AddChoose(uIPlantCardNC);
		}
		DestroyThis();
	}

	public void DestroyThis()
	{
		if (isPooled)
			return;

		isPooled = true;
		StopAllCoroutines();
			if (animationRegistry != null)
				animationRegistry.UnregisterCardAnimation(this);
			animationRegistry = null;

		uIPlantCardNC = null;
		PlantCard = null;

		if (PoolManager.Instance != null &&
			GameManager.Instance != null &&
			GameManager.Instance.GameConf != null &&
			GameManager.Instance.GameConf.CardSlotAnimation != null)
		{
			PoolManager.Instance.PushObj(
				GameManager.Instance.GameConf.CardSlotAnimation,
				base.gameObject
			);
		}
		else
		{
				if (Application.isPlaying)
					Object.Destroy(base.gameObject);
				else
					Object.DestroyImmediate(base.gameObject);
		}
	}

	private IEnumerator ChooseAnimation(Vector3 target, UnityAction action)
	{
		Vector2 dir = (target - base.transform.position).normalized;
		Vector2.Distance(target, base.transform.position);
		if (target.y > base.transform.position.y)
		{
			while (target.y > base.transform.position.y)
			{
				yield return new WaitForFixedUpdate();
				base.transform.Translate(dir * 2000f * Time.deltaTime);
			}
		}
		else
		{
			while (target.y < base.transform.position.y)
			{
				yield return new WaitForFixedUpdate();
				base.transform.Translate(dir * 2000f * Time.deltaTime);
			}
		}
		action?.Invoke();
		DestroyThis();
	}
}
