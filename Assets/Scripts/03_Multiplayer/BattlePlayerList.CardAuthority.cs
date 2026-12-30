using System.Collections.Generic;
using SocketSave;
using UnityEngine;

public partial class BattlePlayerList : MonoBehaviour
{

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

}
