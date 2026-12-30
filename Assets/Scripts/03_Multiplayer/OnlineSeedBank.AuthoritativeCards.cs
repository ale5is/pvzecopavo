using System.Collections.Generic;
using UnityEngine;

public partial class OnlineSeedBank : MonoBehaviour
{

    public void UpdateCD(
        int localCardId,
        bool isClear)
    {
        // The sender's card ID belongs to its local deck. The host allocates
        // a different compact slot ID in this OnlineSeedBank, so always resolve
        // through the same mapping used by CanUsePlantCard/CanUseZombieCard.
        if (!localCardToOnlineSlot.TryGetValue(
                localCardId,
                out UIPlantCard card) ||
            card == null)
        {
            return;
        }

        if (!isClear)
        {
            card.CDEnter();
        }
        else
        {
            // This update is delivered by the authenticated host broadcast.
            // Host-side ClearCD must be able to end an active remote cooldown.
            card.currTimeForCd = 0f;
        }
    }

    public bool CanUsePlantCard(
        int localCardId,
        PlantType plantType,
        bool isImitater)
    {
        if (localCardId < 0 ||
            !localCardToOnlineSlot.TryGetValue(localCardId, out var card) ||
            card == null ||
            !card.isChoosed)
        {
            return false;
        }

        return card.CardPlantType == plantType &&
               card.isImitater == isImitater &&
               card.CanPlace &&
               card.currTimeForCd <= 0f;
    }

    public bool CanUseZombieCard(
        int localCardId,
        ZombieType zombieType)
    {
        if (localCardId < 0 ||
            !localCardToOnlineSlot.TryGetValue(localCardId, out var card) ||
            card == null ||
            !card.isChoosed)
        {
            return false;
        }

        return card.CardZombieType == zombieType &&
               card.CanPlace &&
               card.currTimeForCd <= 0f;
    }

    public bool ClearCD(
        PlantType type)
    {
        for (int i = 0;
             i < slotList.Count;
             i++)
        {
            UIPlantCard card =
                slotList[i];

            if (card == null)
                continue;

            if (card.CardPlantType == type &&
                card.currTimeForCd > 0f)
            {
                card.currTimeForCd = 0f;
                return true;
            }
        }

        return false;
    }

}
