using System;
using System.Collections;
using System.Collections.Generic;
using SocketSave;
using StartScene;
using UnityEngine;
using UnityEngine.Events;

    public partial class LVManager
{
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

        if (AwardScence.Instance == null)
        {
            Debug.LogWarning(
                "LVManager: AwardScence is unavailable; returning to the start menu."
            );
            QuitBattleGame();
            return;
        }

        // ResetScence clears RuntimeObjectsRoot. Preserve the collected reward
        // in the award scene before that cleanup destroys gameplay objects.
        if (booty != null && AwardScence.Instance != null)
        {
            Transform awardRoot = AwardScence.Instance.transform;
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

        AwardScence.Instance.JumpTo(
            booty,
            () =>
            {
                if (GameManager.Instance == null ||
                    GameManager.Instance.isClient)
                {
                    return;
                }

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
                    LV.Instance.CurrLvId % 10000 <
                    adventureCount)
                {
                    LevelSelector.Instance.LoadLastLv();

                    StartGame(
                        null,
                        LV.Instance.CurrLvId
                    );
                }
                else
                {
                    QuitBattleGame();
                }
            }
        );
    }
}
