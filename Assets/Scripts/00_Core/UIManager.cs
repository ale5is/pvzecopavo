using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

public class UIManager : MonoBehaviour
{
    public static UIManager Instance;

    // =========================================================
    // REFERENCIAS DIRECTAS - INSPECTOR
    // =========================================================

    private GameManager gameManager => GameManager.Instance;
    private LVManager lvManager => LVManager.Instance;
    private AudioManager audioManager => AudioManager.Instance;
    [SerializeField] public SeedChooser seedChooser;
    [SerializeField] public ZombieChooser zombieChooser;
    private IBattleEntryPresentation battleEntryPresentationOwner;

    [Header("UI Principal")]
    [SerializeField] private MonoBehaviour focusOverlayComponent;
    private IUIFocusOverlay FocusOverlay => focusOverlayComponent as IUIFocusOverlay;
    private ILogPanelPresentation logPanelPresentationOwner;
    private IConfirmPanelPresentation confirmPanelPresentationOwner;
    private IOverPanelPresentation overPanelPresentationOwner;
    private IOutChatMessagePresentation outChatMessagePresentationOwner;
    private IChatTextHistoryPresentation chatTextHistoryPresentationOwner;
    public ILogPanelPresentation LogPanel => LogPanelPresentationRegistry.Current;
    public IConfirmPanelPresentation ConfirmPanelPresentation => ConfirmPanelPresentationRegistry.Current;
    public IOverPanelPresentation OverPanelPresentation => OverPanelPresentationRegistry.Current;

    [Header("Battle UI")]
    [SerializeField] public GameObject BattleUI;
    [SerializeField] public SetPanel SetPanel;

    [Header("Battle")]
    [SerializeField] public GameObject LastStandBtn;

    [Header("Chat")]
    [SerializeField] public ChatInput chatInput;
    [SerializeField] public GameObject ChatBox;
    [SerializeField] public GameObject OutChatBox;
    [SerializeField] public GameObject OpenChatButton;
    [SerializeField] public GameObject QuickChatGroup;

    private bool isChatBoxOpen;

    // =========================================================
    // CHAT
    // =========================================================

    public bool IsChatBoxOpen
    {
        get
        {
            return isChatBoxOpen;
        }
        set
        {
            isChatBoxOpen = value;

            if (value)
            {
                if (ChatBox != null)
                {
                    ChatBox.SetActive(true);
                }

                if (OutChatBox != null)
                {
                    OutChatBox.SetActive(false);
                }

                if (chatInput != null && chatInput.InputField != null)
                {
                    chatInput.InputField.gameObject.SetActive(true);
                    chatInput.InputField.ActivateInputField();
                    chatInput.InputField.MoveTextEnd(false);
                }
            }
            else
            {
                if (chatInput != null)
                {
                    chatInput.ClearInput();
                }

                if (ChatBox != null)
                {
                    ChatBox.SetActive(false);
                }

                if (OutChatBox != null)
                {
                    OutChatBox.SetActive(true);
                }
            }
        }
    }

    // =========================================================
    // UNITY
    // =========================================================

