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
    private ChatInput chatInput => ChatInput.Instance;
    private AudioManager audioManager => AudioManager.Instance;
    private IChooserPresentation chooserPresentationOwner;
    public IChooserPresentation ChooserPresentation => chooserPresentationOwner;
    private IBattlePlayerRosterPresentation battlePlayerRosterPresentationOwner;
    public IBattlePlayerRosterPresentation BattlePlayerRosterPresentation => battlePlayerRosterPresentationOwner;
    private IMultiplayerCodePresentation multiplayerCodePresentationOwner;
    public IMultiplayerCodePresentation MultiplayerCodePresentation => multiplayerCodePresentationOwner;
    private IBattleEntryPresentation battleEntryPresentationOwner;
    private IOpenChatButtonPresentation openChatButtonPresentationOwner;
    private SetPanel setPanelOwner;
    public SetPanel SetPanel => setPanelOwner;
    private IFrameDisplayVisibility frameDisplayVisibilityOwner;
    private ILVStartEffectPresentation lvStartEffectPresentationOwner;
    public bool HasLastStandButton => battleEntryPresentationOwner != null && battleEntryPresentationOwner.HasLastStandButton;

    [Header("UI Principal")]
    private IUIFocusOverlay focusOverlayOwner;
    private IUIFocusOverlay FocusOverlay => focusOverlayOwner;
    private ILogPanelPresentation logPanelPresentationOwner;
    private IConfirmPanelPresentation confirmPanelPresentationOwner;
    private IOverPanelPresentation overPanelPresentationOwner;
    private IOutChatMessagePresentation outChatMessagePresentationOwner;
    private IChatTextHistoryPresentation chatTextHistoryPresentationOwner;
    public ILogPanelPresentation LogPanel => LogPanelPresentationRegistry.Current;
    public IConfirmPanelPresentation ConfirmPanelPresentation => ConfirmPanelPresentationRegistry.Current;
    public IOverPanelPresentation OverPanelPresentation => OverPanelPresentationRegistry.Current;

    [Header("Battle UI")]

    [Header("Chat")]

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
                if (chatInput != null)
                    chatInput.FocusInputField();
            }
            else
            {
                if (chatInput != null)
                {
                    chatInput.ClearInput();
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
        ResolveSetPanel();
        ResolveFrameDisplayVisibility();
        ResolveLVStartEffectPresentation();
        ResolveBattlePlayerRosterPresentation();
        ResolveMultiplayerCodePresentation();
        ResolveFocusOverlay();
        IChooserPresentation[] chooserPresentations = GetComponentsInChildren<MonoBehaviour>(true)
            .OfType<IChooserPresentation>().ToArray();
        if (chooserPresentations.Length > 1)
        {
            Debug.LogError("[UIManager] Expected exactly one chooser presentation provider in the Canvas hierarchy.", this);
        }
        else if (chooserPresentations.Length == 1)
        {
            chooserPresentationOwner = chooserPresentations[0];
        }
        ResolveBattleEntryPresentation();
        ResolveOpenChatButtonPresentation();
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

    private void ResolveSetPanel()
    {
        SetPanel[] panels = GetComponentsInChildren<SetPanel>(true);
        if (panels.Length != 1)
        {
            Debug.LogError("[UIManager] Expected exactly one SetPanel controller in the Canvas hierarchy.", this);
        }
        else
        {
            setPanelOwner = panels[0];
        }
    }

    private void ResolveFrameDisplayVisibility()
    {
        IFrameDisplayVisibility[] providers = GetComponentsInChildren<MonoBehaviour>(true)
            .OfType<IFrameDisplayVisibility>().ToArray();
        if (providers.Length != 1)
        {
            Debug.LogError("[UIManager] Expected exactly one FPS display visibility provider in the Canvas hierarchy.", this);
        }
        else
        {
            frameDisplayVisibilityOwner = providers[0];
        }
    }

    public void SetFrameDisplayVisible(bool visible)
    {
        frameDisplayVisibilityOwner?.SetVisible(visible);
    }

    private void ResolveLVStartEffectPresentation()
    {
        ILVStartEffectPresentation[] providers = GetComponentsInChildren<MonoBehaviour>(true)
            .OfType<ILVStartEffectPresentation>()
            .Where(provider => provider is Behaviour behaviour && behaviour.isActiveAndEnabled).ToArray();
        if (providers.Length != 1)
        {
            Debug.LogError("[UIManager] Expected exactly one LVStartEF presentation provider in the Canvas hierarchy.", this);
        }
        else
        {
            lvStartEffectPresentationOwner = providers[0];
        }
    }

    private void ResolveBattlePlayerRosterPresentation()
    {
        IBattlePlayerRosterPresentation[] providers = GetComponentsInChildren<MonoBehaviour>(true)
            .OfType<IBattlePlayerRosterPresentation>()
            .Where(provider => provider is Behaviour behaviour && behaviour.isActiveAndEnabled).ToArray();
        if (providers.Length != 1)
        {
            Debug.LogError("[UIManager] Expected exactly one battle-player-roster presentation provider in the Canvas hierarchy.", this);
        }
        else
        {
            battlePlayerRosterPresentationOwner = providers[0];
        }
    }

    private void ResolveMultiplayerCodePresentation()
    {
        IMultiplayerCodePresentation[] providers = GetComponentsInChildren<MonoBehaviour>(true)
            .OfType<IMultiplayerCodePresentation>()
            .Where(provider => provider is Behaviour behaviour && behaviour.isActiveAndEnabled).ToArray();
        if (providers.Length != 1)
        {
            Debug.LogError("[UIManager] Expected exactly one Relay-code presentation provider in the Canvas hierarchy.", this);
        }
        else
        {
            multiplayerCodePresentationOwner = providers[0];
        }
    }

    private void ResolveFocusOverlay()
    {
        IUIFocusOverlay[] focusOverlays = GetComponentsInChildren<MonoBehaviour>(true)
            .OfType<IUIFocusOverlay>().ToArray();
        if (focusOverlays.Length != 1)
        {
            Debug.LogError("[UIManager] Expected exactly one focus-overlay presentation provider in the Canvas hierarchy.", this);
        }
        else
        {
            focusOverlayOwner = focusOverlays[0];
        }
    }

    private void ResolveBattleEntryPresentation()
    {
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
    }

    private void ResolveOpenChatButtonPresentation()
    {
        IOpenChatButtonPresentation[] providers = GetComponentsInChildren<MonoBehaviour>(true)
            .OfType<IOpenChatButtonPresentation>().ToArray();
        if (providers.Length != 1)
        {
            Debug.LogError("[UIManager] Expected exactly one OpenChatButton presentation provider in the Canvas hierarchy.", this);
        }
        else
        {
            openChatButtonPresentationOwner = providers[0];
        }
    }

    private void Start()
    {
        openChatButtonPresentationOwner?.SetVisible(gameManager != null && gameManager.isAndroid);

        SetLastStandButtonActive(false);

        StartCoroutine(InitializeBattleUIOnSceneStart());
    }

    private IEnumerator InitializeBattleUIOnSceneStart()
    {
        if (battleEntryPresentationOwner == null)
        {
            yield break;
        }

        battleEntryPresentationOwner.SetBattleRootScale(Vector3.zero);
        battleEntryPresentationOwner.SetBattleRootActive(true);

        yield return null;
        yield return null;

        battleEntryPresentationOwner.SetBattleRootScale(Vector3.one);
        battleEntryPresentationOwner.SetBattleRootActive(false);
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
        focusOverlayOwner = null;
        chooserPresentationOwner = null;
        battlePlayerRosterPresentationOwner = null;
        multiplayerCodePresentationOwner = null;
        battleEntryPresentationOwner = null;
        openChatButtonPresentationOwner = null;
        setPanelOwner = null;
        frameDisplayVisibilityOwner = null;
        lvStartEffectPresentationOwner = null;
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
        chooserPresentationOwner?.SetChooserType(type);
    }

    public void ChangeChooser()
    {
        chooserPresentationOwner?.ChangeChooser();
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
        lvStartEffectPresentationOwner?.ShowStart();
    }

    public void StopLVStartEF()
    {
        lvStartEffectPresentationOwner?.Stop();
    }

    public void ShowBigWaveEF()
    {
        lvStartEffectPresentationOwner?.ShowBigWave();
    }

    public void ShowFinalWaveEF()
    {
        lvStartEffectPresentationOwner?.ShowFinalWave();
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

        if (SetPanel != null)
        {
            SetPanel.SetQuickChatGroupActive(SetPanel.OpenQuickChat);
        }

        SetBattleRootActive(true);
    }

    public void CloseBattleUI()
    {
        SetBattleRootActive(false);
    }

    public void SetBattleRootActive(bool active)
    {
        battleEntryPresentationOwner?.SetBattleRootActive(active);
    }

    public void SetBattleRootScale(Vector3 scale)
    {
        battleEntryPresentationOwner?.SetBattleRootScale(scale);
    }

    public void SetLastStandButtonActive(bool active)
    {
        battleEntryPresentationOwner?.SetLastStandButtonActive(active);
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
