using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class PlayerShow : MonoBehaviour, IPointerEnterHandler, IEventSystemHandler, IPointerExitHandler
{
    private IPlayerShowView view;
    private bool viewResolved;

    private IPlayerShowView View
    {
        get
        {
            if (!viewResolved)
                ResolveView();
            return view;
        }
    }

    public Image State
    {
        get => View != null ? View.State : null;
        set { if (View != null) View.State = value; }
    }

    public Image MapSprite
    {
        get => View != null ? View.MapSprite : null;
        set { if (View != null) View.MapSprite = value; }
    }

    public Text nameText
    {
        get => View != null ? View.NameText : null;
        set { if (View != null) View.NameText = value; }
    }

    public OnlineSeedBank SeedBank;

    public PlantBase plantInGrid;

    public ZombieBase zombieInGrid;

    private void ResolveView()
    {
        if (viewResolved)
            return;

        viewResolved = true;
        MonoBehaviour[] components = GetComponents<MonoBehaviour>();
        for (int i = 0; i < components.Length; i++)
        {
            IPlayerShowView candidate = components[i] as IPlayerShowView;
            if (candidate == null)
                continue;

            if (view != null)
            {
                view = null;
                Debug.LogError("[PlayerShow] Expected exactly one same-object player-show view provider.", this);
                return;
            }

            view = candidate;
        }

        if (view == null)
            Debug.LogError("[PlayerShow] Expected exactly one same-object player-show view provider.", this);
    }

    public Animator GridSeletor => MultiplayerScenePresentationRegistry.Current != null
        ? MultiplayerScenePresentationRegistry.Current.GridSelector
        : null;

    public TextMesh GridSeletorName => MultiplayerScenePresentationRegistry.Current != null
        ? MultiplayerScenePresentationRegistry.Current.GridSelectorName
        : null;

    private bool isPrepare;

    public bool IsPrepare
    {
        get
        {
            return isPrepare;
        }
        set
        {
            isPrepare = value;

            if (SpectatorList.Instance != null &&
                SpectatorList.Instance.IsSpectator(nameText.text))
            {
                State.color = new Color(0.5f, 0.5f, 0.5f);
                isPrepare = true;
            }
            else if (isPrepare)
            {
                State.color = new Color(0f, 1f, 0f);
            }
            else
            {
                State.color = new Color(1f, 0.432f, 0f);
            }
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (SeedBank == null)
            return;

        bool isSpectator =
            SpectatorList.Instance != null &&
            SpectatorList.Instance.IsSpectator(nameText.text);

        if (!isSpectator)
        {
            SeedBank.transform.localScale =
                new Vector3(1f, 1f, 1f);
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (SeedBank == null)
            return;

        SeedBank.transform.localScale =
            new Vector3(0f, 0f, 0f);
    }
}
