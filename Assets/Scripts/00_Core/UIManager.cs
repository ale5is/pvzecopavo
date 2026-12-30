using System.Collections;
using System.Linq;
using UnityEngine;

public partial class UIManager : MonoBehaviour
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
    private IFadeEffectPresentation fadeEffectPresentationOwner;
    private IOutChatMessagePresentation outChatMessagePresentationOwner;
    private IChatTextHistoryPresentation chatTextHistoryPresentationOwner;
    public ILogPanelPresentation LogPanel => logPanelPresentationOwner;
    public IConfirmPanelPresentation ConfirmPanelPresentation => confirmPanelPresentationOwner;
    public IOverPanelPresentation OverPanelPresentation => overPanelPresentationOwner;
    public IFadeEffectPresentation FadeEffectPresentation => fadeEffectPresentationOwner;
    public IOutChatMessagePresentation OutChatMessagePresentation => outChatMessagePresentationOwner;
    public IChatTextHistoryPresentation ChatTextHistoryPresentation => chatTextHistoryPresentationOwner;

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
                    chatInput.HideInputField();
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
        ResolveLogPanelPresentation();
        ResolveConfirmPanelPresentation();
        ResolveOverPanelPresentation();
        ResolveFadeEffectPresentation();
        ResolveOutChatMessagePresentation();
        ResolveChatTextHistoryPresentation();
        if (SetPanel != null)
            SetPanel.BindSeedBankSettingsContext(SeedBankSettingsContextRegistry.Current);
    }


    public void SetFrameDisplayVisible(bool visible)
    {
        frameDisplayVisibilityOwner?.SetVisible(visible);
    }


    private void Start()
    {
        // SetPanel may remain under an inactive settings root, so its Start
        // callback is not guaranteed to run. Apply the persisted/default
        // visibility through the always-active UI owner during startup.
        SetFrameDisplayVisible(SetPanel == null || SetPanel.isDisFrame);

        // SetPanel can live under an inactive settings root, so its own Start
        // callback is not guaranteed to run during application startup.
        // Apply the desktop resolution from the always-active UI owner instead.
        SetPanel?.ApplyStartupResolution();
        bool showFrameDisplay = SetPanel == null || SetPanel.isDisFrame;
        SetFrameDisplayVisible(showFrameDisplay);
        Debug.Log("[UIManager] FPS/CPU/RAM overlay startup visible=" + showFrameDisplay +
            "; adapterResolved=" + (frameDisplayVisibilityOwner != null));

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
        // SetPanel can be under an inactive settings root, but Alt+Enter is a
        // player-level action and must still be reflected in saved UI state.
        SetPanel?.SyncFullScreenState();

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
        logPanelPresentationOwner = null;
        confirmPanelPresentationOwner = null;
        overPanelPresentationOwner = null;
        fadeEffectPresentationOwner = null;
        outChatMessagePresentationOwner = null;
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
