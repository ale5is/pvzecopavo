using System.Collections;
using System.Collections.Generic;
using FTRuntime;
using SocketSave;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Rendering;

public abstract partial class ZombieBase
{
    public void AnimAttack(bool isFlat = false)
	{
		if (!isDropHead)
		{
			Attack(isFlat);
		}
	}

    protected void Attack(bool isFlat = false)
	{
		if (CurrGrid == null)
		{
			return;
		}
		if (hypnoAttackTarget != null)
		{
			OnAttackEvent();
			AttackEvent(null, hypnoAttackTarget);
			hypnoAttackTarget.Hurt(GetAttack(), AttackDir, isHard: true, HitSound: false);
			if (!isFlat)
			{
				MyTool.RandomOne(new List<UnityAction>
				{
					() =>
					{
						AudioManager.Instance.PlayEFAudio(GameManager.Instance.AudioConf.EatPlant1, base.transform.position);
					},
					() =>
					{
						AudioManager.Instance.PlayEFAudio(GameManager.Instance.AudioConf.EatPlant2, base.transform.position);
					},
					() =>
					{
						AudioManager.Instance.PlayEFAudio(GameManager.Instance.AudioConf.EatPlant3, base.transform.position);
					}
				});
			}
		}
		else if (AttackGrid != null && AttackGrid.CurrPlantBase != null)
		{
			AttackEvent(AttackGrid.CurrPlantBase, null);
			AttackGrid.CurrPlantBase.Hurt(GetAttack(), AttackDir, this, isFlat);
			OnAttackEvent();
		}
	}

    protected virtual void AttackEvent(PlantBase plant, ZombieBase zombie)
	{
	}

    protected virtual void BoomDeadEvent()
	{
	}

    public void BoomHurt(int attackValue, bool HitSound = false)
	{
		if (invincible)
		{
			return;
		}
		if (onlyBoomHurt)
		{
			Hurt(attackValue, Vector2.zero, isHard: true, HitSound: false);
			return;
		}
		int num = Hp;
		if (isDizzy)
		{
			attackValue = ZombieDamagePolicy.ScaleDizzyDamage(attackValue);
		}
		attackValue = HandleBoomHurt(attackValue);
		if (ZombieManager.Instance != null && ZombieManager.Instance.ZombieInvincible)
		{
			attackValue = 0;
		}
		if (attackValue >= num && (ZombieManager.Instance == null || !ZombieManager.Instance.ZombieInvincible))
		{
			if (GameManager.Instance != null && GameManager.Instance.isServer && OnlineNetworkServer.Instance != null)
			{
				SynItem synItem = new SynItem();
				synItem.OnlineId = OnlineId;
				synItem.Type = SynItemType.Zombie;
				synItem.SynCode[0] = 1;
				synItem.SynCode[1] = 1;
				OnlineNetworkServer.Instance.SendSynBag(synItem);
			}
			if (GameManager.Instance == null || !GameManager.Instance.isClient)
			{
				BoomDeadEvent();
				if (InWater || num <= 0)
				{
					Dead(canDropItem: true, 0f);
				}
				else
				{
					PlaceCharred();
				}
				num = 0;
				state = ZombieState.Dead;
			}
		}
		else if (attackValue >= 0)
		{
			Hp -= attackValue;
			HpReduceEvent(isHard: false, HitSound);
			if (BrightCoroutine != null)
			{
				StopCoroutine(BrightCoroutine);
			}
			BrightCoroutine = StartCoroutine(BrightnessEffect(1.5f, null));
		}
	}

    public void CleanerDead(bool synClient = false)
	{
		if (synClient || GameManager.Instance == null || !GameManager.Instance.isClient)
		{
			if (GameManager.Instance != null && GameManager.Instance.isServer && State != ZombieState.Dead && !synClient &&
			    OnlineNetworkServer.Instance != null)
			{
				SynItem synItem = new SynItem();
				synItem.OnlineId = OnlineId;
				synItem.Type = SynItemType.Zombie;
				synItem.SynCode[0] = 1;
				synItem.SynCode[1] = 3;
				OnlineNetworkServer.Instance.SendSynBag(synItem);
			}
			GameObject imitaterPrefab = GameManager.Instance != null && GameManager.Instance.GameConf != null ? GameManager.Instance.GameConf.ImitaterParticle : null;
			if (imitaterPrefab != null)
			{
				GameObject imitaterEffect = PoolManager.AttachToRuntimeRoot(Object.Instantiate(imitaterPrefab));
				if (imitaterEffect != null) imitaterEffect.transform.position = base.transform.position;
			}
			else
			{
				Debug.LogWarning("[ZombieBase] Imitater particle prefab is unavailable; skipping the cleaner-death visual.");
			}
			Hp = 0;
			Dead(canDropItem: true, 0f);
		}
	}

