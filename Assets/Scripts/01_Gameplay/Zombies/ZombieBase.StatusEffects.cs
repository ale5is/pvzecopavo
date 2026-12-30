using System.Collections;
using FTRuntime;
using SocketSave;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Rendering;

public abstract partial class ZombieBase
{
    public void Butter(bool isSyn = false)
	{
		if ((isSyn || !GameManager.Instance.isClient) && base.gameObject.activeInHierarchy && !BanAllInmobilize && canButter && !isDropHead)
		{
			isButter = true;
			ResetAnimationSpeed();
			if (butterCoroutine != null)
			{
				StopCoroutine(butterCoroutine);
				butterCoroutine = null;
			}
			butterCoroutine = StartCoroutine(DoFuncWait(() =>
			{
				butterCoroutine = null;
				UnButter();
			}, 4f));
			if (butter != null)
			{
				butter.enabled = true;
			}
			CheckChaosAcvment();
			if (GameManager.Instance.isServer)
			{
				SynItem synItem = new SynItem();
				synItem.OnlineId = OnlineId;
				synItem.Type = SynItemType.Zombie;
				synItem.SynCode[0] = 0;
				synItem.SynCode[1] = 2;
				OnlineNetworkServer.Instance.SendSynBag(synItem);
			}
		}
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
		if (GameManager.Instance == null)
			return;
		if ((isSyn || !GameManager.Instance.isClient) && State != ZombieState.Dead && !(HeadRenderer == null) && !IsCriticalState && !BanAllInmobilize && canDizzy && !isDropHead)
		{
			if (AudioManager.Instance != null && GameManager.Instance.AudioConf != null)
				AudioManager.Instance.PlayEFAudio(GameManager.Instance.AudioConf.dizzy, base.transform.position);
			if (DizzyObject == null)
			{
				GameObject dizzyPrefab = GameManager.Instance.GameConf != null ? GameManager.Instance.GameConf.Dizzy : null;
				if (dizzyPrefab == null)
				{
					Debug.LogWarning("[ZombieBase] Dizzy effect prefab is not configured; skipping dizzy status.");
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
				Debug.LogError("[ZombieBase] Dizzy effect prefab is missing SortingGroup.");
				Object.Destroy(DizzyObject);
				DizzyObject = null;
				return;
			}
			isDizzy = true;
			this.dizzyTime += dizzyTime;
			ResetAnimationSpeed();
			DizzyObject.SetActive(value: true);
			DizzyObject.transform.position = HeadRenderer.transform.position + new Vector3(0f, 0.2f);
			dizzySorting.sortingOrder = Sorting.sortingOrder + 1;
			if (dizzyCoroutine != null)
			{
				StopCoroutine(dizzyCoroutine);
			}
			dizzyCoroutine = StartCoroutine(DeDizzy());
			CheckChaosAcvment();
			if (GameManager.Instance.isServer)
			{
				SynItem synItem = new SynItem();
				synItem.OnlineId = OnlineId;
				synItem.Type = SynItemType.Zombie;
				synItem.SynCode[0] = 0;
				synItem.SynCode[1] = 6;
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

    public void Frozen(Vector2 dirct, bool isAudio = true, int frozenLvl = 1)
	{
		if (!GameManager.Instance.isClient && State != ZombieState.Dead && canFrozen && (DoorHp <= 0 || !IsFacingLeft || !(dirct.x > 0f)) && (DoorHp <= 0 || IsFacingLeft || !(dirct.x < 0f)))
		{
			if (!isFrozen & isAudio)
			{
				AudioManager.Instance.PlayEFAudio(GameManager.Instance.AudioConf.Frozen, base.transform.position);
			}
			FrozenLevel += frozenLvl;
			int num = 9 - frozenLvl;
			if (FrozenLevel > 8 && Random.Range(0, 10) > num)
			{
				Ice();
			}
			if (GameManager.Instance.isServer)
			{
				SynItem synItem = new SynItem();
				synItem.OnlineId = OnlineId;
				synItem.Type = SynItemType.Zombie;
				synItem.SynCode[0] = 0;
				synItem.SynCode[1] = 0;
				synItem.SynCode[2] = (byte)FrozenLevel;
				OnlineNetworkServer.Instance.SendSynBag(synItem);
			}
		}
	}

    public void GameOverFakeDeath()
	{
		animator.speed = 0f;
		AnimatorSpeedChange(0f);
		IsOVer = true;
		StopAllCoroutines();
	}

    public void Hypno(bool synClient = false)
	{
		if (synClient || !GameManager.Instance.isClient)
		{
			needHypnoPurple = true;
			ResetColor();
			hypZombie(synClient);
			CheckChaosAcvment();
		}
	}

    public void Ice(bool isSyn = false)
	{
		if ((isSyn || !GameManager.Instance.isClient) && State != ZombieState.Dead && !BanAllInmobilize && !IsCriticalState && canIce)
		{
			isIcetrap = true;
			ResetAnimationSpeed();
			if (icetrapCoroutine != null)
			{
				StopCoroutine(icetrapCoroutine);
			}
			CheckChaosAcvment();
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
			icetrapCoroutine = StartCoroutine(DoFuncWait(() =>
			{
				UnIce();
				GameObject particlePrefab = GameManager.Instance != null && GameManager.Instance.GameConf != null ? GameManager.Instance.GameConf.UnIceParticle : null;
				GameObject particle = GetPooledEffectObject(particlePrefab, "unfreeze particle");
				if (particle != null) particle.transform.position = base.transform.position;
			}, time));
			FrozenLevel = 10;
			if (!InWater)
			{
				Icetrap.enabled = true;
			}
			OnIceEvent();
			if (GameManager.Instance.isServer)
			{
				SynItem synItem = new SynItem();
				synItem.OnlineId = OnlineId;
				synItem.Type = SynItemType.Zombie;
				synItem.SynCode[0] = 0;
				synItem.SynCode[1] = 1;
				OnlineNetworkServer.Instance.SendSynBag(synItem);
			}
		}
	}

    public void RatThis(bool synClient = false)
	{
		if (synClient || !GameManager.Instance.isClient)
		{
			needHypnoPurple = false;
			ResetColor();
			hypZombie(synClient);
		}
	}

    private void UnButter()
	{
		if (butterCoroutine != null)
		{
			StopCoroutine(butterCoroutine);
			butterCoroutine = null;
		}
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
		// Cancel the previous countdown before clearing its handle. Otherwise,
		// a new Dizzy call could start a second coroutine while the old one is
		// still waiting and both would decrement the new status timer.
		if (dizzyCoroutine != null)
		{
			StopCoroutine(dizzyCoroutine);
			dizzyCoroutine = null;
		}
		dizzyTime = 0;
		ResetAnimationSpeed();
		if (DizzyObject != null)
		{
			DizzyObject.SetActive(value: false);
		}
	}

    public void UnFrozen(int UnLvl)
	{
		if (!isIcetrap)
		{
			FrozenLevel -= UnLvl;
			if (FrozenLevel == 0)
			{
				isFrozen = false;
			}
		}
	}

    private void UnFrozenOne()
	{
		UnFrozen(1);
	}

    private void UnIce()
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

    public void Yuck()
	{
		if (IsCriticalState || State == ZombieState.Dead)
		{
			return;
		}
		dontChangeState = true;
		animator.speed = 0f;
		if (yuckHead != null)
		{
			HeadRenderer.sprite = yuckHead;
			JawRenderer.enabled = false;
		}
		if (Random.Range(0, 2) == 1)
		{
			AudioManager.Instance.PlayEFAudio(GameManager.Instance.AudioConf.yuck1, base.transform.position);
		}
		else
		{
			AudioManager.Instance.PlayEFAudio(GameManager.Instance.AudioConf.yuck2, base.transform.position);
		}
		StartCoroutine(DoFuncWait(() =>
		{
			if (yuckHead != null)
			{
				HeadRenderer.sprite = normalHead;
				JawRenderer.enabled = true;
			}
			if (!isButter && !isIcetrap && !isDizzy)
			{
				if (Hp <= 0)
				{
					State = ZombieState.Dead;
				}
				if (State == ZombieState.Dead)
				{
					ResetAnimationSpeed();
				}
				dontChangeState = false;
				if (State != ZombieState.Dead)
				{
					ResetAnimationSpeed();
					ChangeLine();
				}
			}
		}, 0.4f));
	}

    private void hypZombie(bool synClient)
	{
		GoBack();
		isHypno = !isHypno;
		HypnoEvent();
		ZombieManager.Instance.ZombieHypno(this);
		hypnoAttackTarget = null;
		if (GameManager.Instance.isServer && !synClient)
		{
			SynItem synItem = new SynItem();
			synItem.OnlineId = OnlineId;
			synItem.Type = SynItemType.Zombie;
			synItem.SynCode[0] = 0;
			synItem.SynCode[1] = 4;
			if (needHypnoPurple)
			{
				synItem.SynCode[2] = 1;
			}
			OnlineNetworkServer.Instance.SendSynBag(synItem);
		}
	}
}
