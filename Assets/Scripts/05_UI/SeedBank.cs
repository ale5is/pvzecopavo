using System.Collections;
using System.Collections.Generic;
using SocketSave;
using UnityEngine;

public partial class SeedBank : MonoBehaviour, IPlantCardSeedBankContext, ILevelSeedBankContext, ISeedBankSettingsContext, ISeedBankNetworkContext, ISeedBankCommandContext, ISeedBankPersistenceContext, ISeedBankCardInventoryContext, IPlayerManagerSeedBankContext, IGloveSeedBankContext, IGuestPlayerSeedBankContext, ISeedBankCardChooserContext, IPlantManagerSeedBankContext, ISeedBankCardAnimationRegistry, ISeedBankVaseContext, ISeedBankResourceAnchorContext, IDropCardSpawnReceiver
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


    /*
     * Selecciona una carta en el SeedBank remoto.
     *
     * IMPORTANTE:
     * El PlantCard remoto recibe AddChoose(nC), por lo que
     * conserva CardPlantType/CardZombieType.
     */


    /*
     * Mtodo original conservado para compatibilidad.
     */


    /*
     * NUEVO:
     * Libera una carta remota usando su CardId.
     *
     * El propio PlantCard contiene CardPlantType/CardZombieType,
     * as que podemos recuperar exactamente la UIPlantCardNC
     * que haba sido bloqueada.
     */


}