    private void Dead(bool canDropItem = true, float delay = 1f)
	{
		if (CreatePanel.Instance != null)
			CreatePanel.Instance.ZombieDeadEvent(this);
		hp = 0;
		if (collider2d != null)
			collider2d.enabled = false;
		ZombieOnDead(canDropItem);
		if (canDropItem && LV.Instance != null && LV.Instance.CurrLVType != LVType.IZombie &&
		    LvItemManager.Instance != null)
		{
			LvItemManager.Instance.DropCoin(base.transform.position);
		}
		StopAllCoroutines();
		if (ZombieManager.Instance != null)
			ZombieManager.Instance.RemoveZombie(this);
		else
			Debug.LogWarning("[ZombieBase] ZombieManager is unavailable while cleaning up a dead zombie.");
		if (delay == 0f)
		{
			ReturnToPool();
		}
		else
		{
			StartCoroutine(DeadWait(delay));
		}
	}

    protected virtual void DeadStateGetStaticBuff()
	{
	}

    private IEnumerator DeadWait(float delay)
	{
		yield return new WaitForSeconds(delay);
		if (sprites.Count == 0 || sprites[0] == null)
		{
			ReturnToPool();
			yield break;
		}
		float currAlpha = sprites[0].color.a;
		while (currAlpha > 0f)
		{
			yield return null;
			currAlpha -= 8f * Time.deltaTime;
			SetAlpha(currAlpha);
		}
		ReturnToPool();
	}

    public void DirectDead(bool canDropItem = true, float delay = 1f, bool synClient = false)
	{
		if (synClient || !GameManager.Instance.isClient)
		{
			if (GameManager.Instance.isServer && !synClient)
			{
				SynItem synItem = new SynItem();
				synItem.OnlineId = OnlineId;
				synItem.Type = SynItemType.Zombie;
				synItem.SynCode[0] = 1;
				synItem.SynCode[1] = 2;
				synItem.SynCode[2] = (canDropItem ? 1 : 0);
				synItem.Twofloat = new Vector2(delay, 0f);
				OnlineNetworkServer.Instance.SendSynBag(synItem);
			}
			Dead(canDropItem, delay);
		}
	}

    protected virtual void DoorHpReduceEvent()
	{
	}

    protected void DropArm()
	{
		if (!isDropArm)
		{
			isDropArm = true;
			if (lostArm != null)
			{
				UpArmRenderer.sprite = lostArm;
			}
			if (MidArmRenderer != null)
			{
				MidArmRenderer.material.SetInt("_OpenDisplay", 0);
			}
			if (LowArmRenderer != null)
			{
				LowArmRenderer.material.SetInt("_OpenDisplay", 0);
			}
			if (!PerformanceMode.IsMaximumPerformance)
			{
				GameObject prefab = GameManager.Instance != null && GameManager.Instance.GameConf != null ? GameManager.Instance.GameConf.ArmDropEF : null;
				ArmDropEF effect = GetPooledEffect<ArmDropEF>(prefab, "arm drop");
				if (effect != null)
					effect.CreateInit(Sorting.sortingOrder, CurrGrid, MidArmRenderer, LowArmRenderer, new Vector3(animator.transform.localScale.x * BaseTransform.localScale.x * base.transform.localScale.x, animator.transform.localScale.y * BaseTransform.localScale.y * base.transform.localScale.y), IsFacingLeft);
			}
		}
	}

    protected void DropEquip(SpriteRenderer renderer)
	{
		if (PerformanceMode.IsMaximumPerformance)
			return;

		GameObject prefab = GameManager.Instance != null && GameManager.Instance.GameConf != null ? GameManager.Instance.GameConf.EquipDropEF : null;
		EquipDropEF effect = GetPooledEffect<EquipDropEF>(prefab, "equipment drop");
		if (effect != null)
			effect.CreateInit(Sorting.sortingOrder, CurrGrid, renderer, new Vector3(animator.transform.localScale.x * BaseTransform.localScale.x * base.transform.localScale.x, animator.transform.localScale.y * BaseTransform.localScale.y * base.transform.localScale.y), IsFacingLeft);
	}

    public void DropHead()
	{
		if (!isDropHead)
		{
			if (NeedDropHead)
			{
				if (!PerformanceMode.IsMaximumPerformance)
				{
					GameObject prefab = GameManager.Instance != null && GameManager.Instance.GameConf != null ? GameManager.Instance.GameConf.HeadDropEF : null;
					HeadDropEF effect = GetPooledEffect<HeadDropEF>(prefab, "head drop");
					if (effect != null)
						effect.CreateInit(Sorting.sortingOrder, CurrGrid, HeadRenderer, headSprites, new Vector3(animator.transform.localScale.x * BaseTransform.localScale.x * base.transform.localScale.x, animator.transform.localScale.y * BaseTransform.localScale.y * base.transform.localScale.y), IsFacingLeft);
				}
				if (AudioManager.Instance != null && GameManager.Instance != null && GameManager.Instance.AudioConf != null)
					AudioManager.Instance.PlayEFAudio(GameManager.Instance.AudioConf.DropHead, base.transform.position);
			}
			isDropHead = true;
			for (int i = 0; i < headSprites.Count; i++)
			{
				headSprites[i].gameObject.SetActive(value: false);
			}
		}
	}

    public int GetAttack()
	{
		return ZombieDamagePolicy.CalculateAttack(attackValue, customAttack);
	}

