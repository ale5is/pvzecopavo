using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class ReConnect : MonoBehaviour
{
    public static ReConnect Instance;

    [System.NonSerialized] private ISeedBankCardPlacementCancellationContext seedBankPlacementContext;

    public Text BtnText;
    public Text NameText;
    public Text AnimText;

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
        if (SeedBankCardPlacementCancellationRegistry.Current != null)
            BindSeedBankContext(SeedBankCardPlacementCancellationRegistry.Current);
    }

    private void OnDestroy()
    {
        if (ReferenceEquals(Instance, this))
            Instance = null;
        seedBankPlacementContext = null;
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
        NameText.text = "";

        Time.timeScale = 0f;

        AnimText.gameObject.SetActive(true);

        if (needCnt)
        {
            AnimText.gameObject.SetActive(false);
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
        NameText.text = "";

        AnimText.gameObject.SetActive(true);

        for (int i = 0; i < names.Count; i++)
        {
            NameText.text += names[i] + "\n";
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
