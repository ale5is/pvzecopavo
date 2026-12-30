using System.Collections;
using System.Collections.Generic;
using SocketSave;
using UnityEngine;
using UnityEngine.Events;

public partial class LVManager
{
    private void OnAllZombieDeadAction()
    {
        if (!levelReady)
            return;

        CurrLVWave++;

        if (ZombieManager.Instance != null)
        {
            ZombieManager.Instance.RemoveAllZombieDeadAction(
                OnAllZombieDeadAction
            );
        }

        if (AutoNextWaveCoroutine != null)
            StopCoroutine(
                AutoNextWaveCoroutine
            );

        AutoNextWaveCoroutine = null;
    }


    public void StartLastStand()
    {
        if (GameManager.Instance == null ||
            seedBankContext == null ||
            UIManager.Instance == null ||
            !UIManager.Instance.HasLastStandButton)
            return;

        RunLv();

        LastStandNoCd = false;

        seedBankContext.StartAllCooldowns();

        UIManager.Instance.SetLastStandButtonActive(false);

        if (GameManager.Instance.isServer &&
            OnlineNetworkServer.Instance != null)
        {
            OnlineNetworkServer.Instance.BigWaveComing(
                new WaveComing
                {
                    WaveType = 6
                }
            );
        }
    }


    private void startRunLV()
    {
        if (LV.Instance == null ||
            GameManager.Instance == null ||
            seedBankContext == null)
            return;

        if (LV.Instance.CurrLVType == LVType.PvP)
        {
            if (SkyManager.Instance != null)
                SkyManager.Instance.StartTime();
            return;
        }

        if (
            LV.Instance.CurrLVType == LVType.IZombie ||
            LV.Instance.CurrLVType == LVType.VaseBreaker
        )
        {
            return;
        }

        if (
            LV.Instance.LvSpStates != null &&
            LV.Instance.LvSpStates.Contains(
                LVSpState.LastStand
            )
        )
        {
            LastStandNoCd = true;

            seedBankContext.ClearAllCooldowns();

            if (ChatInput.Instance != null)
                ChatInput.Instance.AddMessage("开始建造你的阵型！！");

            if (!GameManager.Instance.isClient &&
                UIManager.Instance != null &&
                UIManager.Instance.HasLastStandButton)
            {
                UIManager.Instance.SetLastStandButtonActive(true);
            }
        }
        else
        {
            RunLv();
        }
    }


    private void RunLv()
    {
        if (SkyManager.Instance == null ||
            GameManager.Instance == null ||
            LV.Instance == null)
        {
            Debug.LogError("LVManager: no se puede iniciar la oleada; faltan SkyManager, GameManager o LV.");
            return;
        }

        SkyManager.Instance.StartTime();

        if (GameManager.Instance.isClient)
            return;

        isWaitSpawn = true;
        waitingGoNextWave = false;

        if (CurrSubLv == 0)
        {
            float time =
                UnityEngine.Random.Range(
                    LV.Instance.SetupTime.x,
                    LV.Instance.SetupTime.y
                );

            StartCoroutine(
                WaitTimeDo(
                    () =>
                    {
                        if (!levelReady)
                            return;

                        AllTime();
                        isWaitSpawn = false;
                        AutoStartNextWave();

                        if (GameManager.Instance != null &&
                            GameManager.Instance.AudioConf != null)
                        {
                            PlayEffect(GameManager.Instance.AudioConf.Awooga);
                        }
                    },
                    time
                )
            );
        }
        else
        {
            IsRestTime = true;

            if (SkipRestBtn.Instance != null)
                SkipRestBtn.Instance.CanSkipWave();

            if (RestSpawnCoroutine != null)
                StopCoroutine(
                    RestSpawnCoroutine
                );

            RestSpawnCoroutine =
                StartCoroutine(
                    RestZombie()
                );
        }
    }


    private void AutoStartNextWave()
    {
        if (!levelReady)
            return;

        if (GameManager.Instance == null ||
            GameManager.Instance.isClient)
            return;

        StartCoroutine(
            NextWave()
        );
    }


    public void OnZombieDeadEvent()
    {
        if (!levelReady)
            return;

        CheckNextWaveBtn();
    }


