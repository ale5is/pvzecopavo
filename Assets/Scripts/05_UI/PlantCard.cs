using System.Collections;
using System.Collections.Generic;
using SocketSave;
using UnityEngine;
using UnityEngine.Rendering;

public partial class PlantCard : MonoBehaviour, ISeedBankCooldownCard, ISeedBankSelectedCard, IDropCardLifecycleItem, IDropCardSpawnedCard, ISeedBankCardSelectionSlot, ISeedBankCardSlotAvailability
{
    public int OnlineId;

    public int CardId;

    private Sprite sprite;

    private TextMesh WantSunText;

    public Transform mask;

    public SpriteRenderer grayImg;

    public SpriteRenderer ImgRenderer;

    public int NeedSun;

    public bool isNeedSun;

    public float CDTime;

    public PlantType CardPlantType;

    public ZombieType CardZombieType;

    public float currTimeForCd;

    int ISeedBankCooldownCard.CooldownCardId => CardId;
    PlantType ISeedBankCooldownCard.CooldownPlantType => CardPlantType;
    float ISeedBankCooldownCard.RemainingCooldown
    {
        get => currTimeForCd;
        set => currTimeForCd = value;
    }
    bool ISeedBankCooldownCard.CanPlace
    {
        get => CanPlace;
        set => CanPlace = value;
    }

    bool ISeedBankSelectedCard.HasSelection =>
        CardPlantType != PlantType.Nope || CardZombieType != ZombieType.Nope;
    bool ISeedBankSelectedCard.IsImitaterSelection => isImitater;
    PlantType ISeedBankSelectedCard.SelectedPlantType => CardPlantType;
    ZombieType ISeedBankSelectedCard.SelectedZombieType => CardZombieType;

    int IDropCardSpawnedCard.OnlineId
    {
        get => OnlineId;
        set => OnlineId = value;
    }

    bool ISeedBankCardSelectionSlot.IsSelectionSlotAlive => this != null;
    bool ISeedBankCardSelectionSlot.IsSelectorSelected => SelectorSelected;
    bool ISeedBankCardSelectionSlot.IsChosen => isChoosed;
    bool ISeedBankCardSelectionSlot.HasSelectionCard => MyPlantCard != null;
    int ISeedBankCardSelectionSlot.SelectionCardId => CardId;
    PlantType ISeedBankCardSelectionSlot.SelectionPlantType =>
        MyPlantCard != null ? MyPlantCard.CardPlantType : PlantType.Nope;
    ZombieType ISeedBankCardSelectionSlot.SelectionZombieType =>
        MyPlantCard != null ? MyPlantCard.CardZombieType : ZombieType.Nope;

    bool ISeedBankCardSlotAvailability.IsCardSlotAlive => this != null;
    bool ISeedBankCardSlotAvailability.IsCardSlotEmpty =>
        CardPlantType == PlantType.Nope && CardZombieType == ZombieType.Nope;

    bool IDropCardLifecycleItem.IsDropCardAlive => this != null;
    int IDropCardLifecycleItem.DropOnlineId => OnlineId;
    void IDropCardLifecycleItem.SetDropColliderEnabled(bool enabled)
    {
        if (boxCollider != null)
            boxCollider.enabled = enabled;
    }
    void IDropCardLifecycleItem.ApplyDropSynchronization(SynItem syn) => OnlineSyn(syn);
    void IDropCardLifecycleItem.CancelDropPlacement() => CancelPlace();
    void IDropCardLifecycleItem.DestroyDropCard() => DestroyCardSlot();

    private bool canPlace;

    [SerializeField]
    private bool wantPlace;

    private PlantBase plant;

    private List<PlantBase> plantInGrids = new List<PlantBase>();

    private ZombieBase zombie;

    private List<ZombieBase> zombieInGrids = new List<ZombieBase>();

    private List<Grid> InGridGrids = new List<Grid>();

    [SerializeField]
    private CardState cardState;

