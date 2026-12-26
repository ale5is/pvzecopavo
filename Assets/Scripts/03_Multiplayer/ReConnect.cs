using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class ReConnect : MonoBehaviour
{
    public static ReConnect Instance;

    [System.NonSerialized] private ISeedBankCardPlacementCancellationContext seedBankPlacementContext;
    private IReConnectPresentation presentation;

    public bool IsOpening
    {
        get
        {
            return transform.localScale.x > 0f &&
                   transform.localScale.y > 0f;
        }
    }

    private void Awake()
    {
        Instance = this;
        IReConnectPresentation[] providers = GetComponents<MonoBehaviour>()
            .OfType<IReConnectPresentation>().ToArray();
        if (providers.Length > 1)
            Debug.LogError("[ReConnect] Expected one same-object presentation provider.", this);
        else if (providers.Length == 1)
            presentation = providers[0];
        if (SeedBankCardPlacementCancellationRegistry.Current != null)
            BindSeedBankContext(SeedBankCardPlacementCancellationRegistry.Current);
    }

    private void OnDestroy()
    {
        if (ReferenceEquals(Instance, this))
            Instance = null;
        seedBankPlacementContext = null;
        presentation = null;
    }

    public void BindSeedBankContext(ISeedBankCardPlacementCancellationContext context)
    {
        seedBankPlacementContext = context;
    }

    public void UnbindSeedBankContext(ISeedBankCardPlacementCancellationContext context)
    {
        if (ReferenceEquals(seedBankPlacementContext, context))
            seedBankPlacementContext = null;
    }

    public void OpenInit(bool needCnt)
    {
        presentation.ClearPlayerNames();

        Time.timeScale = 0f;

        presentation.SetAnimationVisible(true);

        if (needCnt)
        {
            presentation.SetAnimationVisible(false);
        }

        if (!IsOpening)
        {
            seedBankPlacementContext = SeedBankCardPlacementCancellationRegistry.Current;
            if (seedBankPlacementContext != null)
                seedBankPlacementContext.CancelAllCardPlacement(cancelSelection: true);
            else
                Debug.LogWarning("ReConnect: SeedBank placement cancellation context is unavailable.");
            transform.localScale = Vector3.one;
        }
    }

    public void OverClose()
    {
        Time.timeScale = 1f;
        transform.localScale = Vector3.zero;
    }

    public void LoadPlayerList(List<string> names)
    {
        presentation.ClearPlayerNames();

        presentation.SetAnimationVisible(true);

        for (int i = 0; i < names.Count; i++)
        {
            presentation.AppendPlayerName(names[i]);
        }
    }

    public void Reconnect()
    {
        MultiplayerUI.Instance?.ReJoinGame();
    }

    public void ReConnectBtn()
    {
        Reconnect();
    }

    public void GiveUpBtn()
    {
        if (GameManager.Instance.isServer)
        {
            OnlineNetworkServer.Instance.GiveUpReConnect();
            return;
        }

        OverClose();

        LVManager.Instance.QuitBattleGame();

        OnlineNetworkClient.Instance.ReConnectGiveUp();
    }
}
