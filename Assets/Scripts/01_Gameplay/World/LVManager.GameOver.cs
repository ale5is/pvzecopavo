using System;
using System.Collections;
using System.Collections.Generic;
using SocketSave;
using StartScene;
using UnityEngine;
using UnityEngine.Events;

    public partial class LVManager
{
    private bool isPresentingAward;
    private int awardPresentationVersion;

    public void CancelAwardPresentation()
    {
        awardPresentationVersion++;
        isPresentingAward = false;
    }

    public void ZombieGameOver(Vector2 overPos)
    {
        if (LvDontFail || GameManager.Instance == null)
            return;

        if (GameManager.Instance.isServer &&
            OnlineNetworkServer.Instance != null)
        {
            OnlineNetworkServer.Instance.GameOver(
                new GameOver
                {
                    pos = overPos
                }
            );
        }

        StatsRecorder.AddStatsNum(StatsEnum.FailNum);

        StopAllCoroutines();

        if (CameraControl.Instance != null &&
            MapManager.Instance != null &&
            MapManager.Instance.mapList != null)
        {
            CameraControl.Instance.GoOtherYard(
                MapManager.Instance.mapList.IndexOf(
                    MapManager.Instance.GetCurrMap(overPos)
                )
            );
        }

        if (Shovel.Instance != null) Shovel.Instance.CancelShovel();
        if (SkyManager.Instance != null) SkyManager.Instance.ResetAll();
        if (MapManager.Instance != null) MapManager.Instance.GameOverPause();
        if (PlantManager.Instance != null) PlantManager.Instance.GameOverPause();
        if (ZombieManager.Instance != null) ZombieManager.Instance.GameOverPause();
        if (AudioManager.Instance != null) AudioManager.Instance.StopBgAudio();
        if (seedBankContext != null) seedBankContext.CancelAllCardPlacement(true);

        if (GameManager.Instance != null &&
            GameManager.Instance.AudioConf != null)
        {
            PlayEffect(GameManager.Instance.AudioConf.GameOver);
            PlayEffect(GameManager.Instance.AudioConf.EatPlant1);
        }

        UIManager.Instance?.OverPanelPresentation?.Over();
    }

    public void GameOver2()
    {
        if (LvDontFail)
            return;

        StopAllCoroutines();

        if (Shovel.Instance != null) Shovel.Instance.CancelShovel();
        if (SkyManager.Instance != null) SkyManager.Instance.ResetAll();
        if (MapManager.Instance != null) MapManager.Instance.GameOverPause();
        if (PlantManager.Instance != null) PlantManager.Instance.GameOverPause();
        if (ZombieManager.Instance != null) ZombieManager.Instance.GameOverPause();
        if (AudioManager.Instance != null) AudioManager.Instance.StopBgAudio();
        if (seedBankContext != null) seedBankContext.CancelAllCardPlacement(true);

        if (GameManager.Instance != null &&
            GameManager.Instance.AudioConf != null)
            PlayEffect(GameManager.Instance.AudioConf.GameOver);

        OverPanelEvent();
    }

    public void PvPGameOver(
        Vector2 overPos,
        bool isRedFail)
    {
        if (LvDontFail ||
            GameManager.Instance == null ||
            PvPSelector.Instance == null)
            return;

        if (GameManager.Instance.isServer &&
            OnlineNetworkServer.Instance != null)
        {
            OnlineNetworkServer.Instance.GameOver(
                new GameOver
                {
                    pos = overPos,
                    isRedFail = isRedFail
                }
            );
        }

        StopAllCoroutines();

        if (CameraControl.Instance != null &&
            MapManager.Instance != null &&
            MapManager.Instance.mapList != null)
        {
            CameraControl.Instance.GoOtherYard(
                MapManager.Instance.mapList.IndexOf(
                    MapManager.Instance.GetCurrMap(overPos)
                )
            );
        }

        if (Shovel.Instance != null) Shovel.Instance.CancelShovel();
        if (SkyManager.Instance != null) SkyManager.Instance.ResetAll();
        if (MapManager.Instance != null) MapManager.Instance.GameOverPause();
        if (PlantManager.Instance != null) PlantManager.Instance.GameOverPause();
        if (ZombieManager.Instance != null) ZombieManager.Instance.GameOverPause();
        if (AudioManager.Instance != null) AudioManager.Instance.StopBgAudio();
        if (seedBankContext != null) seedBankContext.CancelAllCardPlacement(true);

        if (GameManager.Instance.AudioConf != null)
        {
            bool localTeamLost =
                PvPSelector.Instance.LocalIsRedTeam == isRedFail;

            PlayEffect(
                localTeamLost
                    ? GameManager.Instance.AudioConf.GameOver
                    : GameManager.Instance.AudioConf.GameWin
            );
        }

        ILogPanelPresentation logPanel = UIManager.Instance != null ? UIManager.Instance.LogPanel : null;
        if (logPanel == null)
            return;

        logPanel.DisplayLog(
            isRedFail
                ? "蓝方获得胜利！"
                : "红方获得胜利！",
            () =>
            {
                if (GameManager.Instance != null &&
                    !GameManager.Instance.isClient)
                    QuitBattleGame();
            }
        );

        logPanel.SetButtonText("返回主界面");

        if (GameManager.Instance.isClient)
            logPanel.SetButtonVisible(false);
    }