    public bool isChoosed;

    private UIPlantCardNC myPlantCard;

    public UIPlantCardNC MyPlantCard => myPlantCard;

    private Coroutine CdCoroutine;

    private bool secondClick;

    private bool IsDropType;

    public bool isImitater;

    private float downTargetPosY;

    private bool isFromSky;

    public BoxCollider2D boxCollider;

    private bool DropNeedDes;

    private bool selectorSelected;

    public bool CanUnChoose;

    private bool dontSelect;

    private bool isRat;

    private bool isStarted => LVManager.Instance.GameIsStart;

    public bool SelectorSelected
    {
        get
        {
            if (selectorSelected)
            {
                return !IsDropType;
            }
            return false;
        }
        private set
        {
            selectorSelected = value;
        }
    }

    public bool IsRat
    {
        get
        {
            if (IsDropType)
            {
                return isRat;
            }
            if (LV.Instance.CurrLVType == LVType.IZombie)
            {
                return false;
            }
            return true;
        }
        private set
        {
            isRat = value;
        }
    }

    [System.NonSerialized] private IPlantCardSeedBankContext seedBankContext;
    private IPlantPlacementContext plantPlacementContext => seedBankContext;
    private IZombiePlacementContext zombiePlacementContext => seedBankContext;

    public void BindSeedBankContext(IPlantCardSeedBankContext context)
    {
        seedBankContext = context;
    }


    public CardState CardState
    {
        get
        {
            return cardState;
        }
        set
        {
            if (!seedBankContext.CardSelector)
            {
                SelectorSelected = false;
            }
            if (cardState == value)
            {
                if (cardState == CardState.CanPlace && SelectorSelected && !dontSelect)
                {
                    WantPlaceThis();
                }
                return;
            }
            cardState = value;
            if (cardState == CardState.CanPlace && SelectorSelected && !dontSelect)
            {
                WantPlaceThis();
            }
            switch (value)
            {
                case CardState.CanPlace:
                    grayImg.color = Color.white;
                    ImgRenderer.color = Color.white;
                    mask.localScale = new Vector3(mask.localScale.x, 0f);
                    break;
                case CardState.NotCD:
                    grayImg.color = new Color(0.7f, 0.7f, 0.7f);
                    ImgRenderer.color = new Color(0.5f, 0.5f, 0.5f);
                    CDEnter();
                    if (WantPlace)
                    {
                        CancelPlace();
                    }
                    break;
                case CardState.NotSun:
                    grayImg.color = new Color(0.7f, 0.7f, 0.7f);
                    ImgRenderer.color = new Color(0.5f, 0.5f, 0.5f);
                    if (WantPlace)
                    {
                        CancelPlace();
                    }
                    mask.localScale = new Vector3(mask.localScale.x, 0f);
                    break;
                case CardState.NotAll:
                    grayImg.color = new Color(0.6f, 0.6f, 0.6f);
                    ImgRenderer.color = new Color(0.4f, 0.4f, 0.4f);
                    CDEnter();
                    if (WantPlace)
                    {
                        CancelPlace();
                    }
                    break;
            }
        }
    }

    public bool CanPlace
    {
        get
        {
            return canPlace;
        }
        set
        {
            if (canPlace != value)
            {
                if (CDTime <= 0f || seedBankContext.IsNoCooldown || IsDropType || LV.Instance.CurrLVType == LVType.IZombie || LVManager.Instance.LastStandNoCd)
                {
                    canPlace = true;
                }
                else
                {
                    canPlace = value;
                }
                CheckState();
            }
        }
    }

