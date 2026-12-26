using System;
using System.Collections.Generic;
using SocketSave;
using StartScene;
using UnityEngine;
using UnityEngine.Events;

public class PlayerManager : MonoBehaviour
{
	private UnityAction SunNumUpdateAction;

    private readonly PlayerResourceLedger resourceLedger = new PlayerResourceLedger();

    [System.NonSerialized] private ISeedBankResourcePresentation seedBankResourcePresentation;
    [System.NonSerialized] private ISeedBankCardInventoryContext seedBankCardInventoryContext;

	public static PlayerManager Instance;

	public bool IsDebug;

	public List<Allcoin> Coins = new List<Allcoin>();

	private float sunNum
    {
        get => resourceLedger.GetRawResource(true, false);
        set => resourceLedger.SetResource(true, false, value);
    }

	private float moonNum
    {
        get => resourceLedger.GetRawResource(false, false);
        set => resourceLedger.SetResource(false, false, value);
    }

	private float sunNumTeam
    {
        get => resourceLedger.GetRawResource(true, true);
        set => resourceLedger.SetResource(true, true, value);
    }

	private float moonNumTeam
    {
        get => resourceLedger.GetRawResource(false, true);
        set => resourceLedger.SetResource(false, true, value);
    }

	private bool sunInfinite
    {
        get => resourceLedger.SunInfinite;
        set => resourceLedger.SunInfinite = value;
    }

