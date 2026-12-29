using System;
using System.Collections;
using System.Collections.Generic;
using SocketSave;
using StartScene;
using UnityEngine;
using UnityEngine.Events;

public partial class LVManager
{
    public void QuitBattleGame(
        bool StartScenceAnim = true)
    {
        CancelAwardPresentation();

        if (GameManager.Instance != null && GameManager.Instance.isServer &&
            OnlineNetworkServer.Instance != null)
        {
            OnlineNetworkServer.Instance.LoadLv(
                new LoadLVBag { LoadType = 2 }
            );
        }

        ResetScence();

        if (LevelSelector.Instance != null)
            LevelSelector.Instance.LoadLastLv();
        if (PvPSelector.Instance != null)
            PvPSelector.Instance.ResetPvPInfo();
        if (CreatePanel.Instance != null)
            CreatePanel.Instance.LvRest();
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayBgAudio(BgmType.Nor);
        if (CameraControl.Instance != null)
            CameraControl.Instance.SetPosition(Vector2.down * 30f);
        if (StartSceneManager.Instance != null)
            StartSceneManager.Instance.LoadStartScence(StartScenceAnim);
        FrontendCatalogSceneBootstrap.UnloadOptionalScene(
            FrontendCatalogSceneBootstrap.AwardSceneName
        );
    }

    public void ReStartGame()
    {
        StatsRecorder.AddStatsNum(StatsEnum.ReStartNum);

        if (GameManager.Instance != null && GameManager.Instance.isServer &&
            OnlineNetworkServer.Instance != null)
        {
            OnlineNetworkServer.Instance.LoadLv(
                new LoadLVBag { LoadType = 1 }
            );
        }

        ResetScence();
        if (LevelSelector.Instance != null)
            LevelSelector.Instance.StartCurrGame();
    }

    private void StopLevelCoroutines()
    {
        // Stop every coroutine owned by LVManager, including delayed WaitTimeDo
        // callbacks that are not stored in one of the named coroutine fields.
        // Otherwise an old setup/wave callback can fire after a restart and
        // observe the new levelReady state as if it belonged to the old level.
        StopAllCoroutines();

        StartGameCoroutine = null;
        StartSubLevelCoroutine = null;
        RestSpawnCoroutine = null;
        AutoNextWaveCoroutine = null;

        isWaitSpawn = false;
        waitingGoNextWave = false;
        CanHandNextWave = false;
    }

    private void ResetScence()
    {
        ResetLv();

        PassTime = 0;
        CurrSubLv = 0;

        levelReady = false;
        levelStarting = false;
        startLvSucceeded = false;

        IGlobalLightContext globalLightContext = GlobalLightContextRegistry.Current;
        if (globalLightContext != null && globalLightContext.HasLight)
            globalLightContext.Intensity = 1f;

        if (AudioManager.Instance != null)
            AudioManager.Instance.ChangeMapReset();
        if (seedBankContext != null)
            seedBankContext.IsCardClickEnabled = true;
        if (UIManager.Instance != null)
        {
            UIManager.Instance.StopLVStartEF();
            UIManager.Instance.OverPanelPresentation?.Hide();
            if (UIManager.Instance.LogPanel != null)
                UIManager.Instance.LogPanel.Close();
            UIManager.Instance.SetBattleRootActive(false);
            UIManager.Instance.SetLastStandButtonActive(false);
        }

        if (PlantManager.Instance != null)
            PlantManager.Instance.LvReset();
        if (ZombieManager.Instance != null)
            ZombieManager.Instance.LvReset();
        if (SkyManager.Instance != null)
            SkyManager.Instance.ResetAll();
        if (MapManager.Instance != null)
            MapManager.Instance.ResetScence();

        if (PoolManager.Instance != null)
            PoolManager.Instance.ClearPool();

        if (Timetable.Instance != null)
            Timetable.Instance.LvReset();
        if (EffectPanel.Instance != null)
            EffectPanel.Instance.LvReset();

        ClearRuntimeObjects();

        StopLevelCoroutines();

        if (GameManager.Instance != null)
            GameManager.Instance.SaveSAInfo();

        if (LvItemManager.Instance != null)
            LvItemManager.Instance.LvReset();
        if (BigTitle.Instance != null)
            BigTitle.Instance.LvReset();
    }

    private void ClearRuntimeObjects()
    {
        Transform runtimeRoot = RuntimeObjectsRoot;
        for (int i = runtimeRoot.childCount - 1; i >= 0; i--)
        {
            Transform child = runtimeRoot.GetChild(i);
            if (child != null)
                Destroy(child.gameObject);
        }
    }

    private void ResetLv()
    {
        currLVWave = 0;
        BIGwaveNum = 0;
        AllWeight = 0;
        IsRestTime = false;
        isBigWave = false;
        LastStandNoCd = false;
        LvStartAction = null;
        runStartRequested = false;
        CurrLVState = LVState.Start;

        if (PlayerManager.Instance != null)
            PlayerManager.Instance.ClearMoney();
        if (CobCannonTarget.Instance != null)
            CobCannonTarget.Instance.StopAim();
        if (Shovel.Instance != null)
            Shovel.Instance.CancelShovel();

        if (seedBankContext != null)
        {
            seedBankContext.ClearCardSlot();
            seedBankContext.StartMoveBack(false);
        }

        SetChoosers(
            false,
            false
        );

        if (NextWaveBtn.Instance != null)
            NextWaveBtn.Instance.CloseBtn();
        if (SkipRestBtn.Instance != null)
            SkipRestBtn.Instance.CloseBtn();
        if (AcvmentManager.Instance != null)
            AcvmentManager.Instance.LVResetThis();
        if (UIManager.Instance != null && UIManager.Instance.SetPanel != null)
            UIManager.Instance.SetPanel.LvReset();
        if (SkyManager.Instance != null)
            SkyManager.Instance.StopTime();
        if (PlayerManager.Instance != null)
            PlayerManager.Instance.LvReset();
    }
}
