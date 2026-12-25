using System.Collections;
using System.Collections.Generic;
using System.Linq;
using SaveClass;
using UnityEngine;
using UnityEngine.UI;

public class SetPanel : MonoBehaviour
{
    [System.NonSerialized] private ISeedBankSettingsContext seedBankSettingsContext;
    private IMoreOptionPresentation moreOptionPresentation;
    private ISetPanelView view;

    private Slider MusicSlider => view != null ? view.MusicSlider : null;
    private Slider SoundSlider => view != null ? view.SoundSlider : null;
    private Text ContinueText => view != null ? view.ContinueText : null;
    private Text ContinueText2 => view != null ? view.ContinueText2 : null;
    private GameObject BackMenu => view != null ? view.BackMenu : null;
    private GameObject Restart => view != null ? view.Restart : null;
    private GameObject ClientQuit => view != null ? view.ClientQuit : null;
    private GameObject MoreOption => view != null ? view.MoreOption : null;
    private Image FullScreen => view != null ? view.FullScreen : null;
    private Image X2Speed => view != null ? view.X2Speed : null;

    private Image MaximumPerformanceBt;
    private Text MaximumPerformanceText;

    [Header("Estado")]
    public bool isOpen;
    public int FrameType;
    public bool is1080P = true;
    public bool is2xSpeed;
    public bool isVsync;
    public bool isOpenMapFade;
    public bool isDisFrame;
    public bool OpenQuickChat;

    private bool isFullScreen;
    private int resolutionWidth = 1920;
    private int resolutionHeight = 1080;
    private readonly List<Vector2Int> availableResolutions = new List<Vector2Int>();
    private bool resolutionsInitialized;
    private bool resolutionOptionsForFullscreen;
    private bool resolutionOptionsForMobile;
    private bool isMaxPerformance;
    private int normalQualityLevel = -1;
    private bool QuickChatLimit;

    public bool IsMaxPerformance => isMaxPerformance;
    public int NormalQualityLevel => normalQualityLevel >= 0 ? normalQualityLevel : QualitySettings.GetQualityLevel();
    private bool wasBattle;

    private static readonly WaitForSeconds QuickChatWait =
        new WaitForSeconds(1f);

    private void Awake()
    {
        normalQualityLevel = QualitySettings.GetQualityLevel();
        MonoBehaviour[] descendants = transform.root.GetComponentsInChildren<MonoBehaviour>(true);
        for (int i = 0; i < descendants.Length; i++)
        {
            IMoreOptionPresentation candidate = descendants[i] as IMoreOptionPresentation;
            if (candidate == null)
                continue;

            moreOptionPresentation = candidate;
            break;
        }

        ISetPanelView[] views = GetComponents<MonoBehaviour>()
            .OfType<ISetPanelView>().ToArray();
        if (views.Length != 1)
        {
            Debug.LogError("[SetPanel] Expected exactly one same-object SetPanel view provider.", this);
        }
        else
        {
            view = views[0];
        }

        CreateMaximumPerformanceControl();
    }

    private GameObject AllMoreOptionPage => moreOptionPresentation != null ? moreOptionPresentation.AllMoreOptionPage : null;
    private GameObject MOMainPage => moreOptionPresentation != null ? moreOptionPresentation.MOMainPage : null;
    private GameObject MOHardPage => moreOptionPresentation != null ? moreOptionPresentation.MOHardPage : null;
    private GameObject MOGraphicsPage => moreOptionPresentation != null ? moreOptionPresentation.MOGraphicsPage : null;
    private GameObject MOQuickChatPage => moreOptionPresentation != null ? moreOptionPresentation.MOQuickChatPage : null;
    private GameObject MOStatisticsPage => moreOptionPresentation != null ? moreOptionPresentation.MOStatisticsPage : null;
    private GameObject GrapNoAndroid => moreOptionPresentation != null ? moreOptionPresentation.GrapNoAndroid : null;
    private Text FrameText => moreOptionPresentation != null ? moreOptionPresentation.FrameText : null;
    private Text ResolutionText => moreOptionPresentation != null ? moreOptionPresentation.ResolutionText : null;
    private Image RainFogBt => moreOptionPresentation != null ? moreOptionPresentation.RainFogBt : null;
    private Image VsyncBt => moreOptionPresentation != null ? moreOptionPresentation.VsyncBt : null;
    private Image SunUpBt => moreOptionPresentation != null ? moreOptionPresentation.SunUpBt : null;
    private Image NormalSunBt => moreOptionPresentation != null ? moreOptionPresentation.NormalSunBt : null;
    private Image CdDownBt => moreOptionPresentation != null ? moreOptionPresentation.CdDownBt : null;
    private Image LightningBt => moreOptionPresentation != null ? moreOptionPresentation.LightningBt : null;
    private Image SlowSunBt => moreOptionPresentation != null ? moreOptionPresentation.SlowSunBt : null;
    private Image CardSlectorBt => moreOptionPresentation != null ? moreOptionPresentation.CardSlectorBt : null;
    private Image FrameDisplayBt => moreOptionPresentation != null ? moreOptionPresentation.FrameDisplayBt : null;
    private Image OpenQChatBt => moreOptionPresentation != null ? moreOptionPresentation.OpenQChatBt : null;
    private InputField QuickChat1 => moreOptionPresentation != null ? moreOptionPresentation.QuickChat1 : null;
    private InputField QuickChat2 => moreOptionPresentation != null ? moreOptionPresentation.QuickChat2 : null;
    private InputField QuickChat3 => moreOptionPresentation != null ? moreOptionPresentation.QuickChat3 : null;