    private void CheckNextWaveBtn()
    {
        if (!levelReady ||
            MapManager.Instance == null ||
            MapManager.Instance.mapList == null ||
            LV.Instance == null ||
            LV.Instance.Weights == null ||
            LV.Instance.Weights.Count == 0 ||
            LV.Instance.Weights[0] == null ||
            ZombieManager.Instance == null ||
            NextWaveBtn.Instance == null)
        {
            return;
        }

        int limit =
            MapManager.Instance.mapList.Count * 2;

        if (
            CanHandNextWave &&
            ZombieManager.Instance.GetZombieNum() <= limit &&
            CurrLVWave <
                LV.Instance.Weights[0].Count - 1 &&
            !LastStandNoCd
        )
        {
            NextWaveBtn.Instance.CanNextWave();
        }
    }


    public void NextWaveBtnEvent()
    {
        if (!levelReady)
            return;

        if (CanHandNextWave)
            OnAllZombieDeadAction();
    }


    private IEnumerator AutoNextWave(float time)
    {
        if (MapManager.Instance == null || MapManager.Instance.mapList == null)
        {
            Debug.LogError("LVManager: cannot schedule the next wave without an active map list.");
            yield break;
        }

        CanHandNextWave = false;
        int handTime = 15 + MapManager.Instance.mapList.Count * 5;
        time = Mathf.Max(0f, time);

        if (time > handTime)
        {
            yield return new WaitForSeconds(handTime);
            CanHandNextWave = true;
            CheckNextWaveBtn();
            yield return new WaitForSeconds(Mathf.Max(0f, time - handTime));
        }
        else
        {
            yield return new WaitForSeconds(time);
        }

        CanHandNextWave = false;
        if (NextWaveBtn.Instance != null)
            NextWaveBtn.Instance.CloseBtn();

        OnAllZombieDeadAction();
    }


    private void AllTime()
    {
        if (LV.Instance == null ||
            LV.Instance.Weights == null ||
            LV.Instance.Weights.Count == 0 ||
            LV.Instance.Weights[0] == null ||
            MapManager.Instance == null ||
            MapManager.Instance.mapList == null)
        {
            LvTotalTime = 0;
            return;
        }

        int mapCount = MapManager.Instance.mapList.Count;
        WaveDurationCalculationResult result = WaveDurationCalculator.Calculate(
            CurrSubLv,
            LV.Instance.SetupTime.y,
            LV.Instance.Weights,
            LV.Instance.BigWaveNum,
            mapCount,
            LV.Instance.NextWaveLossTime);

        if (!result.IsValid)
        {
            if (!string.IsNullOrEmpty(result.Error))
                Debug.LogError(result.Error);
            LvTotalTime = 0;
            return;
        }

        LvTotalTime = result.TotalTime;
    }


    private IEnumerator WaitTimeDo(
        UnityAction action,
        float time)
    {
        yield return new WaitForSeconds(time);
        action?.Invoke();
    }


    public void ZombieNumChange(int num)
    {
        if (!IsRestTime ||
            SkipRestBtn.Instance == null)
        {
            return;
        }

        if (num > 0)
            SkipRestBtn.Instance.CloseBtn();
        else if (LvTotalTime > 10)
            if (SkipRestBtn.Instance != null)
                SkipRestBtn.Instance.CanSkipWave();
    }


    public void SumWeight()
    {
        WaveWeightCalculationResult result = WaveWeightCalculator.Calculate(
            LV.Instance != null ? LV.Instance.Weights : null,
            LV.Instance != null ? LV.Instance.BigWaveNum : null);
        AllWeight = result.TotalWeight;
        if (!string.IsNullOrEmpty(result.Error))
            Debug.LogError(result.Error);
    }


    public void SettleLv(Vector3 pos)
    {
        if (LV.Instance == null)
            return;

        if (LV.Instance.SubLvs == null ||
            LV.Instance.SubLvs.Count <= CurrSubLv)
        {
            SpawnBooty(pos);
            return;
        }

        if (GameManager.Instance == null)
            return;

        if (GameManager.Instance.isServer && OnlineNetworkServer.Instance != null)
        {
            OnlineNetworkServer.Instance.BigWaveComing(
                new WaveComing
                {
                    WaveType = 4
                }
            );
        }

        waitingGoNextWave = true;

        if (GameManager.Instance.AudioConf != null)
            PlayEffect(GameManager.Instance.AudioConf.HugeWave);

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.FadeBgAndPlayNew(
                BgmType.Nope,
                faster: true
            );
        }

