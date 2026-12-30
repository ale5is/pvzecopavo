using System.Collections;
using SocketSave;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Rendering;

public abstract partial class PlantBase
{
    public void Butter(bool synClient = false)
	{
		if ((!synClient && GameManager.Instance != null && GameManager.Instance.isClient) || !base.gameObject.activeInHierarchy)
		{
			return;
		}
		if (ProtectPlant != null)
		{
			ProtectPlant.Butter(synClient);
		}
		else if (CarryPlant != null)
		{
			CarryPlant.Butter(synClient);
		}
		else if (canButter)
		{
			isButter = true;
			ResetAnimationSpeed();
			if (butterCoroutine != null)
			{
				StopCoroutine(butterCoroutine);
			}
			butterCoroutine = StartCoroutine(DoFuncWait(UnButter, 4f));
			if (butter == null && Icetrap != null && NormalSprite.Instance != null)
			{
				GameObject butterObject = Object.Instantiate(Icetrap.gameObject);
				butter = butterObject != null ? butterObject.GetComponent<SpriteRenderer>() : null;
				if (butter != null)
				{
					butter.sprite = NormalSprite.Instance.PlantButter;
					butter.transform.SetParent(base.transform);
					butter.transform.position = Icetrap.transform.position + new Vector3(0f, -0.14f);
				}
				else if (butterObject != null)
				{
					Object.Destroy(butterObject);
					Debug.LogError("[PlantBase] Icetrap visual is missing SpriteRenderer for butter overlay.");
				}
			}
			if (butter != null)
			{
				butter.sortingOrder = Icetrap.sortingOrder;
				butter.enabled = true;
			}
			if (GameManager.Instance != null && GameManager.Instance.isServer && OnlineNetworkServer.Instance != null)
			{
				SynItem synItem = new SynItem();
				synItem.OnlineId = OnlineId;
				synItem.Type = SynItemType.Plant;
				synItem.SynCode[0] = 0;
				synItem.SynCode[1] = 7;
				OnlineNetworkServer.Instance.SendSynBag(synItem);
			}
		}
	}

    private void ClearIce()
	{
		isIcetrap = false;
		if (icetrapCoroutine != null)
		{
			StopCoroutine(icetrapCoroutine);
		}
		ResetAnimationSpeed();
		ResetColor();
		Icetrap.enabled = false;
		UnFrozen(1);
	}

    private IEnumerator DeDizzy()
	{
		while (dizzyTime > 0)
		{
			yield return new WaitForSeconds(1f);
			dizzyTime--;
		}
		if (dizzyTime <= 0)
		{
			dizzyTime = 0;
			UnDizzy();
		}
	}

    public void Dizzy(int dizzyTime, bool isSyn = false)
	{
		if (!isSyn && GameManager.Instance != null && GameManager.Instance.isClient)
			return;
		if (ProtectPlant != null)
		{
			ProtectPlant.Dizzy(dizzyTime, isSyn);
		}
		else if (CarryPlant != null)
		{
			CarryPlant.Dizzy(dizzyTime, isSyn);
		}
		else if (canDizzy)
		{
			if (AudioManager.Instance != null && GameManager.Instance != null && GameManager.Instance.AudioConf != null)
				AudioManager.Instance.PlayEFAudio(GameManager.Instance.AudioConf.dizzy, base.transform.position);
			if (DizzyObject == null)
			{
				GameObject dizzyPrefab = GameManager.Instance != null && GameManager.Instance.GameConf != null ? GameManager.Instance.GameConf.Dizzy : null;
				if (dizzyPrefab == null)
				{
					Debug.LogWarning("[PlantBase] Dizzy effect prefab is not configured; skipping dizzy status.");
					return;
				}
				DizzyObject = Object.Instantiate(dizzyPrefab);
				if (DizzyObject == null)
					return;
				DizzyObject.transform.SetParent(base.transform);
			}
			SortingGroup dizzySorting = DizzyObject.GetComponent<SortingGroup>();
			if (dizzySorting == null)
			{
				Debug.LogError("[PlantBase] Dizzy effect prefab is missing SortingGroup.");
				Object.Destroy(DizzyObject);
				DizzyObject = null;
				return;
			}
			isDizzy = true;
			this.dizzyTime += dizzyTime;
			ResetAnimationSpeed();
			DizzyObject.SetActive(value: true);
			DizzyObject.transform.position = base.transform.position + new Vector3(0f, 0.4f);
			dizzySorting.sortingOrder = SortingOrder + 1;
			if (dizzyCoroutine != null)
			{
				StopCoroutine(dizzyCoroutine);
			}
			dizzyCoroutine = StartCoroutine(DeDizzy());
			if (GameManager.Instance != null && GameManager.Instance.isServer && OnlineNetworkServer.Instance != null)
			{
				SynItem synItem = new SynItem();
				synItem.OnlineId = OnlineId;
				synItem.Type = SynItemType.Plant;
				synItem.SynCode[0] = 0;
				synItem.SynCode[1] = 8;
				synItem.SynCode[2] = dizzyTime;
				OnlineNetworkServer.Instance.SendSynBag(synItem);
			}
		}
	}