    private void Awake()
    {
        Instance = this;
        IBattleEntryPresentation[] battleEntryPresentations = GetComponentsInChildren<MonoBehaviour>(true)
            .OfType<IBattleEntryPresentation>().ToArray();
        if (battleEntryPresentations.Length > 1)
        {
            Debug.LogError("[UIManager] Found more than one battle-entry presentation provider in the Canvas hierarchy.", this);
        }
        else if (battleEntryPresentations.Length == 1)
        {
            battleEntryPresentationOwner = battleEntryPresentations[0];
        }
        ILogPanelPresentation[] presentations = GetComponentsInChildren<MonoBehaviour>(true)
            .OfType<ILogPanelPresentation>().ToArray();
        if (presentations.Length != 1 || !LogPanelPresentationRegistry.Register(presentations.SingleOrDefault()))
        {
            Debug.LogError("[UIManager] Expected exactly one LogPanel presentation provider in the Canvas hierarchy.", this);
        }
        else
        {
            logPanelPresentationOwner = presentations[0];
        }
        IConfirmPanelPresentation[] confirmPresentations = GetComponentsInChildren<MonoBehaviour>(true)
            .OfType<IConfirmPanelPresentation>().ToArray();
        if (confirmPresentations.Length != 1 || !ConfirmPanelPresentationRegistry.Register(confirmPresentations.SingleOrDefault()))
        {
            Debug.LogError("[UIManager] Expected exactly one ConfirmPanel presentation provider in the Canvas hierarchy.", this);
        }
        else
        {
            confirmPanelPresentationOwner = confirmPresentations[0];
        }
        IOverPanelPresentation[] overPresentations = GetComponentsInChildren<MonoBehaviour>(true)
            .OfType<IOverPanelPresentation>().ToArray();
        if (overPresentations.Length != 1 || !OverPanelPresentationRegistry.Register(overPresentations.SingleOrDefault()))
        {
            Debug.LogError("[UIManager] Expected exactly one OverPanel presentation provider in the Canvas hierarchy.", this);
        }
        else
        {
            overPanelPresentationOwner = overPresentations[0];
        }
        IOutChatMessagePresentation[] outChatPresentations = GetComponentsInChildren<MonoBehaviour>(true)
            .OfType<IOutChatMessagePresentation>().ToArray();
        if (outChatPresentations.Length != 1 || !OutChatMessagePresentationRegistry.Register(outChatPresentations.SingleOrDefault()))
        {
            Debug.LogError("[UIManager] Expected exactly one OutChat message presentation provider in the Canvas hierarchy.", this);
        }
        else
        {
            outChatMessagePresentationOwner = outChatPresentations[0];
        }
        IChatTextHistoryPresentation[] chatHistoryPresentations = GetComponentsInChildren<MonoBehaviour>(true)
            .OfType<IChatTextHistoryPresentation>().ToArray();
        if (chatHistoryPresentations.Length != 1 || !ChatTextHistoryPresentationRegistry.Register(chatHistoryPresentations.SingleOrDefault()))
        {
            Debug.LogError("[UIManager] Expected exactly one chat history presentation provider in the Canvas hierarchy.", this);
        }
        else
        {
            chatTextHistoryPresentationOwner = chatHistoryPresentations[0];
        }
        if (SetPanel != null)
            SetPanel.BindSeedBankSettingsContext(SeedBankSettingsContextRegistry.Current);
    }

    private void Start()
    {
        if (OpenChatButton != null)
        {
            OpenChatButton.SetActive(
                gameManager != null &&
                gameManager.isAndroid
            );
        }

        if (LastStandBtn != null)
        {
            LastStandBtn.SetActive(false);
        }

        if (ChatBox != null)
        {
            ChatBox.SetActive(false);
        }

        if (OutChatBox != null)
        {
            OutChatBox.SetActive(true);
        }

        StartCoroutine(InitializeBattleUIOnSceneStart());
    }

    private IEnumerator InitializeBattleUIOnSceneStart()
    {
        if (BattleUI == null)
        {
            yield break;
        }

        BattleUI.transform.localScale = Vector3.zero;
        BattleUI.SetActive(true);

        yield return null;
        yield return null;

        if (BattleUI != null)
        {
            BattleUI.transform.localScale = Vector3.one;
            BattleUI.SetActive(false);
        }
    }

    private void Update()
    {
        if (SetPanel != null && (SetPanel.isOpen || isChatBoxOpen))
        {
            if (InputCompat.GetKeyDown(KeyCode.Escape))
            {
                if (SetPanel.isOpen)
                {
                    SetPanel.CloseSetPanel();
                }
                else
                {
                    IsChatBoxOpen = false;
                }
            }

            return;
        }

        if (
            InputCompat.GetKeyDown(KeyCode.Escape) &&
            lvManager != null &&
            lvManager.InGame
        )
        {
            ShowBattleSetPanel();
        }

        if (InputCompat.GetKeyDown(KeyCode.T))
        {
            IsChatBoxOpen = true;
        }

        if (InputCompat.GetKeyDown(KeyCode.Slash))
        {
            IsChatBoxOpen = true;

            if (chatInput != null)
            {
                chatInput.SlashOpen();
            }
        }
    }

    private void OnDestroy()
    {
        LogPanelPresentationRegistry.Unregister(logPanelPresentationOwner);
        logPanelPresentationOwner = null;
        ConfirmPanelPresentationRegistry.Unregister(confirmPanelPresentationOwner);
        confirmPanelPresentationOwner = null;
        OverPanelPresentationRegistry.Unregister(overPanelPresentationOwner);
        overPanelPresentationOwner = null;
        OutChatMessagePresentationRegistry.Unregister(outChatMessagePresentationOwner);
        outChatMessagePresentationOwner = null;
        ChatTextHistoryPresentationRegistry.Unregister(chatTextHistoryPresentationOwner);
        chatTextHistoryPresentationOwner = null;
        battleEntryPresentationOwner = null;
        if (Instance == this)
        {
            Instance = null;
        }
    }

    // =========================================================
    // CHOOSER
    // =========================================================

