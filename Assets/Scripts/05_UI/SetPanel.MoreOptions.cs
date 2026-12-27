using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public partial class SetPanel
    {
    private void SetMorePage(GameObject page)
    {
        SetActive(MOMainPage, page == MOMainPage);
        SetActive(MOHardPage, page == MOHardPage);
        SetActive(MOGraphicsPage, page == MOGraphicsPage);
        SetActive(MOQuickChatPage, page == MOQuickChatPage);
        SetActive(MOStatisticsPage, page == MOStatisticsPage);
    }
    private void InitMoreOption()
    {
        SetMorePage(MOMainPage);
        if (StatsManager.Instance != null)
            StatsManager.Instance.CloseViwer();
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
    public void CardSlectorBtn()
        {
            if (seedBankSettingsContext == null)
                return;

            seedBankSettingsContext.CardSelector = !seedBankSettingsContext.CardSelector;
            SetCheck(CardSlectorBt, seedBankSettingsContext.CardSelector);
            PlayButtonSound();
        }
    private GameObject AllMoreOptionPage => moreOptionPresentation != null ? moreOptionPresentation.AllMoreOptionPage : null;
}
