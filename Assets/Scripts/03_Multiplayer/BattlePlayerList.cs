using System.Collections.Generic;
using SocketSave;
using UnityEngine;

public partial class BattlePlayerList : MonoBehaviour
{
    public static BattlePlayerList Instance;

    public PlayerShow HostShow;
    public PlayerShow Player2Show;
    public PlayerShow Player3Show;
    public PlayerShow Player4Show;

    private static readonly List<Animator> EmptyAnims = new List<Animator>();
    public List<Animator> ShovelAnims => MultiplayerScenePresentationRegistry.Current != null
        ? MultiplayerScenePresentationRegistry.Current.ShovelAnims
        : EmptyAnims;
    public List<Animator> HammerAnims => MultiplayerScenePresentationRegistry.Current != null
        ? MultiplayerScenePresentationRegistry.Current.HammerAnims
        : EmptyAnims;

    private int ShovelAnimNum;
    private int HammerAnimNum;

    private List<string> pendingPlayers;
    private List<int> pendingCardNum;
    private bool hasPendingPlayerData;

    private void Awake()
    {
        Instance = this;
        ClearPlayerList();
        SetPlayerShowOrder();
    }

    private void OnEnable()
    {
        Instance = this;
        SetPlayerShowOrder();

        if (!hasPendingPlayerData)
            return;

        hasPendingPlayerData = false;

        LoadAllSeedBankInternal(
            pendingPlayers,
            pendingCardNum
        );

        pendingPlayers = null;
        pendingCardNum = null;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    private void ClearPlayerList()
    {
        HidePlayer(HostShow);
        HidePlayer(Player2Show);
        HidePlayer(Player3Show);
        HidePlayer(Player4Show);
    }

    private void SetPlayerShowOrder()
    {
        if (HostShow != null)
            HostShow.transform.SetAsFirstSibling();

        if (Player2Show != null)
            Player2Show.transform.SetAsLastSibling();

        if (Player3Show != null)
            Player3Show.transform.SetAsLastSibling();

        if (Player4Show != null)
            Player4Show.transform.SetAsLastSibling();
    }

    private PlayerShow GetPlayerShow(string playerName)
    {
        if (string.IsNullOrEmpty(playerName))
            return null;

        if (IsPlayer(HostShow, playerName))
            return HostShow;

        if (IsPlayer(Player2Show, playerName))
            return Player2Show;

        if (IsPlayer(Player3Show, playerName))
            return Player3Show;

        if (IsPlayer(Player4Show, playerName))
            return Player4Show;

        if (IsHostPlayer(playerName))
        {
            if (HostShow != null)
                ShowPlayer(HostShow, playerName);

            return HostShow;
        }

        return null;
    }

    private bool IsPlayer(
        PlayerShow show,
        string playerName)
    {
        return show != null &&
               show.nameText != null &&
               show.nameText.text == playerName;
    }

    private bool IsHostPlayer(string playerName)
    {
        if (string.IsNullOrEmpty(playerName))
            return false;

        if (IsPlayer(HostShow, playerName))
            return true;

        if (GameManager.Instance != null &&
            !string.IsNullOrEmpty(GameManager.Instance.HostName))
        {
            return GameManager.Instance.HostName == playerName;
        }

        // Fallback por si HostName todavia no se sincronizo
        // (por ejemplo, en el propio host antes del primer
        // UpdatePlayerList): en ese caso, en la propia maquina
        // del servidor, el nombre local coincide con el host.
        if (GameManager.Instance != null &&
            GameManager.Instance.LocalPlayerSave != null &&
            GameManager.Instance.isServer)
        {
            return GameManager.Instance.LocalPlayerSave.playerName == playerName;
        }

        return false;
    }

    private string GetLocalHostName()
    {
        if (GameManager.Instance == null ||
            GameManager.Instance.LocalPlayerSave == null)
        {
            return null;
        }

        if (!GameManager.Instance.isServer)
            return null;

        return GameManager.Instance.LocalPlayerSave.playerName;
    }

    private void EnsureHostShow()
    {
        string hostName = GetLocalHostName();

        if (string.IsNullOrEmpty(hostName))
            return;

        ShowPlayer(HostShow, hostName);

        if (HostShow != null)
            HostShow.transform.SetAsFirstSibling();
    }

    private void ShowPlayer(
        PlayerShow show,
        string playerName)
    {
        if (show == null)
            return;

        show.gameObject.SetActive(true);

        if (show.nameText != null)
            show.nameText.text = playerName;

        if (show.GridSeletorName != null)
            show.GridSeletorName.text = playerName;

        show.IsPrepare = false;

        if (show.SeedBank != null)
            show.SeedBank.OwnerShow = show;
    }

    private void HidePlayer(PlayerShow show)
    {
        if (show == null)
            return;

        ClearPreview(show);

        if (show.nameText != null)
            show.nameText.text = "";

        if (show.GridSeletorName != null)
            show.GridSeletorName.text = "";

        show.IsPrepare = false;

        if (show.SeedBank != null)
        {
            show.SeedBank.OwnerShow = show;
            show.SeedBank.ClearCardSlot();
        }

        show.gameObject.SetActive(false);
    }

    public void LoadAllSeedBank(
        List<string> players,
        List<int> cardNum)
    {
        if (!gameObject.activeInHierarchy)
        {
            pendingPlayers =
                players != null
                    ? new List<string>(players)
                    : null;

            pendingCardNum =
                cardNum != null
                    ? new List<int>(cardNum)
                    : null;

            hasPendingPlayerData = true;
            return;
        }

        LoadAllSeedBankInternal(players, cardNum);
    }

    private void LoadAllSeedBankInternal(
        List<string> players,
        List<int> cardNum)
    {
        // Cada carga de nivel debe empezar con los PlayerShow y sus
        // OnlineSeedBank completamente limpios.
        // Esto es especialmente importante al pasar al siguiente nivel
        // sin destruir la escena.
        ClearPlayerList();
        ResetPlayerOrder();
        EnsureHostShow();

        if (players == null || cardNum == null)
            return;

        int count = Mathf.Min(
            players.Count,
            cardNum.Count
        );

        if (count <= 0)
            return;

        AssignPlayers(players, count);
        CreatePlayerSeedBanks(players, cardNum, count);
        UpdateAllMapSprites();
        SetPlayerShowOrder();
    }

    private void ResetPlayerOrder()
    {
        if (HostShow != null)
        {
            HostShow.IsPrepare = false;
            HostShow.transform.SetAsFirstSibling();
        }

        if (Player2Show != null)
        {
            Player2Show.IsPrepare = false;
            Player2Show.transform.SetAsLastSibling();
        }

        if (Player3Show != null)
        {
            Player3Show.IsPrepare = false;
            Player3Show.transform.SetAsLastSibling();
        }

        if (Player4Show != null)
        {
            Player4Show.IsPrepare = false;
            Player4Show.transform.SetAsLastSibling();
        }
    }

    private void AssignPlayers(
        List<string> players,
        int count)
    {
        for (int i = 0; i < count; i++)
        {
            string playerName = players[i];

            if (string.IsNullOrEmpty(playerName))
                continue;

            if (IsHostPlayer(playerName))
            {
                ShowPlayer(HostShow, playerName);

                if (HostShow != null)
                    HostShow.transform.SetAsFirstSibling();

                continue;
            }

            PlayerShow existing = GetPlayerShow(playerName);

            if (existing != null)
            {
                ShowPlayer(existing, playerName);
                continue;
            }

            AssignPlayerToFreeSlot(playerName);
        }
    }

    private void AssignPlayerToFreeSlot(string playerName)
    {
        if (string.IsNullOrEmpty(playerName) ||
            IsHostPlayer(playerName))
        {
            return;
        }

        if (TryAssign(Player2Show, playerName))
            return;

        if (TryAssign(Player3Show, playerName))
            return;

        TryAssign(Player4Show, playerName);
    }

    private bool TryAssign(
        PlayerShow show,
        string playerName)
    {
        if (show == null ||
            show.gameObject.activeSelf)
        {
            return false;
        }

        ShowPlayer(show, playerName);
        return true;
    }

    private void CreatePlayerSeedBanks(
        List<string> players,
        List<int> cardNum,
        int count)
    {
        for (int i = 0; i < count; i++)
        {
            string playerName = players[i];

            if (string.IsNullOrEmpty(playerName))
                continue;

            PlayerShow show = GetPlayerShow(playerName);

            if (show == null && IsHostPlayer(playerName))
            {
                ShowPlayer(HostShow, playerName);
                show = HostShow;
            }

            if (show == null ||
                show.SeedBank == null)
            {
                continue;
            }

            show.SeedBank.OwnerShow = show;

            int amount = Mathf.Max(0, cardNum[i]);

            show.SeedBank.SpawnCardSlot(amount);
        }
    }

    private bool CanUsePlayerPreview(string playerName)
    {
        if (LV.Instance == null ||
            GameManager.Instance == null ||
            GameManager.Instance.LocalPlayerSave == null)
        {
            return false;
        }

        if (playerName ==
            GameManager.Instance.LocalPlayerSave.playerName)
        {
            return false;
        }

        return LV.Instance.CurrLVType != LVType.PvP ||
               PvPSelector.Instance == null ||
               PvPSelector.Instance.IsSameTeam(playerName);
    }

    private static UIPlantCardNC ResolveSelectedCardInfo(
        PlantType plantType,
        ZombieType zombieType)
    {
        UIPlantCardNC card = SeedChooser.Instance != null
            ? SeedChooser.Instance.GetCardInfo(plantType)
            : null;

        if (card == null && ZombieChooser.Instance != null)
            card = ZombieChooser.Instance.GetCardInfo(plantType);

        if (card == null &&
            zombieType != ZombieType.Nope &&
            ZombieChooser.Instance != null)
        {
            card = ZombieChooser.Instance.GetCardInfo(zombieType);
        }

        return card;
    }

    public void SelectCard(
        string playerName,
        PlantType plantType,
        ZombieType zombieType,
        bool noAnim,
        int cardId = -1)
    {
        PlayerShow show = GetPlayerShow(playerName);

        if (show == null ||
            show.SeedBank == null)
        {
            return;
        }

        UIPlantCardNC card = ResolveSelectedCardInfo(plantType, zombieType);

        if (card == null)
            return;

        bool sameTeam =
            LV.Instance == null ||
            LV.Instance.CurrLVType != LVType.PvP ||
            PvPSelector.Instance == null ||
            PvPSelector.Instance.IsSameTeam(
                playerName
            );

        show.SeedBank.ChooseCard(
            card,
            sameTeam && !noAnim,
            cardId
        );

        if (IsLocalHostPlayer(playerName) &&
            OnlineNetworkServer.Instance != null)
        {
            OnlineNetworkServer.Instance.SelectCard(
                SeedBankSelectionMessageFactory.CreateHostMessage(
                    playerName, plantType, zombieType, false, noAnim, cardId)
            );
        }
    }

    public bool CanUsePlantCard(
        string playerName,
        int cardId,
        PlantType plantType,
        bool isImitater)
    {
        PlayerShow show = GetPlayerShow(playerName);
        return show != null &&
               show.SeedBank != null &&
               show.SeedBank.CanUsePlantCard(cardId, plantType, isImitater);
    }

    public bool CanUseZombieCard(
        string playerName,
        int cardId,
        ZombieType zombieType)
    {
        PlayerShow show = GetPlayerShow(playerName);
        return show != null &&
               show.SeedBank != null &&
               show.SeedBank.CanUseZombieCard(cardId, zombieType);
    }

    public void CancelCard(
        string playerName,
        int cardId)
    {
        PlayerShow show = GetPlayerShow(playerName);

        if (show == null ||
            show.SeedBank == null ||
            LV.Instance == null)
        {
            return;
        }

        bool needAnim = true;

        if (LV.Instance.CurrLVType == LVType.PvP)
        {
            if (PvPSelector.Instance == null)
                return;

            needAnim =
                PvPSelector.Instance.IsSameTeam(
                    show.nameText != null
                        ? show.nameText.text
                        : playerName
                );
        }

        show.SeedBank.ClearChoose(
            cardId,
            needAnim
        );

        if (IsLocalHostPlayer(playerName) &&
            OnlineNetworkServer.Instance != null)
        {
            OnlineNetworkServer.Instance.SelectCard(
                SeedBankSelectionMessageFactory.CreateHostMessage(
                    playerName, default(PlantType), default(ZombieType),
                    true, !needAnim, cardId)
            );
        }
    }

    private bool IsLocalHostPlayer(string playerName)
    {
        if (string.IsNullOrEmpty(playerName) ||
            GameManager.Instance == null ||
            GameManager.Instance.LocalPlayerSave == null)
        {
            return false;
        }

        if (!GameManager.Instance.isServer)
            return false;

        return playerName ==
               GameManager.Instance.LocalPlayerSave.playerName;
    }

    public bool CheckPrepare()
    {
        return IsPrepared(Player2Show) &&
               IsPrepared(Player3Show) &&
               IsPrepared(Player4Show);
    }

    private bool IsPrepared(PlayerShow show)
    {
        if (show == null ||
            !show.gameObject.activeSelf ||
            show.nameText == null ||
            string.IsNullOrEmpty(show.nameText.text))
        {
            return true;
        }

        return show.IsPrepare;
    }

    public void UpdateCardCD(
        string playerName,
        int cardID,
        bool isOk)
    {
        PlayerShow show =
            GetPlayerShow(playerName);

        if (show == null ||
            show.SeedBank == null)
        {
            return;
        }

        show.SeedBank.UpdateCD(
            cardID,
            isOk
        );
    }

    public void UpdateState(
        string playerName,
        bool isPrepare)
    {
        PlayerShow show =
            GetPlayerShow(playerName);

        if (show == null ||
            show == HostShow)
        {
            return;
        }

        show.IsPrepare = isPrepare;
    }

    public void UpdatePlayerList(
        PlayerInfo Host,
        List<PlayerInfo> players)
    {
        if (Host != null)
        {
            ShowPlayer(
                HostShow,
                Host.Name
            );

            if (HostShow != null)
                HostShow.transform.SetAsFirstSibling();
        }
        else
        {
            HidePlayer(HostShow);
        }

        if (players == null)
        {
            SetPlayerShowOrder();
            return;
        }

        UpdatePlayerSlot(Player2Show, players);
        UpdatePlayerSlot(Player3Show, players);
        UpdatePlayerSlot(Player4Show, players);

        for (int i = 0; i < players.Count; i++)
        {
            if (players[i] == null ||
                string.IsNullOrEmpty(players[i].Name) ||
                Contain2(players[i].Name))
            {
                continue;
            }

            if (Host != null &&
                players[i].Name == Host.Name)
            {
                continue;
            }

            AssignPlayerToFreeSlot(players[i].Name);
        }

        SetPlayerShowOrder();
    }

    private void UpdatePlayerSlot(
        PlayerShow show,
        List<PlayerInfo> players)
    {
        if (show == null ||
            !show.gameObject.activeSelf)
        {
            return;
        }

        if (show.nameText == null ||
            !Contain(players, show.nameText.text))
        {
            HidePlayer(show);
        }
    }

    private bool Contain(
        List<PlayerInfo> players,
        string name)
    {
        if (players == null)
            return false;

        for (int i = 0; i < players.Count; i++)
        {
            if (players[i] != null &&
                players[i].Name == name)
            {
                return true;
            }
        }

        return false;
    }

    private bool Contain2(string name)
    {
        return IsPlayer(Player2Show, name) ||
               IsPlayer(Player3Show, name) ||
               IsPlayer(Player4Show, name);
    }

}
