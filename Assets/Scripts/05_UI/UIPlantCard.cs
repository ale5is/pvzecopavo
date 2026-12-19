using System.Collections;
using UnityEngine;

public class UIPlantCard : MonoBehaviour
{
    [Header("Card")]
    public int CardId;
    public int NeedSun;
    public bool isNeedSun;
    public float CDTime;
    public PlantType CardPlantType;
    public ZombieType CardZombieType;
    public float currTimeForCd;
    public bool isChoosed;
    public UIPlantCardNC myPlantCard;
    public bool isImitater;
    public OnlineSeedBank ownerSeedBank;

    [System.NonSerialized] private IUIPlantCardView view;

    private IUIPlantCardView View
    {
        get
        {
            if (view == null)
            {
                MonoBehaviour[] components = GetComponents<MonoBehaviour>();
                for (int i = 0; i < components.Length; i++)
                {
                    if (components[i] is IUIPlantCardView candidate)
                    {
                        if (view != null)
                        {
                            Debug.LogError("UIPlantCard has more than one IUIPlantCardView provider.", this);
                            return null;
                        }
                        view = candidate;
                    }
                }
            }

            return view;
        }
    }

    private bool canPlace;
    private bool wantPlace;

    private PlantBase plant;
    private CardState cardState;

    private int currOrderNum = 3;
    private Coroutine CDCoroutine;

    public CardState CardState
    {
        get => cardState;

        set
        {
            IUIPlantCardView currentView = View;
            if (currentView == null || currentView.Image == null || currentView.MaskImage == null || cardState == value)
                return;

            if (!currentView.ApplyCardState(value))
                return;

            cardState = value;
        }
    }

    public int CurrOrderNum
    {
        get => currOrderNum;

        set
        {
            currOrderNum = value;

            if (currOrderNum > 30)
                currOrderNum = 3;
        }
    }

    public bool CanPlace
    {
        get => canPlace;

        set
        {
            canPlace = value;
            CheckState();
        }
    }

    public bool WantPlace
    {
        get => wantPlace;

        set
        {
            wantPlace = value;

            if (wantPlace)
            {
                if (PlantManager.Instance == null)
                    return;

                plant =
                    PlantManager.Instance.GetNewPlant(
                        CardPlantType
                    );

                if (plant != null)
                {
                    plant.transform.SetParent(
                        PlantManager.Instance.transform
                    );
                }
            }
            else if (plant != null)
            {
                plant.Dead();
                plant = null;
            }
        }
    }

    private void Awake()
    {
        View?.CaptureOriginalSprite();
    }

    private void Start()
    {
        InitThis();
    }

    private void InitThis()
    {
        IUIPlantCardView currentView = View;
        if (currentView == null || currentView.Image == null || currentView.MaskImage == null)
            return;

        currentView.InitializeMaterials();
        currentView.CaptureOriginalSprite();
        isChoosed = false;

        if (PlayerManager.Instance != null)
        {
            PlayerManager.Instance
                .AddSunNumUpdateActionListener(
                    CheckState
                );
        }

        if (LVManager.Instance != null)
        {
            LVManager.Instance
                .AddLVStartActionListenr(
                    OnLVStartAction
                );
        }

        CanPlace = true;
    }

    private void OnLVStartAction()
    {
        if (View == null || View.Image == null)
            return;

        if (CDTime > 7.5f)
        {
            CanPlace = false;
            CDEnter();
        }
        else
        {
            CanPlace = true;
        }
    }

    private void CheckState()
    {
        if (View == null ||
            View.Image == null ||
            PlayerManager.Instance == null ||
            ownerSeedBank == null ||
            ownerSeedBank.OwnerShow == null ||
            ownerSeedBank.OwnerShow.nameText == null)
        {
            return;
        }

        string playerName =
            ownerSeedBank
                .OwnerShow
                .nameText
                .text;

        if (string.IsNullOrEmpty(playerName))
            return;

        float sunNum =
            PlayerManager.Instance.GetSunNum(
                isNeedSun,
                playerName
            );

        if (canPlace)
        {
            CardState =
                sunNum >= NeedSun
                    ? CardState.CanPlace
                    : CardState.NotSun;
        }
        else
        {
            CardState =
                sunNum >= NeedSun
                    ? CardState.NotCD
                    : CardState.NotAll;
        }
    }