        if (BigTitle.Instance != null)
            BigTitle.Instance.DisPlayInfo("更多的僵尸要来了！", 4, GoNextSubLv);
        else
            GoNextSubLv();
    }


    private void GoNextSubLv()
    {
        if (StartSubLevelCoroutine != null)
            return;

        if (LV.Instance == null ||
            LV.Instance.SubLvs == null ||
            CurrSubLv >= LV.Instance.SubLvs.Count)
        {
            return;
        }

        StartSubLevelCoroutine =
            StartCoroutine(
                GoNextSubLvRoutine()
            );
    }


    private IEnumerator GoNextSubLvRoutine()
    {
        levelReady = false;
        startLvSucceeded = false;

        ResetLv();

        if (LV.Instance == null ||
            LV.Instance.SubLvs == null ||
            CurrSubLv >= LV.Instance.SubLvs.Count)
        {
            StartSubLevelCoroutine = null;
            yield break;
        }

        LV.Instance.ReadSubLv(
            LV.Instance.SubLvs[CurrSubLv]
        );

        CurrSubLv++;

        yield return WaitForBattleUI();

        yield return StartCoroutine(
            StartLv(
                null,
                0,
                false
            )
        );

        if (!startLvSucceeded)
        {
            Debug.LogError(
                "LVManager: no se pudo iniciar el siguiente subnivel; se restaura el estado de menú para evitar dejar la partida bloqueada."
            );

            StartSubLevelCoroutine = null;

            if (GameManager.Instance == null ||
                !GameManager.Instance.isClient)
            {
                QuitBattleGame(StartScenceAnim: false);
            }
            else
            {
                ResetScence();
            }

            yield break;
        }

        levelReady = true;
        StartSubLevelCoroutine = null;
    }


    public void SkipRest()
    {
        if (LvTotalTime <= 5 ||
            UIManager.Instance == null ||
            UIManager.Instance.FadeEffectPresentation == null ||
            SkyManager.Instance == null ||
            GameManager.Instance == null)
            return;

        if (GameManager.Instance.isServer && OnlineNetworkServer.Instance != null)
        {
            OnlineNetworkServer.Instance.BigWaveComing(
                new WaveComing
                {
                    WaveType = 5
                }
            );
        }

        UIManager.Instance.FadeEffectPresentation.FadeOutIn(
            () =>
            {
                if (SkyManager.Instance == null)
                    return;

                SkyManager.Instance.DirectSetTime(
                    SkyManager.Instance.Time + LvTotalTime - 5
                );
                LvTotalTime = 5;
            }
        );
    }


    public void ClientShowBigWave(
        WaveComing bigWave)
    {
        if (!levelReady || bigWave == null)
            return;

        if (bigWave.WaveType == 0)
        {
            isBigWave = false;
        }
        else if (
            bigWave.WaveType == 1 ||
            bigWave.WaveType == 2
        )
        {
            isBigWave = true;

            if (UIManager.Instance != null)
            {
                if (bigWave.WaveType == 1)
                    UIManager.Instance.ShowBigWaveEF();
                else
                    UIManager.Instance.ShowFinalWaveEF();
            }

            StartCoroutine(
                WaitTimeDo(
                    () =>
                    {
                        if (GameManager.Instance != null &&
                            GameManager.Instance.AudioConf != null)
                        {
                            PlayEffect(GameManager.Instance.AudioConf.Awooga);
                        }

                        if (FlagMeter.Instance != null)
                        {
                            FlagMeter.Instance.FlagRise(
                                BIGwaveNum++
                            );
                        }
                    },
                    bigWave.WaitTime
                )
            );
        }
        else if (bigWave.WaveType == 3)
        {
            LvSpawnisOver = true;
        }
        else if (bigWave.WaveType == 5)
        {
            UIManager.Instance?.FadeEffectPresentation?.FadeOutIn(() => LvTotalTime = 5);
        }
        else if (bigWave.WaveType == 6)
        {
            LastStandNoCd = false;
            if (seedBankContext != null)
                seedBankContext.StartAllCooldowns();
        }
    }

    private IEnumerator RestZombie()
    {
        do
        {
            float sunNum =
                PlayerManager.Instance.GetSunNum(
                    true,
                    null
                );

            yield return new WaitForSeconds(
                20f - sunNum / 1000f
            );

            if (!IsRestTime)
                break;

            int item =
                (int)(sunNum / 500f) + 1;

            List<int> waveWeights = new List<int>();

            for (
                int i = 0;
                i < MapManager.Instance.mapList.Count;
                i++
            )
            {
                waveWeights.Add(item);
            }

            while (true)
            {
                int totalWeight = 0;

                foreach (int weight in waveWeights)
                    totalWeight += weight;

                if (totalWeight == 0)
                    break;

                int attempts = 0;

                for (
                    int i = 0;
                    i < waveWeights.Count;
                    i++
                )
                {
                    if (waveWeights[i] == 0)
                        continue;

                    int index;

                    while (true)
                    {
                        attempts++;

                        index =
                            UnityEngine.Random.Range(
                                0,
                                LV.Instance.ZombieTypes[i].Count
                            );

                        ZombieType type =
                            LV.Instance.ZombieTypes[i][index];

                        if (
                            ZombieManager.Instance
                                .GetZombieWeight(type) <=
                                waveWeights[i] ||
                            !LV.Instance.WeightLimit
                        )
                        {
                            break;
                        }

                        if (attempts > 10)
                        {
                            index = 0;
                            break;
                        }
                    }

                    if (
                        i >=
                        MapManager.Instance.mapList.Count
                    )
                    {
                        break;
                    }

                    MapBase map =
                        MapManager.Instance.mapList[i];

                    Vector3 position =
                        map.transform.position;

                    ZombieType typeToSpawn =
                        LV.Instance.ZombieTypes[i][index];

                    bool spawned = false;

                    if (
                        map.SpSpawnZombie(
                            out Vector2 pos,
                            out int spCode
                        )
                    )
                    {
                        spawned = true;

                        if (spCode == 0)
                        {
                            ZombieManager.Instance.MapSPZombie(
                                typeToSpawn,
                                pos,
                                map
                            );
                        }
                        else if (spCode == 1)
                        {
                            ZombieManager.Instance.OutGround(
                                typeToSpawn,
                                pos,
                                null,
                                needArm: false,
                                isHyp: false,
                                purple: false
                            );
                        }
                    }

                    if (
                        !spawned &&
                        ZombieManager.Instance
                            .UpdateZombieOnRandomLine(
                                typeToSpawn,
                                position
                            )
                    )
                    {
                        spawned = true;
                    }

                    if (spawned || attempts > 10)
                    {
                        int weight =
                            Mathf.Min(
                                ZombieManager.Instance
                                    .GetZombieWeight(
                                        typeToSpawn
                                    ),
                                waveWeights[i]
                            );

                        waveWeights[i] -= weight;
                    }
                    else
                    {
                        i--;
                    }
                }

                yield return new WaitForSeconds(
                    UnityEngine.Random.Range(
                        2f,
                        8f
                    )
                );
            }
        }
        while (IsRestTime);
    }


    private IEnumerator NextWave()
    {
        if (!levelReady)
            yield break;

        isBigWave = false;
        CanHandNextWave = false;

        NextWaveBtn.Instance.CloseBtn();

        List<int> waveWeights = new List<int>();

        for (
            int i = 0;
            i < MapManager.Instance.mapList.Count;
            i++
        )
        {
            waveWeights.Add(
                LV.Instance.Weights[i][CurrLVWave]
            );
        }

        bool bigWave =
            CurrLVWave ==
            LV.Instance.BigWaveNum[BIGwaveNum];

        if (GameManager.Instance.isServer)
        {
            WaveComing wave = new WaveComing();

            if (bigWave)
            {
                wave.WaveType =
                    BIGwaveNum ==
                    LV.Instance.BigWaveNum.Count - 1
                        ? 2
                        : 1;

                wave.WaitTime = 4f;
            }

            OnlineNetworkServer.Instance.BigWaveComing(
                wave
            );
        }

        if (bigWave)
        {
            if (
                BIGwaveNum ==
                LV.Instance.BigWaveNum.Count - 1
            )
            {
                UIManager.Instance.ShowFinalWaveEF();
            }
            else
            {
                UIManager.Instance.ShowBigWaveEF();
            }

            isBigWave = true;

            yield return new WaitForSeconds(4f);

            PlayEffect(
                GameManager.Instance.AudioConf.Awooga
            );

            if (FlagMeter.Instance != null)
            {
                FlagMeter.Instance.FlagRise(
                    BIGwaveNum++
                );
            }

            for (
                int i = 0;
                i < MapManager.Instance.mapList.Count;
                i++
            )
            {
                Vector3 mapPos =
                    MapManager.Instance.mapList[i]
                        .transform.position;

                for (
                    int j = 0;
                    j <
                    LV.Instance.BigWaveFixedZombie.Count;
                    j++
                )
                {
                    ZombieManager.Instance
                        .UpdateZombieOnRandomLine(
                            LV.Instance.BigWaveFixedZombie[j],
                            mapPos
                        );
                }
            }

            LV.Instance.BigWaveAction?.Invoke();

            MapManager.Instance.AllGraveOutZombie();
            MapManager.Instance.AllMapWaterOutZombie();
        }

        float spawnTime = 5f;

        while (true)
        {
            if (StopSpawn)
            {
                yield return new WaitForSeconds(1f);
                continue;
            }

            int totalWeight = 0;

            foreach (int weight in waveWeights)
                totalWeight += weight;

            if (totalWeight == 0)
                break;

            int attempts = 0;

            for (
                int i = 0;
                i < waveWeights.Count;
                i++
            )
            {
                if (waveWeights[i] == 0)
                    continue;

                int index;

                while (true)
                {
                    attempts++;

                    index =
                        UnityEngine.Random.Range(
                            0,
                            LV.Instance.ZombieTypes[i].Count
                        );

                    ZombieType type =
                        LV.Instance.ZombieTypes[i][index];

                    if (
                        (
                            ZombieManager.Instance
                                .GetZombieWeight(type) <=
                            waveWeights[i] ||
                            !LV.Instance.WeightLimit
                        ) &&
                        (
                            CurrLVWave >=
                                LV.Instance.ProphaseLimitWave ||
                            !LV.Instance.ProphaseLimitZombie
                                .Contains(type)
                        )
                    )
                    {
                        break;
                    }

                    if (attempts > 10)
                    {
                        index = 0;
                        break;
                    }
                }

                if (
                    i >=
                    MapManager.Instance.mapList.Count
                )
                {
                    break;
                }

                MapBase map =
                    MapManager.Instance.mapList[i];

                Vector3 position =
                    map.transform.position;

                bool spawned = false;

                ZombieType zombieType =
                    LV.Instance.ZombieTypes[i][index];

                if (
                    map.SpSpawnZombie(
                        out Vector2 pos,
                        out int spCode
                    )
                )
                {
                    spawned = true;

                    if (spCode == 0)
                    {
                        ZombieManager.Instance.MapSPZombie(
                            zombieType,
                            pos,
                            map
                        );
                    }
                    else if (spCode == 1)
                    {
                        ZombieManager.Instance.OutGround(
                            zombieType,
                            pos,
                            null,
                            needArm: false,
                            isHyp: false,
                            purple: false
                        );
                    }
                }

                int spawnCode =
                    CurrLVWave <
                        LV.Instance.ProphaseLimitWave &&
                    attempts <= 10
                        ? 1
                        : 0;

                if (
                    !spawned &&
                    LV.Instance.LvSpStates.Contains(
                        LVSpState.BungiMode
                    ) &&
                    !ZombieManager.Instance.CantBungiSky
                        .Contains(zombieType) &&
                    UnityEngine.Random.Range(
                        0f,
                        1f
                    ) <=
                        LV.Instance.BungiSpRate &&
                    ZombieManager.Instance
                        .UpdateBungiZombieOnRandomLine(
                            zombieType,
                            position
                        )
                )
                {
                    spawned = true;
                }

                if (
                    !spawned &&
                    ZombieManager.Instance
                        .UpdateZombieOnRandomLine(
                            zombieType,
                            position,
                            spawnCode
                        )
                )
                {
                    spawned = true;
                }

                if (spawned || attempts > 10)
                {
                    int weight =
                        Mathf.Min(
                            ZombieManager.Instance
                                .GetZombieWeight(
                                    zombieType
                                ),
                            waveWeights[i]
                        );

                    waveWeights[i] -= weight;

                    if (FlagMeter.Instance != null)
                    {
                        FlagMeter.Instance.UpdateHead(
                            weight
                        );
                    }
                }
                else
                {
                    i--;
                }
            }

            if (
                MapManager.Instance.mapList.Count == 0
            )
            {
                break;
            }

            float delay =
                UnityEngine.Random.Range(
                    0.2f,
                    1.5f
                );

            if (spawnTime >= delay)
            {
                spawnTime -= delay;

                yield return new WaitForSeconds(
                    delay
                );
            }
        }

        if (ZombieManager.Instance != null)
        {
            ZombieManager.Instance.AddAllZombieDeadAction(
                OnAllZombieDeadAction
            );
        }

        AutoNextWaveCoroutine =
            StartCoroutine(
                AutoNextWave(
                    WaveTimingPolicy.CalculateAutoTime(waveWeights, LV.Instance.NextWaveLossTime) +
                    spawnTime
                )
            );
    }
}