    public void SetQuickChatGroupActive(bool active)
    {
        GameObject quickChatPage = MOQuickChatPage;
        if (quickChatPage != null)
            quickChatPage.SetActive(active);
    }

    public bool TryGetQuickChatText(int slot, out string text)
    {
        switch (slot)
        {
            case 1:
                if (QuickChat1 != null)
                {
                    text = QuickChat1.text;
                    return true;
                }
                break;
            case 2:
                if (QuickChat2 != null)
                {
                    text = QuickChat2.text;
                    return true;
                }
                break;
            case 3:
                if (QuickChat3 != null)
                {
                    text = QuickChat3.text;
                    return true;
                }
                break;
        }

        text = null;
        return false;
    }

    public void BindSeedBankSettingsContext(ISeedBankSettingsContext context)
    {
        seedBankSettingsContext = context;
    }

    public void UnbindSeedBankSettingsContext(ISeedBankSettingsContext context)
    {
        if (ReferenceEquals(seedBankSettingsContext, context))
            seedBankSettingsContext = null;
    }

    private void Start()
    {
        if (IsMobileResolutionPlatform())
        {
            if (FullScreen != null)
                FullScreen.gameObject.SetActive(false);
        }

        ApplyStartupResolution();

        RefreshMaximumPerformanceUI();
    }

    public void SyncFullScreenState()
    {
        // Unity handles Alt+Enter in the standalone player. Keep the settings
        // state and its toggle synchronized with that native mode change.
        if (IsMobileResolutionPlatform())
            return;

        bool actualFullScreen = Screen.fullScreen;
        if (isFullScreen == actualFullScreen)
            return;

        isFullScreen = actualFullScreen;
        SetCheck(FullScreen, isFullScreen);
    }

    private void CreateMaximumPerformanceControl()
    {
        if (MOGraphicsPage == null || RainFogBt == null)
            return;

        RectTransform templateRect = RainFogBt.GetComponent<RectTransform>();
        if (templateRect == null)
            return;

        GameObject buttonObject = new GameObject(
            "MaximumPerformanceToggle",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image),
            typeof(Button)
        );

        RectTransform buttonRect = buttonObject.GetComponent<RectTransform>();
        buttonRect.SetParent(MOGraphicsPage.transform, false);
        buttonRect.anchorMin = templateRect.anchorMin;
        buttonRect.anchorMax = templateRect.anchorMax;
        buttonRect.pivot = templateRect.pivot;
        buttonRect.sizeDelta = templateRect.sizeDelta;
        buttonRect.localScale = templateRect.localScale;
        buttonRect.anchoredPosition = templateRect.anchoredPosition +
            new Vector2(
                0f,
                Application.platform == RuntimePlatform.Android ? -52f : -145f
            );

        Image image = buttonObject.GetComponent<Image>();
        image.sprite = RainFogBt.sprite;
        image.color = RainFogBt.color;
        image.type = RainFogBt.type;
        image.preserveAspect = RainFogBt.preserveAspect;
        image.raycastTarget = true;