    protected IEnumerator DoFuncWait(UnityAction fun, float time)
	{
		yield return new WaitForSeconds(time);
		fun?.Invoke();
	}

    public void GameOverFakeDeath()
	{
		SetAnimSpeed(0f);
		GameOverSpecial();
		CancelInvoke();
		StopAllCoroutines();
	}

    protected virtual void GameOverSpecial()
	{
	}

    public void GoAwake(bool synClient = false)
	{
		if (synClient || GameManager.Instance == null || !GameManager.Instance.isClient)
		{
			isSleeping = false;
			if (ZZZ != null)
		{
			ZZZ.gameObject.SetActive(value: false);
		}
			SetEyeTex(0);
			if (EyeREnderer != null)
			{
				EyeREnderer.material.SetTexture("_EyeTex", null);
			}
			GoAwakeSpecial();
			WeatherChangeEvent();
			if (GameManager.Instance != null && GameManager.Instance.isServer && OnlineNetworkServer.Instance != null)
			{
				SynItem synItem = new SynItem();
				synItem.OnlineId = OnlineId;
				synItem.Type = SynItemType.Plant;
				synItem.SynCode[0] = 0;
				synItem.SynCode[1] = 2;
				OnlineNetworkServer.Instance.SendSynBag(synItem);
			}
		}
	}

    protected virtual void GoAwakeSpecial()
	{
	}

    public void GoSleep(bool synClient = false)
	{
		if ((PlantManager.Instance == null || !PlantManager.Instance.PlantDontSleep) && (synClient || GameManager.Instance == null || !GameManager.Instance.isClient))
		{
			isSleeping = true;
			if (ZZZ != null) ZZZ.gameObject.SetActive(value: true);
			SetEyeTex(2);
			if (EyeREnderer != null)
			{
				EyeREnderer.material.SetTexture("_EyeTex", (eye2 == null) ? null : eye2.texture);
			}
			GoSleepSpecial();
			if (GameManager.Instance != null && GameManager.Instance.isServer && OnlineNetworkServer.Instance != null)
			{
				SynItem synItem = new SynItem();
				synItem.OnlineId = OnlineId;
				synItem.Type = SynItemType.Plant;
				synItem.SynCode[0] = 0;
				synItem.SynCode[1] = 1;
				OnlineNetworkServer.Instance.SendSynBag(synItem);
			}
		}
	}

    protected virtual void GoSleepSpecial()
	{
	}

    public void Hypno(bool synClient = false)
	{
		if (synClient || GameManager.Instance == null || !GameManager.Instance.isClient)
		{
			if (CarryPlant != null)
			{
				CarryPlant.Hypno();
				CarryPlant.GoBack();
			}
			if (ProtectPlant != null)
			{
				ProtectPlant.Hypno();
				ProtectPlant.GoBack();
			}
			needHypnoPurple = true;
			ResetColor();
			hypPlant(synClient);
		}
	}