    public void OverPanelEvent()
    {
        ILogPanelPresentation logPanel = UIManager.Instance != null ? UIManager.Instance.LogPanel : null;
        if (GameManager.Instance == null || GameManager.Instance.isClient || logPanel == null)
            return;

        logPanel.DisplayLog(
            "游戏结束。",
            () =>
            {
                if (GameManager.Instance != null &&
                    !GameManager.Instance.isClient)
                {
                    ReStartGame();
                }
            }
        );

        logPanel.SetButtonText("重新开始");
    }

    public void GameWin(Booty booty)
    {
        if (isPresentingAward)
            return;

        CurrLVState = LVState.End;

        if (LV.Instance == null)
        {
            QuitBattleGame();
            return;
        }

        if (LV.Instance.CurrLVType == LVType.PvP)
        {
            QuitBattleGame();
            return;
        }

        OnlyBooty = null;

        isPresentingAward = true;
        int version = ++awardPresentationVersion;
        StartCoroutine(LoadAwardAndPresent(booty, version));
    }

    private IEnumerator LoadAwardAndPresent(Booty booty, int version)
    {
        bool completed = false;
        bool succeeded = false;
        string loadError = string.Empty;

        FrontendCatalogSceneBootstrap.EnsureOptionalSceneLoaded(
            FrontendCatalogSceneBootstrap.AwardSceneName,
            () =>
            {
                succeeded = true;
                completed = true;
            },
            error =>
            {
                loadError = error;
                completed = true;
            }
        );

        float deadline = Time.realtimeSinceStartup + 30f;
        while (!completed && Time.realtimeSinceStartup < deadline)
            yield return null;

        if (version != awardPresentationVersion)
            yield break;

        if (!completed || !succeeded || AwardScence.Instance == null)
        {
            isPresentingAward = false;
            Debug.LogWarning(
                "LVManager: Could not load FrontendAward; returning to the start menu. " +
                loadError
            );
            QuitBattleGame();
            yield break;
        }

        // Move the collected reward only after the destination scene exists,
        // but before ResetScence clears RuntimeObjectsRoot.
        Transform awardRoot = AwardScence.Instance.transform;
        if (booty != null)
        {
            booty.transform.SetParent(null, true);
            if (booty.gameObject.scene != awardRoot.gameObject.scene)
            {
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(
                    booty.gameObject,
                    awardRoot.gameObject.scene
                );
            }
            booty.transform.SetParent(awardRoot, true);
        }

        ResetScence();
        AwardScence.Instance.JumpTo(booty, ContinueAfterAward);
    }

    private void ContinueAfterAward()
    {
        isPresentingAward = false;
        if (GameManager.Instance == null || GameManager.Instance.isClient)
            return;

        if (LV.Instance == null)
        {
            QuitBattleGame();
            return;
        }

        if (GameManager.Instance.TryGetSelectedSeriesCounts(
                out int adventureCount,
                out _,
                out _) &&
            LevelSelector.Instance != null &&
            LV.Instance.CurrLvId % 10000 < adventureCount)
        {
            LevelSelector.Instance.LoadLastLv();
            StartGame(null, LV.Instance.CurrLvId);
        }
        else
        {
            QuitBattleGame();
        }
    }
}
