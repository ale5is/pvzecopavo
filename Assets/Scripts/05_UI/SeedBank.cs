using System.Collections;
using System.Collections.Generic;
using SocketSave;
using UnityEngine;

public class SeedBank : MonoBehaviour
{
    public int CardNum = 4;

    private int DecidedCardNum;
    private int choosedNum;

    public bool isFull;
    public bool isCanClick;
    public bool isNoCD;

    public GameObject SunPos;
    public GameObject MoonPos;
    public GameObject MoonBank;
    public GameObject Selector;
    public GameObject SelectorOff;

    public Sprite SunBankSpite;
    public Sprite MoonBankSpite;
    public Sprite SunAndMoonBankSpite;

    private SpriteRenderer seedBank;

    public TextMesh sunNumText;
    public TextMesh moonNumText;

    private List<PlantCard> slotList = new List<PlantCard>();
    private List<PlantCard> DropCards = new List<PlantCard>();
    public IReadOnlyList<PlantCard> SlotCards => slotList;

    public Sprite NoCardSprite;

    public static SeedBank Instance;

    [SerializeField] private MonoBehaviour auxiliaryPresentationComponent;
    private ISeedBankAuxiliaryPresentation AuxiliaryPresentation => auxiliaryPresentationComponent as ISeedBankAuxiliaryPresentation;

    private int currOrderNum = 14;

    public bool IsCdDown;
    public bool CardSelector = true;

    [SerializeField]
    private int currSelectedId;

    public List<UIPlantCardAnimation> uICardAnims =
        new List<UIPlantCardAnimation>();

    public List<CardType> LastSelectCard =
        new List<CardType>();

    public bool NeedSummonSun
    {
        get
        {
            if (LV.Instance == null) return false;

            if (LV.Instance.CurrBankType == BankType.Normal ||
                LV.Instance.CurrBankType == BankType.SlotMachine)
            {
                if (LV.Instance.CurrSeedBankType != SeedBankType.SunBank)
                {
                    return LV.Instance.CurrSeedBankType ==
                           SeedBankType.SunAndMoonBank;
                }

                return true;
            }

            return false;
        }
    }

    public bool NeedSummonMoon
    {
        get
        {
            if (LV.Instance == null) return false;

            if (LV.Instance.CurrBankType == BankType.Normal ||
                LV.Instance.CurrBankType == BankType.SlotMachine)
            {
                if (LV.Instance.CurrSeedBankType != SeedBankType.MoonBank)
                {
                    return LV.Instance.CurrSeedBankType ==
                           SeedBankType.SunAndMoonBank;
                }

                return true;
            }

            return false;
        }
    }

    public int noBasePlantExtra => 50;

    public int ChoosedNum
    {
        get => choosedNum;

        set
        {
            choosedNum = Mathf.Max(0, value);
            isFull = choosedNum >= CardNum;
        }
    }

    public int LastChosenCardId
    {
        get => DecidedCardNum;
    }
    public int CurrOrderNum
    {
        get => currOrderNum;

        set
        {
            currOrderNum = value;

            if (value > FixedInfo.PlantBack)
                currOrderNum = FixedInfo.PlantFront;
        }
    }

    private int CurrSelectedId
    {
        get => currSelectedId;

        set
        {
            if (!CardSelector ||
                Time.timeScale == 0f ||
                slotList.Count == 0)
            {
                return;
            }

            if (HaveSelect())
            {
                currSelectedId = value;

                if (currSelectedId > slotList.Count - 1)
                    currSelectedId = 0;

                if (currSelectedId < 0)
                    currSelectedId = slotList.Count - 1;

                if (currSelectedId < 0)
                    currSelectedId = 0;
            }

            if (Selector != null)
                Selector.transform.localScale = Vector3.one;

            if (SelectorOff != null)
                SelectorOff.transform.localScale = Vector3.zero;

            if (currSelectedId >= 0 &&
                currSelectedId < slotList.Count)
            {
                PlantCard selectedCard = slotList[currSelectedId];
                if (selectedCard != null)
                {
                    selectedCard.WantPlaceThis();

                    if (Selector != null)
                        Selector.transform.localPosition =
                            selectedCard.transform.localPosition;

                    if (SelectorOff != null)
                        SelectorOff.transform.localPosition =
                            selectedCard.transform.localPosition;
                }
            }
        }
    }

    private bool HaveSelect()
    {
        for (int i = 0; i < slotList.Count; i++)
        {
            if (slotList[i] != null &&
                slotList[i].SelectorSelected)
            {
                return true;
            }
        }

        return false;
    }

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        seedBank =
            transform.GetComponent<SpriteRenderer>();

        Transform sunText =
            transform.Find("SunNumText");

        if (sunText != null)
            sunNumText = sunText.GetComponent<TextMesh>();

