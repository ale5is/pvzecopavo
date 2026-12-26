using SocketSave;
using UnityEngine;
using UnityEngine.EventSystems;

public class UIPlantCardNC : MonoBehaviour, IPointerDownHandler, IEventSystemHandler
{
    [System.NonSerialized] private IUIPlantCardNCView view;

    private IUIPlantCardNCView View
    {
        get
        {
            if (view != null)
                return view;

            view = ResolveViewProvider(GetComponents<MonoBehaviour>());
            return view;
        }
    }

    internal static IUIPlantCardNCView ResolveViewProvider(MonoBehaviour[] components)
    {
        IUIPlantCardNCView resolved = null;
        for (int i = 0; i < components.Length; i++)
        {
            if (components[i] is IUIPlantCardNCView candidate)
            {
                if (resolved != null)
                    throw new MissingComponentException("UIPlantCardNC has more than one IUIPlantCardNCView provider.");
                resolved = candidate;
            }
        }

        if (resolved == null)
            throw new MissingComponentException("UIPlantCardNC requires one same-object IUIPlantCardNCView provider.");

        return resolved;
    }

    public Sprite OwnerSprite;

    private bool isChoosed;
    private bool isUnLock = true;

    [System.NonSerialized] private ISeedBankCardChooserContext seedBankContext;

    public ISeedBankCardAnimationRegistry CardAnimationRegistry =>
        seedBankContext as ISeedBankCardAnimationRegistry;

    public bool isNeedSun;
    public int NeedNum;
    public float CDTime;

    public PlantType CardPlantType;
    public ZombieType CardZombieType;

    public bool isForCreate;

    public bool IsChoosed
    {
        get => isChoosed;

        set
        {
            isChoosed = isUnLock && value;

            IUIPlantCardNCView currentView = View;
            if (currentView.HasCardImage)
                currentView.SetCardColor(isChoosed ? new Color(0.3f, 0.3f, 0.3f) : Color.white);
        }
    }

    public bool IsUnLock
    {
        get => isUnLock;

        set
        {
            isUnLock = value;

            IUIPlantCardNCView currentView = View;
            if (!currentView.HasCardImage)
                return;

            if (value)
            {
                Sprite ownerSprite = EnsureOwnerSprite();
                if (ownerSprite != null)
                    currentView.SetCardSprite(ownerSprite);
                currentView.SetCardColor(isChoosed ? new Color(0.3f, 0.3f, 0.3f) : Color.white);

                if (currentView.HasNeedText)
                {
                    currentView.SetNeedText(NeedNum.ToString());

                    if (LV.Instance != null &&
                        LV.Instance.LvSpStates != null &&
                        LV.Instance.LvSpStates.Contains(LVSpState.FreeDay))
                    {
                        currentView.SetNeedText("0");
                    }
                }
            }
            else
            {
                isChoosed = false;
                currentView.SetCardColor(Color.white);

                if (seedBankContext != null)
                    currentView.SetCardSprite(seedBankContext.NoCardSprite);

                if (currentView.HasNeedText)
                    currentView.SetNeedText("");
            }
        }
    }

    private void Awake()
    {
        EnsureOwnerSprite();
        BindSeedBankContext(SeedBankCardChooserContextRegistry.Current);
    }

    public Sprite EnsureOwnerSprite()
    {
        if (OwnerSprite != null)
            return OwnerSprite;

        IUIPlantCardNCView currentView = View;
        if (currentView == null)
            return null;

        currentView.ResolveTargets();
        if (currentView.HasCardImage)
            OwnerSprite = currentView.CaptureOwnerSprite();

        return OwnerSprite;
    }

    public void BindSeedBankContext(ISeedBankCardChooserContext context)
    {
        seedBankContext = context;
    }

    public void UnbindSeedBankContext(ISeedBankCardChooserContext context)
    {
        if (ReferenceEquals(seedBankContext, context))
            seedBankContext = null;
    }

    private void Start()
    {
        IsChoosed = false;
    }

    public void ClickThis(bool haveSound)
    {
        if (!IsUnLock)
            return;

        if (CardPlantType == PlantType.Heronsbill &&
            LV.Instance != null &&
            LV.Instance.CurrLVType == LVType.PvP)
        {
            if (haveSound &&
                AudioManager.Instance != null &&
                GameManager.Instance != null &&
                GameManager.Instance.AudioConf != null)
            {
                AudioManager.Instance.PlayEFAudio(
                    GameManager.Instance.AudioConf.Buzzer,
                    transform.position,
                    isAll: true
                );
            }

            return;
        }

        if (isForCreate)
        {
            if (SeedChooser.Instance != null)
                SeedChooser.Instance.ChooseOver();

            if (ZombieChooser.Instance != null)
                ZombieChooser.Instance.ChooseOver();

            if (CreatePanel.Instance != null)
            {
                CreatePanel.Instance.SelectCard(
                    CardPlantType,
                    CardZombieType
                );
            }

            return;
        }

        if (!IsChoosed &&
            (CardPlantType != PlantType.Nope ||
             CardZombieType != ZombieType.Nope) &&
            seedBankContext != null &&
            !seedBankContext.IsFull &&
            SeedChooser.Instance != null &&
            !SeedChooser.Instance.isPrepare)
        {
            if (!seedBankContext.ChooseCard(this))
                return;

            IsChoosed = true;

            if (haveSound &&
                AudioManager.Instance != null &&
                GameManager.Instance != null &&
                GameManager.Instance.AudioConf != null)
            {
                AudioClip tapAudio =
                    Random.Range(0, 2) == 1
                        ? GameManager.Instance.AudioConf.Tap
                        : GameManager.Instance.AudioConf.Tap2;

                AudioManager.Instance.PlayEFAudio(
                    tapAudio,
                    transform.position,
                    isAll: true
                );
            }

            if (GameManager.Instance == null ||
                GameManager.Instance.LocalPlayerSave == null)
            {
                return;
            }

            string playerName =
                GameManager.Instance.LocalPlayerSave.playerName;

            if (string.IsNullOrEmpty(playerName))
                return;

            int localCardId =
                seedBankContext.LastChosenCardId;

            if (BattlePlayerList.Instance != null)
            {
                BattlePlayerList.Instance.SelectCard(
                    playerName,
                    CardPlantType,
                    CardZombieType,
                    false,
                    localCardId
                );
            }

            if (GameManager.Instance.isClient &&
                OnlineNetworkClient.Instance != null)
            {
                OnlineNetworkClient.Instance.SelectCard(
                    SeedBankSelectionMessageFactory.CreateClientMessage(
                        CardPlantType, CardZombieType, false, false, localCardId)
                );
            }

            return;
        }

        if (haveSound &&
            AudioManager.Instance != null &&
            GameManager.Instance != null &&
            GameManager.Instance.AudioConf != null)
        {
            AudioManager.Instance.PlayEFAudio(
                GameManager.Instance.AudioConf.Buzzer,
                transform.position,
                isAll: true
            );
        }
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        ClickThis(true);
    }
}
