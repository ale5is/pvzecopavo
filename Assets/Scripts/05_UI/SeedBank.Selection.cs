using System.Collections.Generic;
using SocketSave;
using UnityEngine;

public partial class SeedBank
{
    public void SaveSelectedCard()
    {
        SeedBankSelectionPersistenceService.Capture(slotList, LastSelectCard);
        if (GameManager.Instance == null)
            return;

        GameManager.Instance.SaveUserInfo();
    }

    public void LoadLastCard()
    {
        if (LV.Instance == null || LastSelectCard == null)
            return;

        SeedBankSelectionPersistenceService.Restore(
            LastSelectCard,
            LV.Instance.CurrSeedBankType,
            plantType => GetPlantNc(plantType)?.ClickThis(false),
            zombieType => GetZombieNc(zombieType)?.ClickThis(false));
    }

    public void ClickSelect(PlantCard card)
    {
        if (card == null)
            return;

        int num = slotList.IndexOf(card);

        if (num < 0)
            return;

        if (currSelectedId >= 0 &&
            currSelectedId < slotList.Count &&
            slotList[currSelectedId] != null)
        {
            slotList[currSelectedId].WantPlaceThis();
        }

        CurrSelectedId = num;
    }

    public void CancelSelect()
    {
        if (!CardSelector)
            return;

        if (Selector != null)
            Selector.transform.localScale = Vector3.zero;

        if (SelectorOff != null)
            SelectorOff.transform.localScale = Vector3.one;
    }

    public void PlantFailClearCD(int cardID)
    {
        SeedBankCooldownService.ClearFailedCooldown(slotList, cardID);
    }

    public void ChangeCard(
        int plantId,
        int cardId)
    {
        for (int i = 0; i < slotList.Count; i++)
        {
            if (i == cardId - 1 && slotList[i] != null)
            {
                UIPlantCardNC cardInfo = SeedChooser.Instance != null
                    ? SeedChooser.Instance.GetCardInfo(plantId)
                    : null;

                if (cardInfo != null)
                {
                    slotList[i].AddChoose(cardInfo);
                    slotList[i].currTimeForCd = 0f;
                }
            }
        }
    }

    public void AddCards(
        List<CardType> cardTypes,
        bool canAddSlot)
    {
        if (cardTypes == null)
            return;

        for (int i = 0; i < cardTypes.Count; i++)
        {
            AddCard(
                cardTypes[i].plantType,
                cardTypes[i].zombieType,
                0f,
                false,
                canAddSlot
            );

            int localCardId = GetSelectedCardId(
                cardTypes[i].plantType,
                cardTypes[i].zombieType
            );
            if (localCardId < 0)
                continue;

            SendSelect(
                cardTypes[i].plantType,
                cardTypes[i].zombieType,
                localCardId
            );
        }
    }

    private int GetSelectedCardId(
        PlantType plantType,
        ZombieType zombieType)
    {
        return SeedBankCardSelectionService.FindSelectedCardId(
            slotList, plantType, zombieType);
    }

    private void SendSelect(
        PlantType CardPlantType,
        ZombieType CardZombieType,
        int cardId)
    {
        if (GameManager.Instance != null &&
            GameManager.Instance.isClient &&
            OnlineNetworkClient.Instance != null)
        {
            OnlineNetworkClient.Instance.SelectCard(
                SeedBankSelectionMessageFactory.CreateClientMessage(
                    CardPlantType, CardZombieType, false, true, cardId)
            );
        }

        if (GameManager.Instance != null &&
            GameManager.Instance.isServer &&
            OnlineNetworkServer.Instance != null &&
            GameManager.Instance.LocalPlayerSave != null)
        {
            OnlineNetworkServer.Instance.SelectCard(
                SeedBankSelectionMessageFactory.CreateHostMessage(
                    GameManager.Instance.LocalPlayerSave.playerName,
                    CardPlantType, CardZombieType, false, true, 0)
            );
        }
    }