    public void CDEnter()
    {
        if (CDCoroutine != null)
        {
            StopCoroutine(
                CDCoroutine
            );
        }

        CanPlace = false;

        View?.SetCooldownFill(1f);

        CDCoroutine =
            StartCoroutine(
                CalCD()
            );
    }

    private IEnumerator CalCD()
    {
        if (CDTime <= 0f)
        {
            CanPlace = true;
            CDCoroutine = null;
            yield break;
        }

        float calCD =
            1f / CDTime * 0.1f;

        for (
            currTimeForCd = CDTime;
            currTimeForCd >= 0f;
            currTimeForCd -= 0.1f
        )
        {
            yield return new WaitForSeconds(
                0.1f
            );

            View?.ReduceCooldownFill(calCD);
        }

        CanPlace = true;
        CDCoroutine = null;
    }

    public void AddChoose(UIPlantCardNC nC)
    {
        if (nC == null)
            return;

        if (ownerSeedBank == null)
        {
            Debug.LogWarning(
                "UIPlantCard.AddChoose: " +
                gameObject.name +
                " no tiene ownerSeedBank."
            );

            return;
        }

        if (ownerSeedBank.OwnerShow == null)
        {
            Debug.LogWarning(
                "UIPlantCard.AddChoose: " +
                gameObject.name +
                " no tiene OwnerShow."
            );

            return;
        }

        InitThis();

        isImitater = false;

        View?.SetGray(false);

        myPlantCard = nC;
        isChoosed = true;

        if (myPlantCard.CardPlantType ==
            PlantType.Imitater)
        {
            isImitater = true;

            View?.SetGray(true);

            UIPlantCard preCard =
                ownerSeedBank.GetPreCard(
                    this
                );

            if (preCard == null)
            {
                if (SeedChooser.Instance != null)
                {
                    myPlantCard =
                        SeedChooser.Instance
                            .GetCardInfo(1);
                }
            }
            else
            {
                myPlantCard = ResolvePlantCardInfo(preCard.CardPlantType);
            }
        }

        if (myPlantCard == null)
            return;

        NeedSun =
            myPlantCard.NeedNum;

        isNeedSun =
            myPlantCard.isNeedSun;

        CDTime =
            myPlantCard.CDTime;

        CardPlantType =
            myPlantCard.CardPlantType;

        CardZombieType =
            myPlantCard.CardZombieType;

        View?.SetCardSprite(myPlantCard.OwnerSprite);
        View?.SetWantSunText(NeedSun.ToString());

        if (isImitater)
        {
            myPlantCard = ResolvePlantCardInfo(PlantType.Imitater);
        }

        if (LV.Instance != null &&
            LV.Instance.LvSpStates.Contains(
                LVSpState.FreeDay
            ))
        {
            NeedSun = 0;

            View?.SetWantSunText("0");
        }
    }

    private static UIPlantCardNC ResolvePlantCardInfo(PlantType plantType)
    {
        UIPlantCardNC card = SeedChooser.Instance != null
            ? SeedChooser.Instance.GetCardInfo(plantType)
            : null;
        if (card == null && ZombieChooser.Instance != null)
            card = ZombieChooser.Instance.GetCardInfo(plantType);
        return card;
    }

    public void ClearChoose()
    {
        View?.RestoreOriginalSprite();
        View?.SetWantSunText("");

        isChoosed = false;
        NeedSun = 0;
        CDTime = 0f;
        CardPlantType = PlantType.Nope;
        CardZombieType = default;
        myPlantCard = null;
        isImitater = false;
    }

    public void ClearChoose(bool noAnimation)
    {
        if (myPlantCard != null)
        {
            myPlantCard.IsChoosed = false;
        }
    }

    public void ClearChooseOk()
    {
    }

    public void DestroyCardSlot()
    {
        if (CDCoroutine != null)
        {
            StopCoroutine(
                CDCoroutine
            );

            CDCoroutine = null;
        }

        Destroy(gameObject);
    }
}