    public bool WantPlace
    {
        get
        {
            return wantPlace;
        }
        private set
        {
            wantPlace = value;
            seedBankContext.SetDropCardCollidersEnabled(!wantPlace);
            if (wantPlace)
            {
                InstantiatePlantZombie();
                ImgRenderer.color = new Color(0.75f, 0.75f, 0.75f);
                Vector3 vector = Camera.main.ScreenToWorldPoint(InputCompat.mousePosition);
                if (plant != null)
                {
                    plant.transform.position = new Vector3(vector.x, vector.y, 0f);
                }
                if (zombie != null)
                {
                    zombie.transform.position = new Vector3(vector.x, vector.y, 0f);
                }
                if (!DropNeedDes && seedBankContext.CardSelector)
                {
                    GetComponent<SortingGroup>().sortingOrder = 2002;
                }
            }
            else
            {
                ImgRenderer.color = new Color(1f, 1f, 1f);
                if (seedBankContext.CardSelector)
                {
                    GetComponent<SortingGroup>().sortingOrder = 2001;
                }
            }
        }
    }


    private void Update()
    {
        if (Time.timeScale == 0f)
        {
            return;
        }
        if (isChoosed && isStarted)
        {
            if (InputCompat.GetMouseButtonDown(1))
            {
                GoCancelPlant();
            }
            if (WantPlace)
            {
                Vector3 vector = Camera.main.ScreenToWorldPoint(InputCompat.mousePosition);
                if (plant != null)
                {
                    plant.transform.position = new Vector3(vector.x, vector.y, 0f);
                }
                if (zombie != null)
                {
                    zombie.transform.position = new Vector3(vector.x, vector.y, 0f);
                }
                if (!secondClick && InputCompat.GetMouseButtonDown(0))
                {
                    secondClick = true;
                    return;
                }
                Grid gridByWorldPos = MapManager.Instance.GetGridByWorldPos(vector);
                if (gridByWorldPos == null)
                {
                    return;
                }
                float num = Vector2.Distance(vector, gridByWorldPos.Position);
                if (num < 1f)
                {
                    if (plant != null && CanPlacePlant(plant, gridByWorldPos, NeedSun, GameManager.Instance.LocalPlayerSave.playerName))
                    {
                        planting(gridByWorldPos);
                    }
                    else if (zombie != null && CanPlaceZombie(CardZombieType, gridByWorldPos, NeedSun, GameManager.Instance.LocalPlayerSave.playerName))
                    {
                        Zombieing(gridByWorldPos);
                    }
                    else
                    {
                        ClearInGrid();
                    }
                }
                else if (!MyTool.IsPointerOverGameObject())
                {
                    if (InputCompat.GetMouseButtonDown(0) && num > 1.5f && secondClick)
                    {
                        GoCancelPlant();
                    }
                    ClearInGrid();
                }
            }
        }
        if (isFromSky && base.transform.position.y > downTargetPosY)
        {
            base.transform.Translate(Vector3.down * Time.deltaTime);
        }
    }


    private void OnMouseOver()
    {
        if (MyTool.IsPointerOverGameObject() || !seedBankContext.IsCardClickEnabled || !InputCompat.GetMouseButtonDown(0))
        {
            return;
        }
        if (isStarted && isChoosed)
        {
            if (cardState != CardState.CanPlace)
            {
                AudioManager.Instance.PlayEFAudio(GameManager.Instance.AudioConf.Buzzer, base.transform.position, isAll: true);
                return;
            }
            if (WantPlace)
            {
                GoCancelPlant();
            }
            else
            {
                if (!IsDropType)
                {
                    seedBankContext.SelectCard(this);
                }
                WantPlaceThis();
                AudioManager.Instance.PlayEFAudio(GameManager.Instance.AudioConf.GetPlant, base.transform.position, isAll: true);
            }
            secondClick = false;
        }
        else if (!isStarted && isChoosed && (CardPlantType != PlantType.Nope || CardZombieType != ZombieType.Nope))
        {
            if (CanUnChoose)
            {
                ClearChoose();
            }
            else
            {
                AudioManager.Instance.PlayEFAudio(GameManager.Instance.AudioConf.Buzzer, base.transform.position, isAll: true);
            }
        }
    }


}
