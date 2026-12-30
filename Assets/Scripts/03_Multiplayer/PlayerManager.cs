using System;
using System.Collections.Generic;
using SocketSave;
using StartScene;
using UnityEngine;
using UnityEngine.Events;

public partial class PlayerManager : MonoBehaviour
{
	private UnityAction SunNumUpdateAction;

    private readonly PlayerResourceLedger resourceLedger = new PlayerResourceLedger();

    [System.NonSerialized] private ISeedBankResourcePresentation seedBankResourcePresentation;
    [System.NonSerialized] private ISeedBankCardInventoryContext seedBankCardInventoryContext;

	public static PlayerManager Instance;

	public bool IsDebug;

	public List<Allcoin> Coins = new List<Allcoin>();

	public bool GetSunUp;

	public bool NormalSunUp;

	private bool enableCreate;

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

}
