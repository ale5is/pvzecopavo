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

	private void Awake()
	{
		Transform sunText = transform.Find("CardSunNumText");
		WantSunText = sunText != null ? sunText.GetComponent<Text>() : null;
		image = GetComponent<Image>();
	}

	public void CreateInit(Vector2 initPos, UIPlantCardNC nC, PlantCard pC)
	{
		isPooled = false;
		if (nC == null || pC == null ||
			SeedBank.Instance == null ||
			SeedChooser.Instance == null ||
			SeedChooser.Instance.ForGetSizeNc == null ||
			image == null)
		{
			Debug.LogWarning("[UIPlantCardAnimation] Cannot initialize card animation with missing references.");
			DestroyThis();
			return;
		}

		if (SeedBank.Instance.uICardAnims == null)
			SeedBank.Instance.uICardAnims = new System.Collections.Generic.List<UIPlantCardAnimation>();
		SeedBank.Instance.uICardAnims.Add(this);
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
		if (SeedBank.Instance != null && SeedBank.Instance.uICardAnims != null)
			SeedBank.Instance.uICardAnims.Remove(this);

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
			Object.Destroy(base.gameObject);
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