    public void SetChooserType(SeedBankType type)
    {
        if (seedChooser == null || zombieChooser == null)
        {
            return;
        }

        if (type == SeedBankType.SunBank)
        {
            seedChooser.gameObject.SetActive(true);
            zombieChooser.gameObject.SetActive(false);

            if (seedChooser.ChangeChooserBtn != null)
                seedChooser.ChangeChooserBtn.gameObject.SetActive(false);
            if (zombieChooser.ChangeChooserBtn != null)
                zombieChooser.ChangeChooserBtn.gameObject.SetActive(false);
        }
        else if (type == SeedBankType.MoonBank)
        {
            seedChooser.gameObject.SetActive(false);
            zombieChooser.gameObject.SetActive(true);

            seedChooser.ChangeChooserBtn.gameObject.SetActive(false);
            zombieChooser.ChangeChooserBtn.gameObject.SetActive(false);
        }
        else if (type == SeedBankType.SunAndMoonBank)
        {
            seedChooser.gameObject.SetActive(true);
            zombieChooser.gameObject.SetActive(false);

            if (seedChooser.ChangeChooserBtn != null)
                seedChooser.ChangeChooserBtn.gameObject.SetActive(true);
            if (zombieChooser.ChangeChooserBtn != null)
                zombieChooser.ChangeChooserBtn.gameObject.SetActive(true);
        }
    }

    public void ChangeChooser()
    {
        if (seedChooser == null || zombieChooser == null)
        {
            return;
        }

        bool seed = !seedChooser.gameObject.activeSelf;

        seedChooser.gameObject.SetActive(seed);
        zombieChooser.gameObject.SetActive(!seed);
    }

    // =========================================================
    // AUDIO
    // =========================================================

    private void PlayButtonAudio()
    {
        if (
            audioManager == null ||
            gameManager == null ||
            gameManager.AudioConf == null
        )
        {
            return;
        }

        audioManager.PlayEFAudio(
            gameManager.AudioConf.GraveButton,
            transform.position,
            isAll: true
        );
    }

    // =========================================================
    // CHAT
    // =========================================================

    public void OpenChatBtn()
    {
        if (IsChatBoxOpen)
        {
            if (chatInput != null)
            {
                chatInput.SendContent();
            }
        }
        else
        {
            IsChatBoxOpen = true;
        }

        PlayButtonAudio();
    }

    // =========================================================
    // EF
    // =========================================================

    public void ShowLVStartEF()
    {
        LVStartEffectPresentationRegistry.Current?.ShowStart();
    }

    public void StopLVStartEF()
    {
        LVStartEffectPresentationRegistry.Current?.Stop();
    }

    public void ShowBigWaveEF()
    {
        LVStartEffectPresentationRegistry.Current?.ShowBigWave();
    }

    public void ShowFinalWaveEF()
    {
        LVStartEffectPresentationRegistry.Current?.ShowFinalWave();
    }

    // =========================================================
    // SET PANEL
    // =========================================================

    public void ShowSetPanel()
    {
        if (SetPanel != null)
        {
            SetPanel.ShowPanel(true, false);
        }
    }

    public void ShowBattleSetPanel()
    {
        if (SetPanel != null)
        {
            SetPanel.ShowPanel(true, true);
        }
    }

    // =========================================================
    // MULTIPLAYER COMPATIBILIDAD
    // =========================================================

    public void ConnectSuccess()
    {
        MultiplayerUI.Instance?.ConnectSuccess();
    }

    public void ReJoinGame()
    {
        MultiplayerUI.Instance?.ReJoinGame();
    }

    // =========================================================
    // UI BACKGROUND
    // =========================================================

    public void OpenAndFocusUI(bool isBlack = true)
    {
        FocusOverlay?.Open(isBlack);
    }

    public void CloseUI()
    {
        FocusOverlay?.Close();
    }

    // =========================================================
    // BATTLE UI
    // =========================================================

    public void OpenBattleUI()
    {
        battleEntryPresentationOwner?.OpenBattleUI();

        if (QuickChatGroup != null && SetPanel != null)
        {
            QuickChatGroup.SetActive(SetPanel.OpenQuickChat);
        }

        if (BattleUI != null)
        {
            BattleUI.SetActive(true);
        }
    }

    public void CloseBattleUI()
    {
        if (BattleUI != null)
        {
            BattleUI.SetActive(false);
        }
    }

    // =========================================================
    // LAST STAND
    // =========================================================

    public void StartLastStand()
    {
        if (lvManager != null)
        {
            lvManager.StartLastStand();
        }

        PlayButtonAudio();
    }
}
