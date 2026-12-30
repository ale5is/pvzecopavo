using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class StartButton : MonoBehaviour, IPointerEnterHandler, IEventSystemHandler, IPointerExitHandler, IPointerClickHandler
{
    private IStartButtonView view;
    private bool viewResolved;

    private IStartButtonView View
    {
        get
        {
            if (!viewResolved)
                ResolveView();
            return view;
        }
    }

    public Text StartText
    {
        get => View != null ? View.StartText : null;
        set { if (View != null) View.StartText = value; }
    }

    private void ResolveView()
    {
        if (viewResolved)
            return;

        viewResolved = true;
        MonoBehaviour[] components = GetComponents<MonoBehaviour>();
        for (int i = 0; i < components.Length; i++)
        {
            IStartButtonView candidate = components[i] as IStartButtonView;
            if (candidate == null)
                continue;

            if (view != null)
            {
                view = null;
                Debug.LogError("[StartButton] Expected exactly one same-object view provider.", this);
                return;
            }

            view = candidate;
        }

        if (view == null)
            Debug.LogError("[StartButton] Expected exactly one same-object view provider.", this);
    }

    private void Awake()
    {
        Image lightImage = View != null ? View.LightImage : null;

        if (lightImage != null)
            lightImage.transform.localScale = Vector3.zero;

        if (lightImage == null)
            Debug.LogWarning("[StartButton] Optional Light image is missing.");
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        Image lightImage = View != null ? View.LightImage : null;
        if (lightImage != null)
            lightImage.transform.localScale = Vector3.one;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        Image lightImage = View != null ? View.LightImage : null;
        if (lightImage != null)
            lightImage.transform.localScale = Vector3.zero;
    }

        public void OnPointerClick(PointerEventData eventData)
    {
        GameManager gameManager = GameManager.Instance;
        if (gameManager == null)
        {
            Debug.LogError("[StartButton] GameManager is unavailable.");
            return;
        }

        if (!gameManager.TrySaveSelectedCard())
        {
            Debug.LogError("[StartButton] SeedBank persistence context is unavailable.");
            return;
        }

        if (AudioManager.Instance != null &&
            gameManager.AudioConf != null &&
            gameManager.AudioConf.ButtonClick != null)
        {
            AudioManager.Instance.PlayEFAudio(
                gameManager.AudioConf.ButtonClick,
                transform.position,
                isAll: true
            );
        }

        // Remote clients only submit their ready/deck state; the host starts the level.
        if (gameManager.isClient)
        {
            if (SpectatorList.Instance == null)
            {
                Debug.LogError("[StartButton] SpectatorList is unavailable.");
                return;
            }

            if (SpectatorList.Instance.LocalIsSpectator)
                return;

            if (SeedChooser.Instance == null ||
                ZombieChooser.Instance == null)
            {
                Debug.LogError("[StartButton] Client card choosers are unavailable.");
                return;
            }

            SeedChooser.Instance.Prepare();
            ZombieChooser.Instance.Prepare();
            return;
        }

        if (gameManager.isServer)
        {
            if (BattlePlayerList.Instance == null)
            {
                Debug.LogError("[StartButton] BattlePlayerList is unavailable.");
                return;
            }

            if (!BattlePlayerList.Instance.CheckPrepare())
                return;

            if (OnlineNetworkServer.Instance == null)
            {
                Debug.LogError("[StartButton] OnlineNetworkServer is unavailable.");
                return;
            }

            OnlineNetworkServer.Instance.StartRunLv();
        }

        if (SeedChooser.Instance == null ||
            ZombieChooser.Instance == null)
        {
            Debug.LogError("[StartButton] Local card choosers are unavailable.");
            return;
        }

        SeedChooser.Instance.StartRunLv();
        ZombieChooser.Instance.StartRunLv();
    }
}