	private int money
    {
        get => resourceLedger.Money;
        set => resourceLedger.SetMoney(value);
    }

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
            if (showForLocalPlayer)
                seedBankResourcePresentation?.SetSunAmount(sunNum.ToString());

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
            if (showForLocalPlayer)
                seedBankResourcePresentation?.SetMoonAmount(moonNum.ToString());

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
                PvPSelector.Instance != null && PvPSelector.Instance.LocalIsBlueTeam)
                seedBankResourcePresentation?.SetSunAmount(sunNumTeam.ToString());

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
                PvPSelector.Instance != null && PvPSelector.Instance.LocalIsBlueTeam)
                seedBankResourcePresentation?.SetMoonAmount(moonNumTeam.ToString());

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
			// Count only money that is actually credited after the wallet cap.
			int clampedValue = Mathf.Clamp(value, 0, 9999999);
			if (clampedValue > money)
			{
                StatsRecorder.AddStatsNum(
                    StatsEnum.EarnMoney,
                    clampedValue - money
                );
			}
			SetMoney(clampedValue);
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

                seedBankResourcePresentation?.SetSunAmount("无限");
                seedBankResourcePresentation?.SetMoonAmount("无限");
                sunInfinite = true;
                SunNumUpdateAction?.Invoke();
            }
            else
            {
                sunInfinite = false;
                if (GameManager.Instance != null && GameManager.Instance.isClient)
                {
                    sunNum = moonNum = sunNumTeam = moonNumTeam = 10000f;

                    bool showBlueTeam = LV.Instance != null &&
                        LV.Instance.CurrLVType == LVType.PvP &&
                        PvPSelector.Instance != null &&
                        PvPSelector.Instance.LocalIsBlueTeam;

                    seedBankResourcePresentation?.SetSunAmount(
                        (showBlueTeam ? sunNumTeam : sunNum).ToString()
                    );
                    seedBankResourcePresentation?.SetMoonAmount(
                        (showBlueTeam ? moonNumTeam : moonNum).ToString()
                    );

                    SunNumUpdateAction?.Invoke();
                }
                else
                {
                    SunNum = MoonNum = SunNumTeam = MoonNumTeam = 10000f;
                }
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
		IPlayerManagerSeedBankContext context = PlayerManagerSeedBankContextRegistry.Current;
		BindSeedBankResourcePresentation(context != null ? context.ResourcePresentation : null);
		BindSeedBankCardInventoryContext(context);
	}

	private void OnDestroy()
	{
		UnbindSeedBankResourcePresentation(seedBankResourcePresentation);
		UnbindSeedBankCardInventoryContext(seedBankCardInventoryContext);
		if (Instance == this)
			Instance = null;
	}

    public void BindSeedBankResourcePresentation(ISeedBankResourcePresentation presentation)
    {
        seedBankResourcePresentation = presentation;
    }

    public void UnbindSeedBankResourcePresentation(ISeedBankResourcePresentation presentation)
    {
        if (ReferenceEquals(seedBankResourcePresentation, presentation))
            seedBankResourcePresentation = null;
    }

    public ISeedBankCardInventoryContext SeedBankCardInventoryContext =>
        seedBankCardInventoryContext;

    public void BindSeedBankCardInventoryContext(ISeedBankCardInventoryContext context)
    {
        seedBankCardInventoryContext = context;
    }

    public void UnbindSeedBankCardInventoryContext(ISeedBankCardInventoryContext context)
    {
        if (ReferenceEquals(seedBankCardInventoryContext, context))
            seedBankCardInventoryContext = null;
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
		if (Coinbank.Instance != null)
			Coinbank.Instance.UpdateCoinbankNum(money);
		if (StoreScence.Instance != null)
			StoreScence.Instance.UpdateMoneyBank(money);
	}

	public void ReadSave(int money2)
	{
		SetMoney(money2);
	}

	public float GetSunNum(bool isSun, string Player)
    {
        bool isPvP = LV.Instance != null && LV.Instance.CurrLVType == LVType.PvP;
        if (Player != null && isPvP && PvPSelector.Instance == null)
            return isSun ? sunNum : moonNum;

        bool isBlueTeam = Player != null && isPvP &&
            PvPSelector.Instance.BlueTeamNames != null &&
            PvPSelector.Instance.BlueTeamNames.Contains(Player);

        float amount = isSun
            ? (isBlueTeam ? sunNumTeam : sunNum)
            : (isBlueTeam ? moonNumTeam : moonNum);

        return Mathf.Min(amount, 10000f);
    }

	public void AddSunNum(float Value, bool isSun, string Player)
    {
        if (GetSunUp && Value > 0f)
            Value *= 2f;

        bool isPvP = LV.Instance != null && LV.Instance.CurrLVType == LVType.PvP;
        if (Player != null && isPvP)
        {
            if (PvPSelector.Instance == null) return;
            if (PvPSelector.Instance.RedTeamNames != null &&
                PvPSelector.Instance.RedTeamNames.Contains(Player))
            {
                if (isSun) SunNum += Value;
                else MoonNum += Value;
            }
            else if (PvPSelector.Instance.BlueTeamNames != null &&
                     PvPSelector.Instance.BlueTeamNames.Contains(Player))
            {
                if (isSun) SunNumTeam += Value;
                else MoonNumTeam += Value;
            }
            return;
        }

        if (isSun) SunNum += Value;
        else MoonNum += Value;
    }

	public void SetSunNum(float Value, bool isSun, string Player)
    {
        bool isPvP = LV.Instance != null && LV.Instance.CurrLVType == LVType.PvP;
        if (Player != null && isPvP)
        {
            if (PvPSelector.Instance == null) return;
            if (PvPSelector.Instance.RedTeamNames != null &&
                PvPSelector.Instance.RedTeamNames.Contains(Player))
            {
                if (isSun) SunNum = Value;
                else MoonNum = Value;
            }
            else if (PvPSelector.Instance.BlueTeamNames != null &&
                     PvPSelector.Instance.BlueTeamNames.Contains(Player))
            {
                if (isSun) SunNumTeam = Value;
                else MoonNumTeam = Value;
            }
            return;
        }

        if (isSun) SunNum = Value;
        else MoonNum = Value;
    }

	public void ClientUpdateSunNum(SunNumBag bag)
    {
        if (bag == null) return;

        if (bag.sunNum == 1000000)
        {
            if (!SunInfinite) SunInfinite = true;
            return;
        }

        int receivedValue = Mathf.Clamp(bag.sunNum, 0, 10000);
        if (SunInfinite)
            SunInfinite = false;

        bool isPvP = LV.Instance != null && LV.Instance.CurrLVType == LVType.PvP;
        bool isLocalTeam = !isPvP ||
            (PvPSelector.Instance != null &&
             ((PvPSelector.Instance.LocalIsRedTeam && !bag.isBlTeam) ||
              (PvPSelector.Instance.LocalIsBlueTeam && bag.isBlTeam)));

        // Keep both team pools current on every client. Remote OnlineSeedBank
        // cards also query GetSunNum(playerName) to render their availability;
        // only the local team's value should update the visible resource HUD.
        bool useTeamPool = isPvP && bag.isBlTeam;
        if (bag.isSun)
        {
            if (useTeamPool) sunNumTeam = receivedValue;
            else sunNum = receivedValue;

            if (isLocalTeam)
                seedBankResourcePresentation?.SetSunAmount((useTeamPool ? sunNumTeam : sunNum).ToString());
        }
        else
        {
            if (useTeamPool) moonNumTeam = receivedValue;
            else moonNum = receivedValue;

            if (isLocalTeam)
                seedBankResourcePresentation?.SetMoonAmount((useTeamPool ? moonNumTeam : moonNum).ToString());
        }

        SunNumUpdateAction?.Invoke();
    }

	public void ClearCardUpdateEvent()
	{
		SunNumUpdateAction = null;
	}

	public void ResetSunNum()
    {
        if (LV.Instance == null) return;

        int num = LV.Instance.LvNormalSunNum;
        if (NormalSunUp)
        {
            int num2 = num / 25;
            if (num2 < 2) num2 = 2;
            num += num2 / 2 * 25;
        }

        SunNum = num;
        MoonNum = num;
        SunNumTeam = num;
        MoonNumTeam = num;
    }

	public void ClearMoney()
    {
        if (Coins == null) return;

        List<Allcoin> list = new List<Allcoin>(Coins);
        for (int i = 0; i < list.Count; i++)
        {
            if (list[i] != null)
                list[i].Destroy();
        }

        // Remove any stale null/destroyed entries left in the original list.
        Coins.Clear();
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