    public void HammerHurt(int NAttackValue, Vector2 dirction)
	{
		if (invincible)
		{
			return;
		}
		NAttackValue = HandleHurt(NAttackValue, dirction);
		if (ZombieManager.Instance != null && ZombieManager.Instance.ZombieInvincible)
		{
			NAttackValue = 0;
		}
		if (DoorHp > 0 && ((dirction.x > 0f && IsFacingLeft) || (dirction.x < 0f && !IsFacingLeft)))
		{
				int num = ZombieDamagePolicy.CalculateHammerDamage(DoorHp, HammerDoorHpState);
			if (num > 0 || (ZombieManager.Instance != null && ZombieManager.Instance.ZombieInvincible))
			{
				if (DoorBrightCoroutine != null)
				{
					StopCoroutine(DoorBrightCoroutine);
				}
				DoorBrightCoroutine = StartCoroutine(DoorBrightnessEffect(1.5f, null));
			}
			DoorHp -= num;
			if (num > 0)
			{
				DoorHpReduceEvent();
			}
			return;
		}
		int num2 = ZombieDamagePolicy.CalculateHammerDamage(Hp, HammerHpState);
		if (ArmorHp > 0)
		{
			num2 = ZombieDamagePolicy.ApplyArmorAbsorption(
				num2, ArmorHpAbsorb, out int armorDamage);
			ArmorHp -= armorDamage;
		}
		if (num2 > 0 || (ZombieManager.Instance != null && ZombieManager.Instance.ZombieInvincible))
		{
			if (BrightCoroutine != null)
			{
				StopCoroutine(BrightCoroutine);
			}
			BrightCoroutine = StartCoroutine(BrightnessEffect(1.5f, null));
		}
		Hp -= num2;
		if (num2 > 0)
		{
			HpReduceEvent(isHard: true, HitSound: true);
		}
	}

    protected virtual int HandleBoomHurt(int attackValue)
	{
		return attackValue;
	}

    protected virtual int HandleHurt(int attackValue, Vector2 dirction)
	{
		return attackValue;
	}

    protected virtual void HpReduceEvent(bool isHard, bool HitSound)
	{
	}

    public void Hurt(int attackValue, Vector2 dirction, bool isHard = true, bool HitSound = true)
	{
		if (invincible)
		{
			return;
		}
		if (isDizzy)
		{
			attackValue = ZombieDamagePolicy.ScaleDizzyDamage(attackValue);
		}
		attackValue = HandleHurt(attackValue, dirction);
		if (attackValue < 0)
		{
			attackValue = 0;
		}
		if (ZombieManager.Instance != null && ZombieManager.Instance.ZombieInvincible)
		{
			attackValue = 0;
		}
		if (DoorHp > 0 && ((dirction.x > 0f && IsFacingLeft) || (dirction.x < 0f && !IsFacingLeft)))
		{
			if (attackValue > 0 || (ZombieManager.Instance != null && ZombieManager.Instance.ZombieInvincible))
			{
				if (DoorBrightCoroutine != null)
				{
					StopCoroutine(DoorBrightCoroutine);
				}
				DoorBrightCoroutine = StartCoroutine(DoorBrightnessEffect(1.5f, null));
			}
			DoorHp -= attackValue;
			if (attackValue > 0)
			{
				DoorHpReduceEvent();
			}
			return;
		}
		if (ArmorHp > 0)
		{
			attackValue = ZombieDamagePolicy.ApplyArmorAbsorption(
				attackValue, ArmorHpAbsorb, out int armorDamage);
			ArmorHp -= armorDamage;
		}
		if (attackValue > 0 || (ZombieManager.Instance != null && ZombieManager.Instance.ZombieInvincible))
		{
			if (BrightCoroutine != null)
			{
				StopCoroutine(BrightCoroutine);
			}
			BrightCoroutine = StartCoroutine(BrightnessEffect(1.5f, null));
		}
		Hp -= attackValue;
		if (attackValue >= 0)
		{
			HpReduceEvent(isHard, HitSound);
		}
	}

    protected virtual void PlaceCharred()
	{
		Dead();
		animator.speed = 0f;
		AnimatorSpeedChange(animator.speed);
		SetAllColor(Color.black);
	}

    private void ReturnToPool()
	{
		GameObject prefab = null;
		if (GameManager.Instance != null && GameManager.Instance.GameConf != null)
			prefab = Prefab;

		if (prefab != null && PoolManager.Instance != null)
		{
			PoolManager.Instance.PushObj(prefab, base.gameObject);
			return;
		}

		Debug.LogError("[ZombieBase] Cannot return dead zombie '" + base.gameObject.name +
		               "' to its pool because its configured prefab is unavailable. Destroying the instance.");
		base.gameObject.SetActive(false);
		Object.Destroy(base.gameObject);
	}

    public void TangkleStopAction()
	{
		animator.speed = 0f;
		anCanMove = false;
		TangkleStopActionVirtual();
		WhiteWater.gameObject.SetActive(value: false);
		AnimatorSpeedChange(animator.speed);
	}

    protected virtual void TangkleStopActionVirtual()
	{
	}
}
