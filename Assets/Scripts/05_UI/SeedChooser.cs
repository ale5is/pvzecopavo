using System;
using System.Collections.Generic;
using System.Linq;
using SocketSave;
using UnityEngine;

public class SeedChooser : MonoBehaviour
{
    public static SeedChooser Instance;

    private GameManager gameManager => GameManager.Instance;
    private LV lv => LV.Instance;
    private LVManager lvManager => LVManager.Instance;
    private OnlineNetworkClient socketClient => OnlineNetworkClient.Instance;
    [SerializeField] private BattlePlayerList battlePlayerList;
    private SpectatorList spectatorList => SpectatorList.Instance;
    private CameraControl cameraControl => CameraControl.Instance;

    public StartButton startButton;

    private IChooserPanelView view;
    private bool viewResolved;

    private IChooserPanelView View
    {
        get
        {
            if (!viewResolved)
                ResolveView();
            return view;
        }
    }

    public List<Transform> Pages
    {
        get => View != null ? View.Pages : null;
        set { if (View != null) View.Pages = value; }
    }

    public UIPlantCardNC ForGetSizeNc
    {
        get => View != null ? View.ForGetSizeNc : null;
        set { if (View != null) View.ForGetSizeNc = value; }
    }

    public Transform ChangeChooserBtn
    {
        get => View != null ? View.ChangeChooserButton : null;
        set { if (View != null) View.ChangeChooserButton = value; }
    }

    public Transform CallBtn
    {
        get => View != null ? View.CallButton : null;
        set { if (View != null) View.CallButton = value; }
    }

    public Transform LookGroundBtn
    {
        get => View != null ? View.LookGroundButton : null;
        set { if (View != null) View.LookGroundButton = value; }
    }

    public bool isPrepare;

    private RectTransform rectTransform;
    private UIPlantCardNC[][] cards;
    [System.NonSerialized] private ISeedBankCardChooserContext seedBankContext;
    private int currPage;

    private bool isMoving;
    private float moveTargetPosX;
    private bool moveIsOut;

    private static readonly PlantType[] LastStandPlants =
    {
        PlantType.SunFlower,
        PlantType.SunShroom,
        PlantType.TwinSunflower,
        PlantType.Heronsbill
    };

    public int CurrPage
    {
        get => currPage;

        set
        {
            IChooserPanelView view = View;
            if (view == null || view.PageCount == 0)
                return;

            int oldPage = currPage;

            if (value >= view.PageCount)
                currPage = 0;
            else if (value < 0)
                currPage = view.PageCount - 1;
            else
                currPage = value;

            if (oldPage >= 0 &&
                oldPage < view.PageCount &&
                oldPage != currPage &&
                view.Pages[oldPage] != null)
            {
                view.SetPageActive(oldPage, false);
            }

            view.SetPageActive(currPage, true);
        }
    }

    private void Awake()
    {
        Instance = this;
        ResolveView();

        rectTransform = GetComponent<RectTransform>();
        ResolveDependencies();
        InitializeCards();
        BindSeedBankContext(SeedBankCardChooserContextRegistry.Current);
        InitializePages();
    }

    private void ResolveView()
    {
        if (viewResolved)
            return;

        viewResolved = true;
        IChooserPanelView[] views = GetComponents<MonoBehaviour>()
            .OfType<IChooserPanelView>().ToArray();
        if (views.Length != 1)
        {
            Debug.LogError("[SeedChooser] Expected exactly one same-object chooser panel view provider.", this);
            return;
        }

        view = views[0];
    }

    public void BindSeedBankContext(ISeedBankCardChooserContext context)
    {
        seedBankContext = context;
        if (context == null || cards == null)
            return;

        for (int i = 0; i < cards.Length; i++)
        {
            UIPlantCardNC[] pageCards = cards[i];
            if (pageCards == null)
                continue;

            for (int j = 0; j < pageCards.Length; j++)
            {
                if (pageCards[j] != null)
                    pageCards[j].BindSeedBankContext(context);
            }
        }
    }

    public void UnbindSeedBankContext(ISeedBankCardChooserContext context)
    {
        if (!ReferenceEquals(seedBankContext, context))
            return;

        seedBankContext = null;
        if (cards == null)
            return;

        for (int i = 0; i < cards.Length; i++)
        {
            UIPlantCardNC[] pageCards = cards[i];
            if (pageCards == null)
                continue;

            for (int j = 0; j < pageCards.Length; j++)
            {
                if (pageCards[j] != null)
                    pageCards[j].UnbindSeedBankContext(context);
            }
        }
    }

    private void ResolveDependencies()
    {
        if (battlePlayerList == null)
            battlePlayerList = BattlePlayerList.Instance;

    }

