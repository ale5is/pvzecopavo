using System.Collections;
using System.Collections.Generic;
using SocketSave;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Rendering;

public abstract partial class PlantBase
{
    private void ClearGrid(bool isFlat)
	{
		if (currGrid == null)
		{
			return;
		}
		if (currGrid.CurrPlantBase != null && (currGrid.CurrPlantBase.CarryPlant != null || currGrid.CurrPlantBase.ProtectPlant != null))
		{
			base.transform.SetParent(currGrid.CurrPlantBase.transform.parent);
			if (currGrid.CurrPlantBase.CarryPlant == this)
			{
				currGrid.CurrPlantBase.CarryPlant = null;
			}
			else if (currGrid.CurrPlantBase.ProtectPlant == this)
			{
				currGrid.CurrPlantBase.ProtectPlant = null;
			}
		}
		if (CarryPlant != null)
		{
			PlantBase carriedPlant = CarryPlant;
			CarryPlant = null;
			carriedPlant.transform.SetParent(base.transform.parent);
			carriedPlant.Dead(isFlat);
		}
		if (ProtectPlant != null)
		{
			PlantBase protectedPlant = ProtectPlant;
			if (CanCarryOtherPlant)
			{
				ProtectPlant = null;
				protectedPlant.Dead(isFlat);
			}
			else
			{
				protectedPlant.transform.SetParent(base.transform.parent);
				if (isFlat)
				{
					ProtectPlant = null;
					protectedPlant.Dead(isFlat: true);
				}
				else
				{
					currGrid.CurrPlantBase = protectedPlant;
					ProtectPlant = null;
				}
			}
		}
		if (currGrid.CurrPlantBase == this)
		{
			currGrid.CurrPlantBase = null;
		}
		if (isFloatPlant && currGrid.CurrFloatPlant == this)
		{
			currGrid.CurrFloatPlant = null;
		}
		currGrid.CheckLadder();
		OnClearGrid();
	}

    private void CreateFlatDead()
	{
		if (currGrid == null)
		{
			StartCoroutine(WaitDead(1f));
			return;
		}
		if (plantType == PlantType.Squash && GameManager.Instance != null && GameManager.Instance.LocalPlayerSave != null && PlacePlayer == GameManager.Instance.LocalPlayerSave.playerName)
		{
			if (AcvmentManager.Instance != null)
			{
				AcvmentManager.Instance.GetAchievement(Acvname.FlatSquash);
			}
		}
		if (ZZZ != null)
		{
			ZZZ.gameObject.SetActive(value: false);
		}
		Vector3 vector = currGrid.Position;
		base.transform.position = new Vector3(vector.x, vector.y - 0.2f);
		base.transform.localScale = new Vector3(base.transform.localScale.x, 0.4f, base.transform.localScale.z);
		SetAnimSpeed(0f);
		if (Shadow != null)
		{
			Shadow.enabled = false;
		}
		HurtAudio();
		StartCoroutine(WaitDead(1f));
	}

    public void Dead(bool isFlat = false, float waitTime = 0f, bool synClient = false, bool deadRattle = true)
	{
		if ((!synClient && GameManager.Instance != null && GameManager.Instance.isClient) || !base.gameObject.activeSelf)
		{
			return;
		}
		ClearGrid(isFlat);
		hp = 0f;
		if (CreatePanel.Instance != null)
		{
			CreatePanel.Instance.PlantDeadEvent(this);
		}
		if (Shadow != null)
		{
			Shadow.enabled = false;
		}
		DeadEvent();
		if (deadRattle)
		{
			DeadrattleEvent();
		}
		if (GameManager.Instance != null && GameManager.Instance.isServer && !synClient && OnlineNetworkServer.Instance != null)
		{
			SynItem synItem = new SynItem();
			synItem.OnlineId = OnlineId;
			synItem.Type = SynItemType.Plant;
			synItem.SynCode[0] = 0;
			synItem.SynCode[1] = 0;
			if (isFlat && needFlatDead)
			{
				synItem.SynCode[2] = 1;
			}
			if (!deadRattle)
			{
				synItem.SynCode[2] = 2;
			}
			synItem.Twofloat.x = waitTime;
			OnlineNetworkServer.Instance.SendSynBag(synItem);
		}
		if (isFlat && needFlatDead && currGrid != null && !currGrid.isNoIceWater)
		{
			CreateFlatDead();
		}
		else
		{
			StartCoroutine(WaitDead(waitTime));
		}
	}

