using System.Collections;
using SocketSave;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Rendering;

public abstract partial class PlantBase
{
    protected void ServerSendSyn(int code1, int code2 = 0, int code3 = 0)
	{
		ServerSendSyn(code1, Vector2.zero, code2, code3);
	}

    protected void ServerSendSyn(int code1, Vector2 pos, int code2 = 0, int code3 = 0, string AName = "")
	{
		if (GameManager.Instance != null && GameManager.Instance.isServer && OnlineNetworkServer.Instance != null)
		{
			SynItem synItem = new SynItem();
			synItem.OnlineId = OnlineId;
			synItem.Type = SynItemType.Plant;
			synItem.Twofloat = pos;
			synItem.SynCode[0] = 1;
			synItem.SynCode[1] = code1;
			synItem.SynCode[2] = code2;
			synItem.SynCode[3] = code3;
			synItem.AName = AName;
			OnlineNetworkServer.Instance.SendSynBag(synItem);
		}
	}

    protected virtual void OnlineSyn(SynItem syn)
	{
	}

    public virtual void OnlineSynPlant(SynItem syn)
	{
		if (syn != null && syn.SynCode != null && syn.SynCode.Length > 0 && syn.SynCode[0] == 0 && GameManager.Instance != null && GameManager.Instance.isClient)
		{
			if (syn.SynCode[1] == 0)
			{
				Dead(syn.SynCode[2] == 1, syn.Twofloat.x, synClient: true, syn.SynCode[2] != 2);
			}
			else if (syn.SynCode[1] == 1)
			{
				GoSleep(synClient: true);
			}
			else if (syn.SynCode[1] == 2)
			{
				GoAwake(synClient: true);
			}
			else if (syn.SynCode[1] == 3)
			{
				FrozenLevel = syn.SynCode[2];
			}
			else if (syn.SynCode[1] == 4)
			{
				Ice(isSyn: true);
			}
			else if (syn.SynCode[1] == 5)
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
			else if (syn.SynCode[1] == 6)
			{
				if (AudioManager.Instance != null && GameManager.Instance != null && GameManager.Instance.AudioConf != null)
					AudioManager.Instance.PlayEFAudio(GameManager.Instance.AudioConf.Frozen, base.transform.position);
				GameObject frozenPrefab = GameManager.Instance != null && GameManager.Instance.GameConf != null ? GameManager.Instance.GameConf.FrozenEvolutionParticle : null;
				GameObject frozenEffect = GetPooledPlantEffect(frozenPrefab, "plant frozen-evolution particle");
				if (frozenEffect != null)
					frozenEffect.transform.position = base.transform.position + new Vector3(0f, 0.1f);
			}
			else if (syn.SynCode[1] == 7)
			{
				Butter(synClient: true);
			}
			else if (syn.SynCode[1] == 8)
			{
				Dizzy(syn.SynCode[2], isSyn: true);
			}
			else if (syn.SynCode[1] == 9)
			{
				CustomHp(syn.SynCode[2], synClient: true);
			}
			else if (syn.SynCode[1] == 10)
			{
				CustomSpeed(syn.Twofloat.x, synClient: true);
			}
			else if (syn.SynCode[1] == 11)
			{
				CustomAttack(syn.Twofloat.x, synClient: true);
			}
			else if (syn.SynCode[1] == 12)
			{
				Grid gridByWorldPos = MapManager.Instance != null ? MapManager.Instance.GetGridByWorldPos(syn.Twofloat) : null;
				if (gridByWorldPos != null)
				{
					MoveToGrid(gridByWorldPos, synClient: true);
				}
			}
		}
		else if (syn.SynCode[0] == 1)
		{
			OnlineSyn(syn);
		}
	}

    public void CustomHp(int chp, bool synClient = false)
	{
		if (synClient || GameManager.Instance == null || !GameManager.Instance.isClient)
		{
			Hp = chp;
			if (GameManager.Instance != null && GameManager.Instance.isServer && OnlineNetworkServer.Instance != null)
			{
				SynItem synItem = new SynItem();
				synItem.OnlineId = OnlineId;
				synItem.Type = SynItemType.Zombie;
				synItem.SynCode[0] = 0;
				synItem.SynCode[1] = 9;
				synItem.SynCode[2] = chp;
				OnlineNetworkServer.Instance.SendSynBag(synItem);
			}
		}
	}

    public void CustomSpeed(float speed, bool synClient = false)
	{
		if (synClient || GameManager.Instance == null || !GameManager.Instance.isClient)
		{
			customSpeed = speed;
			ResetSpeedRate();
			if (GameManager.Instance != null && GameManager.Instance.isServer && OnlineNetworkServer.Instance != null)
			{
				SynItem synItem = new SynItem();
				synItem.OnlineId = OnlineId;
				synItem.Type = SynItemType.Zombie;
				synItem.SynCode[0] = 0;
				synItem.SynCode[1] = 10;
				synItem.Twofloat = new Vector2(speed, 0f);
				OnlineNetworkServer.Instance.SendSynBag(synItem);
			}
		}
	}

    public void CustomAttack(float value, bool synClient = false)
	{
		if (synClient || GameManager.Instance == null || !GameManager.Instance.isClient)
		{
			customAttack = value;
			if (GameManager.Instance != null && GameManager.Instance.isServer && OnlineNetworkServer.Instance != null)
			{
				SynItem synItem = new SynItem();
				synItem.OnlineId = OnlineId;
				synItem.Type = SynItemType.Zombie;
				synItem.SynCode[0] = 0;
				synItem.SynCode[1] = 11;
				synItem.Twofloat = new Vector2(value, 0f);
				OnlineNetworkServer.Instance.SendSynBag(synItem);
			}
		}
	}
}