        isFull = false;
        isCanClick = true;
    }

    private void Update()
    {
        if (Time.timeScale != 0f && CardSelector)
        {
            if (InputCompat.GetAxis("Mouse ScrollWheel") > 0f)
                CurrSelectedId--;

            if (InputCompat.GetAxis("Mouse ScrollWheel") < 0f)
                CurrSelectedId++;
        }
    }

    public void UpdateSeedBankType(SeedBankType type)
    {
        if (UIManager.Instance != null)
            UIManager.Instance.SetChooserType(type);

        switch (type)
        {
            case SeedBankType.SunBank:
                if (seedBank != null)
                    seedBank.sprite = SunBankSpite;

                if (MoonBank != null)
                {
                    MoonBank.transform.localScale =
                        Vector3.zero;

                    MoonBank.transform.localPosition =
                        new Vector3(
                            0.65f,
                            MoonBank.transform.localPosition.y
                        );
                }

                break;

            case SeedBankType.MoonBank:
                if (seedBank != null)
                    seedBank.sprite = MoonBankSpite;

                if (MoonBank != null)
                {
                    MoonBank.transform.localScale =
                        Vector3.one;

                    MoonBank.transform.localPosition =
                        new Vector3(
                            0.65f,
                            MoonBank.transform.localPosition.y
                        );
                }

                break;

            case SeedBankType.SunAndMoonBank:
                if (seedBank != null)
                    seedBank.sprite = SunAndMoonBankSpite;

                if (MoonBank != null)
                {
                    MoonBank.transform.localScale =
                        Vector3.one;

                    MoonBank.transform.localPosition =
                        new Vector3(
                            -0.5f,
                            MoonBank.transform.localPosition.y
                        );
                }

                break;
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

    public void AllDropBox(bool enable)
    {
        if (DropCards == null)
            return;

        for (int i = 0; i < DropCards.Count; i++)
        {
            if (DropCards[i] != null &&
                DropCards[i].boxCollider != null)
            {
                DropCards[i].boxCollider.enabled = enable;
            }
        }
    }

    public void UpdateSunNum(string sunNum)
    {
        if (sunNumText != null)
            sunNumText.text = sunNum;
    }

    public void UpdateMoonNum(string moonNum)
    {
        if (moonNumText != null)
            moonNumText.text = moonNum;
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

    public void SynDropCard(SynItem syn)
    {
        if (syn == null || DropCards == null)
            return;

        for (int i = 0; i < DropCards.Count; i++)
        {
            if (DropCards[i] != null &&
                DropCards[i].OnlineId == syn.OnlineId)
            {
                DropCards[i].OnlineSyn(syn);
                break;
            }
        }
    }

    private IEnumerator RainCardSpawner()
    {
        if (MapManager.Instance == null || MapManager.Instance.mapList == null ||
            LV.Instance == null || LV.Instance.GeneralCardPool == null ||
            LV.Instance.GeneralCardPool.Count == 0 || SkyManager.Instance == null ||
            LVManager.Instance == null)
            yield break;

        float pp = 12 - MapManager.Instance.mapList.Count * 2;
        if (pp < 6f) pp = 6f;

        do
        {
            if (LV.Instance == null || LV.Instance.GeneralCardPool == null ||
                LV.Instance.GeneralCardPool.Count == 0 ||
                SkyManager.Instance == null || LVManager.Instance == null)
            {
                yield break;
            }

            List<CardType> cards = new List<CardType>(LV.Instance.GeneralCardPool);
            int num = cards.Count / 5;
            for (int i = 0; i < num; i++)
                cards.Add(LV.Instance.GeneralCardPool[Random.Range(0, LV.Instance.GeneralCardPool.Count)]);

            cards.Shuffle();
            for (int j = 0; j < cards.Count; j++)
            {
                if (LV.Instance == null || LVManager.Instance == null ||
                    SkyManager.Instance == null)
                {
                    yield break;
                }

                float maxDelay = Mathf.Max(2f, pp - SkyManager.Instance.RainScale * 0.3f);
                yield return new WaitForSeconds(Random.Range(2f, maxDelay));

                if (LV.Instance == null || LV.Instance.GeneralCardPool == null ||
                    LVManager.Instance == null)
                {
                    yield break;
                }

                if (!LVManager.Instance.BootyIsAppeared &&
                    LV.Instance.GeneralCardPool.Count > 0)
                {
                    CardType cardType = LV.Instance.GeneralCardPool[
                        Random.Range(0, LV.Instance.GeneralCardPool.Count)];
                    SpawnSkyCard(cardType.plantType, cardType.zombieType);
                }
            }
        }
        while (LVManager.Instance != null && !LVManager.Instance.BootyIsAppeared);
    }

    public void ClientSpawnCard(CardSpawn cardSpawn)
    {
        if (cardSpawn == null || cardSpawn.cardType == null) return;

        PlantCard card = null;
        if (cardSpawn.spawnType == SpawnCardType.Drop)
        {
            card = SpawnDropCard(cardSpawn.cardType.plantType, cardSpawn.cardType.zombieType,
                cardSpawn.SpaPos, cardSpawn.TwoFloat.x == 0f, cardSpawn.TwoFloat.y);
        }
        else if (cardSpawn.spawnType == SpawnCardType.FromSky)
        {
            card = SpawnSkyCard(cardSpawn.cardType.plantType, cardSpawn.cardType.zombieType,
                cardSpawn.SpaPos);
        }
        else if (cardSpawn.spawnType == SpawnCardType.ConveyerBelt)
        {
            card = SpawnBeltCard(cardSpawn.cardType.plantType, cardSpawn.cardType.zombieType, true);
        }

        if (card != null)
            card.OnlineId = cardSpawn.OnlineId;
    }

    public void RemoveDropCard(PlantCard card)
    {
        if (card == null) return;
        AuxiliaryPresentation?.RemoveConveyorCard(card);
        if (DropCards != null)
            DropCards.Remove(card);
        card.DestroyCardSlot();
    }

    public void SpawnDropCard(
        PlantType type,
        ZombieType zombieType,
        Vector2 pos)
    {
        if (GameManager.Instance == null || GameManager.Instance.isClient ||
            GameManager.Instance.GameConf == null ||
            GameManager.Instance.GameConf.CardSlot == null)
            return;

        bool isLeft = Random.Range(0, 2) == 0;
        float x = Random.Range(0.2f, 0.8f);
        PlantCard card = SpawnDropCard(type, zombieType, pos, isLeft, x);
        if (card == null) return;

        if (GameManager.Instance.isServer && OnlineNetworkServer.Instance != null)
        {
            card.OnlineId = OnlineNetworkServer.Instance.ItemId;
            OnlineNetworkServer.Instance.SpawnDropCard(new CardSpawn
            {
                OnlineId = card.OnlineId,
                spawnType = SpawnCardType.Drop,
                cardType = new CardType(type, zombieType),
                SpaPos = pos,
                TwoFloat = new Vector2(isLeft ? 0f : 1f, x)
            });
        }
    }

    private PlantCard SpawnDropCard(
        PlantType type,
        ZombieType zombieType,
        Vector2 pos,
        bool isLeft,
        float x)
    {
        if (GameManager.Instance == null || GameManager.Instance.GameConf == null ||
            GameManager.Instance.GameConf.CardSlot == null)
            return null;

        GameObject cardObject = Object.Instantiate(GameManager.Instance.GameConf.CardSlot);
        PlantCard card = cardObject != null ? cardObject.GetComponent<PlantCard>() : null;
        if (card == null)
        {
            if (cardObject != null) Object.Destroy(cardObject);
            Debug.LogError("[SeedBank] CardSlot prefab is missing PlantCard.");
            return null;
        }

        UIPlantCardNC cardInfo = type != PlantType.Nope
            ? GetPlantNc(type)
            : GetZombieNc(zombieType);
        if (cardInfo == null)
        {
            Object.Destroy(card.gameObject);
            Debug.LogWarning("[SeedBank] Cannot spawn a drop card because its card data is missing.");
            return null;
        }

        card.InitForDrop(pos, isLeft, x);
        card.AddChoose(cardInfo);
        card.transform.position = new Vector3(pos.x, pos.y, -1f);
        if (DropCards == null) DropCards = new List<PlantCard>();
        DropCards.Add(card);
        return card;
    }

    public void SpawnSkyCard(
        PlantType type,
        ZombieType zombieType)
    {
        if (GameManager.Instance == null || GameManager.Instance.isClient ||
            GameManager.Instance.GameConf == null ||
            GameManager.Instance.GameConf.CardSlot == null ||
            MapManager.Instance == null)
            return;

        Grid randomGrid = MapManager.Instance.GetRandomGrid();
        if (randomGrid == null) return;

        Vector3 position = randomGrid.Position + new Vector2(
            Random.Range(-0.7f, 0.7f),
            Random.Range(-0.7f, 0f));

        PlantCard card = SpawnSkyCard(type, zombieType, position);
        if (card == null) return;

        if (GameManager.Instance.isServer && OnlineNetworkServer.Instance != null)
        {
            card.OnlineId = OnlineNetworkServer.Instance.ItemId;
            OnlineNetworkServer.Instance.SpawnDropCard(new CardSpawn
            {
                OnlineId = card.OnlineId,
                spawnType = SpawnCardType.FromSky,
                cardType = new CardType(type, zombieType),
                SpaPos = position
            });
        }
    }

    private PlantCard SpawnSkyCard(
        PlantType type,
        ZombieType zombieType,
        Vector3 gridPos)
    {
        if (GameManager.Instance == null || GameManager.Instance.GameConf == null ||
            GameManager.Instance.GameConf.CardSlot == null || MapManager.Instance == null)
            return null;

        GameObject cardObject = Object.Instantiate(GameManager.Instance.GameConf.CardSlot);
        PlantCard card = cardObject != null ? cardObject.GetComponent<PlantCard>() : null;
        if (card == null)
        {
            if (cardObject != null) Object.Destroy(cardObject);
            Debug.LogError("[SeedBank] CardSlot prefab is missing PlantCard.");
            return null;
        }

        UIPlantCardNC cardInfo = type != PlantType.Nope
            ? GetPlantNc(type)
            : GetZombieNc(zombieType);
        if (cardInfo == null)
        {
            Object.Destroy(card.gameObject);
            Debug.LogWarning("[SeedBank] Cannot spawn a sky card because its card data is missing.");
            return null;
        }

        card.InitForSky(gridPos.y,
            new Vector3(gridPos.x, MapManager.Instance.GetMapYHighest(gridPos)));
        card.AddChoose(cardInfo);
        if (DropCards == null) DropCards = new List<PlantCard>();
        DropCards.Add(card);
        return card;
    }

    public PlantCard SpawnBeltCard(
        PlantType type,
        ZombieType zombieType,
        bool synClient = false)
    {
        ISeedBankAuxiliaryPresentation presentation = AuxiliaryPresentation;
        if (GameManager.Instance == null ||
            (GameManager.Instance.isClient && !synClient) ||
            GameManager.Instance.GameConf == null ||
            GameManager.Instance.GameConf.CardSlot == null ||
            presentation == null || !presentation.HasConveyorBelt)
            return null;

        GameObject cardObject = Object.Instantiate(GameManager.Instance.GameConf.CardSlot);
        PlantCard card = cardObject != null ? cardObject.GetComponent<PlantCard>() : null;
        if (card == null)
        {
            if (cardObject != null) Object.Destroy(cardObject);
            Debug.LogError("[SeedBank] CardSlot prefab is missing PlantCard.");
            return null;
        }

        UIPlantCardNC cardInfo = type != PlantType.Nope
            ? GetPlantNc(type)
            : GetZombieNc(zombieType);
        if (cardInfo == null)
        {
            Object.Destroy(card.gameObject);
            Debug.LogWarning("[SeedBank] Cannot spawn a belt card because its card data is missing.");
            return null;
        }

        card.InitForBelt();
        card.AddChoose(cardInfo);
        if (DropCards == null) DropCards = new List<PlantCard>();
        DropCards.Add(card);
        presentation.AddConveyorCard(card);

        if (GameManager.Instance.isServer && OnlineNetworkServer.Instance != null)
        {
            card.OnlineId = OnlineNetworkServer.Instance.ItemId;
            OnlineNetworkServer.Instance.SpawnDropCard(new CardSpawn
            {
                OnlineId = card.OnlineId,
                spawnType = SpawnCardType.ConveyerBelt,
                cardType = new CardType(type, zombieType)
            });
        }

        return card;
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

    public void SaveSelectedCard()
    {
        LastSelectCard.Clear();
        if (GameManager.Instance == null)
            return;

        for (int i = 0; i < slotList.Count; i++)
        {
            PlantCard card = slotList[i];

            if (card == null)
                continue;

            if (card.CardPlantType != PlantType.Nope ||
                card.CardZombieType != ZombieType.Nope)
            {
                if (card.isImitater)
                {
                    LastSelectCard.Add(
                        new CardType(
                            PlantType.Imitater,
                            card.CardZombieType
                        )
                    );
                }
                else
                {
                    LastSelectCard.Add(
                        new CardType(
                            card.CardPlantType,
                            card.CardZombieType
                        )
                    );
                }
            }
        }

        GameManager.Instance.SaveUserInfo();
    }

    public void LoadLastCard()
    {
        if (LV.Instance == null || LastSelectCard == null)
            return;

        for (int i = 0; i < LastSelectCard.Count; i++)
        {
            CardType card = LastSelectCard[i];

            if (card.plantType != PlantType.Nope)
            {
                if (LV.Instance.CurrSeedBankType ==
                    SeedBankType.SunBank)
                {
                    UIPlantCardNC cardInfo = GetPlantNc(card.plantType);

                    if (cardInfo != null)
                        cardInfo.ClickThis(false);
                }
                else if (
                    LV.Instance.CurrSeedBankType ==
                    SeedBankType.SunAndMoonBank)
                {
                    GetPlantNc(
                        card.plantType
                    )?.ClickThis(false);
                }
            }
            else
            {
                if (card.zombieType == ZombieType.Nope)
                    continue;

                if (LV.Instance.CurrSeedBankType ==
                    SeedBankType.MoonBank)
                {
                    UIPlantCardNC cardInfo = GetZombieNc(card.zombieType);

                    if (cardInfo != null)
                        cardInfo.ClickThis(false);
                }
                else if (
                    LV.Instance.CurrSeedBankType ==
                    SeedBankType.SunAndMoonBank)
                {
                    GetZombieNc(
                        card.zombieType
                    )?.ClickThis(false);
                }
            }
        }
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
        for (int i = 0; i < slotList.Count; i++)
        {
            if (slotList[i] != null && slotList[i].CardId == cardID)
            {
                slotList[i].currTimeForCd = 0f;
                break;
            }
        }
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
        for (int i = slotList.Count - 1; i >= 0; i--)
        {
            PlantCard card = slotList[i];
            if (card != null &&
                card.isChoosed &&
                card.MyPlantCard != null &&
                card.MyPlantCard.CardPlantType == plantType &&
                card.MyPlantCard.CardZombieType == zombieType)
            {
                return card.CardId;
            }
        }

        return -1;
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
                new SelectCard
                {
                    plantType = CardPlantType,
                    zombieType = CardZombieType,
                    isBack = false,
                    noAnim = true,
                    cardId = cardId
                }
            );
        }

        if (GameManager.Instance != null &&
            GameManager.Instance.isServer &&
            OnlineNetworkServer.Instance != null &&
            GameManager.Instance.LocalPlayerSave != null)
        {
            OnlineNetworkServer.Instance.SelectCard(
                new SelectCard
                {
                    PlayerName =
                        GameManager.Instance
                            .LocalPlayerSave
                            .playerName,

                    plantType = CardPlantType,
                    zombieType = CardZombieType,
                    isBack = false,
                    noAnim = true
                }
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

        for (int i = 0; i < slotList.Count; i++)
        {
            if (slotList[i] != null &&
                slotList[i].CardPlantType == PlantType.Nope &&
                slotList[i].CardZombieType == ZombieType.Nope)
            {
                slotList[i].AddChoose(card);
                slotList[i].CDTo(CurrCd);
                slotList[i].CanUnChoose = CanUnChoose;
                card.IsChoosed = true;
                ChoosedNum++;
                return;
            }
        }

        if (canAddSlot &&
            slotList.Count < 15)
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
        if (DropCards == null) DropCards = new List<PlantCard>();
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

        for (int i = DropCards.Count - 1; i >= 0; i--)
        {
            if (DropCards[i] != null)
                DropCards[i].DestroyCardSlot();
        }

        for (int i = uICardAnims.Count - 1; i >= 0; i--)
        {
            if (uICardAnims[i] != null)
                uICardAnims[i].DestroyThis();
        }

        AuxiliaryPresentation?.ClearConveyorCards();

        ChoosedNum = 0;

        uICardAnims.Clear();
        slotList.Clear();
        DropCards.Clear();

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

        for (int i = 0; DropCards != null && i < DropCards.Count; i++)
        {
            if (DropCards[i] != null)
                DropCards[i].CancelPlace();
        }

        if (NoSelect)
            CancelSelect();
    }

    /*
     * Selecciona una carta en el SeedBank remoto.
     *
     * IMPORTANTE:
     * El PlantCard remoto recibe AddChoose(nC), por lo que
     * conserva CardPlantType/CardZombieType.
     */
    public bool ChooseCard(
        UIPlantCardNC nC,
        bool needAnimation = true)
    {
        if (nC == null ||
            slotList.Count < 1)
        {
            return false;
        }

        int freeSlot = -1;

        for (int i = 0; i < slotList.Count; i++)
        {
            if (slotList[i] != null &&
                !slotList[i].isChoosed)
            {
                freeSlot = i;
                break;
            }
        }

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

        if (!needAnimation ||
            Camera.main == null ||
            PoolManager.Instance == null ||
            GameManager.Instance == null ||
            GameManager.Instance.GameConf == null ||
            UIManager.Instance == null)
        {
            return true;
        }

        Vector2 vector =
            Camera.main.WorldToScreenPoint(
                target.transform.position
            );

        if (GameManager.Instance.GameConf.CardSlotAnimation == null)
            return true;

        GameObject animationObject = PoolManager.Instance.GetObj(
            GameManager.Instance.GameConf.CardSlotAnimation
        );
        UIPlantCardAnimation animation = animationObject != null
            ? animationObject.GetComponent<UIPlantCardAnimation>()
            : null;

        if (animation == null)
        {
            if (animationObject != null)
                Object.Destroy(animationObject);
            return true;
        }

        animation.transform.SetParent(
            UIManager.Instance.transform
        );

        animation.CreateInit(
            nC.transform.position,
            nC,
            target
        );

        animation.PlayChooseAnimation(
            vector,
            false
        );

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

    /*
     * Mtodo original conservado para compatibilidad.
     */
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

        PlayClearChooseAnimation(
            nC,
            pC
        );
    }

    /*
     * NUEVO:
     * Libera una carta remota usando su CardId.
     *
     * El propio PlantCard contiene CardPlantType/CardZombieType,
     * as que podemos recuperar exactamente la UIPlantCardNC
     * que haba sido bloqueada.
     */
    public void ClearChoose(
        int cardId,
        bool needAnimation)
    {
        PlantCard card = null;

        for (int i = 0; i < slotList.Count; i++)
        {
            if (slotList[i] != null &&
                slotList[i].CardId == cardId)
            {
                card = slotList[i];
                break;
            }
        }

        if (card == null)
            return;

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

        PlayClearChooseAnimation(
            nC,
            card,
            needAnimation
        );
    }

    private void PlayClearChooseAnimation(
        UIPlantCardNC nC,
        PlantCard pC,
        bool needAnimation = true)
    {
        if (!needAnimation ||
            nC == null ||
            pC == null ||
            Camera.main == null ||
            PoolManager.Instance == null ||
            GameManager.Instance == null ||
            GameManager.Instance.GameConf == null ||
            UIManager.Instance == null)
        {
            return;
        }

        if (GameManager.Instance.GameConf.CardSlotAnimation == null)
            return;

        GameObject animationObject = PoolManager.Instance.GetObj(
            GameManager.Instance.GameConf.CardSlotAnimation
        );
        UIPlantCardAnimation animation = animationObject != null
            ? animationObject.GetComponent<UIPlantCardAnimation>()
            : null;
        if (animation == null)
        {
            if (animationObject != null)
                Object.Destroy(animationObject);
            return;
        }

        if (UIManager.Instance == null)
        {
            animation.DestroyThis();
            return;
        }

        animation.transform.SetParent(
            UIManager.Instance.transform
        );

        Vector2 initPos =
            Camera.main.WorldToScreenPoint(
                pC.transform.position
            );

        animation.CreateInit(
            initPos,
            nC,
            pC
        );

        animation.PlayChooseAnimation(
            nC.transform.position,
            true
        );
    }

    public bool ClearCD(PlantType type)
    {
        if (GameManager.Instance == null)
            return false;

        // A client cannot authoritatively clear a multiplayer cooldown. The
        // old type-8 packet carried only a card ID and a client-chosen bool,
        // so a modified client could instantly ready any selected card.
        if (GameManager.Instance != null &&
            GameManager.Instance.isClient)
        {
            return false;
        }

        for (int i = 0; i < slotList.Count; i++)
        {
            if (slotList[i] != null &&
                slotList[i].CardPlantType == type &&
                slotList[i].currTimeForCd > 0f)
            {
                slotList[i].currTimeForCd = 0f;

                if (GameManager.Instance.isServer &&
                    OnlineNetworkServer.Instance != null)
                {
                    OnlineNetworkServer.Instance.SendHostCD(
                        slotList[i].CardId,
                        true
                    );
                }

                return true;
            }
        }

        return false;
    }

    public void StartAllCD()
    {
        for (int i = 0; i < slotList.Count; i++)
        {
            if (slotList[i] != null)
                slotList[i].CanPlace = false;
        }
    }

    public void ClearAllCD()
    {
        for (int i = 0; i < slotList.Count; i++)
        {
            if (slotList[i] != null)
                slotList[i].currTimeForCd = 0f;
        }
    }

    public void LikeColumnPlace(
        Grid grid,
        PlantType plantType,
        ZombieType zombieType,
        int SPCode,
        string Name,
        bool isRat)
    {
        if (grid == null ||
            LV.Instance == null ||
            LV.Instance.LvSpStates == null ||
            !LV.Instance.LvSpStates.Contains(LVSpState.PlantLikeColumn) ||
            MapManager.Instance == null)
            return;

        List<Grid> columnGrids =
            MapManager.Instance.GetColumnGrids(
                grid.Position
            );

        if (columnGrids == null)
            return;

        for (int i = 0; i < columnGrids.Count; i++)
        {
            Grid candidateGrid = columnGrids[i];
            if (candidateGrid == null || candidateGrid == grid)
                continue;

            if (plantType != PlantType.Nope)
            {
                if (PlantManager.Instance == null)
                    return;

                PlantBase newPlant =
                    PlantManager.Instance.GetNewPlant(
                        plantType
                    );

                if (newPlant == null)
                    continue;

                if (CheckPlant(
                        newPlant,
                        candidateGrid,
                        -1,
                        Name))
                {
                    if (!PlantConfirm(
                        newPlant,
                        candidateGrid,
                        -1,
                        SPCode,
                        Name
                    ))
                    {
                        Object.Destroy(newPlant.gameObject);
                    }
                }
                else
                {
                    Object.Destroy(newPlant.gameObject);
                }
            }
            else if (zombieType != ZombieType.Nope)
            {
                if (ZombieManager.Instance == null)
                    return;

                ZombieBase newZombie =
                    ZombieManager.Instance.GetNewZombie(
                        zombieType
                    );

                if (newZombie == null)
                    continue;

                newZombie.CreateInit(
                    false,
                    null,
                    isRat
                );

                if (CheckZombie(
                        zombieType,
                        candidateGrid,
                        -1,
                        Name))
                {
                    ZombieConfirm(
                        zombieType,
                        newZombie,
                        candidateGrid,
                        -1,
                        Name,
                        isRat
                    );
                }
                else
                {
                    Object.Destroy(newZombie.gameObject);
                }
            }
        }
    }

    public bool CheckPlant(
        PlantBase plant,
        Grid grid,
        int NeedSun,
        string PlacePlayer)
    {
        if (plant == null || grid == null || LV.Instance == null ||
            PlayerManager.Instance == null)
            return false;

        if (NeedSun == -1)
        {
            UIPlantCardNC plantNc =
                GetPlantNc(
                    plant.GetPlantType()
                );

            if (plantNc == null)
                return false;

            NeedSun = plantNc.NeedNum;
        }

        if (LV.Instance.LvSpStates != null &&
            LV.Instance.LvSpStates.Contains(LVSpState.FreeDay))
        {
            NeedSun = 0;
        }

        if (plant.IsZombiePlant)
        {
            if (PlayerManager.Instance.GetSunNum(
                    false,
                    PlacePlayer
                ) < NeedSun)
            {
                return false;
            }
        }
        else if (
            PlayerManager.Instance.GetSunNum(
                true,
                PlacePlayer
            ) < NeedSun)
        {
            return false;
        }

        if (plant != null)
        {
            if (LV.Instance.CurrLVType == LVType.PvP)
            {
                if (PvPSelector.Instance == null) return false;
                if (grid.CurrGridType != TeamType.Normal)
                {
                    bool flag =
                        PvPSelector.Instance.RedTeamNames.Contains(
                            PlacePlayer
                        );

                    if (flag &&
                        grid.CurrGridType == TeamType.BlueTeam)
                    {
                        return false;
                    }

                    if (!flag &&
                        grid.CurrGridType == TeamType.RedTeam)
                    {
                        return false;
                    }
                }

                if (grid.CurrPlantBase != null &&
                    !PvPSelector.Instance.IsSameTeam(
                        PlacePlayer,
                        grid.CurrPlantBase.PlacePlayer))
                {
                    return false;
                }
            }

            if (grid.IceRoadNum > 0 ||
                (grid.Vases != null && grid.Vases.Count > 0) ||
                grid.HaveCrater ||
                grid.isOccupied ||
                grid.isEmpty)
            {
                return false;
            }

            if (plant.GetPlantType() ==
                PlantType.Gravebuster)
            {
                return grid.HaveGraveStone &&
                       grid.CurrPlantBase == null;
            }

            if (grid.HaveGraveStone)
                return false;

            if (!plant.isHaveSpecialCheck)
            {
                if (plant.BasePlant == PlantType.Nope)
                    return NormalCheck(
                        plant,
                        grid,
                        PlacePlayer
                    );

                if (grid.CurrPlantBase != null)
                {
                    if (grid.CurrPlantBase.GetPlantType() ==
                            plant.BasePlant &&
                        grid.CurrPlantBase.CarryPlant == null)
                    {
                        return true;
                    }

                    if (grid.CurrPlantBase.CarryPlant != null &&
                        grid.CurrPlantBase.CarryPlant.GetPlantType() ==
                            plant.BasePlant)
                    {
                        return true;
                    }
                }

                if (plant.BasePlantSunNum < 0 ||
                    NeedSun == -2)
                {
                    return NormalCheck(
                        plant,
                        grid,
                        PlacePlayer
                    );
                }

                int num =
                    NeedSun +
                    plant.BasePlantSunNum +
                    noBasePlantExtra;

                if (PlayerManager.Instance.GetSunNum(
                        true,
                        PlacePlayer) >= num)
                {
                    return NormalCheck(
                        plant,
                        grid,
                        PlacePlayer
                    );
                }
            }
            else if (
                plant.SpecialPlantCheck(
                    grid,
                    NeedSun,
                    PlacePlayer))
            {
                return true;
            }
        }

        return false;
    }

    private bool NormalCheck(
        PlantBase plant,
        Grid grid,
        string PlacePlayer)
    {
        if (grid.CurrPlantBase != null)
        {
            if (grid.CurrPlantBase.isHypno)
                return false;

            if (CanUseFirstAidNut(
                    plant.GetPlantType()) &&
                (
                    GameManager.Instance
                        .LocalPlayerSave
                        .SpItems
                        .Contains(SpItem.FirstAidNut) ||
                    PlacePlayer !=
                    GameManager.Instance
                        .LocalPlayerSave
                        .playerName
                ))
            {
                if (grid.CurrPlantBase.GetPlantType() ==
                    plant.GetPlantType() &&
                    grid.CurrPlantBase.Hp <=
                    grid.CurrPlantBase.MaxHp / 3f * 2f)
                {
                    return true;
                }

                if (grid.CurrPlantBase.CarryPlant != null &&
                    grid.CurrPlantBase.CarryPlant.GetPlantType() ==
                    plant.GetPlantType() &&
                    grid.CurrPlantBase.CarryPlant.Hp <=
                    grid.CurrPlantBase.CarryPlant.MaxHp / 3f * 2f)
                {
                    return true;
                }

                if (grid.CurrPlantBase.ProtectPlant != null &&
                    grid.CurrPlantBase.ProtectPlant.GetPlantType() ==
                    plant.GetPlantType() &&
                    grid.CurrPlantBase.ProtectPlant.Hp <=
                    grid.CurrPlantBase.ProtectPlant.MaxHp / 3f * 2f)
                {
                    return true;
                }
            }

            if (!plant.CanCarryed &&
                !plant.isProtectPlant)
            {
                return false;
            }

            if (grid.CurrPlantBase.CanPlaceOnWater &&
                grid.CurrPlantBase.CanCarryOtherPlant &&
                !plant.CanPlaceOnWaterCarry)
            {
                return false;
            }

            if (grid.CurrPlantBase.CanCarryOtherPlant &&
                !plant.CanCarryOtherPlant &&
                grid.CurrPlantBase.CarryPlant == null &&
                !plant.isProtectPlant)
            {
                return true;
            }

            if (plant.isProtectPlant &&
                grid.CurrPlantBase.CanProtect &&
                grid.CurrPlantBase.ProtectPlant == null &&
                (
                    grid.CurrPlantBase.CarryPlant == null ||
                    grid.CurrPlantBase.CarryPlant.CanProtect
                ))
            {
                return true;
            }

            if (grid.CurrPlantBase.isProtectPlant &&
                plant.CanProtect &&
                plant.CanPlaceOnGrass)
            {
                return true;
            }

            if (!grid.CurrPlantBase.CanCarryOtherPlant &&
                plant.CanCarryOtherPlant &&
                grid.CurrPlantBase.CanCarryed &&
                grid.CurrPlantBase.GetPlantType() !=
                    PlantType.CobCannon)
            {
                if (plant.CanPlaceOnWater &&
                    (grid.isHavePuddle ||
                     grid.isWaterGrid) &&
                    !grid.CurrPlantBase.CanPlaceOnWater &&
                    grid.CurrPlantBase.GetPlantType() !=
                        PlantType.PotatoMine)
                {
                    return true;
                }

                if (plant.CanPlaceOnGrass &&
                    !grid.isWaterGrid)
                {
                    return true;
                }
            }
        }
        else
        {
            if (!grid.isWaterGrid &&
                !grid.isHavePuddle &&
                !grid.isHardGrid &&
                plant.CanPlaceOnGrass)
            {
                return true;
            }

            if (grid.isWaterGrid &&
                !grid.IsIce &&
                plant.CanPlaceOnWater)
            {
                return true;
            }

            if ((grid.isHardGrid ||
                 (grid.isWaterGrid && grid.IsIce)) &&
                plant.CanPlaceOnHardGround)
            {
                return true;
            }

            if (grid.isHavePuddle &&
                plant.CanPlaceOnPuddle)
            {
                return true;
            }
        }

        return false;
    }

    public bool PlantConfirm(
        PlantBase plant,
        Grid grid,
        int NeedSun,
        int SPcode,
        string PlacePlayer)
    {
        if (plant == null || grid == null || PlantManager.Instance == null ||
            PlayerManager.Instance == null || LV.Instance == null ||
            GameManager.Instance == null || MapManager.Instance == null)
            return false;

        MapBase placementMap = MapManager.Instance.GetCurrMap(grid.Position);
        if (placementMap == null || placementMap.GridList == null ||
            !placementMap.GridList.Contains(grid))
        {
            Debug.LogWarning(
                "[SeedBank] PlantConfirm rejected a grid that is not owned by the map resolved from its world position.",
                this);
            return false;
        }

        plant.PlacePlayer = PlacePlayer;

        bool sendOnlineSpawn =
            GameManager.Instance.isServer &&
            OnlineNetworkServer.Instance != null;
        if (sendOnlineSpawn && LV.Instance.CurrLVType == LVType.PvP &&
            (PvPSelector.Instance == null || SpectatorList.Instance == null))
        {
            Debug.LogError(
                "[SeedBank] Refusing online PvP plant placement because PvPSelector or SpectatorList is not initialized.",
                this);
            return false;
        }

        int onlineId = sendOnlineSpawn
            ? OnlineNetworkServer.Instance.ItemId
            : 0;
        PlantType spawnedPlantType = plant.GetPlantType();

        if (SPcode == 2)
        {
            PlantBase imitaterBase = PlantManager.Instance.GetNewPlant(PlantType.Imitater);
            Imitater component = imitaterBase != null ? imitaterBase.GetComponent<Imitater>() : null;
            if (component == null)
            {
                if (imitaterBase != null) Object.Destroy(imitaterBase.gameObject);
                Object.Destroy(plant.gameObject);
                return false;
            }

            component.CopyPlantInfo(plant);
            component.PlacePlayer = PlacePlayer;
            // Preserve the network identity when the temporary selected plant
            // is replaced by the Imitater instance on host and remote clients.
            component.OnlineId = plant.OnlineId;

            plant.Dead(
                false,
                0f,
                true,
                false
            );

            plant = component;
        }

        if (sendOnlineSpawn)
            plant.OnlineId = onlineId;

        if (NeedSun == -1)
        {
            UIPlantCardNC card =
                GetPlantNc(
                    plant.GetPlantType()
                );

            if (card != null)
                NeedSun = card.NeedNum;
        }

        if (LV.Instance.LvSpStates != null &&
            LV.Instance.LvSpStates.Contains(LVSpState.FreeDay))
            NeedSun = 0;

        if (!plant.InitForPlace(
            grid,
            CurrOrderNum,
            SPcode != 3
        ))
        {
            Debug.LogWarning(
                "[SeedBank] Plant initialization failed; the placement was not committed or published.",
                plant);
            return false;
        }

        if (PlantManager.Instance.plants == null)
            PlantManager.Instance.plants = new List<PlantBase>();
        if (!PlantManager.Instance.plants.Contains(plant))
            PlantManager.Instance.plants.Add(plant);

        SetGridInfo(
            plant,
            grid,
            NeedSun,
            PlacePlayer
        );

        CurrOrderNum++;

        if (NeedSun == -2)
            NeedSun = 0;

        if (plant.IsZombiePlant)
        {
            PlayerManager.Instance.AddSunNum(
                -NeedSun,
                false,
                PlacePlayer
            );
        }
        else
        {
            PlayerManager.Instance.AddSunNum(
                -NeedSun,
                true,
                PlacePlayer
            );
        }

        if (SPcode == 1)
            plant.OpenBlackAndWhite(true);

        if (LV.Instance.CurrLVType == LVType.PvP &&
            PvPSelector.Instance != null &&
            SpectatorList.Instance != null &&
            !PvPSelector.Instance.IsSameTeam(PlacePlayer))
        {
            plant.RatThis(true);
        }

        plant.PlaceOverEvent();

        // Publish only after map membership, plant initialization and grid
        // ownership have all succeeded on the authoritative host.
        if (sendOnlineSpawn)
        {
            PlantSpawn plantSpawn = new PlantSpawn
            {
                OnlineId = onlineId,
                plantType = spawnedPlantType,
                PlacePlayer = PlacePlayer,
                GridPos = grid.Position,
                SPcode = SPcode
            };

            if (LV.Instance.CurrLVType == LVType.PvP &&
                !PvPSelector.Instance.IsSameTeam(PlacePlayer))
            {
                plantSpawn.GridPos = new Vector2(-grid.Position.x, grid.Position.y);
            }

            OnlineNetworkServer.Instance.SpawnPlant(plantSpawn);
        }

        return true;
    }

    public void SetGridInfo(
        PlantBase plant,
        Grid grid,
        int NeedSun,
        string PlacePlayer)
    {
        if (plant == null || grid == null || MapManager.Instance == null) return;

        if (plant.isHaveSpecialCheck)
        {
            plant.SpCheckInitPlace();
        }
        else if (plant.BasePlant != PlantType.Nope)
        {
            bool flag = true;

            MapManager.Instance.PlantnoFlash(
                plant.BasePlant
            );

            if (grid.CurrPlantBase != null &&
                grid.CurrPlantBase.CanCarryOtherPlant &&
                grid.CurrPlantBase.GetPlantType() !=
                    plant.BasePlant)
            {
                if (grid.CurrPlantBase.CarryPlant != null)
                {
                    grid.CurrPlantBase.CarryPlant.Dead();
                    flag = false;
                }

                plant.transform.SetParent(
                    grid.CurrPlantBase.transform
                );

                grid.CurrPlantBase.CarryPlant = plant;
            }
            else if (grid.CurrPlantBase != null)
            {
                if (grid.CurrPlantBase.GetPlantType() !=
                        plant.BasePlant &&
                    grid.CurrPlantBase.isProtectPlant)
                {
                    plant.ProtectPlant =
                        grid.CurrPlantBase;

                    plant.ProtectPlant.transform.SetParent(
                        plant.transform
                    );
                }
                else if (
                    grid.CurrPlantBase.ProtectPlant != null)
                {
                    plant.ProtectPlant =
                        grid.CurrPlantBase.ProtectPlant;

                    grid.CurrPlantBase.ProtectPlant = null;

                    plant.ProtectPlant.transform.SetParent(
                        plant.transform
                    );

                    grid.CurrPlantBase.Dead();
                    flag = false;
                }
                else
                {
                    grid.CurrPlantBase.Dead();
                    flag = false;
                }

                grid.CurrPlantBase = plant;
            }
            else
            {
                grid.CurrPlantBase = plant;
            }

            if (flag &&
                plant.BasePlantSunNum >= 0 &&
                NeedSun != -2)
            {
                PlayerManager.Instance.AddSunNum(
                    -(plant.BasePlantSunNum +
                      noBasePlantExtra),
                    true,
                    PlacePlayer
                );
            }
        }
        else if (grid.CurrPlantBase != null)
        {
            if (CanUseFirstAidNut(
                    plant.GetPlantType()) &&
                grid.CurrPlantBase.GetPlantType() ==
                    plant.GetPlantType())
            {
                plant.ProtectPlant =
                    grid.CurrPlantBase.ProtectPlant;

                grid.CurrPlantBase.Dead();
                grid.CurrPlantBase = plant;

                if (plant.ProtectPlant != null)
                {
                    plant.ProtectPlant.transform.SetParent(
                        plant.transform
                    );
                }

                if (PlacePlayer ==
                    GameManager.Instance
                        .LocalPlayerSave
                        .playerName)
                {
                    StatsRecorder.AddStatsNum(
                        StatsEnum.NutFirstAidNum
                    );
                }
            }
            else if (
                CanUseFirstAidNut(
                    plant.GetPlantType()) &&
                grid.CurrPlantBase.CarryPlant != null &&
                grid.CurrPlantBase.CarryPlant.GetPlantType() ==
                    plant.GetPlantType())
            {
                grid.CurrPlantBase.CarryPlant.Dead();

                plant.transform.SetParent(
                    grid.CurrPlantBase.transform
                );

                grid.CurrPlantBase.CarryPlant = plant;

                if (PlacePlayer ==
                    GameManager.Instance
                        .LocalPlayerSave
                        .playerName)
                {
                    StatsRecorder.AddStatsNum(
                        StatsEnum.NutFirstAidNum
                    );
                }
            }
            else if (
                plant.isProtectPlant &&
                CanUseFirstAidNut(
                    plant.GetPlantType()) &&
                grid.CurrPlantBase.ProtectPlant != null &&
                grid.CurrPlantBase.ProtectPlant.GetPlantType() ==
                    plant.GetPlantType())
            {
                grid.CurrPlantBase.ProtectPlant.Dead();

                plant.transform.SetParent(
                    grid.CurrPlantBase.transform
                );

                grid.CurrPlantBase.ProtectPlant = plant;

                if (PlacePlayer ==
                    GameManager.Instance
                        .LocalPlayerSave
                        .playerName)
                {
                    StatsRecorder.AddStatsNum(
                        StatsEnum.NutFirstAidNum
                    );
                }
            }
            else if (
                grid.CurrPlantBase.CanCarryOtherPlant &&
                !plant.isProtectPlant)
            {
                plant.transform.SetParent(
                    grid.CurrPlantBase.transform
                );

                grid.CurrPlantBase.CarryPlant = plant;
            }
            else if (plant.isProtectPlant)
            {
                grid.CurrPlantBase.ProtectPlant = plant;

                plant.transform.SetParent(
                    grid.CurrPlantBase.transform
                );
            }
            else if (
                grid.CurrPlantBase.isProtectPlant &&
                !plant.CanCarryOtherPlant)
            {
                grid.CurrPlantBase.transform.SetParent(
                    plant.transform
                );

                plant.ProtectPlant =
                    grid.CurrPlantBase;

                grid.CurrPlantBase = plant;
            }
            else if (
                !grid.CurrPlantBase.CanCarryOtherPlant &&
                plant.CanCarryOtherPlant)
            {
                grid.CurrPlantBase.transform.SetParent(
                    plant.transform
                );

                if (grid.CurrPlantBase.isProtectPlant)
                {
                    plant.ProtectPlant =
                        grid.CurrPlantBase;
                }
                else
                {
                    plant.CarryPlant =
                        grid.CurrPlantBase;
                }

                grid.CurrPlantBase.transform.position +=
                    new Vector3(
                        plant.CarryOffset.x,
                        plant.CarryOffset.y
                    );

                if (grid.CurrPlantBase.ProtectPlant != null)
                {
                    plant.ProtectPlant =
                        grid.CurrPlantBase.ProtectPlant;

                    plant.ProtectPlant.transform.SetParent(
                        plant.transform
                    );

                    grid.CurrPlantBase.ProtectPlant =
                        null;
                }

                grid.CurrPlantBase = plant;
            }
        }
        else
        {
            grid.CurrPlantBase = plant;
        }
    }

    public bool CheckZombie(
        ZombieType type2,
        Grid grid,
        int NeedMoon,
        string PlacePlayer)
    {
        if (grid == null || PlayerManager.Instance == null || LV.Instance == null)
            return false;

        if (NeedMoon == -1)
        {
            UIPlantCardNC card =
                GetZombieNc(type2);

            if (card == null)
                return false;

            NeedMoon = card.NeedNum;
        }

        if (PlayerManager.Instance.GetSunNum(
                false,
                PlacePlayer) < NeedMoon)
        {
            return false;
        }

        if (!grid.CanPlaceZombie &&
            type2 != ZombieType.BungiZombie)
        {
            return false;
        }

        if (LV.Instance.CurrLVType == LVType.PvP && PvPSelector.Instance == null)
            return false;

        if (LV.Instance.CurrLVType == LVType.PvP &&
            grid.CurrGridType != TeamType.Normal &&
            PlacePlayer != null)
        {
            bool flag =
                PvPSelector.Instance.RedTeamNames.Contains(
                    PlacePlayer
                );

            if (type2 == ZombieType.BungiZombie)
            {
                if (!flag &&
                    grid.CurrGridType == TeamType.BlueTeam)
                    return false;

                if (flag &&
                    grid.CurrGridType == TeamType.RedTeam)
                    return false;

                if (grid.CurrGridType == TeamType.AllTeam)
                    return false;
            }
            else
            {
                if (flag &&
                    grid.CurrGridType == TeamType.BlueTeam)
                    return false;

                if (!flag &&
                    grid.CurrGridType == TeamType.RedTeam)
                    return false;

                if (grid.CurrGridType == TeamType.AllTeam)
                    return false;
            }
        }

        return true;
    }

    public bool ZombieConfirm(
        ZombieType type,
        ZombieBase zombie,
        Grid grid,
        int NeedMoon,
        string PlacePlayer,
        bool ratZombie)
    {
        if (zombie == null || grid == null || ZombieManager.Instance == null ||
            PlayerManager.Instance == null || LV.Instance == null ||
            (LV.Instance.CurrLVType == LVType.PvP && PvPSelector.Instance == null))
            return false;

        if (NeedMoon == -1)
        {
            UIPlantCardNC card =
                GetZombieNc(type);

            if (card == null)
                return false;

            NeedMoon = card.NeedNum;
        }

        zombie.PlacePlayer = PlacePlayer;

        if (!ZombieManager.Instance.UpdateZombie(
                type,
                zombie,
                grid.Position,
                grid.Point.y))
        {
            Object.Destroy(zombie.gameObject);
            return false;
        }

        if (LV.Instance.CurrLVType == LVType.PvP)
        {
            if (PvPSelector.Instance == null) return false;
            if (PvPSelector.Instance.IsSameTeam(
                    PlacePlayer))
            {
                zombie.RatThis(true);
            }
        }
        else if (ratZombie)
        {
            zombie.RatThis();
        }

        PlayerManager.Instance.AddSunNum(
            -NeedMoon,
            false,
            PlacePlayer
        );
        return true;
    }

    public enum PlantReplaceResult
    {
        NotStarted,
        Replaced,
        OldPlantRemoved
    }

    public void ReplacePlant(
        PlantBase plant,
        PlantType type)
    {
        TryReplacePlant(plant, type);
    }

    public PlantReplaceResult TryReplacePlant(
        PlantBase plant,
        PlantType type)
    {
        if (plant == null ||
            !plant.gameObject.activeInHierarchy ||
            plant.currGrid == null ||
            PlantManager.Instance == null ||
            PlayerManager.Instance == null ||
            LV.Instance == null ||
            GameManager.Instance == null ||
            MapManager.Instance == null)
        {
            return PlantReplaceResult.NotStarted;
        }

        bool sendOnlineSpawn =
            GameManager.Instance.isServer &&
            OnlineNetworkServer.Instance != null;

        if (sendOnlineSpawn &&
            LV.Instance.CurrLVType == LVType.PvP &&
            (PvPSelector.Instance == null ||
             SpectatorList.Instance == null))
        {
            return PlantReplaceResult.NotStarted;
        }

        PlantBase newPlant =
            PlantManager.Instance.GetNewPlant(type);

        if (newPlant == null)
            return PlantReplaceResult.NotStarted;

        newPlant.PlacePlayer = plant.PlacePlayer;
        Grid currGrid = plant.currGrid;

        // From this point the old plant is consumed, even if placement later fails.
        plant.Dead();

        if (!PlantConfirm(
                newPlant,
                currGrid,
                -2,
                3,
                newPlant.PlacePlayer))
        {
            if (newPlant != null)
                Object.Destroy(newPlant.gameObject);

            Debug.LogError(
                "[SeedBank] Frozen evolution removed the old plant but failed to place its replacement.",
                this);
            return PlantReplaceResult.OldPlantRemoved;
        }

        return PlantReplaceResult.Replaced;
    }

    private bool CanUseFirstAidNut(PlantType type)
    {
        return type == PlantType.WallNut ||
               type == PlantType.Tallnut ||
               type == PlantType.Pumpkin ||
               type == PlantType.Garlic;
    }

    public void StartMove(SeedBankType type)
    {
        if (LV.Instance == null || GameManager.Instance == null)
            return;

        if (LV.Instance.LvSpStates != null &&
            LV.Instance.LvSpStates.Contains(LVSpState.RainPlant))
        {
            if (!GameManager.Instance.isClient)
                StartCoroutine(RainCardSpawner());
            return;
        }

        if (LV.Instance.CurrBankType == BankType.ConveryorBelt)
        {
            if (AuxiliaryPresentation != null && AuxiliaryPresentation.HasConveyorBelt)
                AuxiliaryPresentation.StartConveyorMove();
        }
        else
        {
            UpdateSeedBankType(type);
            transform.localScale = new Vector3(1.1f, 1.1f);
            StartCoroutine(DoMove(5.1f));
        }

        if (LV.Instance.CurrBankType == BankType.SlotMachine &&
            AuxiliaryPresentation != null && AuxiliaryPresentation.HasSlotMachine)
            AuxiliaryPresentation.StartSlotMachineMove();
    }

    public void StartMoveBack(bool fade)
    {
        if (LV.Instance == null)
            return;

        if (LV.Instance.CurrBankType == BankType.ConveryorBelt)
        {
            if (AuxiliaryPresentation != null && AuxiliaryPresentation.HasConveyorBelt)
                AuxiliaryPresentation.StartConveyorMoveBack(fade);
        }
        else
        {
            StopAllCoroutines();
            if (fade)
                StartCoroutine(DoMove(6.8f));
            else
            {
                transform.localPosition = new Vector3(
                    transform.localPosition.x,
                    6.8f,
                    transform.localPosition.z);
                transform.localScale = Vector3.zero;
            }
        }

        if (LV.Instance.CurrBankType == BankType.SlotMachine &&
            AuxiliaryPresentation != null && AuxiliaryPresentation.HasSlotMachine)
            AuxiliaryPresentation.StartSlotMachineMoveBack(fade);
    }

    private IEnumerator DoMove(float targetPosY)
    {
        while (
            transform.localPosition.y != targetPosY)
        {
            yield return null;

            transform.localPosition =
                Vector3.MoveTowards(
                    transform.localPosition,
                    new Vector3(
                        transform.localPosition.x,
                        targetPosY,
                        transform.localPosition.z
                    ),
                    Time.deltaTime * 5f
                );
        }
    }
}