        Button button = buttonObject.GetComponent<Button>();
        Button templateButton = RainFogBt.GetComponent<Button>();
        if (templateButton != null)
        {
            button.transition = templateButton.transition;
            button.colors = templateButton.colors;
            button.spriteState = templateButton.spriteState;
            button.animationTriggers = templateButton.animationTriggers;
            button.navigation = templateButton.navigation;
        }
        button.targetGraphic = image;
        button.onClick.AddListener(ToggleMaximumPerformance);
        MaximumPerformanceBt = image;

        Text templateText = RainFogBt.GetComponentInChildren<Text>(true);
        if (templateText != null)
        {
            GameObject labelObject = Instantiate(
                templateText.gameObject,
                buttonObject.transform,
                false
            );
            labelObject.name = "MaximumPerformanceLabel";
            MaximumPerformanceText = labelObject.GetComponent<Text>();
            if (MaximumPerformanceText != null)
            {
                MaximumPerformanceText.text = "Máximo rendimiento";
                MaximumPerformanceText.raycastTarget = false;
            }
        }

        buttonObject.transform.SetAsLastSibling();
    }

    private void RefreshMaximumPerformanceUI()
    {
        SetCheck(MaximumPerformanceBt, isMaxPerformance);
        if (MaximumPerformanceText != null)
            MaximumPerformanceText.text = "Máximo rendimiento";
    }

    private void ToggleMaximumPerformance()
    {
        if (!isMaxPerformance)
        {
            normalQualityLevel = QualitySettings.GetQualityLevel();
            isMaxPerformance = true;
            QualitySettings.SetQualityLevel(0, true);
        }
        else
        {
            isMaxPerformance = false;
            int qualityCount = QualitySettings.names != null
                ? QualitySettings.names.Length
                : 0;
            if (qualityCount > 0)
            {
                normalQualityLevel = Mathf.Clamp(
                    normalQualityLevel,
                    0,
                    qualityCount - 1
                );
                QualitySettings.SetQualityLevel(normalQualityLevel, true);
            }
        }

        // Quality changes never alter Screen resolution, render scale or the
        // user's frame-rate/VSync choices.
        QualitySettings.vSyncCount = isVsync ? 1 : 0;
        Application.targetFrameRate = SetFrameType(FrameType);
        PerformanceMode.SetMaximumPerformance(isMaxPerformance);
        RefreshMaximumPerformanceUI();
        PlayButtonSound();

        if (GameManager.Instance != null)
            GameManager.Instance.SaveSetting();
    }

    private void PlayButtonSound()
    {
        if (AudioManager.Instance == null ||
            GameManager.Instance == null ||
            GameManager.Instance.AudioConf == null ||
            GameManager.Instance.AudioConf.ButtonClick == null)
            return;

        AudioManager.Instance.PlayEFAudio(
            GameManager.Instance.AudioConf.ButtonClick,
            transform.position,
            true
        );
    }

    private void SetActive(GameObject obj, bool value)
    {
        if (obj != null)
            obj.SetActive(value);
    }

    private void SetActive(Image image, bool value)
    {
        if (image != null)
            image.gameObject.SetActive(value);
    }

    private void SetCheck(Image image, bool value)
    {
        if (image == null || NormalSprite.Instance == null)
            return;

        image.sprite = value
            ? NormalSprite.Instance.CheckBoxYes
            : NormalSprite.Instance.CheckBox;
    }

    private void SetMorePage(GameObject page)
    {
        SetActive(MOMainPage, page == MOMainPage);
        SetActive(MOHardPage, page == MOHardPage);
        SetActive(MOGraphicsPage, page == MOGraphicsPage);
        SetActive(MOQuickChatPage, page == MOQuickChatPage);
        SetActive(MOStatisticsPage, page == MOStatisticsPage);
    }

    private void SetGameSpeed()
    {
        if (GameManager.Instance == null ||
            GameManager.Instance.isOnline)
            return;

        Time.timeScale = is2xSpeed ? 2f : 1f;
    }

    public void ShowPanel(bool show, bool battle)
    {
        isOpen = show;

        if (GameManager.Instance == null)
        {
            if (!show)
                gameObject.SetActive(false);
            return;
        }

        if (show)
            wasBattle = battle;

        PlayButtonSound();

        if (!show)
        {
            GameManager.Instance.SaveSetting();

            if (!GameManager.Instance.isOnline)
            {
                SetGameSpeed();

                if (wasBattle && AudioManager.Instance != null)
                    AudioManager.Instance.ResumeBgAudio();
            }

            SetActive(AllMoreOptionPage, false);
            gameObject.SetActive(false);
            return;
        }

        gameObject.SetActive(true);

        if (battle)
        {
            if (!GameManager.Instance.isOnline)
            {
                Time.timeScale = 0f;
                if (AudioManager.Instance != null)
                    AudioManager.Instance.StopBgAudio();

                if (AudioManager.Instance != null &&
                    GameManager.Instance.AudioConf != null &&
                    GameManager.Instance.AudioConf.Pause != null)
                {
                    AudioManager.Instance.PlayEFAudio(
                        GameManager.Instance.AudioConf.Pause,
                        transform.position,
                        true
                    );
                }
            }

            SetActive(X2Speed, !GameManager.Instance.isOnline);

            SetCheck(X2Speed, is2xSpeed);

            if (GameManager.Instance.isClient)
            {
                SetActive(ClientQuit, true);
                SetActive(BackMenu, false);
                SetActive(Restart, false);
            }
            else
            {
                SetActive(ClientQuit, false);
                SetActive(BackMenu, true);

                SetActive(
                    Restart,
                    LV.Instance != null && LV.Instance.CurrLVType != LVType.PvP
                );
            }

            SetActive(MoreOption, false);

            if (ContinueText != null) ContinueText.text = "Continuar";
            if (ContinueText2 != null) ContinueText2.text = "Continuar";
        }
        else
        {
            SetActive(X2Speed, false);
            SetActive(BackMenu, false);
            SetActive(MoreOption, true);
            SetActive(Restart, false);
            SetActive(ClientQuit, false);

            if (ContinueText != null) ContinueText.text = "Aceptar";
            if (ContinueText2 != null) ContinueText2.text = "Aceptar";

            if (!GameManager.Instance.isOnline)
                SetGameSpeed();
        }
    }

    public void LvReset()
    {
        is2xSpeed = false;
        Time.timeScale = 1f;
        SetCheck(X2Speed, false);
    }

    public void VolumeChange()
    {
        if (AudioManager.Instance == null ||
            SoundSlider == null ||
            MusicSlider == null)
            return;

        AudioManager.Instance.SetVolume(
            SoundSlider.value,
            MusicSlider.value
        );
    }

    public void SaveInit(SettingSave save)
    {
        if (save == null)
            return;

        float bgmVolume = float.IsNaN(save.bgmVolume) || float.IsInfinity(save.bgmVolume)
            ? 1f
            : Mathf.Clamp01(save.bgmVolume);
        float soundVolume = float.IsNaN(save.soundVolume) || float.IsInfinity(save.soundVolume)
            ? 1f
            : Mathf.Clamp01(save.soundVolume);

        if (MusicSlider != null)
            MusicSlider.value = bgmVolume;
        if (SoundSlider != null)
            SoundSlider.value = soundVolume;

        if (AudioManager.Instance != null)
            AudioManager.Instance.SetVolume(soundVolume, bgmVolume);

        isFullScreen = save.isFullScreen;
        is1080P = save.isF1080P;
        resolutionWidth = save.resolutionWidth > 0 ? save.resolutionWidth : (is1080P ? 1920 : 1280);
        resolutionHeight = save.resolutionHeight > 0 ? save.resolutionHeight : (is1080P ? 1080 : 720);
        isVsync = save.isVsync;
        FrameType = save.FrameType;
        isDisFrame = save.isDisFrame;
        isMaxPerformance = save.isMaxPerformance;

        int qualityCount = QualitySettings.names != null
            ? QualitySettings.names.Length
            : 0;
        if (qualityCount > 0)
        {
            normalQualityLevel = Mathf.Clamp(
                save.normalQualityLevel,
                0,
                qualityCount - 1
            );
            QualitySettings.SetQualityLevel(
                isMaxPerformance ? 0 : normalQualityLevel,
                true
            );
        }
        else
        {
            normalQualityLevel = QualitySettings.GetQualityLevel();
        }

        PerformanceMode.SetMaximumPerformance(isMaxPerformance);

        if (SkyManager.Instance != null)
            SkyManager.Instance.isRainFog = save.isRainFog;
        if (seedBankSettingsContext != null)
            seedBankSettingsContext.CardSelector = save.isCardSelector;

        SetCheck(FullScreen, isFullScreen);
        SetCheck(VsyncBt, isVsync);
        RefreshMaximumPerformanceUI();
        SetCheck(RainFogBt, SkyManager.Instance != null && SkyManager.Instance.isRainFog);
        SetCheck(FrameDisplayBt, isDisFrame);
        SetCheck(CardSlectorBt, seedBankSettingsContext != null && seedBankSettingsContext.CardSelector);

        QualitySettings.vSyncCount = isVsync ? 1 : 0;
        Application.targetFrameRate = SetFrameType(FrameType);

        if (IsMobileResolutionPlatform() || (GameManager.Instance != null && !GameManager.Instance.isAndroid))
            ApplyResolution();

        if (UIManager.Instance != null)
            UIManager.Instance.SetFrameDisplayVisible(isDisFrame);
    }

    private int SetFrameType(int frameType)
    {
        int fps;

        switch (frameType)
        {
            case 0:
                fps = 60;
                break;

            case 1:
                fps = 120;
                break;

            case 2:
                fps = 160;
                break;

            case 3:
                fps = 320;
                break;

            case 4:
                fps = -1;
                break;

            case 5:
                fps = 30;
                break;

            default:
                FrameType = 0;
                fps = 60;
                break;
        }

        if (FrameText != null)
        {
            FrameText.text =
                fps == -1
                    ? "Sin límite"
                    : fps.ToString();
        }

        return fps;
    }

    public void RestartScene()
    {
        if (GameManager.Instance == null ||
            GameManager.Instance.isClient ||
            UIManager.Instance == null ||
            UIManager.Instance.ConfirmPanelPresentation == null ||
            LVManager.Instance == null)
            return;

        UIManager.Instance.ConfirmPanelPresentation.InitEvent(
            () =>
            {
                Time.timeScale = 1f;

                PlayButtonSound();

                if (LVManager.Instance != null)
                    LVManager.Instance.ReStartGame();
                CloseSetPanel();
            },
            "¿Reiniciar este nivel?",
            "¿Seguro que quieres reiniciar este nivel?",
            "",
            transform
        );
    }

    public void BackMainScene()
    {
        if (GameManager.Instance == null ||
            GameManager.Instance.isClient ||
            UIManager.Instance == null ||
            UIManager.Instance.ConfirmPanelPresentation == null ||
            LVManager.Instance == null)
            return;

        string warn = "";

        if (LVManager.Instance.GameIsStart)
            warn = "*Esta versión no puede guardar el progreso actual*";

        UIManager.Instance.ConfirmPanelPresentation.InitEvent(
            () =>
            {
                Time.timeScale = 1f;

                PlayButtonSound();

                if (LVManager.Instance != null)
                    LVManager.Instance.QuitBattleGame();
                CloseSetPanel();
            },
            "¿Volver al menú principal?",
            "¿Seguro que quieres volver al menú principal?",
            warn,
            transform
        );
    }

    public void DoClientQuit()
    {
        if (GameManager.Instance == null ||
            !GameManager.Instance.isClient ||
            OnlineNetworkClient.Instance == null)
            return;

        OnlineNetworkClient.Instance.CloseClient();
        CloseSetPanel();
    }

    private void InitMoreOption()
    {
        SetMorePage(MOMainPage);
        if (StatsManager.Instance != null)
            StatsManager.Instance.CloseViwer();
    }

    public void QuickChat1Btn()
    {
        SendQuickChat(1);
    }

    public void QuickChat2Btn()
    {
        SendQuickChat(2);
    }

    public void QuickChat3Btn()
    {
        SendQuickChat(3);
    }

    public void SendQuickChat(int num)
    {
        if (!QuickChatLimit)
        {
            string text = "";

            switch (num)
            {
                case 1:
                    text = QuickChat1 != null ? QuickChat1.text : "";
                    break;

                case 2:
                    text = QuickChat2 != null ? QuickChat2.text : "";
                    break;

                case 3:
                    text = QuickChat3 != null ? QuickChat3.text : "";
                    break;

                default:
                    return;
            }

            if (!string.IsNullOrEmpty(text) &&
                ChatInput.Instance != null)
            {
                StartCoroutine(WaitLimit());

                ChatInput.Instance.SendMessageToAll(
                    text,
                    true
                );
            }
        }

        PlayButtonSound();
    }

    private IEnumerator WaitLimit()
    {
        QuickChatLimit = true;

        yield return QuickChatWait;

        QuickChatLimit = false;
    }

    public void OpenMoreOption()
    {
        if (AllMoreOptionPage == null)
            return;

        AllMoreOptionPage.SetActive(true);
        InitMoreOption();
        PlayButtonSound();
    }

    public void MoreOptionBack()
    {
        if (MOMainPage != null && MOMainPage.activeSelf)
        {
            if (GameManager.Instance != null)
                GameManager.Instance.SaveUserInfo();
            SetActive(AllMoreOptionPage, false);
        }
        else
        {
            InitMoreOption();
        }

        PlayButtonSound();
    }

    public void OpenQuickChatPage()
    {
        SetMorePage(MOQuickChatPage);
        PlayButtonSound();
    }

    public void OpenStatisticsPage()
    {
        SetMorePage(MOStatisticsPage);
        if (StatsManager.Instance != null)
            StatsManager.Instance.LoadStats();
        PlayButtonSound();
    }

    public void OpenHardPage()
    {
        SetMorePage(MOHardPage);
        PlayButtonSound();
    }

    public void OpenGraphicsPage()
    {
        SetMorePage(MOGraphicsPage);
        PlayButtonSound();
    }

    public void MoreOptionRead(
        List<bool> bools,
        bool openQuickChat,
        List<string> chats)
    {
        if (bools == null) bools = new List<bool>();
        if (chats == null) chats = new List<string>();

        IGlobalLightContext globalLightContext = GlobalLightContextRegistry.Current;
        if (bools.Count > 0 && globalLightContext != null)
            globalLightContext.LightingNotDark = bools[0];

        if (bools.Count > 1 && seedBankSettingsContext != null)
            seedBankSettingsContext.IsCooldownDown = bools[1];

        if (bools.Count > 2 && PlayerManager.Instance != null)
            PlayerManager.Instance.NormalSunUp = bools[2];

        if (bools.Count > 3 && PlayerManager.Instance != null)
            PlayerManager.Instance.GetSunUp = bools[3];

        if (bools.Count > 4 && SkyManager.Instance != null)
            SkyManager.Instance.SlowSunAutoCollect = bools[4];

        SetCheck(CdDownBt, seedBankSettingsContext != null && seedBankSettingsContext.IsCooldownDown);
        SetCheck(LightningBt, globalLightContext != null && globalLightContext.LightingNotDark);
        SetCheck(NormalSunBt, PlayerManager.Instance != null && PlayerManager.Instance.NormalSunUp);
        SetCheck(SunUpBt, PlayerManager.Instance != null && PlayerManager.Instance.GetSunUp);
        SetCheck(SlowSunBt, SkyManager.Instance != null && SkyManager.Instance.SlowSunAutoCollect);

        OpenQuickChat = openQuickChat;
        SetCheck(OpenQChatBt, OpenQuickChat);

        if (chats.Count > 0 && QuickChat1 != null)
            QuickChat1.text = chats[0];
        if (chats.Count > 1 && QuickChat2 != null)
            QuickChat2.text = chats[1];
        if (chats.Count > 2 && QuickChat3 != null)
            QuickChat3.text = chats[2];
    }

    public void CDDownBtn()
    {
        if (seedBankSettingsContext == null)
            return;

        seedBankSettingsContext.IsCooldownDown = !seedBankSettingsContext.IsCooldownDown;
        SetCheck(CdDownBt, seedBankSettingsContext.IsCooldownDown);
        PlayButtonSound();
    }

    public void LightningBtn()
    {
        IGlobalLightContext globalLightContext = GlobalLightContextRegistry.Current;
        if (globalLightContext == null)
            return;

        globalLightContext.LightingNotDark = !globalLightContext.LightingNotDark;
        SetCheck(LightningBt, globalLightContext.LightingNotDark);
        PlayButtonSound();
    }

    public void NormalSunBtn()
    {
        if (PlayerManager.Instance == null)
            return;

        PlayerManager.Instance.NormalSunUp = !PlayerManager.Instance.NormalSunUp;
        SetCheck(NormalSunBt, PlayerManager.Instance.NormalSunUp);
        PlayButtonSound();
    }

    public void SunUpBtn()
    {
        if (PlayerManager.Instance == null)
            return;

        PlayerManager.Instance.GetSunUp = !PlayerManager.Instance.GetSunUp;
        SetCheck(SunUpBt, PlayerManager.Instance.GetSunUp);
        PlayButtonSound();
    }

    public void SlowSunBtn()
    {
        if (SkyManager.Instance == null)
            return;

        SkyManager.Instance.SlowSunAutoCollect = !SkyManager.Instance.SlowSunAutoCollect;
        SetCheck(SlowSunBt, SkyManager.Instance.SlowSunAutoCollect);
        PlayButtonSound();
    }

    public void RainFogBtn()
    {
        if (SkyManager.Instance == null)
            return;

        SkyManager.Instance.isRainFog = !SkyManager.Instance.isRainFog;
        SetCheck(RainFogBt, SkyManager.Instance.isRainFog);
        PlayButtonSound();
    }

    public void VsyncBtn()
    {
        isVsync = !isVsync;

        QualitySettings.vSyncCount =
            isVsync ? 1 : 0;

        SetCheck(VsyncBt, isVsync);

        PlayButtonSound();
    }

    public void FrameUpBtn()
    {
        ChangeFrame(1);
    }

    public void FrameDownBtn()
    {
        ChangeFrame(-1);
    }

    private void ChangeFrame(int amount)
    {
        FrameType += amount;

        if (FrameType > 5)
            FrameType = 0;

        if (FrameType < 0)
            FrameType = 5;

        Application.targetFrameRate =
            SetFrameType(FrameType);

        PlayButtonSound();
    }

    public void ResolutionUpBtn()
    {
        ChangeResolution(1);
    }

    public void ResolutionDownBtn()
    {
        ChangeResolution(-1);
    }

    private void ChangeResolution(int direction)
    {
        EnsureResolutionOptions();
        if (availableResolutions.Count == 0)
            return;

        int currentIndex = FindResolutionIndex(resolutionWidth, resolutionHeight);
        if (currentIndex < 0)
            currentIndex = FindClosestResolutionIndex(resolutionWidth, resolutionHeight);

        currentIndex = (currentIndex + direction + availableResolutions.Count) % availableResolutions.Count;
        Vector2Int selected = availableResolutions[currentIndex];
        resolutionWidth = selected.x;
        resolutionHeight = selected.y;
        is1080P = resolutionWidth == 1920 && resolutionHeight == 1080;

        if (IsMobileResolutionPlatform() || (GameManager.Instance != null && !GameManager.Instance.isAndroid))
            ApplyResolution();

        if (GameManager.Instance != null)
            GameManager.Instance.SaveSetting();

        PlayButtonSound();
    }

    private void EnsureResolutionOptions()
    {
        bool mobile = IsMobileResolutionPlatform();
        if (resolutionsInitialized &&
            resolutionOptionsForFullscreen == isFullScreen &&
            resolutionOptionsForMobile == mobile)
            return;

        resolutionsInitialized = true;
        resolutionOptionsForFullscreen = isFullScreen;
        resolutionOptionsForMobile = mobile;
        availableResolutions.Clear();

        if (mobile)
        {
            MobileDisplayResolution.AppendOptions(availableResolutions);
            return;
        }

        Resolution[] supported = Screen.resolutions;
        if (supported != null)
        {
            for (int i = 0; i < supported.Length; i++)
                AddResolution(supported[i].width, supported[i].height);
        }

        AddResolution(Screen.currentResolution.width, Screen.currentResolution.height);

        if (!isFullScreen)
        {
            // Common 4:3, 16:10, 16:9 and ultrawide window sizes. The desktop
            // bounds check in AddResolution keeps only sizes that can fit.
            AddResolution(800, 600);
            AddResolution(1024, 768);
            AddResolution(1280, 720);
            AddResolution(1280, 800);
            AddResolution(1366, 768);
            AddResolution(1440, 900);
            AddResolution(1600, 900);
            AddResolution(1680, 1050);
            AddResolution(1920, 1080);
            AddResolution(2560, 1080);
            AddResolution(2560, 1440);
            AddResolution(3440, 1440);
            AddResolution(3840, 2160);
        }

        if (availableResolutions.Count == 0)
        {
            AddResolution(1280, 720);
            AddResolution(1366, 768);
            AddResolution(1600, 900);
            AddResolution(1920, 1080);
        }

        availableResolutions.Sort((left, right) =>
        {
            int widthOrder = left.x.CompareTo(right.x);
            return widthOrder != 0 ? widthOrder : left.y.CompareTo(right.y);
        });
    }

    private void AddResolution(int width, int height)
    {
        if (width < 800 || height < 600)
            return;

        // A window cannot be larger than the current desktop work area. Keep
        // fullscreen modes unrestricted, but avoid offering oversized window
        // dimensions that Windows would silently clamp or clip.
        if (!isFullScreen &&
            (width > Screen.currentResolution.width || height > Screen.currentResolution.height))
            return;

        for (int i = 0; i < availableResolutions.Count; i++)
        {
            if (availableResolutions[i].x == width && availableResolutions[i].y == height)
                return;
        }

        availableResolutions.Add(new Vector2Int(width, height));
    }

    private int FindResolutionIndex(int width, int height)
    {
        for (int i = 0; i < availableResolutions.Count; i++)
        {
            if (availableResolutions[i].x == width && availableResolutions[i].y == height)
                return i;
        }

        return -1;
    }

    private int FindClosestResolutionIndex(int width, int height)
    {
        int bestIndex = 0;
        long bestDistance = long.MaxValue;
        for (int i = 0; i < availableResolutions.Count; i++)
        {
            long distance = System.Math.Abs((long)availableResolutions[i].x - width) +
                System.Math.Abs((long)availableResolutions[i].y - height);
            if (distance < bestDistance)
            {
                bestDistance = distance;
                bestIndex = i;
            }
        }

        return bestIndex;
    }

    private void ApplyResolution()
    {
        EnsureResolutionOptions();

        if (IsMobileResolutionPlatform() && (resolutionWidth <= 0 || resolutionHeight <= 0))
        {
            resolutionWidth = MobileDisplayResolution.ReferenceWidth;
            resolutionHeight = MobileDisplayResolution.ReferenceHeight;
        }

        if (availableResolutions.Count > 0 && FindResolutionIndex(resolutionWidth, resolutionHeight) < 0)
        {
            Vector2Int fallback = availableResolutions[FindClosestResolutionIndex(resolutionWidth, resolutionHeight)];
            resolutionWidth = fallback.x;
            resolutionHeight = fallback.y;
        }

        int width = resolutionWidth > 0 ? resolutionWidth : 1920;
        int height = resolutionHeight > 0 ? resolutionHeight : 1080;
        is1080P = width == 1920 && height == 1080;

        if (IsMobileResolutionPlatform())
        {
            if (!MobileDisplayResolution.TryApply(width, height, out string error))
                Debug.LogError("[SetPanel] " + error, this);

            if (ResolutionText != null)
                ResolutionText.text = MobileDisplayResolution.FormatLabel(
                    MobileDisplayResolution.GetRenderScale(width, height));
            return;
        }

        Screen.SetResolution(
            width,
            height,
            isFullScreen ? FullScreenMode.ExclusiveFullScreen : FullScreenMode.Windowed
        );

        if (ResolutionText != null)
        {
            ResolutionText.text = width + " × " + height;
        }
    }

    public int ResolutionWidth => resolutionWidth;
    public int ResolutionHeight => resolutionHeight;

    public void ApplyStartupResolution()
    {
        ApplyResolution();
    }

    public void FrameDisplayBtn()
    {
        isDisFrame = !isDisFrame;
        if (UIManager.Instance != null)
            UIManager.Instance.SetFrameDisplayVisible(isDisFrame);
        SetCheck(FrameDisplayBt, isDisFrame);
        PlayButtonSound();
    }

    public void CardSlectorBtn()
    {
        if (seedBankSettingsContext == null)
            return;

        seedBankSettingsContext.CardSelector = !seedBankSettingsContext.CardSelector;
        SetCheck(CardSlectorBt, seedBankSettingsContext.CardSelector);
        PlayButtonSound();
    }

    public void OpenQuickChatBtn()
    {
        OpenQuickChat = !OpenQuickChat;

        SetCheck(
            OpenQChatBt,
            OpenQuickChat
        );

        PlayButtonSound();
    }

    public void CloseSetPanel()
    {
        ShowPanel(false, wasBattle);
    }

    public void FullScreenButton()
    {
        if (IsMobileResolutionPlatform())
            return;

        isFullScreen = !Screen.fullScreen;

        SetCheck(
            FullScreen,
            isFullScreen
        );

        ApplyResolution();

        PlayButtonSound();
    }

    private static bool IsMobileResolutionPlatform()
    {
        return Application.isMobilePlatform ||
               (GameManager.Instance != null && GameManager.Instance.isAndroid);
    }

    public void XSpeedButton()
    {
        if (GameManager.Instance == null || GameManager.Instance.isOnline)
            return;

        is2xSpeed = !is2xSpeed;

        SetCheck(
            X2Speed,
            is2xSpeed
        );

        PlayButtonSound();
    }
}