    private void InitializeCards()
    {
        IChooserPanelView view = View;
        if (view == null)
        {
            cards = new UIPlantCardNC[0][];
            return;
        }

        cards = new UIPlantCardNC[view.PageCount][];

        for (int i = 0; i < view.PageCount; i++)
        {
            cards[i] = view.GetPageCards(i);
        }
    }

    private void InitializePages()
    {
        IChooserPanelView view = View;
        if (view == null || view.PageCount == 0)
            return;

        currPage = 0;

        // Desactivar todas las páginas inicialmente.
        for (int i = 0; i < view.PageCount; i++)
            view.SetPageActive(i, false);

        // Activar Page 0.
        view.SetPageActive(0, true);

        // Activar Page 1 para inicializarla y después cerrarla.
        if (view.PageCount > 1)
        {
            view.SetPageActive(1, true);
            view.SetPageActive(1, false);
        }

        // Garantizar que Page 0 sea la página seleccionada.
        currPage = 0;

        view.SetPageActive(0, true);
    }

    private void OnEnable()
    {
        InitializePages();
    }

    private void OnDisable()
    {
        isMoving = false;
    }

    private void OnDestroy()
    {
        if (seedBankContext != null)
            UnbindSeedBankContext(seedBankContext);
        if (ReferenceEquals(Instance, this))
            Instance = null;
    }

    private void Update()
    {
        UpdateMovement();
    }

    private void UpdateMovement()
    {
        if (!isMoving || rectTransform == null)
            return;

        Vector3 position = rectTransform.position;

        position.x = Mathf.MoveTowards(
            position.x,
            moveTargetPosX,
            4000f * Time.deltaTime
        );

        rectTransform.position = position;

        if (Mathf.Abs(moveTargetPosX - position.x) > 0.1f)
            return;

        position.x = moveTargetPosX;
        rectTransform.position = position;

        isMoving = false;

        if (moveIsOut)
        {
            ClearAllChoose();
            gameObject.SetActive(false);
        }
    }

    private void StartMoveTo(float targetPosX, bool isOut)
    {
        if (rectTransform == null)
        {
            Debug.LogError(
                "[SeedChooser] StartMoveTo BLOQUEADO: rectTransform == null"
            );

            return;
        }

        moveTargetPosX = targetPosX;
        moveIsOut = isOut;
        isMoving = true;

        Debug.Log(
            $"[SeedChooser] Movimiento iniciado | target={targetPosX} | isOut={isOut}"
        );
    }

    public UIPlantCardNC GetCardInfo(PlantType plantType)
    {
        if (plantType == PlantType.Nope || cards == null)
            return null;

        for (int i = 0; i < cards.Length; i++)
        {
            UIPlantCardNC[] pageCards = cards[i];

            if (pageCards == null)
                continue;

            for (int j = 0; j < pageCards.Length; j++)
            {
                if (pageCards[j] != null &&
                    pageCards[j].CardPlantType == plantType)
                {
                    pageCards[j].EnsureOwnerSprite();
                    return pageCards[j];
                }
            }
        }

        return null;
    }

    public UIPlantCardNC[] GetCardInfos(int pageIndex)
    {
        if (cards == null ||
            pageIndex < 0 ||
            pageIndex >= cards.Length)
        {
            return null;
        }

        return cards[pageIndex];
    }

    public UIPlantCardNC GetCardInfo(int cardId)
    {
        if (cards == null)
            return null;

        int count = 0;

        for (int i = 0; i < cards.Length; i++)
        {
            UIPlantCardNC[] pageCards = cards[i];

            if (pageCards == null)
                continue;

            for (int j = 0; j < pageCards.Length; j++)
            {
                if (pageCards[j] == null)
                    continue;

                count++;

                if (count == cardId)
                    return pageCards[j];
            }
        }

        return null;
    }

    public PlantType GetCardType(int cardId)
    {
        UIPlantCardNC card = GetCardInfo(cardId);

        return card != null
            ? card.CardPlantType
            : PlantType.Nope;
    }

    public void ClearAllChoose()
    {
        if (cards == null)
            return;

        for (int i = 0; i < cards.Length; i++)
        {
            UIPlantCardNC[] pageCards = cards[i];

            if (pageCards == null)
                continue;

            for (int j = 0; j < pageCards.Length; j++)
            {
                if (pageCards[j] != null)
                    pageCards[j].IsChoosed = false;
            }
        }
    }

