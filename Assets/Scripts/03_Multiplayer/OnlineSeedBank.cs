using System.Collections.Generic;
using UnityEngine;

public partial class OnlineSeedBank : MonoBehaviour
{
    public int CardNum = 4;

    private int DecidedCardNum;
    private int choosedNum;

    public bool isFull;
    public bool isCanClick;

    private IOnlineSeedBankView view;
    private bool viewResolved;

    private IOnlineSeedBankView View
    {
        get
        {
            if (!viewResolved)
                ResolveView();
            return view;
        }
    }

    public Transform group
    {
        get => View != null ? View.Group : null;
        set { if (View != null) View.Group = value; }
    }

    public PlayerShow OwnerShow;

    private RectTransform seedBank;

    private List<UIPlantCard> slotList =
        new List<UIPlantCard>();

    private Dictionary<int, UIPlantCard> localCardToOnlineSlot =
        new Dictionary<int, UIPlantCard>();

    private bool isInitialized;

    private void ResolveView()
    {
        if (viewResolved)
            return;

        viewResolved = true;
        MonoBehaviour[] components = GetComponents<MonoBehaviour>();
        for (int i = 0; i < components.Length; i++)
        {
            IOnlineSeedBankView candidate = components[i] as IOnlineSeedBankView;
            if (candidate == null)
                continue;

            if (view != null)
            {
                view = null;
                Debug.LogError("[OnlineSeedBank] Expected exactly one same-object view provider.", this);
                return;
            }

            view = candidate;
        }

        if (view == null)
            Debug.LogError("[OnlineSeedBank] Expected exactly one same-object view provider.", this);
    }

    public int ChoosedNum
    {
        get
        {
            return choosedNum;
        }
        set
        {
            choosedNum = Mathf.Max(0, value);

            if (choosedNum >= CardNum)
                isFull = true;
            else
                isFull = false;
        }
    }

    private void Awake()
    {
        Initialize();
    }

    private void Initialize()
    {
        if (isInitialized)
            return;

        seedBank =
            transform as RectTransform;

        isFull = false;
        isCanClick = true;

        isInitialized = true;
    }

    private bool EnsureInitialized()
    {
        if (!isInitialized ||
            seedBank == null)
        {
            seedBank =
                transform as RectTransform;

            if (seedBank == null)
            {
                Debug.LogError(
                    "OnlineSeedBank: " +
                    gameObject.name +
                    " no tiene RectTransform."
                );

                return false;
            }

            isFull = false;
            isCanClick = true;

            isInitialized = true;
        }

        return true;
    }

    public UIPlantCard GetPreCard(
        UIPlantCard pC)
    {
        int num =
            slotList.IndexOf(pC);

        if (num <= 0)
            return null;

        return slotList[num - 1];
    }

    public void UpdateSunNum(
        int sunNum)
    {
    }

    // Validate a remote client's selected slot on the host before accepting
    // a placement request. The client-provided card ID is only a lookup key;
    // the selected type and authoritative host-side cooldown must also match.
}