    public void AddCard(
        PlantType type,
        ZombieType type1,
        float CurrCd,
        bool CanUnChoose,
        bool canAddSlot)
    {
        if (LV.Instance != null && LV.Instance.CurrLVType == LVType.PvP)
            return;

        UIPlantCardNC card = null;

        if (type != PlantType.Nope)
            card = GetPlantNc(type);
        else if (type1 != ZombieType.Nope)
            card = GetZombieNc(type1);

        if (card == null || !card.IsUnLock)
            return;

        if (isNoCD)
            CurrCd = 0f;

        int emptySlot = SeedBankCardSlotAllocationService.FindFirstEmptySlot(slotList);
        if (emptySlot >= 0)
        {
            PlantCard slot = slotList[emptySlot];
            slot.AddChoose(card);
            slot.CDTo(CurrCd);
            slot.CanUnChoose = CanUnChoose;
            card.IsChoosed = true;
            ChoosedNum++;
            return;
        }

        if (SeedBankCardSlotAllocationService.CanCreateSlot(canAddSlot, slotList.Count, 15))
        {
            if (seedBank != null)
            {
                seedBank.size =
                    new Vector2(
                        4.9f +
                        (slotList.Count + 1 - 4) *
                        0.85f,
                        seedBank.size.y
                    );
            }

            if (GameManager.Instance == null || GameManager.Instance.GameConf == null ||
                GameManager.Instance.GameConf.CardSlot == null)
            {
                Debug.LogError("[SeedBank] Cannot add a card slot: CardSlot prefab is missing.");
                return;
            }

            GameObject cardObject = Object.Instantiate(GameManager.Instance.GameConf.CardSlot);
            PlantCard component = cardObject != null ? cardObject.GetComponent<PlantCard>() : null;
            if (component == null)
            {
                if (cardObject != null) Object.Destroy(cardObject);
                Debug.LogError("[SeedBank] CardSlot prefab is missing PlantCard.");
                return;
            }

            component.BindSeedBankContext(this);
            component.CardSlotInit();
            component.transform.SetParent(transform);

            component.transform.localPosition =
                new Vector3(
                    1.75f +
                    0.85f * slotList.Count,
                    0f
                );

            component.transform.localScale =
                new Vector3(
                    0.8f,
                    0.8f
                );

            component.CardId = slotList.Count;
            slotList.Add(component);

            component.AddChoose(card);
            component.CDTo(CurrCd);
            component.CanUnChoose = CanUnChoose;
            card.IsChoosed = true;
            ChoosedNum++;
        }
    }

    public void ClearCardSlot()
    {
        if (slotList == null) slotList = new List<PlantCard>();
        if (uICardAnims == null) uICardAnims = new List<UIPlantCardAnimation>();

        for (int i = 0; i < slotList.Count; i++)
        {
            PlantCard card = slotList[i];

            if (card != null)
            {
                if (card.isChoosed)
                {
                    card.ClearChoose(true);
                    ChoosedNum--;
                }

                card.DestroyCardSlot();
            }
        }

        dropCards.DestroyAll();

        ClearCardAnimations();

        AuxiliaryPresentation?.ClearConveyorCards();

        ChoosedNum = 0;

        slotList.Clear();

        isFull = false;
        currSelectedId = 0;

        if (PlayerManager.Instance != null)
            PlayerManager.Instance.ClearCardUpdateEvent();
    }

    public void AllCancelPlace(bool NoSelect)
    {
        for (int i = 0; i < slotList.Count; i++)
        {
            if (slotList[i] != null)
                slotList[i].CancelPlace();
        }

        dropCards.CancelAllPlacement();

        if (NoSelect)
            CancelSelect();
    }

    public bool ChooseCard(
        UIPlantCardNC nC,
        bool needAnimation = true)
    {
        if (nC == null ||
            slotList.Count < 1)
        {
            return false;
        }

        int freeSlot = SeedBankCardSelectionService.FindFirstAvailableIndex(slotList);

        if (freeSlot < 0)
            return false;

        DecidedCardNum = freeSlot;

        PlantCard target =
            slotList[DecidedCardNum];

        if (target == null)
            return false;

        target.AddChoose(nC);
        target.isChoosed = true;

        ChoosedNum++;

        CardSelectionPresentation?.PlayChooseAnimation(nC, target, needAnimation);

        return true;
    }

    public PlantCard GetPreCard(PlantCard pC)
    {
        if (pC == null || slotList == null)
            return null;

        int num = slotList.IndexOf(pC);
        if (num <= 0)
            return null;

        return slotList[num - 1];
    }

    public void ClearChoose(
        UIPlantCardNC nC,
        PlantCard pC)
    {
        if (pC == null)
            return;

        if (ChoosedNum > 0)
            ChoosedNum--;

        if (pC.isChoosed)
            pC.ClearChoose(true);

        CardSelectionPresentation?.PlayClearChooseAnimation(nC, pC);
    }