    public void ResetThis()
    {
        ResolveDependencies();

        IChooserPanelView view = View;
        if (view == null || view.PageCount == 0)
            return;

        InitializePages();

        isMoving = false;
        moveIsOut = false;

        if (startButton != null)
            startButton.gameObject.SetActive(true);

        view.SetControlActive(ChooserPanelControl.Call, true);
        view.SetControlActive(ChooserPanelControl.LookGround, true);

        if (rectTransform != null)
        {
            rectTransform.anchoredPosition =
                new Vector2(-600f, -45f);
        }

        if (cards == null)
            return;

        for (int i = 0; i < cards.Length; i++)
        {
            UIPlantCardNC[] pageCards = cards[i];

            if (pageCards == null)
                continue;

            for (int j = 0; j < pageCards.Length; j++)
            {
                UIPlantCardNC card = pageCards[j];

                if (card == null ||
                    card.CardPlantType == PlantType.Nope)
                {
                    continue;
                }

                card.isForCreate = false;

                if (gameManager != null &&
                    gameManager.LocalPlayerSave != null)
                {
                    card.IsUnLock =
                        gameManager.LocalPlayerSave
                            .UnlockedPlants
                            .Contains(card.CardPlantType);
                }

                if (lv != null &&
                    lv.LvSpStates != null &&
                    lv.LvSpStates.Contains(LVSpState.LastStand) &&
                    System.Array.IndexOf(
                        LastStandPlants,
                        card.CardPlantType
                    ) >= 0)
                {
                    card.IsChoosed = true;
                }
            }
        }
    }

    public void StartMove()
    {
        ResolveDependencies();

        if (gameManager == null ||
            startButton == null ||
            startButton.StartText == null ||
            seedBankContext == null)
        {
            Debug.LogError(
                "[SeedChooser] StartMove blocked: required game/UI references are missing."
            );
            return;
        }

        bool isSpectator =
            spectatorList != null && spectatorList.LocalIsSpectator;

        if (gameManager.isClient)
        {
            isPrepare = isSpectator;
            startButton.StartText.text =
                isSpectator ? "Empezar" : "Listo";
        }
        else
        {
            isPrepare = isSpectator;
            startButton.StartText.text = "Empezar";
        }

        if (Camera.main == null)
        {
            Debug.LogError(
                "[SeedChooser] StartMove blocked: Camera.main is unavailable."
            );
            return;
        }

        if (rectTransform == null)
            rectTransform = GetComponent<RectTransform>();

        if (rectTransform == null)
        {
            Debug.LogError(
                "[SeedChooser] StartMove blocked: RectTransform is missing."
            );
            return;
        }

        float targetX =
            Camera.main.WorldToScreenPoint(
                seedBankContext.WorldPosition +
                new Vector3(5f, 0f)
            ).x;

        StartMoveTo(targetX, false);
    }

    public void StartRunLv(bool synClient = false)
    {
        ResolveDependencies();

        if (gameManager == null || lvManager == null)
        {
            Debug.LogError(
                "[SeedChooser] StartRunLv blocked: game manager or level manager is unavailable."
            );
            return;
        }

        if (gameManager.isClient && !synClient)
            return;

        StartMoveTo(-800f, true);
        lvManager.StartRunLv();
    }

    public void Prepare()
    {
        ResolveDependencies();

        if (startButton == null ||
            startButton.StartText == null ||
            socketClient == null ||
            battlePlayerList == null ||
            gameManager == null ||
            gameManager.LocalPlayerSave == null)
        {
            Debug.LogError(
                "[SeedChooser] Prepare blocked: required network, profile, or UI references are missing."
            );
            return;
        }

        isPrepare = !isPrepare;
        startButton.StartText.text =
            isPrepare ? "取消准备" : "准备";

        SelectPrepare selectPrepare = new SelectPrepare
        {
            isPrepare = isPrepare
        };

        socketClient.SelectPrepare(selectPrepare);
        battlePlayerList.UpdateState(
            gameManager.LocalPlayerSave.playerName,
            isPrepare
        );
    }

    public void OpenForCreate()
    {
        ResolveDependencies();

        IChooserPanelView view = View;
        if (lvManager == null || !lvManager.GameIsStart || view == null)
            return;

        gameObject.SetActive(true);

        if (startButton != null)
            startButton.gameObject.SetActive(false);

        view.SetControlActive(ChooserPanelControl.Call, false);
        view.SetControlActive(ChooserPanelControl.LookGround, false);

        if (Camera.main != null &&
            cameraControl != null &&
            rectTransform != null)
        {
            rectTransform.position =
                Camera.main.WorldToScreenPoint(
                    cameraControl.transform.position
                );
        }

        view.SetControlActive(ChooserPanelControl.ChangeChooser, false);

        if (cards == null)
            return;

        for (int i = 0; i < cards.Length; i++)
        {
            UIPlantCardNC[] pageCards = cards[i];

            if (pageCards == null)
                continue;

            for (int j = 0; j < pageCards.Length; j++)
            {
                UIPlantCardNC card = pageCards[j];

                if (card == null ||
                    card.CardPlantType == PlantType.Nope)
                {
                    continue;
                }

                card.IsUnLock = true;
                card.isForCreate = true;
            }
        }
    }

    public void ChooseOver()
    {
        gameObject.SetActive(false);
        ResetThis();
    }
}
