using System.Collections;
using System.Collections.Generic;
using SocketSave;
using UnityEngine;

public class SeedBank : MonoBehaviour, IPlantCardSeedBankContext, ILevelSeedBankContext, ISeedBankSettingsContext, ISeedBankNetworkContext, ISeedBankCommandContext, ISeedBankPersistenceContext, ISeedBankCardInventoryContext, IPlayerManagerSeedBankContext, IGloveSeedBankContext, IGuestPlayerSeedBankContext, ISeedBankCardChooserContext, IPlantManagerSeedBankContext, ISeedBankCardAnimationRegistry, ISeedBankVaseContext, ISeedBankResourceAnchorContext, IDropCardSpawnReceiver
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

    private List<PlantCard> slotList = new List<PlantCard>();
    private readonly DropCardRegistryService dropCards = new DropCardRegistryService();
    private readonly DropCardSpawnService dropCardSpawns = new DropCardSpawnService();
    public IReadOnlyList<PlantCard> SlotCards => slotList;

    public Sprite NoCardSprite;

    public static SeedBank Instance;

    [SerializeField] private MonoBehaviour auxiliaryPresentationComponent;
    private ISeedBankAuxiliaryPresentation AuxiliaryPresentation => auxiliaryPresentationComponent as ISeedBankAuxiliaryPresentation;
    private ISeedBankResourcePresentation ResourcePresentation => auxiliaryPresentationComponent as ISeedBankResourcePresentation;
    private ISeedBankCardSelectionPresentation CardSelectionPresentation => auxiliaryPresentationComponent as ISeedBankCardSelectionPresentation;
    public ISeedBankResourcePresentation ResourceCounterPresentation => ResourcePresentation;
    ISeedBankResourcePresentation IPlayerManagerSeedBankContext.ResourcePresentation => ResourcePresentation;

    private int currOrderNum = 14;

    public bool IsCdDown;
    // The hold-to-select behavior is an opt-in accessibility/control preference.
    // Keep direct tap-to-place as the default on fresh profiles and installs.
    public bool CardSelector = false;

    bool IPlantCardSeedBankContext.CardSelector => CardSelector;
    bool IPlantCardSeedBankContext.IsNoCooldown => isNoCD;
    bool IPlantCardSeedBankContext.IsCooldownDown => IsCdDown;
    bool IPlantCardSeedBankContext.IsCardClickEnabled => isCanClick;
    bool ISeedBankSettingsContext.CardSelector
    {
        get => CardSelector;
        set => CardSelector = value;
    }
    bool ISeedBankSettingsContext.IsCooldownDown
    {
        get => IsCdDown;
        set => IsCdDown = value;
    }
    bool ISeedBankNetworkContext.IsNoCooldown
    {
        get => isNoCD;
        set => isNoCD = value;
    }

    void IPlantCardSeedBankContext.SetDropCardCollidersEnabled(bool enabled) => AllDropBox(enabled);
    void IPlantCardSeedBankContext.RemoveDropCard(PlantCard card) => RemoveDropCard(card);
    void IPlantCardSeedBankContext.CancelCardSelection() => CancelSelect();
    void IPlantCardSeedBankContext.PlaceLikeColumn(Grid grid, PlantType plantType,
        ZombieType zombieType, int spCode, string playerName, bool isRat) =>
        LikeColumnPlace(grid, plantType, zombieType, spCode, playerName, isRat);
    void IPlantCardSeedBankContext.CancelAllCardPlacement(bool cancelSelection) =>
        AllCancelPlace(cancelSelection);
    void IPlantCardSeedBankContext.SelectCard(PlantCard card) => ClickSelect(card);
    PlantCard IPlantCardSeedBankContext.GetPreviousCard(PlantCard card) => GetPreCard(card);
    UIPlantCardNC IPlantCardSeedBankContext.GetPlantCardInfo(PlantType type) => GetPlantNc(type);
    void IPlantCardSeedBankContext.ClearCardChoice(UIPlantCardNC cardInfo, PlantCard card) =>
        ClearChoose(cardInfo, card);

    int ILevelSeedBankContext.CardNum
    {
        get => CardNum;
        set => CardNum = value;
    }

    List<CardType> ILevelSeedBankContext.LastSelectCard => LastSelectCard;
    bool ILevelSeedBankContext.IsCardClickEnabled
    {
        get => isCanClick;
        set => isCanClick = value;
    }

    void ILevelSeedBankContext.SpawnCardSlot() => SpawnCardSlot();
    void ILevelSeedBankContext.ClearCardSlot() => ClearCardSlot();
    void ILevelSeedBankContext.StartMoveBack(bool fade) => StartMoveBack(fade);
    void ILevelSeedBankContext.CancelAllCardPlacement(bool cancelSelection) => AllCancelPlace(cancelSelection);
    void ILevelSeedBankContext.StartMove(SeedBankType type) => StartMove(type);
    void ILevelSeedBankContext.AddCards(List<CardType> cardTypes, bool canAddSlot) => AddCards(cardTypes, canAddSlot);
    void ILevelSeedBankContext.StartAllCooldowns() => StartAllCD();
    void ILevelSeedBankContext.ClearAllCooldowns() => ClearAllCD();

    bool ISeedBankNetworkContext.CheckPlant(PlantBase plant, Grid grid, int needSun, string playerName) =>
        CheckPlant(plant, grid, needSun, playerName);
    bool ISeedBankNetworkContext.PlantConfirm(PlantBase plant, Grid grid, int needSun,
        int spCode, string playerName) =>
        PlantConfirm(plant, grid, needSun, spCode, playerName);
    void ISeedBankNetworkContext.PlaceLikeColumn(Grid grid, PlantType plantType,
        ZombieType zombieType, int spCode, string playerName, bool isRat) =>
        LikeColumnPlace(grid, plantType, zombieType, spCode, playerName, isRat);
    bool ISeedBankNetworkContext.CheckZombie(ZombieType type, Grid grid, int needMoon, string playerName) =>
        CheckZombie(type, grid, needMoon, playerName);
    bool ISeedBankNetworkContext.ZombieConfirm(ZombieType type, ZombieBase zombie, Grid grid,
        int needMoon, string playerName, bool isRat) =>
        ZombieConfirm(type, zombie, grid, needMoon, playerName, isRat);
    void ISeedBankNetworkContext.AddCards(List<CardType> cardTypes, bool canAddSlot) =>
        AddCards(cardTypes, canAddSlot);
    void ISeedBankNetworkContext.PlantFailClearCD(int cardId) => PlantFailClearCD(cardId);
    void ISeedBankNetworkContext.ClientSpawnCard(CardSpawn cardSpawn) => ClientSpawnCard(cardSpawn);

    bool ISeedBankCommandContext.IsNoCooldown
    {
        get => isNoCD;
        set => isNoCD = value;
    }
    void ISeedBankCommandContext.ClearAllCooldowns() => ClearAllCD();
    bool ISeedBankCommandContext.CheckPlant(PlantBase plant, Grid grid, int needSun, string playerName) =>
        CheckPlant(plant, grid, needSun, playerName);
    bool ISeedBankCommandContext.PlantConfirm(PlantBase plant, Grid grid, int needSun,
        int spCode, string playerName) =>
        PlantConfirm(plant, grid, needSun, spCode, playerName);
    void ISeedBankCommandContext.ChangeCard(int plantId, int cardId) => ChangeCard(plantId, cardId);
    void ISeedBankCardPlacementCancellationContext.CancelAllCardPlacement(bool cancelSelection) =>
        AllCancelPlace(cancelSelection);
    bool ISeedBankCardInventoryContext.AllNoSunPlace() => AllNoSunPlace();
    Sprite ISeedBankCardChooserContext.NoCardSprite => NoCardSprite;
    Vector3 ISeedBankCardChooserContext.WorldPosition => transform.position;
    bool ISeedBankCardChooserContext.IsFull => isFull;
    bool ISeedBankCardChooserContext.ChooseCard(UIPlantCardNC card) => ChooseCard(card);
    int ISeedBankCardChooserContext.LastChosenCardId => LastChosenCardId;
    UIPlantCardNC ISeedBankCardChooserContext.GetPlantCardInfo(PlantType plantType) => GetPlantNc(plantType);
    Transform ISeedBankResourceAnchorContext.SunAnchor => SunPos != null ? SunPos.transform : null;
    Transform ISeedBankResourceAnchorContext.MoonAnchor => MoonPos != null ? MoonPos.transform : null;
    bool ISeedBankCooldownContext.ClearCooldown(PlantType plantType) => ClearCD(plantType);
    UIPlantCardNC ISeedBankVaseContext.GetPlantCardInfo(PlantType plantType) => GetPlantNc(plantType);
    void ISeedBankVaseContext.SpawnDropCard(PlantType plantType, ZombieType zombieType, Vector2 position) =>
        SpawnDropCard(plantType, zombieType, position);

    List<CardType> ISeedBankPersistenceContext.LastSelectCard
    {
        get => LastSelectCard;
        set => LastSelectCard = value;
    }
    bool ISeedBankPersistenceContext.IsCooldownDown
    {
        get => IsCdDown;
        set => IsCdDown = value;
    }
    bool ISeedBankPersistenceContext.CardSelector => CardSelector;
    void ISeedBankPersistenceContext.LoadLastCard() => LoadLastCard();

    [SerializeField]
    private int currSelectedId;

    public List<UIPlantCardAnimation> uICardAnims =
        new List<UIPlantCardAnimation>();

    public List<CardType> LastSelectCard =
        new List<CardType>();

    public void RegisterCardAnimation(UIPlantCardAnimation animation)
    {
        if (animation == null)
            return;

        if (uICardAnims == null)
            uICardAnims = new List<UIPlantCardAnimation>();

        if (CardSelectionPresentation != null)
        {
            CardSelectionPresentation.RegisterAnimation(uICardAnims, animation);
            if (CardSelectionPresentation is ISeedBankCardAnimationRegistry registry)
                registry.RegisterCardAnimation(animation);
        }
        else if (!uICardAnims.Contains(animation))
            uICardAnims.Add(animation);
    }

    public void UnregisterCardAnimation(UIPlantCardAnimation animation)
    {
        if (uICardAnims == null || animation == null)
            return;

        if (CardSelectionPresentation != null)
        {
            CardSelectionPresentation.UnregisterAnimation(uICardAnims, animation);
            if (CardSelectionPresentation is ISeedBankCardAnimationRegistry registry)
                registry.UnregisterCardAnimation(animation);
        }
        else
            uICardAnims.Remove(animation);
    }

    public void ClearCardAnimations()
    {
        if (uICardAnims == null)
            uICardAnims = new List<UIPlantCardAnimation>();

        if (CardSelectionPresentation != null)
        {
            CardSelectionPresentation.ClearAnimations(uICardAnims);
            return;
        }

        for (int i = uICardAnims.Count - 1; i >= 0; i--)
        {
            if (uICardAnims[i] != null)
                uICardAnims[i].DestroyThis();
        }

        uICardAnims.Clear();
    }

    public bool NeedSummonSun
    {
        get => SeedBankResourceRules.NeedsSun(LV.Instance);
    }

    public bool NeedSummonMoon
    {
        get => SeedBankResourceRules.NeedsMoon(LV.Instance);
    }

    public int noBasePlantExtra => PlantPlacementService.NoBasePlantExtra;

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
            int resolvedIndex;
            if (!SeedBankCardSelectionService.TryResolveNavigationIndex(
                slotList, currSelectedId, value, CardSelector,
                Time.timeScale == 0f, out resolvedIndex))
                return;

            currSelectedId = resolvedIndex;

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

    private void BindCardChooserContexts(ISeedBankCardChooserContext context)
    {
        if (SeedChooser.Instance != null)
            SeedChooser.Instance.BindSeedBankContext(context);

        if (ZombieChooser.Instance != null)
            ZombieChooser.Instance.BindSeedBankContext(context);
    }

    private void UnbindCardChooserContexts(ISeedBankCardChooserContext context)
    {
        if (SeedChooser.Instance != null)
            SeedChooser.Instance.UnbindSeedBankContext(context);

        if (ZombieChooser.Instance != null)
            ZombieChooser.Instance.UnbindSeedBankContext(context);
    }

    private void Awake()
    {
        Instance = this;
        SeedBankCardPlacementCancellationRegistry.Register(this);
        SeedBankResourceAnchorRegistry.Register(this);
        GloveSeedBankContextRegistry.Register(this);
        PlantManagerSeedBankContextRegistry.Register(this);
        SeedBankCommandContextRegistry.Register(this);
        SeedBankCardChooserContextRegistry.Register(this);
        SeedBankPersistenceContextRegistry.Register(this);
        SeedBankSettingsContextRegistry.Register(this);
        PlayerManagerSeedBankContextRegistry.Register(this);
        LevelSeedBankContextRegistry.Register(this);
        SeedBankVaseContextRegistry.Register(this);
        GuestPlayerSeedBankContextRegistry.Register(this);
        SeedBankNetworkContextRegistry.Register(this);
        BindCardChooserContexts(this);
        if (GuestPlayerManager.Instance != null)
            GuestPlayerManager.Instance.BindSeedBankContext(this);
        if (Glove.Instance != null)
            Glove.Instance.BindSeedBankContext(this);
        if (Shovel.Instance != null)
            Shovel.Instance.BindSeedBankContext(this);
        if (ReConnect.Instance != null)
            ReConnect.Instance.BindSeedBankContext(this);
        if (PlantManager.Instance != null)
        {
            PlantManager.Instance.BindSeedBankPlantTransformationContext(this);
            PlantManager.Instance.BindSeedBankCooldownContext(this);
        }
        if (LvItemManager.Instance != null)
            LvItemManager.Instance.BindSeedBankVaseContext(this);
        if (LVManager.Instance != null)
        {
            LVManager.Instance.BindSeedBankContext(this);
            LVManager.Instance.BindSeedBankCardChooserContext(this);
        }
        if (PlayerManager.Instance != null)
        {
            PlayerManager.Instance.BindSeedBankResourcePresentation(ResourceCounterPresentation);
            PlayerManager.Instance.BindSeedBankCardInventoryContext(this);
        }
        if (UIManager.Instance != null && UIManager.Instance.SetPanel != null)
            UIManager.Instance.SetPanel.BindSeedBankSettingsContext(this);
        if (OnlineNetworkServer.Instance != null)
            OnlineNetworkServer.Instance.BindSeedBankNetworkContext(this);
        if (OnlineNetworkClient.Instance != null)
            OnlineNetworkClient.Instance.BindSeedBankNetworkContext(this);
        if (ChatInput.Instance != null)
            ChatInput.Instance.BindSeedBankCommandContext(this);
        if (CreatePanel.Instance != null)
            CreatePanel.Instance.BindSeedBankCommandContext(this);
        if (GameManager.Instance != null)
            GameManager.Instance.BindSeedBankPersistenceContext(this);
    }

    private void OnDestroy()
    {
        SeedBankCardPlacementCancellationRegistry.Unregister(this);
        SeedBankResourceAnchorRegistry.Unregister(this);
        GloveSeedBankContextRegistry.Unregister(this);
        PlantManagerSeedBankContextRegistry.Unregister(this);
        SeedBankCommandContextRegistry.Unregister(this);
        SeedBankCardChooserContextRegistry.Unregister(this);
        SeedBankPersistenceContextRegistry.Unregister(this);
        SeedBankSettingsContextRegistry.Unregister(this);
        PlayerManagerSeedBankContextRegistry.Unregister(this);
        LevelSeedBankContextRegistry.Unregister(this);
        SeedBankVaseContextRegistry.Unregister(this);
        GuestPlayerSeedBankContextRegistry.Unregister(this);
        SeedBankNetworkContextRegistry.Unregister(this);
        UnbindCardChooserContexts(this);
        if (GuestPlayerManager.Instance != null)
            GuestPlayerManager.Instance.UnbindSeedBankContext(this);
        if (Glove.Instance != null)
            Glove.Instance.UnbindSeedBankContext(this);
        if (Shovel.Instance != null)
            Shovel.Instance.UnbindSeedBankContext(this);
        if (ReConnect.Instance != null)
            ReConnect.Instance.UnbindSeedBankContext(this);
        if (PlantManager.Instance != null)
        {
            PlantManager.Instance.UnbindSeedBankPlantTransformationContext(this);
            PlantManager.Instance.UnbindSeedBankCooldownContext(this);
        }
        if (LvItemManager.Instance != null)
            LvItemManager.Instance.UnbindSeedBankVaseContext(this);
        if (LVManager.Instance != null)
        {
            LVManager.Instance.UnbindSeedBankContext(this);
            LVManager.Instance.UnbindSeedBankCardChooserContext(this);
        }
        if (PlayerManager.Instance != null)
        {
            PlayerManager.Instance.UnbindSeedBankResourcePresentation(ResourceCounterPresentation);
            PlayerManager.Instance.UnbindSeedBankCardInventoryContext(this);
        }
        if (UIManager.Instance != null && UIManager.Instance.SetPanel != null)
            UIManager.Instance.SetPanel.UnbindSeedBankSettingsContext(this);
        if (OnlineNetworkServer.Instance != null)
            OnlineNetworkServer.Instance.UnbindSeedBankNetworkContext(this);
        if (OnlineNetworkClient.Instance != null)
            OnlineNetworkClient.Instance.UnbindSeedBankNetworkContext(this);
        if (ChatInput.Instance != null)
            ChatInput.Instance.UnbindSeedBankCommandContext(this);
        if (CreatePanel.Instance != null)
            CreatePanel.Instance.UnbindSeedBankCommandContext(this);
        if (GameManager.Instance != null)
            GameManager.Instance.UnbindSeedBankPersistenceContext(this);
        if (Instance == this)
            Instance = null;
    }

    private void Start()
    {
        seedBank =
            transform.GetComponent<SpriteRenderer>();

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
        dropCards.SetCollidersEnabled(enable);
    }

    public void UpdateSunNum(string sunNum)
    {
        ResourcePresentation?.SetSunAmount(sunNum);
    }

    public void UpdateMoonNum(string moonNum)
    {
        ResourcePresentation?.SetMoonAmount(moonNum);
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
        dropCards.Synchronize(syn);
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
        dropCardSpawns.Receive(cardSpawn, this);
    }

    IDropCardSpawnedCard IDropCardSpawnReceiver.SpawnReplicatedDrop(
        PlantType plantType, ZombieType zombieType, Vector2 position,
        bool isLeft, float jumpOffset)
    {
        return SpawnDropCard(plantType, zombieType, position, isLeft, jumpOffset);
    }

    IDropCardSpawnedCard IDropCardSpawnReceiver.SpawnReplicatedSky(
        PlantType plantType, ZombieType zombieType, Vector2 position)
    {
        return SpawnSkyCard(plantType, zombieType, position);
    }

    IDropCardSpawnedCard IDropCardSpawnReceiver.SpawnReplicatedConveyor(
        PlantType plantType, ZombieType zombieType)
    {
        return SpawnBeltCard(plantType, zombieType, true);
    }

    public void RemoveDropCard(PlantCard card)
    {
        if (card == null) return;
        AuxiliaryPresentation?.RemoveConveyorCard(card);
        dropCards.Remove(card);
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
            OnlineNetworkServer.Instance.SpawnDropCard(
                dropCardSpawns.CreateDropSpawn(card.OnlineId,
                    new CardType(type, zombieType), pos, isLeft, x));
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

        card.BindSeedBankContext(this);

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
        dropCards.Register(card);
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
            OnlineNetworkServer.Instance.SpawnDropCard(
                dropCardSpawns.CreateSkySpawn(card.OnlineId,
                    new CardType(type, zombieType), position));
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

        card.BindSeedBankContext(this);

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
        dropCards.Register(card);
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

        card.BindSeedBankContext(this);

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
        dropCards.Register(card);
        presentation.AddConveyorCard(card);

        if (GameManager.Instance.isServer && OnlineNetworkServer.Instance != null)
        {
            card.OnlineId = OnlineNetworkServer.Instance.ItemId;
            OnlineNetworkServer.Instance.SpawnDropCard(
                dropCardSpawns.CreateConveyorSpawn(card.OnlineId,
                    new CardType(type, zombieType)));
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

        CardSelectionPresentation?.PlayClearChooseAnimation(nC, pC);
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
        return PlantPlacementService.CanPlacePlant(
            plant,
            grid,
            NeedSun,
            PlacePlayer,
            this);
    }

        public bool PlantConfirm(
        PlantBase plant,
        Grid grid,
        int NeedSun,
        int SPcode,
        string PlacePlayer)
    {
        return PlantPlacementService.TryPlacePlant(
            plant,
            grid,
            NeedSun,
            SPcode,
            PlacePlayer,
            this);
    }

    int IPlantPlacementContext.CurrentOrderNum => CurrOrderNum;

    int? IPlantPlacementContext.ResolvePlantCost(PlantType plantType)
    {
        UIPlantCardNC card = GetPlantNc(plantType);
        return card != null ? (int?)card.NeedNum : null;
    }

    void IPlantPlacementContext.AdvanceOrder()
    {
        CurrOrderNum++;
    }

    public void SetGridInfo(
        PlantBase plant,
        Grid grid,
        int NeedSun,
        string PlacePlayer)
    {
        GameManager gameManager = GameManager.Instance;
        var localSave = gameManager != null ? gameManager.LocalPlayerSave : null;
        bool isLocalPlayer = localSave != null &&
            PlacePlayer == localSave.playerName;

        PlantPlacementService.ApplyGridInfo(
            plant,
            grid,
            NeedSun,
            PlacePlayer,
            isLocalPlayer);
    }

    public bool CheckZombie(
        ZombieType type2,
        Grid grid,
        int NeedMoon,
        string PlacePlayer)
    {
        return ZombiePlacementService.CanPlaceZombie(
            type2,
            grid,
            NeedMoon,
            PlacePlayer,
            this);
    }

    public bool ZombieConfirm(
        ZombieType type,
        ZombieBase zombie,
        Grid grid,
        int NeedMoon,
        string PlacePlayer,
        bool ratZombie)
    {
        return ZombiePlacementService.TryPlaceZombie(
            type,
            zombie,
            grid,
            NeedMoon,
            PlacePlayer,
            ratZombie,
            this);
    }

    int? IZombiePlacementContext.ResolveZombieCost(ZombieType zombieType)
    {
        UIPlantCardNC card = GetZombieNc(zombieType);
        return card != null ? (int?)card.NeedNum : null;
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
        PlantPlacementService.PlantReplaceResult result =
            PlantPlacementService.TryReplacePlant(plant, type, this);

        switch (result)
        {
            case PlantPlacementService.PlantReplaceResult.Replaced:
                return PlantReplaceResult.Replaced;
            case PlantPlacementService.PlantReplaceResult.OldPlantRemoved:
                return PlantReplaceResult.OldPlantRemoved;
            default:
                return PlantReplaceResult.NotStarted;
        }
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
