using System;
using System.Collections.Generic;
using SocketSave;
using StartScene;
using UnityEngine;
using UnityEngine.Events;

public class PlayerManager : MonoBehaviour
{
	private UnityAction SunNumUpdateAction;

	public static PlayerManager Instance;

	public bool IsDebug;

	public List<Allcoin> Coins = new List<Allcoin>();

	private float sunNum;

	private float moonNum;

	private float sunNumTeam;

	private float moonNumTeam;

	private bool sunInfinite;

	private int money;

	public bool GetSunUp;

	public bool NormalSunUp;

	private bool enableCreate;

	private float SunNum
    {
        get => sunNum;
        set
        {
            if (GameManager.Instance == null || GameManager.Instance.isClient || SunInfinite)
                return;

            sunNum = Mathf.Clamp(value, 0f, value == 1000000f ? 1000000f : 10000f);
            bool showForLocalPlayer = LV.Instance == null ||
                LV.Instance.CurrLVType != LVType.PvP ||
                (PvPSelector.Instance != null && PvPSelector.Instance.LocalIsRedTeam);
            if (showForLocalPlayer && SeedBank.Instance != null)
                SeedBank.Instance.UpdateSunNum(sunNum.ToString());

            SunNumUpdateAction?.Invoke();
            if (GameManager.Instance.isServer && OnlineNetworkServer.Instance != null)
            {
                OnlineNetworkServer.Instance.UpdateSunNum(new SunNumBag
                {
                    sunNum = (int)sunNum,
                    isSun = true,
                    isBlTeam = false
                });
            }
        }
    }

	private float MoonNum
    {
        get => moonNum;
        set
        {
            if (GameManager.Instance == null || GameManager.Instance.isClient || SunInfinite)
                return;

            moonNum = Mathf.Clamp(value, 0f, value == 1000000f ? 1000000f : 10000f);
            bool showForLocalPlayer = LV.Instance == null ||
                LV.Instance.CurrLVType != LVType.PvP ||
                (PvPSelector.Instance != null && PvPSelector.Instance.LocalIsRedTeam);
            if (showForLocalPlayer && SeedBank.Instance != null)
                SeedBank.Instance.UpdateMoonNum(moonNum.ToString());

            SunNumUpdateAction?.Invoke();
            if (GameManager.Instance.isServer && OnlineNetworkServer.Instance != null)
            {
                OnlineNetworkServer.Instance.UpdateSunNum(new SunNumBag
                {
                    sunNum = (int)moonNum,
                    isSun = false,
                    isBlTeam = false
                });
            }
        }
    }

	private float SunNumTeam
    {
        get => sunNumTeam;
        set
        {
            if (GameManager.Instance == null || GameManager.Instance.isClient || SunInfinite)
                return;

            sunNumTeam = Mathf.Clamp(value, 0f, value == 1000000f ? 1000000f : 10000f);
            if (LV.Instance != null && LV.Instance.CurrLVType == LVType.PvP &&
                PvPSelector.Instance != null && PvPSelector.Instance.LocalIsBlueTeam &&
                SeedBank.Instance != null)
                SeedBank.Instance.UpdateSunNum(sunNumTeam.ToString());

            SunNumUpdateAction?.Invoke();
            if (GameManager.Instance.isServer && OnlineNetworkServer.Instance != null)
            {
                OnlineNetworkServer.Instance.UpdateSunNum(new SunNumBag
                {
                    sunNum = (int)sunNumTeam,
                    isSun = true,
                    isBlTeam = true
                });
            }
        }
    }

	private float MoonNumTeam
    {
        get => moonNumTeam;
        set
        {
            if (GameManager.Instance == null || GameManager.Instance.isClient || SunInfinite)
                return;

            moonNumTeam = Mathf.Clamp(value, 0f, value == 1000000f ? 1000000f : 10000f);
            if (LV.Instance != null && LV.Instance.CurrLVType == LVType.PvP &&
                PvPSelector.Instance != null && PvPSelector.Instance.LocalIsBlueTeam &&
                SeedBank.Instance != null)
                SeedBank.Instance.UpdateMoonNum(moonNumTeam.ToString());

            SunNumUpdateAction?.Invoke();
            if (GameManager.Instance.isServer && OnlineNetworkServer.Instance != null)
            {
                OnlineNetworkServer.Instance.UpdateSunNum(new SunNumBag
                {
                    sunNum = (int)moonNumTeam,
                    isSun = false,
                    isBlTeam = true
                });
            }
        }
    }

	public int Money
	{
		get
		{
			return money;
		}
		set
		{
			if (value > money)
			{
                if (GameManager.Instance != null && GameManager.Instance.StatsManager != null)
                    GameManager.Instance.StatsManager.AddStatsNum(StatsEnum.EarnMoney, value - money);
			}
			SetMoney(value);
		}
	}

	public bool SunInfinite
    {
        get => sunInfinite;
        set
        {
            if (value == sunInfinite) return;

            if (value)
            {
                if (GameManager.Instance != null && GameManager.Instance.isClient)
                {
                    sunNum = moonNum = sunNumTeam = moonNumTeam = 1000000f;
                }
                else
                {
                    SunNum = MoonNum = SunNumTeam = MoonNumTeam = 1000000f;
                }

                if (SeedBank.Instance != null)
                {
                    SeedBank.Instance.UpdateSunNum("无限");
                    SeedBank.Instance.UpdateMoonNum("无限");
                }
                sunInfinite = true;
            }
            else
            {
                sunInfinite = false;
                SunNum = MoonNum = SunNumTeam = MoonNumTeam = 10000f;
            }
        }
    }