    protected virtual void DeadEvent()
	{
	}

    protected virtual void DeadrattleEvent()
	{
	}

    protected virtual float HandleHurt(float hurt, bool isFlat)
	{
		bool hasUncoveredGrid = false;
		int hailScale = 0;
		if (currGrid != null && currGrid.CoverNum <= 0 && SkyManager.Instance != null)
		{
			hasUncoveredGrid = true;
			hailScale = SkyManager.Instance.HailScale;
		}
		return PlantDamagePolicy.ApplyEnvironmentalModifiers(
			hurt, isSleeping, isIcetrap, hasUncoveredGrid, hailScale);
	}

    protected virtual void HpUpdateEvents(ZombieBase zombie, bool isFlat)
	{
	}

    public void Hurt(float hurtValue, Vector2 dirction, ZombieBase zombie, bool isFlat = false)
	{
		if (!isFlat)
		{
			if (ProtectPlant != null && dirction.x != 0f)
			{
				ProtectPlant.Hurt(hurtValue, dirction, zombie, isFlat);
				return;
			}
			if (CarryPlant != null)
			{
				CarryPlant.Hurt(hurtValue, dirction, zombie, isFlat);
				return;
			}
			if (CanCarryOtherPlant && ProtectPlant != null)
			{
				ProtectPlant.Hurt(hurtValue, dirction, zombie, isFlat);
				return;
			}
			hurtValue = ((PlantManager.Instance == null || !PlantManager.Instance.PlantInvincible) ? HandleHurt(hurtValue, isFlat) : 0f);
			if (isDizzy)
			{
					hurtValue = PlantDamagePolicy.ScaleDizzyDamage(hurtValue);
			}
			Hp -= hurtValue;
			if (zombie != null)
			{
				if (Hp <= 0f)
				{
					if (AudioManager.Instance != null && GameManager.Instance != null && GameManager.Instance.AudioConf != null)
					{
						AudioManager.Instance.PlayEFAudio(GameManager.Instance.AudioConf.gulp, base.transform.position);
					}
				}
				else
				{
					HurtAudio();
				}
			}
			if (Hp <= 0f)
			{
				HpUpdateEvents(zombie, isFlat);
				Dead();
			}
			else
			{
				HpUpdateEvents(zombie, isFlat);
			}
			return;
		}
		hurtValue = ((PlantManager.Instance == null || !PlantManager.Instance.PlantInvincible) ? HandleHurt(hurtValue, isFlat) : 0f);
		if (hurtValue > 0f)
		{
			if (ProtectPlant != null)
			{
				ProtectPlant.Hurt(hurtValue, dirction, zombie, isFlat);
			}
			if (CarryPlant != null)
			{
				CarryPlant.Hurt(hurtValue, dirction, zombie, isFlat);
			}
			HpUpdateEvents(zombie, isFlat);
			Dead(isFlat: true);
		}
	}

    protected virtual void HurtAudio()
	{
		if (AudioManager.Instance == null || GameManager.Instance == null || GameManager.Instance.AudioConf == null)
		{
			return;
		}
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

    protected virtual void OnClearGrid()
	{
	}

    private IEnumerator WaitDead(float waitTime)
	{
		if (waitTime != 0f)
		{
			yield return new WaitForSeconds(waitTime);
		}
		SetAnimSpeed(0f);
		currGrid = null;
		StopAllCoroutines();
		CancelInvoke();
		if (CurrMap != null)
		{
			CurrMap.EntityTempt -= Temperature;
		}
		CurrMap = null;
		if (PlantManager.Instance != null)
		{
			PlantManager.Instance.PlantDeadRemove(this);
		}
	}
}