    public void ClearChoose(
        int cardId,
        bool needAnimation)
    {
        int cardIndex = SeedBankCardSelectionService.FindIndexByCardId(slotList, cardId);
        if (cardIndex < 0)
            return;

        PlantCard card = slotList[cardIndex];

        PlantType plantType =
            card.CardPlantType;

        ZombieType zombieType =
            card.CardZombieType;

        UIPlantCardNC nC = null;

        if (plantType != PlantType.Nope)
            nC = GetPlantNc(plantType);
        else if (zombieType != ZombieType.Nope)
            nC = GetZombieNc(zombieType);

        if (nC != null)
            nC.IsChoosed = false;

        if (card.isChoosed)
        {
            card.ClearChoose(true);

            if (ChoosedNum > 0)
                ChoosedNum--;
        }

        CardSelectionPresentation?.PlayClearChooseAnimation(nC, card, needAnimation);
    }
    public void SpawnCardSlot()
    {
        ClearCardSlot();

        isFull = false;

        if (seedBank == null)
            seedBank =
                transform.GetComponent<SpriteRenderer>();

        if (seedBank != null)
        {
            if (CardNum == 0)
            {
                isFull = true;

                seedBank.size =
                    new Vector2(
                        4.9f,
                        seedBank.size.y
                    );
            }
            else
            {
                seedBank.size =
                    new Vector2(
                        4.9f +
                        (CardNum - 4) * 0.85f,
                        seedBank.size.y
                    );
            }

            if (seedBank.size.x < 5.8f)
            {
                seedBank.size =
                    new Vector2(
                        5.8f,
                        seedBank.size.y
                    );
            }
        }

        if (GameManager.Instance == null || GameManager.Instance.GameConf == null ||
            GameManager.Instance.GameConf.CardSlot == null)
        {
            Debug.LogError("[SeedBank] Cannot create card slots: CardSlot prefab is missing.");
            return;
        }

        CardNum = Mathf.Max(0, CardNum);
        for (int i = 0; i < CardNum; i++)
        {
            GameObject cardObject = Object.Instantiate(GameManager.Instance.GameConf.CardSlot);
            PlantCard component = cardObject != null ? cardObject.GetComponent<PlantCard>() : null;
            if (component == null)
            {
                if (cardObject != null) Object.Destroy(cardObject);
                Debug.LogError("[SeedBank] CardSlot prefab is missing PlantCard.");
                continue;
            }

            component.BindSeedBankContext(this);
            component.CardSlotInit();
            component.transform.SetParent(transform);

            component.transform.localPosition =
                new Vector3(
                    1.75f +
                    0.85f * i,
                    0f
                );

            component.transform.localScale =
                new Vector3(
                    0.8f,
                    0.8f
                );

            component.CardId = i;

            slotList.Add(component);
        }

        if (CardSelector &&
            slotList.Count > 0)
        {
            CurrSelectedId = 0;

            if (Selector != null)
            {
                Selector.transform.localPosition =
                    slotList[0].transform.localPosition;
            }
        }
        else
        {
            if (Selector != null)
                Selector.transform.localScale =
                    Vector3.zero;

            if (SelectorOff != null)
                SelectorOff.transform.localScale =
                    Vector3.zero;
        }
    }

    public bool AllNoSunPlace()
    {
        for (int i = 0; i < slotList.Count; i++)
        {
            PlantCard card = slotList[i];

            if (card != null &&
                card.isChoosed &&
                (card.CardState == CardState.CanPlace ||
                 card.CardState == CardState.NotCD))
            {
                return false;
            }
        }

        return true;
    }
    public UIPlantCardNC GetPlantNc(PlantType type)
    {
        UIPlantCardNC cardInfo = null;
        if (SeedChooser.Instance != null)
            cardInfo = SeedChooser.Instance.GetCardInfo(type);
        if (cardInfo == null && ZombieChooser.Instance != null)
            cardInfo = ZombieChooser.Instance.GetCardInfo(type);
        return cardInfo;
    }
    public UIPlantCardNC GetZombieNc(ZombieType type)
    {
        if (ZombieChooser.Instance == null)
            return null;

        return ZombieChooser.Instance.GetCardInfo(type);
    }
    public bool ClearCD(PlantType type)
    {
        GameManager manager = GameManager.Instance;
        if (manager == null)
            return false;

        // A client cannot authoritatively clear a multiplayer cooldown. The
        // old type-8 packet carried only a card ID and a client-chosen bool,
        // so a modified client could instantly ready any selected card.
        OnlineNetworkServer server = manager.isServer
            ? OnlineNetworkServer.Instance
            : null;
        return SeedBankCooldownService.ClearCooldown(
            slotList,
            type,
            manager.isClient,
            server != null
                ? (System.Action<int>)(cardId => server.SendHostCD(cardId, true))
                : null);
    }
    public void StartAllCD()
    {
        SeedBankCooldownService.StartAllCooldowns(slotList);
    }
    public void ClearAllCD()
    {
        SeedBankCooldownService.ClearAllCooldowns(slotList);
    }

}