	public bool EnableCreate
    {
        get => enableCreate;
        set
        {
            enableCreate = value;
            if (Glove.Instance != null) Glove.Instance.LvStart();
            if (CreatePanel.Instance != null) CreatePanel.Instance.EnableCreateUpdate();
        }
    }

	private void Awake()
	{
		Instance = this;
	}

	private void SetMoney(int money2)
	{
		money = money2;
		if (money > 9999999)
		{
			money = 9999999;
		}
		if (money < 0)
		{
			money = 0;
		}
		Coinbank.Instance.UpdateCoinbankNum(money);
		StoreScence.Instance.UpdateMoneyBank(money);
	}

	public void ReadSave(int money2)
	{
		SetMoney(money2);
	}

	public float GetSunNum(bool isSun, string Player)
	{
		float num = ((Player == null) ? ((!isSun) ? MoonNum : SunNum) : ((LV.Instance.CurrLVType == LVType.PvP) ? (PvPSelector.Instance.BlueTeamNames.Contains(Player) ? ((!isSun) ? MoonNumTeam : SunNumTeam) : ((!isSun) ? MoonNum : SunNum)) : ((!isSun) ? MoonNum : SunNum)));
		if (num > 10000f)
		{
			num = 10000f;
		}
		return num;
	}

	public void AddSunNum(float Value, bool isSun, string Player)
	{
		if (GetSunUp && Value > 0f)
		{
			Value *= 2f;
		}
		if (Player == null)
		{
			if (isSun)
			{
				SunNum += Value;
			}
			else
			{
				MoonNum += Value;
			}
		}
		else if (LV.Instance.CurrLVType == LVType.PvP)
		{
			if (PvPSelector.Instance.RedTeamNames.Contains(Player))
			{
				if (isSun)
				{
					SunNum += Value;
				}
				else
				{
					MoonNum += Value;
				}
			}
			else if (PvPSelector.Instance.BlueTeamNames.Contains(Player))
			{
				if (isSun)
				{
					SunNumTeam += Value;
				}
				else
				{
					MoonNumTeam += Value;
				}
			}
		}
		else if (isSun)
		{
			SunNum += Value;
		}
		else
		{
			MoonNum += Value;
		}
	}

	public void SetSunNum(float Value, bool isSun, string Player)
	{
		if (Player == null)
		{
			if (isSun)
			{
				SunNum = Value;
			}
			else
			{
				MoonNum = Value;
			}
		}
		else if (LV.Instance.CurrLVType == LVType.PvP)
		{
			if (PvPSelector.Instance.RedTeamNames.Contains(Player))
			{
				if (isSun)
				{
					SunNum = Value;
				}
				else
				{
					MoonNum = Value;
				}
			}
			else if (PvPSelector.Instance.BlueTeamNames.Contains(Player))
			{
				if (isSun)
				{
					SunNumTeam = Value;
				}
				else
				{
					MoonNumTeam = Value;
				}
			}
		}
		else if (isSun)
		{
			SunNum = Value;
		}
		else
		{
			MoonNum = Value;
		}
	}

	public void ClientUpdateSunNum(SunNumBag bag)
	{
		if (bag.sunNum == 1000000)
		{
			if (!SunInfinite)
			{
				SunInfinite = true;
			}
			return;
		}
		if (SunInfinite)
		{
			SunInfinite = false;
		}
		if (bag.isSun)
		{
			if (LV.Instance.CurrLVType == LVType.PvP)
			{
				if (PvPSelector.Instance.LocalIsRedTeam && !bag.isBlTeam)
				{
					sunNum = bag.sunNum;
					SeedBank.Instance.UpdateSunNum(sunNum.ToString());
				}
				else if (PvPSelector.Instance.LocalIsBlueTeam && bag.isBlTeam)
				{
					sunNumTeam = bag.sunNum;
					SeedBank.Instance.UpdateSunNum(sunNumTeam.ToString());
				}
			}
			else
			{
				sunNum = bag.sunNum;
				SeedBank.Instance.UpdateSunNum(sunNum.ToString());
			}
		}
		else if (LV.Instance.CurrLVType == LVType.PvP)
		{
			if (PvPSelector.Instance.LocalIsRedTeam && !bag.isBlTeam)
			{
				moonNum = bag.sunNum;
				SeedBank.Instance.UpdateMoonNum(moonNum.ToString());
			}
			else if (PvPSelector.Instance.LocalIsBlueTeam && bag.isBlTeam)
			{
				moonNumTeam = bag.sunNum;
				SeedBank.Instance.UpdateMoonNum(moonNumTeam.ToString());
			}
		}
		else
		{
			moonNum = bag.sunNum;
			SeedBank.Instance.UpdateMoonNum(moonNum.ToString());
		}
		if (SunNumUpdateAction != null)
		{
			SunNumUpdateAction();
		}
	}

	public void ClearCardUpdateEvent()
	{
		SunNumUpdateAction = null;
	}

	public void ResetSunNum()
	{
		int num = LV.Instance.LvNormalSunNum;
		if (NormalSunUp)
		{
			int num2 = num / 25;
			if (num2 < 2)
			{
				num2 = 2;
			}
			num += num2 / 2 * 25;
		}
		SunNum = num;
		MoonNum = num;
		SunNumTeam = num;
		MoonNumTeam = num;
	}

	public void ClearMoney()
	{
		List<Allcoin> list = new List<Allcoin>(Coins);
		for (int i = 0; i < list.Count; i++)
		{
			list[i].Destroy();
		}
	}

	public void AddSunNumUpdateActionListener(UnityAction action)
	{
		SunNumUpdateAction = (UnityAction)Delegate.Combine(SunNumUpdateAction, action);
	}

	public void LvReset()
	{
		SunNumUpdateAction = null;
	}
}
