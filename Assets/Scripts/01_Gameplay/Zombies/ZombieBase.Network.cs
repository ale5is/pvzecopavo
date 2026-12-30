using System.Collections;
using System.Collections.Generic;
using FTRuntime;
using SocketSave;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Rendering;

public abstract partial class ZombieBase
{
    protected void ServerSendSyn(int code1, int code2 = 0, int code3 = 0)
	{
		ServerSendSyn(code1, Vector2.zero, code2, code3);
	}

    protected void ServerSendSyn(int code1, Vector2 pos, int code2 = 0, int code3 = 0)
	{
		if (GameManager.Instance.isServer)
		{
			SynItem synItem = new SynItem();
			synItem.OnlineId = OnlineId;
			synItem.Type = SynItemType.Zombie;
			synItem.Twofloat = pos;
			synItem.SynCode[0] = 2;
			synItem.SynCode[1] = code1;
			synItem.SynCode[2] = code2;
			synItem.SynCode[3] = code3;
			OnlineNetworkServer.Instance.SendSynBag(synItem);
		}
	}

    protected virtual void OnlineSyn(SynItem syn)
	{
	}

    public void OnlineSynZombie(SynItem syn)
	{
		if (syn.SynCode[0] == 0)
		{
			if (syn.SynCode[1] == 0)
			{
				FrozenLevel = syn.SynCode[2];
			}
			else if (syn.SynCode[1] == 1)
			{
				Ice(isSyn: true);
			}
			else if (syn.SynCode[1] == 2)
			{
				Butter(isSyn: true);
			}
			else if (syn.SynCode[1] == 3)
			{
				if (changeLineCoroutine == null)
				{
					changeLineCoroutine = StartCoroutine(MovetoLine(syn.SynCode[2]));
				}
			}
			else if (syn.SynCode[1] == 4)
			{
				if (syn.SynCode[2] == 1)
				{
					Hypno(synClient: true);
				}
				else
				{
					RatThis(synClient: true);
				}
			}
			else if (syn.SynCode[1] == 5)
			{
				TeleportTo(syn.Twofloat, synClient: true);
			}
			else if (syn.SynCode[1] == 6)
			{
				Dizzy(syn.SynCode[2], isSyn: true);
			}
			else if (syn.SynCode[1] == 7)
			{
				CustomHp(syn.SynCode[2], synClient: true);
			}
			else if (syn.SynCode[1] == 8)
			{
				CustomSpeed(syn.Twofloat.x, synClient: true);
			}
			else if (syn.SynCode[1] == 9)
			{
				CustomAttack(syn.Twofloat.x, synClient: true);
			}
		}
		else if (syn.SynCode[0] == 1)
		{
			if (syn.SynCode[1] == 0)
			{
				if (isButter)
				{
					UnButter();
				}
				if (isIcetrap)
				{
					UnIce();
				}
				if (isDizzy)
				{
					UnDizzy();
				}
				Hp = 0;
				if (ArmorHp > 0)
				{
					armorHp = 0;
				}
				HpReduceEvent(isHard: false, HitSound: false);
				state = ZombieState.Dead;
				CheckState();
				ResetAnimationSpeed();
			}
			else if (syn.SynCode[1] == 1)
			{
				hp = 0;
				state = ZombieState.Dead;
				if (InWater)
				{
					Dead(canDropItem: true, 0f);
					return;
				}
				Dead();
				PlaceCharred();
			}
			else if (syn.SynCode[1] == 2)
			{
				DirectDead(syn.SynCode[2] == 1, syn.Twofloat.x, synClient: true);
			}
			else if (syn.SynCode[1] == 3)
			{
				CleanerDead(synClient: true);
			}
		}
		else if (syn.SynCode[0] == 2)
		{
			OnlineSyn(syn);
		}
		else if (syn.SynCode[0] == 3 && syn.SynCode[1] == 0)
		{
			ClickEvent(syn.AName);
		}
	}

    public void CustomHp(int chp, bool synClient = false)
	{
		if (synClient || !GameManager.Instance.isClient)
		{
			Hp = chp;
			if (GameManager.Instance.isServer)
			{
				SynItem synItem = new SynItem();
				synItem.OnlineId = OnlineId;
				synItem.Type = SynItemType.Zombie;
				synItem.SynCode[0] = 0;
				synItem.SynCode[1] = 7;
				synItem.SynCode[2] = chp;
				OnlineNetworkServer.Instance.SendSynBag(synItem);
			}
		}
	}

    public void CustomSpeed(float speed, bool synClient = false)
	{
		if (synClient || !GameManager.Instance.isClient)
		{
			customSpeed = speed;
			ResetSpeedRate();
			if (GameManager.Instance.isServer)
			{
				SynItem synItem = new SynItem();
				synItem.OnlineId = OnlineId;
				synItem.Type = SynItemType.Zombie;
				synItem.SynCode[0] = 0;
				synItem.SynCode[1] = 8;
				synItem.Twofloat = new Vector2(speed, 0f);
				OnlineNetworkServer.Instance.SendSynBag(synItem);
			}
		}
	}

    public void CustomAttack(float value, bool synClient = false)
	{
		if (synClient || !GameManager.Instance.isClient)
		{
			customAttack = value;
			if (GameManager.Instance.isServer)
			{
				SynItem synItem = new SynItem();
				synItem.OnlineId = OnlineId;
				synItem.Type = SynItemType.Zombie;
				synItem.SynCode[0] = 0;
				synItem.SynCode[1] = 9;
				synItem.Twofloat = new Vector2(value, 0f);
				OnlineNetworkServer.Instance.SendSynBag(synItem);
			}
		}
	}
}
