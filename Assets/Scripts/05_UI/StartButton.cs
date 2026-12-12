using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class StartButton : MonoBehaviour, IPointerEnterHandler, IEventSystemHandler, IPointerExitHandler, IPointerClickHandler
{
    public Text StartText;

    private Image LightImage;

    private void Awake()
    {
        Transform light = base.transform.Find("Light");
        LightImage = light != null ? light.GetComponent<Image>() : null;

        if (LightImage != null)
            LightImage.transform.localScale = Vector3.zero;

        if (LightImage == null)
            Debug.LogWarning("[StartButton] Optional Light image is missing.");
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (LightImage != null)
            LightImage.transform.localScale = Vector3.one;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        LightImage.transform.localScale = Vector3.zero;
    }

        public void OnPointerClick(PointerEventData eventData)
    {
        if (SeedBank.Instance == null)
        {
            Debug.LogError("[StartButton] SeedBank is unavailable.");
            return;
        }

        GameManager gameManager = GameManager.Instance;
        if (gameManager == null)
        {
            Debug.LogError("[StartButton] GameManager is unavailable.");
            return;
        }

        SeedBank.Instance.SaveSelectedCard();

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