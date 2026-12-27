using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public partial class SetPanel
    {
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

    private int SetFrameType(int frameType)
    {
        FrameRateOption option = FrameRateCatalog.Resolve(frameType);
        FrameType = option.FrameType;
        if (FrameText != null)
            FrameText.text = option.Label;

        return option.TargetFrameRate;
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

        if (!DisplayResolutionOptionsCatalog.TryCycle(
            availableResolutions,
            resolutionWidth,
            resolutionHeight,
            direction,
            out Vector2Int selected))
            return;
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
        DisplayResolutionOptionsCatalog.Build(
            availableResolutions,
            mobile,
            isFullScreen,
            Screen.resolutions,
            new Vector2Int(Screen.currentResolution.width, Screen.currentResolution.height),
            Screen.currentResolution.width,
            Screen.currentResolution.height);
    }

    private void ApplyResolution()
    {
        EnsureResolutionOptions();

        if (IsMobileResolutionPlatform() && (resolutionWidth <= 0 || resolutionHeight <= 0))
        {
            resolutionWidth = MobileDisplayResolution.ReferenceWidth;
            resolutionHeight = MobileDisplayResolution.ReferenceHeight;
        }

        if (availableResolutions.Count > 0 &&
            DisplayResolutionOptionsCatalog.FindIndex(availableResolutions, resolutionWidth, resolutionHeight) < 0)
        {
            int closestIndex = DisplayResolutionOptionsCatalog.FindClosestIndex(
                availableResolutions, resolutionWidth, resolutionHeight);
            Vector2Int fallback = availableResolutions[closestIndex];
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
        public int ResolutionWidth => resolutionWidth;
        public int ResolutionHeight => resolutionHeight;
}