    public void Ice(bool isSyn = false)
	{
		if ((isSyn || GameManager.Instance == null || !GameManager.Instance.isClient) && canIce)
		{
			isIcetrap = true;
			ResetAnimationSpeed();
			UnIceTimer();
			FrozenLevel = 10;
			if (Icetrap != null) Icetrap.enabled = true;
			OnIceEvent();
			if (GameManager.Instance != null && GameManager.Instance.isServer && OnlineNetworkServer.Instance != null)
			{
				SynItem synItem = new SynItem();
				synItem.OnlineId = OnlineId;
				synItem.Type = SynItemType.Plant;
				synItem.SynCode[0] = 0;
				synItem.SynCode[1] = 4;
				OnlineNetworkServer.Instance.SendSynBag(synItem);
			}
		}
	}

    protected virtual void OnIceEvent()
	{
	}

    public void RatThis(bool synClient = false)
	{
		if (synClient || GameManager.Instance == null || !GameManager.Instance.isClient)
		{
			needHypnoPurple = false;
			ResetColor();
			hypPlant(synClient);
		}
	}

    private void UnButter()
	{
		isButter = false;
		ResetAnimationSpeed();
		if (butter != null)
		{
			butter.enabled = false;
		}
	}

    private void UnDizzy()
	{
		isDizzy = false;
		ResetAnimationSpeed();
		if (DizzyObject != null)
		{
			DizzyObject.SetActive(value: false);
		}
	}

    public void UnFrozen(int UnLvl)
	{
		if (isIcetrap)
		{
			return;
		}
		if (SkyManager.Instance != null && currGrid != null && SkyManager.Instance.SnowScale > 0 && currGrid.HotNum == 0 && UnLvl <= 1)
		{
			FrozenLevel = FrozenLevel;
			return;
		}
		FrozenLevel -= UnLvl;
		if (FrozenLevel == 0)
		{
			isFrozen = false;
		}
	}

    private void UnFrozenOne()
	{
		UnFrozen(1);
	}

    private void UnIce()
	{
		if (SkyManager.Instance != null && currGrid != null && SkyManager.Instance.SnowScale > 0 && currGrid.HotNum == 0)
		{
			UnIceTimer();
		}
		else
		{
			ClearIce();
		}
	}

    private void UnIceTimer()
	{
		if (!(CurrMap == null))
		{
			float num = ((CurrMap.CurrTempt < 0f) ? (0.007f * CurrMap.CurrTempt + 0.71f) : ((!(CurrMap.CurrTempt < 20f)) ? (0.1f * CurrMap.CurrTempt - 1f) : (0.0145f * CurrMap.CurrTempt + 0.71f)));
			if (num > 4f)
			{
				num = 4f;
			}
			if (num < 0.5f)
			{
				num = 0.5f;
			}
			float time = 4f / num;
			if (icetrapCoroutine != null)
			{
				StopCoroutine(icetrapCoroutine);
			}
			icetrapCoroutine = StartCoroutine(DoFuncWait(() =>
			{
				UnIce();
				GameObject unfreezePrefab = GameManager.Instance != null && GameManager.Instance.GameConf != null ? GameManager.Instance.GameConf.UnIceParticle : null;
				GameObject unfreezeEffect = GetPooledPlantEffect(unfreezePrefab, "plant unfreeze particle");
				if (unfreezeEffect != null)
					unfreezeEffect.transform.position = base.transform.position;
			}, time));
		}
	}

    private void hypPlant(bool synClient)
	{
		GoBack();
		isHypno = !isHypno;
		if (GameManager.Instance != null && GameManager.Instance.isServer && !synClient && OnlineNetworkServer.Instance != null)
		{
			SynItem synItem = new SynItem();
			synItem.OnlineId = OnlineId;
			synItem.Type = SynItemType.Plant;
			synItem.SynCode[0] = 0;
			synItem.SynCode[1] = 5;
			if (needHypnoPurple)
			{
				synItem.SynCode[2] = 1;
			}
			OnlineNetworkServer.Instance.SendSynBag(synItem);
		}
	}
}
