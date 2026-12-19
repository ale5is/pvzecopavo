using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class ZombieChooser : MonoBehaviour
{
    public static ZombieChooser Instance;

    public StartButton startButton;

    private int currPage;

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

    [System.NonSerialized] private ISeedBankCardChooserContext seedBankContext;

    public int CurrPage
    {
        get
        {
            return currPage;
        }
        set
        {
            IChooserPanelView view = View;
            if (view == null || view.PageCount == 0)
            {
                currPage = 0;
                return;
            }

            int index = currPage;

            if (value > view.PageCount - 1)
            {
                currPage = 0;
            }
            else if (value < 0)
            {
                currPage = view.PageCount - 1;
            }
            else
            {
                currPage = value;
            }

            if (index >= 0 && index < view.PageCount)
                view.SetPageActive(index, false);

            if (currPage >= 0 && currPage < view.PageCount)
                view.SetPageActive(currPage, true);
        }
    }

    private void Awake()
    {
        Instance = this;
        ResolveView();

        rectTransform = GetComponent<RectTransform>();

        BindSeedBankContext(SeedBankCardChooserContextRegistry.Current);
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
            Debug.LogError("[ZombieChooser] Expected exactly one same-object chooser panel view provider.", this);
            return;
        }

        view = views[0];
    }

    private void OnDestroy()
    {
        if (seedBankContext != null)
            UnbindSeedBankContext(seedBankContext);
        if (ReferenceEquals(Instance, this))
            Instance = null;
    }

    public void BindSeedBankContext(ISeedBankCardChooserContext context)
    {
        seedBankContext = context;
        IChooserPanelView view = View;
        if (context == null || view == null)
            return;

        for (int i = 0; i < view.PageCount; i++)
        {
            UIPlantCardNC[] cards = view.GetPageCards(i);
            for (int j = 0; j < cards.Length; j++)
            {
                if (cards[j] != null)
                    cards[j].BindSeedBankContext(context);
            }
        }
    }

    public void UnbindSeedBankContext(ISeedBankCardChooserContext context)
    {
        if (!ReferenceEquals(seedBankContext, context))
            return;

        seedBankContext = null;
        IChooserPanelView view = View;
        if (view == null)
            return;

        for (int i = 0; i < view.PageCount; i++)
        {
            UIPlantCardNC[] cards = view.GetPageCards(i);
            for (int j = 0; j < cards.Length; j++)
            {
                if (cards[j] != null)
                    cards[j].UnbindSeedBankContext(context);
            }
        }
    }

    private void Start()
    {
        IChooserPanelView view = View;
        if (view == null || view.PageCount == 0)
        {
            return;
        }

        for (int i = 0; i < view.PageCount; i++)
            view.SetPageActive(i, false);

        CurrPage = 0;
    }

    public UIPlantCardNC[] GetCardInfos(int pageIndex)
    {
        IChooserPanelView view = View;
        return view != null ? view.GetPageCards(pageIndex) : Array.Empty<UIPlantCardNC>();
    }

    public UIPlantCardNC GetCardInfo(PlantType plantType)
    {
        IChooserPanelView view = View;
        if (view == null || plantType == PlantType.Nope)
        {
            return null;
        }

        for (int i = 0; i < view.PageCount; i++)
        {
            UIPlantCardNC[] componentsInChildren = view.GetPageCards(i);

            for (int j = 0; j < componentsInChildren.Length; j++)
            {
                if (componentsInChildren[j].CardPlantType == plantType)
                {
                    return componentsInChildren[j];
                }
            }
        }

        return null;
    }

    public UIPlantCardNC GetCardInfo(ZombieType zombieType)
    {
        IChooserPanelView view = View;
        if (view == null || zombieType == ZombieType.Nope)
        {
            return null;
        }

        for (int i = 0; i < view.PageCount; i++)
        {
            UIPlantCardNC[] componentsInChildren = view.GetPageCards(i);

            for (int j = 0; j < componentsInChildren.Length; j++)
            {
                if (componentsInChildren[j].CardZombieType == zombieType)
                {
                    return componentsInChildren[j];
                }
            }
        }

        return null;
    }

    public UIPlantCardNC GetCardInfo(int cardId)
    {
        IChooserPanelView view = View;
        if (view == null || cardId <= 0)
            return null;

        int num = 0;

        for (int i = 0; i < view.PageCount; i++)
        {
            UIPlantCardNC[] componentsInChildren = view.GetPageCards(i);

            for (int j = 0; j < componentsInChildren.Length; j++)
            {
                num++;

                if (num == cardId)
                {
                    return componentsInChildren[j];
                }
            }
        }

        return null;
    }

    public PlantType GetCardType(int cardId)
    {
        IChooserPanelView view = View;
        if (view == null || cardId <= 0)
            return PlantType.Nope;

        int num = 0;

        for (int i = 0; i < view.PageCount; i++)
        {
            UIPlantCardNC[] componentsInChildren = view.GetPageCards(i);

            for (int j = 0; j < componentsInChildren.Length; j++)
            {
                num++;

                if (num == cardId)
                {
                    return componentsInChildren[j].CardPlantType;
                }
            }
        }

        return PlantType.Nope;
    }

    public void ClearAllChoose()
    {
        IChooserPanelView view = View;
        if (view == null)
            return;

        for (int i = 0; i < view.PageCount; i++)
        {
            UIPlantCardNC[] componentsInChildren = view.GetPageCards(i);

            for (int j = 0; j < componentsInChildren.Length; j++)
            {
                componentsInChildren[j].IsChoosed = false;
            }
        }
    }

    public void ResetThis()
    {
        StopAllCoroutines();
        IChooserPanelView view = View;

        if (view != null && view.PageCount > 0)
        {
            CurrPage = 0;
        }

        if (startButton != null)
        {
            startButton.gameObject.SetActive(true);
        }

        if (view != null)
        {
            view.SetControlActive(ChooserPanelControl.Call, true);
            view.SetControlActive(ChooserPanelControl.LookGround, true);
        }

        if (rectTransform != null)
        {
            rectTransform.anchoredPosition =
                new Vector3(-600f, -45f, 0f);
        }

        if (view == null)
            return;

        for (int i = 0; i < view.PageCount; i++)
        {
            UIPlantCardNC[] componentsInChildren = view.GetPageCards(i);

            for (int j = 0; j < componentsInChildren.Length; j++)
            {
                if (componentsInChildren[j].CardZombieType != ZombieType.Nope ||
                    componentsInChildren[j].CardPlantType != PlantType.Nope)
                {
                    componentsInChildren[j].isForCreate = false;
                }
            }
        }
    }

    public void StartMove()
    {
        if (GameManager.Instance == null)
            return;

        // El objeto debe estar activo antes de iniciar la coroutine.
        if (!gameObject.activeSelf)
        {
            gameObject.SetActive(true);
        }

        if (GameManager.Instance.isClient)
        {
            if (SpectatorList.Instance != null && SpectatorList.Instance.LocalIsSpectator)
            {
                isPrepare = true;

                if (startButton != null && startButton.StartText != null)
                {
                    startButton.StartText.text = "旁观中";
                }
            }
            else
            {
                isPrepare = false;

                if (startButton != null && startButton.StartText != null)
                {
                    if (isPrepare)
                    {
                        startButton.StartText.text = "取消准备";
                    }
                    else
                    {
                        startButton.StartText.text = "准备";
                    }
                }
            }
        }
        else
        {
            if (SpectatorList.Instance != null && SpectatorList.Instance.LocalIsSpectator)
            {
                isPrepare = true;
            }
            else
            {
                isPrepare = false;
            }

            if (startButton != null && startButton.StartText != null)
            {
                startButton.StartText.text = "开始战斗";
            }
        }

        if (rectTransform == null)
        {
            rectTransform = GetComponent<RectTransform>();
        }

        if (Camera.main == null ||
            seedBankContext == null)
        {
            return;
        }

        StartCoroutine(
            DoMove(
                (
                    (Vector2)Camera.main.WorldToScreenPoint(
                        seedBankContext.WorldPosition +
                        new Vector3(5f, 0f)
                    )
                ).x,
                false
            )
        );
    }

    public void StartRunLv(bool synClient = false)
    {
        if (GameManager.Instance == null)
            return;

        if (!gameObject.activeSelf)
        {
            gameObject.SetActive(true);
        }

        if (!GameManager.Instance.isClient || synClient)
        {
            StartCoroutine(DoMove(-800f, true));
        }
    }

    public void Prepare()
    {
        isPrepare = !isPrepare;

        if (startButton == null || startButton.StartText == null)
        {
            return;
        }

        if (isPrepare)
        {
            startButton.StartText.text = "取消准备";
        }
        else
        {
            startButton.StartText.text = "准备";
        }
    }

    private IEnumerator DoMove(float targetPosX, bool isOut)
    {
        if (rectTransform == null)
        {
            rectTransform = GetComponent<RectTransform>();
        }

        if (rectTransform == null)
            yield break;

        Vector3 vector =
            new Vector3(
                targetPosX,
                transform.position.y,
                transform.position.z
            );

        Vector2 dir =
            (vector - transform.position).normalized *
            Time.deltaTime *
            4000f;

        if (targetPosX > transform.position.x)
        {
            while (targetPosX > transform.position.x)
            {
                yield return null;

                rectTransform.Translate(dir);
            }
        }
        else
        {
            while (targetPosX < transform.position.x)
            {
                yield return null;

                rectTransform.Translate(dir);
            }
        }

        if (isOut)
        {
            ClearAllChoose();

            gameObject.SetActive(false);
        }
    }

    public void OpenForCreate()
    {
        IChooserPanelView view = View;
        if (LVManager.Instance == null || !LVManager.Instance.GameIsStart || view == null)
        {
            return;
        }

        gameObject.SetActive(true);

        if (startButton != null)
        {
            startButton.gameObject.SetActive(false);
        }

        view.SetControlActive(ChooserPanelControl.Call, false);
        view.SetControlActive(ChooserPanelControl.LookGround, false);

        if (Camera.main != null &&
            CameraControl.Instance != null &&
            rectTransform != null)
        {
            Vector2 vector =
                Camera.main.WorldToScreenPoint(
                    CameraControl.Instance.transform.position
                );

            rectTransform.position = vector;
        }

        view.SetControlActive(ChooserPanelControl.ChangeChooser, false);

        for (int i = 0; i < view.PageCount; i++)
        {
            UIPlantCardNC[] componentsInChildren = view.GetPageCards(i);

            for (int j = 0; j < componentsInChildren.Length; j++)
            {
                if (componentsInChildren[j].CardZombieType != ZombieType.Nope ||
                    componentsInChildren[j].CardPlantType != PlantType.Nope)
                {
                    componentsInChildren[j].IsUnLock = true;
                    componentsInChildren[j].isForCreate = true;
                }
            }
        }
    }

    public void ChooseOver()
    {
        StopAllCoroutines();

        ClearAllChoose();

        gameObject.SetActive(false);

        ResetThis();
    }
}
