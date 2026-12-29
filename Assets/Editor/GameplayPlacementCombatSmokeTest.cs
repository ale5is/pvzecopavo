using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using SaveClass;
using StartScene;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>
/// Isolated end-to-end coverage for the production SeedBank placement transaction
/// and Peashooter -> Pea -> zombie damage/pool-return path.
/// </summary>
public sealed class GameplayPlacementCombatSmokeTest
{
    private const string SandboxRootEnvironmentVariable = "PVZ_SCENE_RUNTIME_SMOKE_ROOT";
    private static readonly Dictionary<Animator, bool> FixtureEventAnimatorStates =
        new Dictionary<Animator, bool>();

    private static int BootyRewardEventCount;
    private static void CountBootyRewardEvent() { BootyRewardEventCount++; }

    [Test]
    public void PultWindRateResetsWhenReusedProjectileIsInitializedInCalmWeather()
    {
        MethodInfo calculateWindRate = typeof(BulletPult).GetMethod(
            "CalculateWindRate", BindingFlags.Static | BindingFlags.NonPublic);
        Assert.IsNotNull(calculateWindRate, "BulletPult wind-rate calculation is missing.");

        float windyRate = (float)calculateWindRate.Invoke(null, new object[] { 5, false, true, false });
        Assert.AreEqual(0.25f, windyRate, 0.0001f,
            "Wind force should retain the production 0.05-per-level rate and 0.25 cap.");

        float calmRate = (float)calculateWindRate.Invoke(null, new object[] { 0, false, true, false });
        Assert.AreEqual(0f, calmRate, 0.0001f,
            "A reused pult projectile must clear the previous life’s wind modifier when weather becomes calm.");

        float reversedRate = (float)calculateWindRate.Invoke(null, new object[] { 2, false, false, false });
        Assert.AreEqual(-0.1f, reversedRate, 0.0001f,
            "Wind direction must reverse when it opposes the pult projectile direction.");
    }

    [UnityTest]
    public IEnumerator RealLevelCompletesConsecutiveWavesAndTriggersConfiguredBigWave()
    {
        AssertIsolatedSandbox();

        Scene bootScene = EditorSceneManager.OpenScene("Assets/Scenes/Boot.unity", OpenSceneMode.Single);
        GameObject bootCanvas = bootScene.GetRootGameObjects()
            .FirstOrDefault(root => root != null && root.name == "Canvas");
        BootLoader bootLoader = bootCanvas != null ? bootCanvas.GetComponent<BootLoader>() : null;
        Assert.IsNotNull(bootLoader, "Boot scene Canvas is missing BootLoader.");
        bootLoader.enabled = false;
        yield return new EnterPlayMode();

        for (int frame = 0; frame < 120 && GameManager.Instance == null; frame++)
            yield return null;
        Assert.IsNotNull(GameManager.Instance, "Boot did not initialize GameManager.");

        Scene level0 = SceneManager.GetSceneByName("level0");
        if (!level0.isLoaded)
        {
            AsyncOperation load = SceneManager.LoadSceneAsync("level0", LoadSceneMode.Single);
            Assert.IsNotNull(load, "Could not load level0 in the isolated test project.");
            while (!load.isDone)
                yield return null;
        }

        float startupDeadline = Time.realtimeSinceStartup + 90f;
        while (Time.realtimeSinceStartup < startupDeadline &&
               (!FrontendCatalogSceneBootstrap.IsReady || !GameManager.Instance.IsStartupReady) &&
               string.IsNullOrEmpty(FrontendCatalogSceneBootstrap.LoadError))
            yield return null;

        Assert.IsTrue(string.IsNullOrEmpty(FrontendCatalogSceneBootstrap.LoadError),
            "Additive runtime startup failed: " + FrontendCatalogSceneBootstrap.LoadError);
        Assert.IsTrue(FrontendCatalogSceneBootstrap.IsReady, "Additive runtime scenes did not become ready.");
        Assert.IsTrue(GameManager.Instance.IsStartupReady, "GameManager did not become startup-ready.");
        Assert.IsTrue(string.IsNullOrEmpty(GameManager.Instance.lastSavePath),
            "The isolated wave test must not load an on-disk user profile.");
        Assert.IsNotNull(LVManager.Instance, "GameplayWorld did not initialize LVManager.");
        Assert.IsNotNull(ZombieManager.Instance, "GameplayWorld did not initialize ZombieManager.");
        Assert.IsNotNull(MapManager.Instance, "WorldRuntime did not initialize MapManager.");

        UserSave originalProfile = GameManager.Instance.LocalPlayerSave;
        bool originalDifficulty = LevelSelector.Instance.IsEasy;
        bool originalDebug = PlayerManager.Instance.IsDebug;
        float originalTimeScale = Time.timeScale;
        GameManager.Instance.LocalPlayerSave = new UserSave
        {
            playerName = "WaveProgressionSmoke",
            CardSlotNum = 6
        };
        PlayerManager.Instance.IsDebug = false;
        LevelSelector.Instance.IsEasy = true;

        LVManager levelManager = LVManager.Instance;
        FieldInfo levelReadyField = typeof(LVManager).GetField(
            "levelReady", BindingFlags.Instance | BindingFlags.NonPublic);
        FieldInfo autoNextWaveField = typeof(LVManager).GetField(
            "AutoNextWaveCoroutine", BindingFlags.Instance | BindingFlags.NonPublic);
        FieldInfo bigWaveIndexField = typeof(LVManager).GetField(
            "BIGwaveNum", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.IsNotNull(levelReadyField, "LVManager levelReady state is unavailable.");
        Assert.IsNotNull(autoNextWaveField, "LVManager automatic wave coroutine state is unavailable.");
        Assert.IsNotNull(bigWaveIndexField, "LVManager big-wave index is unavailable.");
        Assert.AreEqual(0, MapManager.Instance.mapList.Count,
            "The isolated wave test must begin without pre-existing maps.");

        levelManager.StartGame(null, 10014);
        float levelDeadline = Time.realtimeSinceStartup + 25f;
        while (!(bool)levelReadyField.GetValue(levelManager) && Time.realtimeSinceStartup < levelDeadline)
            yield return null;
        Assert.IsTrue((bool)levelReadyField.GetValue(levelManager),
            "The real level 10014 did not finish initialization.");
        Assert.AreEqual(2, MapManager.Instance.mapList.Count,
            "Level 10014 must instantiate both yard maps.");
        Assert.AreEqual(9, LV.Instance.Weights[0].Count,
            "Easy level 10014 should expose nine configured waves.");
        CollectionAssert.AreEqual(new[] { 5, 8 }, LV.Instance.BigWaveNum,
            "Easy level 10014 big-wave indices changed unexpectedly.");

        Assert.IsNotNull(LV.Instance.BootyEvent, "Level 10014 did not configure its Almanac reward callback.");
        BootyRewardEventCount = 0;
        LV.Instance.BootyEvent += CountBootyRewardEvent;

        LV.Instance.SetupTime = Vector2.zero;
        levelManager.StartRunLv();
        float startDeadline = Time.realtimeSinceStartup + 15f;
        while (!levelManager.GameIsStart && Time.realtimeSinceStartup < startDeadline)
            yield return null;
        Assert.IsTrue(levelManager.GameIsStart, "Level 10014 did not enter Fighting.");

        // Accelerate scaled waits while preserving real coroutine ordering. Each
        // wave is still produced by LVManager.NextWave and completed through the
        // production ZombieBase.DirectDead -> ZombieManager all-dead callback.
        Time.timeScale = 10f;
        const int wavesToComplete = 9; // Includes both configured big waves and final settlement.
        for (int waveIndex = 0; waveIndex < wavesToComplete; waveIndex++)
        {
            float spawnDeadline = Time.realtimeSinceStartup + 20f;
            while (Time.realtimeSinceStartup < spawnDeadline &&
                   (autoNextWaveField.GetValue(levelManager) == null ||
                    ZombieManager.Instance.GetZombieNum() == 0))
                yield return null;

            Assert.AreEqual(waveIndex, levelManager.CurrLVWave,
                "Wave scheduler skipped or duplicated an index before completion.");
            Assert.IsNotNull(autoNextWaveField.GetValue(levelManager),
                "LVManager did not finish spawning wave " + waveIndex + ".");

            ZombieBase[] spawnedZombies = ZombieManager.Instance.GetAllZombies()
                .Where(zombie => zombie != null && zombie.gameObject.activeInHierarchy &&
                    zombie.Hp > 0 && zombie.State != ZombieState.Dead)
                .ToArray();
            Assert.Greater(spawnedZombies.Length, 0,
                "Production wave " + waveIndex + " completed without spawning any zombies.");

            if (waveIndex == 5)
            {
                Assert.AreEqual(1, (int)bigWaveIndexField.GetValue(levelManager),
                    "The configured big wave at index 5 did not advance the big-wave counter.");
                Assert.IsTrue(levelManager.isBigWave,
                    "The configured big wave at index 5 did not enter big-wave state.");
            }
            else if (waveIndex == 8)
            {
                Assert.AreEqual(2, (int)bigWaveIndexField.GetValue(levelManager),
                    "The configured final big wave at index 8 did not advance the big-wave counter.");
                Assert.IsTrue(levelManager.isBigWave,
                    "The configured final big wave at index 8 did not enter big-wave state.");
                Grid settlementGrid = MapManager.Instance.mapList[0].GridList
                    .FirstOrDefault(grid => grid != null);
                Assert.IsNotNull(settlementGrid, "The final-wave settlement map has no usable grid.");
                // SpawnBooty requires the last-dead position to resolve to a real map grid.
                spawnedZombies[spawnedZombies.Length - 1].transform.position = settlementGrid.Position;
            }

            foreach (ZombieBase zombie in spawnedZombies)
            {
                if (zombie != null && zombie.gameObject.activeInHierarchy && zombie.Hp > 0)
                    zombie.DirectDead(canDropItem: false, 0f, synClient: true);
            }

            float advanceDeadline = Time.realtimeSinceStartup + 10f;
            while (levelManager.CurrLVWave == waveIndex && Time.realtimeSinceStartup < advanceDeadline)
                yield return null;
            Assert.AreEqual(waveIndex + 1, levelManager.CurrLVWave,
                "The real all-zombies-dead callback did not advance wave " + waveIndex + ".");
        }

        Assert.AreEqual(9, levelManager.CurrLVWave,
            "The scheduler did not progress through all nine configured waves.");
        Assert.AreEqual(2, (int)bigWaveIndexField.GetValue(levelManager),
            "Both configured big waves must be counted exactly once.");
        Assert.IsTrue(levelManager.LvSpawnisOver,
            "The final wave did not mark the level spawn sequence complete.");
        Assert.IsTrue(levelManager.BootyIsAppeared,
            "Final all-zombies-dead settlement did not spawn the level reward.");
        Assert.IsNotNull(levelManager.OnlyBooty,
            "Final-wave settlement did not retain the spawned reward instance.");

        Booty reward = levelManager.OnlyBooty;
        Assert.IsNotNull(reward, "Final-wave settlement did not retain the spawned reward instance.");
        Assert.IsTrue(reward.gameObject.activeInHierarchy, "The spawned reward is not active for pickup.");
        Assert.IsFalse(GameManager.Instance.LocalPlayerSave.AlmanacUnLock,
            "The isolated profile unexpectedly started with Almanac unlocked.");

        Time.timeScale = 1f;
        Animator rewardAnimator = reward.GetComponent<Animator>();
        Assert.IsNotNull(rewardAnimator, "The spawned reward has no Animator.");
        rewardAnimator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        Assert.IsTrue(rewardAnimator.fireEvents, "The reward Animator must dispatch animation events.");

        // Exercise the production click and delegate, then advance the same
        // BootyShine clip deterministically so its FillScreen event is delivered.
        reward.OnMouseDown();
        Assert.AreEqual(1, BootyRewardEventCount,
            "The real pickup did not invoke the level reward exactly once.");
        Assert.IsTrue(GameManager.Instance.LocalPlayerSave.AlmanacUnLock,
            "The level 10014 reward callback did not unlock Almanac in the in-memory profile.");
        reward.OnMouseDown();
        Assert.AreEqual(1, BootyRewardEventCount,
            "A second pointer click awarded the reward more than once.");

        rewardAnimator.Update(0f);
        Assert.IsTrue(rewardAnimator.GetCurrentAnimatorStateInfo(0).IsName("BootyShine"),
            "The real pickup did not start the BootyShine animation.");
        rewardAnimator.Update(2.9f);
        rewardAnimator.Update(0.2f);

        FieldInfo awardBootyField = typeof(AwardScence).GetField(
            "Booty", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.IsNotNull(awardBootyField, "AwardScence private reward slot was not found.");
        float awardDeadline = Time.realtimeSinceStartup + 8f;
        while ((AwardScence.Instance == null ||
                !ReferenceEquals(awardBootyField.GetValue(AwardScence.Instance), reward)) &&
               Time.realtimeSinceStartup < awardDeadline)
            yield return null;

        Assert.IsNotNull(AwardScence.Instance,
            "The production award scene controller is missing after victory.");
        Assert.AreSame(reward, awardBootyField.GetValue(AwardScence.Instance),
            "BootyShine did not complete the EffectPanel -> GameWin -> AwardScence.JumpTo path.");
        Assert.AreSame(AwardScence.Instance.transform, reward.transform.parent,
            "GameWin did not move the collected reward under the award scene before clearing gameplay objects.");
        Assert.AreEqual(AwardScence.Instance.gameObject.scene, reward.gameObject.scene,
            "The collected reward remained in the gameplay scene and would be destroyed during reset.");
        rewardAnimator.Update(0f);
        Assert.AreEqual(LVState.Start, levelManager.CurrLVState,
            "The victory flow did not reset the level state before showing the award screen.");
        Assert.IsNull(levelManager.OnlyBooty,
            "The award transition did not consume the active Booty reference.");
        Assert.IsTrue(rewardAnimator.GetCurrentAnimatorStateInfo(0).IsName("BootyNormal"),
            "AwardScence did not move the collected reward into its display state.");
        MethodInfo reset = typeof(LVManager).GetMethod(
            "ResetScence", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.IsNotNull(reset, "LVManager.ResetScence is missing.");
        reset.Invoke(levelManager, null);
        Assert.AreEqual(0, ZombieManager.Instance.GetZombieNum(),
            "Wave-test cleanup did not clear active zombies.");
        Assert.AreEqual(0, MapManager.Instance.mapList.Count,
            "Wave-test cleanup did not clear both yard maps.");

        GameManager.Instance.LocalPlayerSave = originalProfile;
        PlayerManager.Instance.IsDebug = originalDebug;
        LevelSelector.Instance.IsEasy = originalDifficulty;
        Time.timeScale = originalTimeScale;
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator RealMowerKillsZombieThenSecondZombieTriggersDefeatAndRestart()
    {
        AssertIsolatedSandbox();

        Scene bootScene = EditorSceneManager.OpenScene("Assets/Scenes/Boot.unity", OpenSceneMode.Single);
        GameObject bootCanvas = bootScene.GetRootGameObjects()
            .FirstOrDefault(root => root != null && root.name == "Canvas");
        BootLoader bootLoader = bootCanvas != null ? bootCanvas.GetComponent<BootLoader>() : null;
        Assert.IsNotNull(bootLoader, "Boot scene Canvas is missing BootLoader.");
        bootLoader.enabled = false;
        yield return new EnterPlayMode();

        for (int frame = 0; frame < 120 && GameManager.Instance == null; frame++)
            yield return null;
        Assert.IsNotNull(GameManager.Instance, "Boot did not initialize GameManager.");

        Scene level0 = SceneManager.GetSceneByName("level0");
        if (!level0.isLoaded)
        {
            AsyncOperation load = SceneManager.LoadSceneAsync("level0", LoadSceneMode.Single);
            Assert.IsNotNull(load, "Could not load level0 in the isolated mower test project.");
            while (!load.isDone)
                yield return null;
        }

        float startupDeadline = Time.realtimeSinceStartup + 90f;
        while (Time.realtimeSinceStartup < startupDeadline &&
               (!FrontendCatalogSceneBootstrap.IsReady || !GameManager.Instance.IsStartupReady) &&
               string.IsNullOrEmpty(FrontendCatalogSceneBootstrap.LoadError))
            yield return null;

        Assert.IsTrue(string.IsNullOrEmpty(FrontendCatalogSceneBootstrap.LoadError),
            "Additive runtime startup failed: " + FrontendCatalogSceneBootstrap.LoadError);
        Assert.IsTrue(FrontendCatalogSceneBootstrap.IsReady, "Additive runtime scenes did not become ready.");
        Assert.IsTrue(GameManager.Instance.IsStartupReady, "GameManager did not become startup-ready.");
        Assert.IsTrue(string.IsNullOrEmpty(GameManager.Instance.lastSavePath),
            "The isolated mower test must not load an on-disk user profile.");
        Assert.IsNotNull(LVManager.Instance, "GameplayWorld did not initialize LVManager.");
        Assert.IsNotNull(ZombieManager.Instance, "GameplayWorld did not initialize ZombieManager.");
        Assert.IsNotNull(MapManager.Instance, "WorldRuntime did not initialize MapManager.");

        UserSave originalProfile = GameManager.Instance.LocalPlayerSave;
        bool originalDifficulty = LevelSelector.Instance.IsEasy;
        bool originalDebug = PlayerManager.Instance.IsDebug;
        float originalTimeScale = Time.timeScale;
        GameManager.Instance.LocalPlayerSave = new UserSave
        {
            playerName = "MowerDefeatSmoke",
            CardSlotNum = 6
        };
        PlayerManager.Instance.IsDebug = false;
        LevelSelector.Instance.IsEasy = true;
        Time.timeScale = 1f;

        LVManager levelManager = LVManager.Instance;
        FieldInfo levelReadyField = typeof(LVManager).GetField(
            "levelReady", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.IsNotNull(levelReadyField, "LVManager levelReady state is unavailable.");
        Assert.AreEqual(0, MapManager.Instance.mapList.Count,
            "The isolated mower test must begin without pre-existing maps.");

        levelManager.StartGame(null, 10014);
        float levelDeadline = Time.realtimeSinceStartup + 25f;
        while (!(bool)levelReadyField.GetValue(levelManager) && Time.realtimeSinceStartup < levelDeadline)
            yield return null;
        Assert.IsTrue((bool)levelReadyField.GetValue(levelManager),
            "The real level 10014 did not finish initialization.");
        Assert.AreEqual(2, MapManager.Instance.mapList.Count,
            "Level 10014 must instantiate both yard maps.");

        LV.Instance.SetupTime = Vector2.zero;
        levelManager.StartRunLv();
        float startDeadline = Time.realtimeSinceStartup + 15f;
        while (!levelManager.GameIsStart && Time.realtimeSinceStartup < startDeadline)
            yield return null;
        Assert.IsTrue(levelManager.GameIsStart, "Level 10014 did not enter Fighting.");
        levelManager.StopAllCoroutines();
        ZombieManager.Instance.ClearAllZombie();

        BackYard backyard = MapManager.Instance.mapList.OfType<BackYard>().FirstOrDefault();
        Assert.IsNotNull(backyard, "Level 10014 did not create its BackYard map.");
        FieldInfo mowersField = typeof(MapBase).GetField("mowers", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.IsNotNull(mowersField, "MapBase mower collection is unavailable.");
        List<LawnMower> mowers = mowersField.GetValue(backyard) as List<LawnMower>;
        Assert.IsNotNull(mowers, "BackYard mower collection was not initialized.");
        Assert.AreEqual(6, mowers.Count, "BackYard must create one production mower for each lane.");

        LawnMower mower = mowers[0];
        Assert.IsNotNull(mower, "BackYard lane 0 mower is missing.");
        Assert.IsTrue(mower.gameObject.activeInHierarchy, "BackYard lane 0 mower is not active.");
        Grid laneGrid = mower.CurrGrid;
        Assert.IsNotNull(laneGrid, "BackYard mower has no initialized lane grid.");
        float mowerStartX = mower.transform.position.x;

        StatsRecorder.EnsureStatsCapacity();
        List<int> stats = GameManager.Instance.StatsAcvSave.OtherStats;
        int mowerStartsBefore = stats[(int)StatsEnum.MowerStartNum];
        int failuresBefore = stats[(int)StatsEnum.FailNum];
        int restartsBefore = stats[(int)StatsEnum.ReStartNum];

        ZombieBase firstZombie = ZombieManager.Instance.UpdateZombie(ZombieType.NormalZombie, laneGrid.Position);
        Assert.IsNotNull(firstZombie, "ZombieManager could not spawn the real NormalZombie for mower activation.");
        PropertyInfo zombieSpeed = typeof(ZombieBase).GetProperty(
            "Speed", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.IsNotNull(zombieSpeed, "ZombieBase movement speed is unavailable for deterministic test pacing.");
        zombieSpeed.SetValue(firstZombie, 5f, null);
        firstZombie.transform.position = new Vector3(
            mowerStartX + 0.05f,
            laneGrid.Position.y,
            0f);
        Assert.AreSame(backyard, firstZombie.GetCurrentMap(),
            "The first zombie did not remain on the mower's BackYard map.");
        Assert.AreEqual(laneGrid.Point.y, firstZombie.CurrLine,
            "The first zombie did not enter the mower's lane.");

        float mowerActivationDeadline = Time.realtimeSinceStartup + 4f;
        while (Time.realtimeSinceStartup < mowerActivationDeadline &&
               (!mower.IsRun || (firstZombie != null && !firstZombie.GetDead())))
            yield return null;
        Assert.IsTrue(mower.IsRun,
            "The production LawnMower.Update path did not launch the mower when a zombie reached its lane.");
        Assert.IsTrue(firstZombie == null || firstZombie.GetDead(),
            "The launched mower did not naturally kill the first zombie in its lane.");
        Assert.AreEqual(mowerStartsBefore + 1, stats[(int)StatsEnum.MowerStartNum],
            "The first real mower launch was not recorded exactly once.");

        float mowerMoveDeadline = Time.realtimeSinceStartup + 3f;
        while (mower.transform.position.x < mowerStartX + 0.3f &&
               Time.realtimeSinceStartup < mowerMoveDeadline)
            yield return null;
        Assert.Greater(mower.transform.position.x, mowerStartX + 0.2f,
            "The launched mower did not travel across its lane.");

        ZombieBase leakingZombie = ZombieManager.Instance.UpdateZombie(ZombieType.NormalZombie, laneGrid.Position);
        Assert.IsNotNull(leakingZombie, "ZombieManager could not spawn the second real NormalZombie.");
        zombieSpeed.SetValue(leakingZombie, 0.5f, null);
        leakingZombie.transform.position = new Vector3(
            backyard.EndLine + 0.25f,
            laneGrid.Position.y,
            0f);
        Assert.AreSame(backyard, leakingZombie.GetCurrentMap(),
            "The second zombie left the BackYard map before reaching the end line.");

        OverPanel overPanel = UIManager.Instance.OverPanelPresentation as OverPanel;
        Assert.IsNotNull(overPanel, "UIManager did not resolve the production OverPanel presenter.");
        float defeatDeadline = Time.realtimeSinceStartup + 5f;
        while (!overPanel.gameObject.activeInHierarchy && Time.realtimeSinceStartup < defeatDeadline)
            yield return null;
        Assert.IsTrue(overPanel.gameObject.activeInHierarchy,
            "A second zombie naturally crossing BackYard.EndLine did not show the defeat panel.");
        Assert.Less(leakingZombie.transform.position.x, backyard.EndLine,
            "The second zombie did not cross the map end line before defeat.");
        Assert.AreEqual(failuresBefore + 1, stats[(int)StatsEnum.FailNum],
            "Natural mower bypass defeat did not record exactly one failed level.");

        Animator defeatAnimator = overPanel.GetComponent<Animator>();
        Assert.IsNotNull(defeatAnimator, "The production OverPanel Animator is missing.");
        defeatAnimator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        defeatAnimator.Update(0f);
        Assert.IsTrue(defeatAnimator.GetCurrentAnimatorStateInfo(0).IsName("OverPanel"),
            "The real defeat did not start the production OverPanel animation.");
        // OverPanel.anim contains the production AnimtionOver event at t=2s.
        defeatAnimator.Update(2.1f);
        LogPanel logPanel = UIManager.Instance.LogPanel as LogPanel;
        Assert.IsNotNull(logPanel, "UIManager did not resolve the production LogPanel presenter.");
        Assert.IsTrue(logPanel.gameObject.activeInHierarchy,
            "The OverPanel completion event did not display the restart confirmation.");

        LevelSelector selector = LevelSelector.Instance;
        FieldInfo currentLevelIdField = typeof(LevelSelector).GetField(
            "CurrLvId", BindingFlags.Instance | BindingFlags.NonPublic);
        PropertyInfo selectedLevelSave = typeof(LevelSelector).GetProperty(
            "SelectedLvSave", BindingFlags.Instance | BindingFlags.Public);
        Assert.IsNotNull(selector, "LevelSelector is missing for the production restart callback.");
        Assert.IsNotNull(currentLevelIdField, "LevelSelector current level id is unavailable.");
        Assert.IsNotNull(selectedLevelSave, "LevelSelector selected save property is unavailable.");
        LvSave restartSave = GameManager.Instance.GetLvSave(10014) ?? new LvSave { LvId = 10014 };
        restartSave.LvId = 10014;
        currentLevelIdField.SetValue(selector, 10014);
        selectedLevelSave.SetValue(selector, restartSave, null);

        logPanel.Confirm();
        Assert.AreEqual(restartsBefore + 1, stats[(int)StatsEnum.ReStartNum],
            "The production LogPanel confirm action did not invoke ReStartGame exactly once.");

        float restartDeadline = Time.realtimeSinceStartup + 25f;
        while (Time.realtimeSinceStartup < restartDeadline &&
               (!(bool)levelReadyField.GetValue(levelManager) ||
                MapManager.Instance.mapList.Count != 2 ||
                overPanel.gameObject.activeInHierarchy ||
                logPanel.gameObject.activeInHierarchy))
            yield return null;

        Assert.IsTrue((bool)levelReadyField.GetValue(levelManager),
            "ReStartGame did not initialize level 10014 again.");
        Assert.AreEqual(2, MapManager.Instance.mapList.Count,
            "The restarted level did not recreate both yard maps.");
        Assert.IsFalse(overPanel.gameObject.activeInHierarchy,
            "The defeat panel remained visible after restart.");
        Assert.IsFalse(logPanel.gameObject.activeInHierarchy,
            "The restart confirmation remained visible after restart.");
        Assert.AreEqual(LVState.Start, levelManager.CurrLVState,
            "The restart callback did not return level 10014 to its ready state.");
        Assert.IsFalse(levelManager.GameIsStart,
            "The restarted level should be ready before the next StartRunLv action.");
        Assert.IsTrue(firstZombie == null || !firstZombie.gameObject.activeInHierarchy,
            "Restart retained the first zombie from the mower test.");
        Assert.IsTrue(leakingZombie == null || !leakingZombie.gameObject.activeInHierarchy,
            "Restart retained the zombie that caused defeat.");
        Assert.AreEqual(mowerStartsBefore + 1, stats[(int)StatsEnum.MowerStartNum],
            "Restart unexpectedly launched an additional mower.");

        BackYard restartedBackyard = MapManager.Instance.mapList.OfType<BackYard>().FirstOrDefault();
        Assert.IsNotNull(restartedBackyard, "Restart did not recreate BackYard.");
        List<LawnMower> restartedMowers = mowersField.GetValue(restartedBackyard) as List<LawnMower>;
        Assert.IsNotNull(restartedMowers, "Restarted BackYard mower collection was not initialized.");
        Assert.AreEqual(6, restartedMowers.Count,
            "Restart did not restore all six lane mowers.");
        Assert.IsTrue(restartedMowers.All(candidate => candidate != null && !candidate.IsRun),
            "Restarted lane mowers must return to their idle positions.");
        levelManager.StartRunLv();
        float restartedGameDeadline = Time.realtimeSinceStartup + 15f;
        while (!levelManager.GameIsStart && Time.realtimeSinceStartup < restartedGameDeadline)
            yield return null;
        Assert.IsTrue(levelManager.GameIsStart,
            "The restarted level could not begin a new gameplay session.");


        MethodInfo reset = typeof(LVManager).GetMethod(
            "ResetScence", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.IsNotNull(reset, "LVManager.ResetScence is missing.");
        reset.Invoke(levelManager, null);
        GameManager.Instance.LocalPlayerSave = originalProfile;
        PlayerManager.Instance.IsDebug = originalDebug;
        LevelSelector.Instance.IsEasy = originalDifficulty;
        Time.timeScale = originalTimeScale;
        yield return new ExitPlayMode();
    }
    [UnityTest]
    public IEnumerator RealLevelCanPlacePeashooterFirePeaDamageZombieAndReturnProjectileToPool()
    {
        AssertIsolatedSandbox();

        Scene bootScene = EditorSceneManager.OpenScene("Assets/Scenes/Boot.unity", OpenSceneMode.Single);
        GameObject bootCanvas = bootScene.GetRootGameObjects()
            .FirstOrDefault(root => root != null && root.name == "Canvas");
        BootLoader bootLoader = bootCanvas != null ? bootCanvas.GetComponent<BootLoader>() : null;
        Assert.IsNotNull(bootLoader, "Boot scene Canvas is missing BootLoader.");
        bootLoader.enabled = false;
        yield return new EnterPlayMode();

        for (int frame = 0; frame < 120 && GameManager.Instance == null; frame++)
            yield return null;
        Assert.IsNotNull(GameManager.Instance, "Boot did not initialize GameManager.");

        Scene level0 = SceneManager.GetSceneByName("level0");
        if (!level0.isLoaded)
        {
            AsyncOperation load = SceneManager.LoadSceneAsync("level0", LoadSceneMode.Single);
            Assert.IsNotNull(load, "Could not load level0 in the isolated test project.");
            while (!load.isDone)
                yield return null;
        }

        float startupDeadline = Time.realtimeSinceStartup + 90f;
        while (Time.realtimeSinceStartup < startupDeadline &&
               (!FrontendCatalogSceneBootstrap.IsReady || !GameManager.Instance.IsStartupReady) &&
               string.IsNullOrEmpty(FrontendCatalogSceneBootstrap.LoadError))
            yield return null;

        Assert.IsTrue(string.IsNullOrEmpty(FrontendCatalogSceneBootstrap.LoadError),
            "Additive runtime startup failed: " + FrontendCatalogSceneBootstrap.LoadError);
        Assert.IsTrue(FrontendCatalogSceneBootstrap.IsReady, "Additive runtime scenes did not become ready.");
        Assert.IsTrue(GameManager.Instance.IsStartupReady, "GameManager did not become startup-ready.");
        Assert.IsTrue(string.IsNullOrEmpty(GameManager.Instance.lastSavePath),
            "The isolated test must not load an on-disk user profile.");

        Assert.IsNotNull(MapManager.Instance, "WorldRuntime did not initialize MapManager.");
        Assert.IsNotNull(PlayerManager.Instance, "GameplayWorld did not initialize PlayerManager.");
        Assert.IsNotNull(PlantManager.Instance, "GameplayWorld did not initialize PlantManager.");
        Assert.IsNotNull(ZombieManager.Instance, "GameplayWorld did not initialize ZombieManager.");
        Assert.IsNotNull(LVManager.Instance, "GameplayWorld did not initialize LVManager.");
        Assert.IsNotNull(SeedBank.Instance, "GameplayUI did not initialize SeedBank.");
        Assert.IsNotNull(PoolManager.Instance, "Core services did not initialize PoolManager.");
        Assert.IsNotNull(GameManager.Instance.GameConf, "GameConf was not loaded.");
        Assert.IsNotNull(GameManager.Instance.GameConf.Pea, "GameConf.Pea is required for the projectile test.");
        Assert.IsNotNull(GameManager.Instance.GameConf.PeaParticle,
            "GameConf.PeaParticle is required for the projectile hit effect.");

        UserSave originalProfile = GameManager.Instance.LocalPlayerSave;
        bool originalDifficulty = LevelSelector.Instance.IsEasy;
        bool originalDebug = PlayerManager.Instance.IsDebug;
        GameManager.Instance.LocalPlayerSave = new UserSave
        {
            playerName = "PlacementCombatSmoke",
            CardSlotNum = 6
        };
        PlayerManager.Instance.IsDebug = false;
        LevelSelector.Instance.IsEasy = true;

        LVManager levelManager = LVManager.Instance;
        FieldInfo levelReadyField = typeof(LVManager).GetField(
            "levelReady", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.IsNotNull(levelReadyField, "LVManager levelReady state is unavailable.");
        Assert.AreEqual(0, MapManager.Instance.mapList.Count,
            "The isolated level-start test must begin without pre-existing maps.");
        levelManager.StartGame(null, 10014);
        float levelDeadline = Time.realtimeSinceStartup + 25f;
        while (!(bool)levelReadyField.GetValue(levelManager) && Time.realtimeSinceStartup < levelDeadline)
            yield return null;
        Assert.IsTrue((bool)levelReadyField.GetValue(levelManager),
            "The real level 10014 did not finish initialization.");
        Assert.AreEqual(2, MapManager.Instance.mapList.Count,
            "The selected level must instantiate both yard maps.");
        Assert.IsNotNull(LV.Instance, "The level data singleton is missing after StartGame.");

        LV.Instance.SetupTime = Vector2.zero;
        levelManager.StartRunLv();
        float startSequenceDeadline = Time.realtimeSinceStartup + 15f;
        while (!levelManager.GameIsStart && Time.realtimeSinceStartup < startSequenceDeadline)
            yield return null;
        Assert.IsTrue(levelManager.GameIsStart, "The level did not enter Fighting after the start callback.");

        float waveDeadline = Time.realtimeSinceStartup + 12f;
        while (ZombieManager.Instance.GetZombieNum() == 0 && Time.realtimeSinceStartup < waveDeadline)
            yield return null;
        Assert.Greater(ZombieManager.Instance.GetZombieNum(), 0,
            "The first production wave did not spawn a zombie.");
        yield return VerifyPlantPlacementAndProjectileCombat(levelManager);

        FieldInfo selectedLevelId = typeof(LevelSelector).GetField(
            "CurrLvId", BindingFlags.Instance | BindingFlags.NonPublic);
        PropertyInfo selectedLevelSave = typeof(LevelSelector).GetProperty(
            "SelectedLvSave", BindingFlags.Instance | BindingFlags.Public);
        Assert.IsNotNull(selectedLevelId, "LevelSelector current level field is missing.");
        Assert.IsNotNull(selectedLevelSave, "LevelSelector selected level property is missing.");
        MethodInfo selectedLevelSetter = selectedLevelSave.GetSetMethod(true);
        Assert.IsNotNull(selectedLevelSetter, "LevelSelector selected level setter is missing.");
        selectedLevelId.SetValue(LevelSelector.Instance, 10014);
        selectedLevelSetter.Invoke(LevelSelector.Instance, new object[] { new LvSave { LvId = 10014 } });

        OverPanel defeatPanel = UIManager.Instance.OverPanelPresentation as OverPanel;
        Assert.IsNotNull(defeatPanel, "The defeat animation callback lost its OverPanel provider.");
        defeatPanel.AnimtionOver();
        LogPanel restartDialog = UIManager.Instance.LogPanel as LogPanel;
        Assert.IsNotNull(restartDialog, "The defeat animation did not resolve the LogPanel provider.");
        Assert.IsTrue(restartDialog.gameObject.activeSelf,
            "OverPanel.AnimtionOver did not display the restart confirmation dialog.");
        restartDialog.Confirm();

        float restartDeadline = Time.realtimeSinceStartup + 30f;
        while (!(bool)levelReadyField.GetValue(levelManager) && Time.realtimeSinceStartup < restartDeadline)
            yield return null;
        Assert.IsTrue((bool)levelReadyField.GetValue(levelManager),
            "ReStartGame did not reload the selected level through LevelSelector.StartCurrGame.");
        Assert.AreEqual(2, MapManager.Instance.mapList.Count,
            "ReStartGame did not recreate both yard maps.");
        OverPanel restartedOverPanel = UIManager.Instance != null
            ? UIManager.Instance.OverPanelPresentation as OverPanel
            : null;
        Assert.IsNotNull(restartedOverPanel, "The game-over presentation provider disappeared during restart.");
        Assert.IsFalse(restartedOverPanel.gameObject.activeSelf,
            "ReStartGame did not hide the game-over presentation.");
        Assert.IsFalse(restartDialog.gameObject.activeSelf,
            "The LogPanel confirmation handler did not close the dialog before restarting.");

        float awardUnloadDeadline = Time.realtimeSinceStartup + 8f;
        while (AwardScence.Instance != null && Time.realtimeSinceStartup < awardUnloadDeadline)
            yield return null;
        Assert.IsNull(AwardScence.Instance,
            "FrontendAward should remain unloaded until a level is won.");
        Assert.IsNotNull(StartSceneManager.Instance,
            "The extracted frontend did not register StartSceneManager.");
        Assert.IsNotNull(SelectMap.Instance,
            "The extracted frontend did not register the map-series selection provider.");
        Assert.IsTrue(SelectMap.Instance.TrySelectSeries(1),
            "The real first map-series stone could not be selected for the victory continuation.");
        Assert.IsTrue(GameManager.Instance.TryGetSelectedSeriesCounts(
                out int adventureCount, out _, out _),
            "The map-series registry did not expose the selected adventure count.");
        Assert.Greater(adventureCount, LV.Instance.CurrLvId % 10000,
            "The smoke level is outside the selected adventure series; victory must not auto-advance it.");
        levelManager.GameWin(null);
        float awardLoadDeadline = Time.realtimeSinceStartup + 15f;
        while ((AwardScence.Instance == null ||
                typeof(AwardScence).GetField("ContinueEvent", BindingFlags.Instance | BindingFlags.NonPublic)
                    ?.GetValue(AwardScence.Instance) == null) &&
               Time.realtimeSinceStartup < awardLoadDeadline)
            yield return null;
        Assert.IsNotNull(AwardScence.Instance,
            "GameWin did not load the optional FrontendAward scene.");
        Assert.AreEqual(LVState.Start, levelManager.CurrLVState,
            "GameWin did not reset the level state before presenting the award scene.");
        Assert.AreEqual(0, MapManager.Instance.mapList.Count,
            "GameWin did not reset the two yard maps before presenting the award scene.");
        Assert.AreEqual(0, ZombieManager.Instance.GetZombieNum(),
            "GameWin did not clear the restarted wave before presenting the award scene.");
        FieldInfo awardContinueField = typeof(AwardScence).GetField(
            "ContinueEvent", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.IsNotNull(awardContinueField, "AwardScence continuation callback field is missing.");
        Assert.IsNotNull(awardContinueField.GetValue(AwardScence.Instance),
            "GameWin did not register the level-continuation callback on AwardScence.");

        UnityAction awardContinue = awardContinueField.GetValue(AwardScence.Instance) as UnityAction;
        Assert.IsNotNull(awardContinue, "AwardScence did not retain its production continuation callback.");
        awardContinueField.SetValue(AwardScence.Instance, null);
        awardContinue.Invoke();
        float victoryContinueDeadline = Time.realtimeSinceStartup + 30f;
        while (!(bool)levelReadyField.GetValue(levelManager) &&
               Time.realtimeSinceStartup < victoryContinueDeadline)
            yield return null;
        Assert.IsTrue((bool)levelReadyField.GetValue(levelManager),
            "The AwardScence continue handler did not load the next adventure level.");
        Assert.AreEqual(2, MapManager.Instance.mapList.Count,
            "The award continue callback did not recreate both yard maps.");

        MethodInfo reset = typeof(LVManager).GetMethod(
            "ResetScence", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.IsNotNull(reset, "LVManager.ResetScence is missing.");
        reset.Invoke(levelManager, null);
        Assert.IsFalse(PlantManager.Instance.plants.Any(plant => plant != null),
            "Final cleanup did not clear the placed plant registry.");
        Assert.AreEqual(0, MapManager.Instance.mapList.Count,
            "Final cleanup did not clear the restarted maps.");
        Assert.AreEqual(0, ZombieManager.Instance.GetZombieNum(),
            "Final cleanup did not clear the restarted wave.");

        GameManager.Instance.LocalPlayerSave = originalProfile;
        PlayerManager.Instance.IsDebug = originalDebug;
        LevelSelector.Instance.IsEasy = originalDifficulty;

        yield return new ExitPlayMode();
    }

    [UnityTearDown]
    public IEnumerator ExitPlayModeAfterFailure()
    {
        Time.timeScale = 1f;
        if (Application.isPlaying)
            yield return new ExitPlayMode();
    }

    private static void AssertIsolatedSandbox()
    {
        string expectedRoot = Environment.GetEnvironmentVariable(SandboxRootEnvironmentVariable);
        Assert.IsFalse(string.IsNullOrWhiteSpace(expectedRoot),
            "Set " + SandboxRootEnvironmentVariable + " to the disposable project root.");
        string actualRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."))
            .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        expectedRoot = Path.GetFullPath(expectedRoot)
            .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        Assert.IsTrue(string.Equals(actualRoot, expectedRoot, StringComparison.OrdinalIgnoreCase),
            "Refusing to run outside the disposable project copy. Actual: " + actualRoot);
        Assert.AreEqual("PavoAuditSandbox", Application.companyName);
        Assert.AreEqual("CanvasReadiness", Application.productName);
        string saveRoot = Path.Combine(actualRoot, "saves");
        if (Directory.Exists(saveRoot))
        {
            Assert.IsEmpty(Directory.GetDirectories(saveRoot, "*", SearchOption.AllDirectories),
                "The isolated test sandbox must not contain user profile directories.");
            string[] unexpectedFiles = Directory.GetFiles(saveRoot, "*", SearchOption.TopDirectoryOnly)
                .Where(file => !string.Equals(Path.GetFileName(file), "Setting.smf", StringComparison.OrdinalIgnoreCase))
                .ToArray();
            Assert.IsEmpty(unexpectedFiles, "The isolated test sandbox must not contain user save files.");
        }
        Assert.IsFalse(Directory.Exists(Path.Combine(actualRoot, "custom")),
            "The isolated test sandbox must not contain imported custom content.");
    }

    private static IEnumerator VerifyPlantPlacementAndProjectileCombat(LVManager levelManager)
    {
        MapBase firstMap = MapManager.Instance.mapList.FirstOrDefault(map =>
            map != null && !map.IsFacingLeft && map.GridList != null && map.GridList.Count > 0);
        Assert.IsNotNull(firstMap,
            "StartGame did not create a right-facing map with initialized grid cells for rightward projectile coverage.");
        FixtureEventAnimatorStates.Clear();
        HashSet<PlantBase> preexistingActivePlants = new HashSet<PlantBase>(
            Resources.FindObjectsOfTypeAll<PlantBase>().Where(plant => plant != null &&
                plant.gameObject.scene.IsValid() && plant.gameObject.activeInHierarchy && plant.CurrMap == firstMap));

        PlantBase selectedPlant = PlantManager.Instance.GetNewPlant(PlantType.PeaShooter);
        Assert.IsNotNull(selectedPlant, "PlantManager could not create the configured Peashooter prefab.");
        PeaShooter peaShooter = selectedPlant.GetComponent<PeaShooter>();
        Assert.IsNotNull(peaShooter, "The Peashooter prefab is missing its PeaShooter component.");
        Assert.IsNotNull(selectedPlant.transform.Find("Animation"),
            "The Peashooter prefab is missing the Animation hierarchy.");
        Assert.IsNotNull(selectedPlant.transform.Find("icetrap"),
            "The Peashooter prefab is missing the icetrap renderer hierarchy.");

        List<ZombieBase> existingZombies = ZombieManager.Instance.GetAllZombies()
            .Concat(ZombieManager.Instance.GetAllHypZombies())
            .Where(zombie => zombie != null && zombie.gameObject.activeInHierarchy &&
                zombie.Hp > 0 && zombie.State != ZombieState.Dead && zombie.CurrGrid != null &&
                MapManager.Instance.GetCurrMap(zombie.transform.position) == firstMap)
            .ToList();
        var placementCandidate = firstMap.GridList
            .Where(grid =>
            grid != null &&
            !grid.isWaterGrid && !grid.isHavePuddle && !grid.isHardGrid &&
            !grid.isEmpty && !grid.isOccupied &&
            grid.IceRoadNum == 0 && !grid.HaveGraveStone && !grid.HaveCrater &&
            (grid.Vases == null || grid.Vases.Count == 0) &&
            grid.CurrPlantBase == null &&
            PlantPlacementRules.CanPlaceOnGrid(selectedPlant, grid, false))
            .Select(grid => new
            {
                Grid = grid,
                Target = ZombieManager.Instance.GetZombieByLineMinDistance(
                    grid.Point.y, grid.Position, false, false)
            })
            .Where(candidate => candidate.Target != null &&
                candidate.Target.CurrMap == firstMap &&
                candidate.Target.GetType() == typeof(Zombie) &&
                candidate.Target.zombieType == ZombieType.NormalZombie &&
                !candidate.Target.invincible && candidate.Target.Hp > 0 &&
                candidate.Target.transform.position.x > candidate.Grid.Position.x + 1.5f)
            .OrderBy(candidate => candidate.Target.transform.position.x - candidate.Grid.Position.x)
            .FirstOrDefault();
        Grid placementGrid = placementCandidate != null ? placementCandidate.Grid : null;
        ZombieBase target = placementCandidate != null ? placementCandidate.Target : null;
        if (placementGrid == null || target == null)
        {
            UnityEngine.Object.Destroy(selectedPlant.gameObject);
            Assert.Fail("No valid Peashooter grass cell has a normal first-map zombie as its nearest target to the right. " +
                "; mapFacingLeft=" + firstMap.IsFacingLeft +
                "; grids=" + firstMap.GridList.Count);
        }

        FieldInfo targetHpField = typeof(ZombieBase).GetField(
            "hp", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.IsNotNull(targetHpField, "ZombieBase HP storage is unavailable for deterministic test isolation.");
        List<ZombieBase> fixtureSpawnedZombies = new List<ZombieBase>();
        Dictionary<ZombieBase, ZombieState> pausedZombieStates = new Dictionary<ZombieBase, ZombieState>();
        string playerName = null;
        Animator eventAnimator = null;
        bool eventAnimatorOriginalEnabled = false;
        try
        {
        bool hasSecondNormalZombie = existingZombies.Any(zombie => zombie != null && zombie != target &&
            zombie.gameObject.activeInHierarchy && zombie.Hp > 0 && zombie.GetType() == typeof(Zombie) &&
            zombie.CurrLine != target.CurrLine);
        if (!hasSecondNormalZombie)
        {
            // The selected real level may begin with only one live zombie. Spawn
            // one deterministic same-map target on another lane for splash/AOE
            // assertions. Keep its collider disabled while parked so it cannot
            // intercept the primary lane's production projectiles.
            int maxMapLine = firstMap.GridList.Where(grid => grid != null).Max(grid => grid.Point.y);
            int supportLine = target.CurrLine < maxMapLine ? target.CurrLine + 1 : target.CurrLine - 1;
            Grid supportGrid = firstMap.GridList.FirstOrDefault(grid => grid != null && grid.Point.y == supportLine);
            Assert.IsNotNull(supportGrid,
                "The selected map has no adjacent lane for the deterministic projectile splash target.");
            ZombieBase splashSupport = ZombieManager.Instance.UpdateZombie(
                ZombieType.NormalZombie,
                supportGrid.Position);
            if (splashSupport != null)
                fixtureSpawnedZombies.Add(splashSupport);
            Assert.IsNotNull(splashSupport,
                "ZombieManager could not create the deterministic second NormalZombie for projectile splash tests.");
            Assert.AreNotSame(target, splashSupport,
                "Projectile splash coverage requires a second distinct NormalZombie instance.");
            Assert.AreSame(firstMap, splashSupport.CurrMap,
                "The deterministic splash target was not initialized on the selected map.");
            Assert.AreEqual(typeof(Zombie), splashSupport.GetType(),
                "The deterministic splash target must use the production NormalZombie component.");
            targetHpField.SetValue(splashSupport, 10000);
            splashSupport.collider2d.enabled = false;
            existingZombies.Add(splashSupport);
        }

        foreach (ZombieBase zombie in existingZombies)
        {
            if (zombie == null || zombie == target || zombie.State == ZombieState.Dead)
                continue;
            pausedZombieStates[zombie] = zombie.State;
            zombie.State = ZombieState.Idel;
        }
        target.State = ZombieState.Idel;
        targetHpField.SetValue(target, 10000);
        int combatLine = target.CurrLine;

        playerName = GameManager.Instance.LocalPlayerSave.playerName;
        Assert.IsTrue(SeedBank.Instance.CheckPlant(selectedPlant, placementGrid, -2, playerName),
            "The production SeedBank.CheckPlant facade rejected an available grass cell.");
        Assert.IsTrue(SeedBank.Instance.PlantConfirm(selectedPlant, placementGrid, -2, 0, playerName),
            "The production SeedBank.PlantConfirm transaction failed to place the Peashooter.");
        Assert.AreSame(selectedPlant, placementGrid.CurrPlantBase,
            "The committed plant was not assigned to the grid.");
        Assert.AreSame(placementGrid, selectedPlant.currGrid,
            "The committed plant did not retain its grid reference.");
        Assert.IsFalse(selectedPlant.IsFacingLeft,
            "The Peashooter must face the rightward target selected by the fixture.");
        Assert.IsTrue(PlantManager.Instance.plants.Contains(selectedPlant),
            "The committed plant was not registered in PlantManager.");
        Assert.IsTrue(selectedPlant.transform.IsChildOf(PlantManager.Instance.RuntimeObjectsRoot),
            "The committed plant escaped the shared RuntimeObjects root.");
        // The selected level may be night-time; normal plants can legitimately
        // enter their random sleep state, and frost can trap any plant. Wake/thaw
        // through the same public gameplay events before waiting for the real
        // Peashooter Animator event to spawn its first projectile.
        if (selectedPlant.isSleeping)
            selectedPlant.GoAwake();
        FieldInfo iceTrapField = typeof(PlantBase).GetField(
            "isIcetrap", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.IsNotNull(iceTrapField, "PlantBase ice-trap state is unavailable.");
        if ((bool)iceTrapField.GetValue(selectedPlant))
            selectedPlant.BurnEvent();
        Assert.IsFalse(selectedPlant.isSleeping,
            "The Peashooter remained asleep after the production wake event.");
        Assert.IsFalse((bool)iceTrapField.GetValue(selectedPlant),
            "The Peashooter remained frozen after the production thaw event.");

        Animator[] plantAnimators = selectedPlant.GetComponentsInChildren<Animator>(includeInactive: true);
        Assert.GreaterOrEqual(plantAnimators.Length, 2,
            "The production Peashooter prefab must retain both its root and Animation-child Animator components.");
        PlantAnimEvent plantAnimEvent = selectedPlant.GetComponentInChildren<PlantAnimEvent>(true);
        Assert.IsNotNull(plantAnimEvent,
            "The production Peashooter is missing its nested PlantAnimEvent receiver.");
        eventAnimator = plantAnimEvent.GetComponent<Animator>();
        Assert.IsNotNull(eventAnimator, "The Peashooter PlantAnimEvent receiver must share its Animator object.");
        eventAnimatorOriginalEnabled = eventAnimator.enabled;
        // Only the Animator that owns the animation-event receiver can emit the
        // autonomous shot; leave the separate root Animator untouched.
        eventAnimator.enabled = false;
        Pea[] projectilesBeforeFire = Resources.FindObjectsOfTypeAll<Pea>()
            .Where(pea => pea != null && pea.gameObject.scene.IsValid() && pea.gameObject.activeInHierarchy)
            .ToArray();
        peaShooter.SpecialAnimEvent1();
        Pea projectile = Resources.FindObjectsOfTypeAll<Pea>().FirstOrDefault(pea =>
            pea != null && pea.gameObject.scene.IsValid() && pea.gameObject.activeInHierarchy &&
            !projectilesBeforeFire.Contains(pea));
        Assert.IsNotNull(projectile,
            "PeaShooter.SpecialAnimEvent1 did not spawn an active pooled Pea projectile.");
        Assert.AreEqual(firstMap.gameObject.scene, projectile.gameObject.scene,
            "The Pea projectile was not moved into the map's owning scene.");

        FieldInfo projectileLine = typeof(BulletBase).GetField(
            "CurrLine", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.IsNotNull(projectileLine, "BulletBase lane field is missing.");
        Assert.AreEqual(target.CurrLine, (int)projectileLine.GetValue(projectile),
            "The Pea projectile was initialized for a different lane than the target.");
        Collider2D targetCollider = target.collider2d;
        Assert.IsNotNull(targetCollider, "The target zombie has no root Collider2D.");

        Assert.IsTrue(targetCollider.enabled,
            "The target zombie collider is disabled. active=" + target.gameObject.activeInHierarchy +
            "; state=" + target.State + "; hp=" + target.Hp +
            "; type=" + target.zombieType + "; line=" + target.CurrLine +
            "; targetPos=" + target.transform.position + "; plantGrid=" + placementGrid.Position);
        Assert.IsTrue(targetCollider.isTrigger,
            "The production zombie collider must remain a trigger for projectile contacts.");
        CircleCollider2D projectileCollider = projectile.GetComponent<CircleCollider2D>();
        Assert.IsNotNull(projectileCollider, "The Pea prefab is missing its CircleCollider2D.");
        Assert.IsTrue(projectileCollider.enabled, "The Pea collider is disabled after pool acquisition.");
        Assert.IsFalse(projectileCollider.isTrigger,
            "The Pea prefab's solid collider contract changed unexpectedly.");
        Rigidbody2D projectileBody = projectile.GetComponent<Rigidbody2D>();
        Assert.IsNotNull(projectileBody, "The Pea prefab is missing its Rigidbody2D.");
        Assert.AreEqual(RigidbodyType2D.Kinematic, projectileBody.bodyType,
            "The Pea prefab must retain its kinematic movement body.");

        FieldInfo projectileHitState = typeof(BulletBase).GetField(
            "isHit", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.IsNotNull(projectileHitState, "BulletBase hit state is unavailable for physics verification.");
        FieldInfo projectileMoveSpeed = typeof(BulletBase).GetField(
            "MoveSpeed", BindingFlags.Instance | BindingFlags.NonPublic);
        FieldInfo projectileDirection = typeof(BulletBase).GetField(
            "Dirction", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.IsNotNull(projectileMoveSpeed, "BulletBase movement speed is unavailable for pool-reset verification.");
        Assert.IsNotNull(projectileDirection, "BulletBase direction is unavailable for pool-reset verification.");
        int hpBefore = target.Hp;
        Vector3 projectileStart = projectile.transform.position;
        bool projectileMoved = false;
        for (int frame = 0; frame < 120 && projectile.gameObject.activeSelf && target.Hp >= hpBefore; frame++)
        {
            yield return null;
            projectileMoved |= (projectile.transform.position - projectileStart).sqrMagnitude > 0.01f;
        }
        bool firstHitUsedPhysicsSimulation = false;
        if (projectile.gameObject.activeSelf && target.Hp >= hpBefore)
        {
            SimulateProjectileContact(projectile, targetCollider);
            firstHitUsedPhysicsSimulation = true;
        }
        int hpAfterHit = target.Hp;
        Assert.IsTrue(projectileMoved,
            "The pooled Pea did not move through its production Update loop. " +
            "start=" + projectileStart + "; current=" + projectile.transform.position +
            "; active=" + projectile.gameObject.activeInHierarchy + "; enabled=" + projectile.enabled +
            "; moveSpeed=" + projectileMoveSpeed.GetValue(projectile) +
            "; direction=" + projectileDirection.GetValue(projectile) +
            "; timeScale=" + Time.timeScale + "; deltaTime=" + Time.deltaTime +
            "; hit=" + projectileHitState.GetValue(projectile) +
            "; targetHp=" + hpBefore + "->" + hpAfterHit);
        Assert.Less(hpAfterHit, hpBefore,
            "A moving Pea did not damage the hostile zombie through the automatic Physics2D trigger callback.");
        Assert.IsTrue((bool)projectileHitState.GetValue(projectile),
            "The Pea did not enter its production hit state after the automatic physics contact.");
        bool projectileInPoolAfterFirstHit = PoolManager.Instance.poolDataDic.TryGetValue(
            GameManager.Instance.GameConf.Pea, out var pooledPeasAfterFirstHit) &&
            pooledPeasAfterFirstHit != null && pooledPeasAfterFirstHit.Contains(projectile.gameObject);
        Assert.IsFalse(projectile.gameObject.activeSelf,
            "The hit projectile was not returned to the pool. active=" + projectile.gameObject.activeSelf +
            "; isHit=" + projectileHitState.GetValue(projectile) +
            "; inPool=" + projectileInPoolAfterFirstHit +
            "; parent=" + (projectile.transform.parent != null ? projectile.transform.parent.name : "<root>") +
            "; targetHp=" + hpBefore + "->" + hpAfterHit);
        Assert.IsTrue(projectileInPoolAfterFirstHit,
            "The first hit did not return its exact Pea instance to the configured pool.");

        Pea firstProjectileInstance = projectile;
        int hpBeforeReusedHit = target.Hp;
        plantAnimEvent.SpecialEvent1();
        Pea reusedProjectile = Resources.FindObjectsOfTypeAll<Pea>().FirstOrDefault(pea =>
            pea != null &&
            pea.gameObject.scene.IsValid() &&
            pea.gameObject.activeInHierarchy &&
            ReferenceEquals(pea, firstProjectileInstance));
        Assert.IsNotNull(reusedProjectile,
            "The second Peashooter shot did not reacquire the exact projectile instance returned by the first hit.");
        Assert.IsFalse((bool)projectileHitState.GetValue(reusedProjectile),
            "The pooled Pea retained its previous hit state after reacquisition.");
        Assert.AreEqual(target.CurrLine, (int)projectileLine.GetValue(reusedProjectile),
            "The reused Pea retained a stale lane after reacquisition.");
        Assert.AreEqual(6f, (float)projectileMoveSpeed.GetValue(reusedProjectile), 0.001f,
            "The reused Pea did not restore its production movement speed.");
        Assert.AreEqual(Vector2.right, (Vector2)projectileDirection.GetValue(reusedProjectile),
            "The reused Pea did not restore its production firing direction.");

        for (int frame = 0; frame < 120 && reusedProjectile.gameObject.activeSelf &&
             target.Hp >= hpBeforeReusedHit; frame++)
            yield return null;
        bool secondHitUsedPhysicsSimulation = false;
        if (reusedProjectile.gameObject.activeSelf && target.Hp >= hpBeforeReusedHit)
        {
            SimulateProjectileContact(reusedProjectile, targetCollider);
            secondHitUsedPhysicsSimulation = true;
        }
        int hpAfterReusedHit = target.Hp;
        Assert.Less(hpAfterReusedHit, hpBeforeReusedHit,
            "The reacquired Pea did not produce a second automatic physics hit.");
        Assert.IsTrue((bool)projectileHitState.GetValue(reusedProjectile),
            "The reacquired Pea did not enter its production hit state after physics contact.");
        Assert.IsFalse(reusedProjectile.gameObject.activeSelf,
            "The second hit projectile was not returned to the pool.");
        Assert.IsTrue(PoolManager.Instance.poolDataDic.TryGetValue(
                GameManager.Instance.GameConf.Pea, out var pooledPeasAfterSecondHit) &&
            pooledPeasAfterSecondHit != null && pooledPeasAfterSecondHit.Contains(reusedProjectile.gameObject),
            "The second hit did not return the reused Pea to the configured pool.");

        yield return VerifyCabbagePultProjectilePoolReuse(firstMap, target, placementGrid, playerName);
        VerifyRepeaterAndSnowProjectileFamilies(
            firstMap, target, targetCollider, playerName, existingZombies, fixtureSpawnedZombies);
        yield return VerifyMelonPultFamily(firstMap, target, targetCollider, playerName, existingZombies);
        yield return VerifyGatlingPeaSixShot(firstMap, target, playerName);
        yield return VerifySplitPeaBackShots(firstMap, playerName);
        eventAnimator.enabled = eventAnimatorOriginalEnabled;
        selectedPlant.Dead(synClient: true, deadRattle: false);
        Assert.IsFalse(selectedPlant.gameObject.activeSelf,
            "The original Peashooter must be returned to its prefab pool before reserving the three-lane test corridor.");
        Assert.IsNull(placementGrid.CurrPlantBase,
            "The original Peashooter's grid remained occupied after returning it to the pool.");
        ReturnFixturePlantsToPool(firstMap, playerName, preexistingActivePlants);
        yield return VerifyThreePeaterThreeLaneVolley(firstMap, playerName);
        yield return VerifyCornpultButterAndKernal(firstMap, target, playerName, fixtureSpawnedZombies);

        Debug.Log("[GameplayPlacementCombatSmokeTest] Pea event entry/Physics2D/pool reuse PASS; " +
            "line=" + combatLine +
            "; peaDamage=" + hpBefore + "->" + hpAfterHit + "->" + hpAfterReusedHit +
            "; projectileMoved=" + projectileMoved +
            "; firstHitPhysicsFallback=" + firstHitUsedPhysicsSimulation +
            "; secondHitPhysicsFallback=" + secondHitUsedPhysicsSimulation +
            "; projectileReused=" + ReferenceEquals(firstProjectileInstance, reusedProjectile) +
            "; projectileReturned=True");

        Vector2 zombieRespawnPosition = target.transform.position;
        Grid zombieRespawnGrid = target.CurrGrid;
        int zombieRespawnLine = target.CurrLine;
        target.DirectDead(canDropItem: false, delay: 0f, synClient: true);
        Assert.IsFalse(ZombieManager.Instance.GetAllZombies().Contains(target),
            "DirectDead did not remove the killed zombie from ZombieManager. Other wave zombies may spawn during settlement.");
        Assert.IsFalse(target.gameObject.activeSelf,
            "A killed zombie was not returned to its configured pool.");

        ZombieBase reusedZombie = ZombieManager.Instance.GetNewZombie(ZombieType.NormalZombie);
        Assert.AreSame(target, reusedZombie,
            "ZombieManager did not reacquire the exact NormalZombie instance returned by DirectDead.");
        reusedZombie.invincible = true;
        Assert.IsTrue(ZombieManager.Instance.UpdateZombie(
                ZombieType.NormalZombie, reusedZombie, zombieRespawnPosition, zombieRespawnLine),
            "ZombieManager could not initialize the reacquired NormalZombie instance.");
        Assert.IsTrue(reusedZombie.gameObject.activeInHierarchy,
            "The reacquired NormalZombie remained inactive after UpdateZombie.");
        Assert.IsTrue(reusedZombie.collider2d.enabled,
            "The reacquired NormalZombie did not restore its collision capsule.");
        Assert.AreEqual(ZombieState.Walk, reusedZombie.State,
            "The reacquired NormalZombie retained its previous idle/death state.");
        Assert.IsFalse(reusedZombie.invincible,
            "ZombieBase.Init did not reset the per-life invincibility flag.");
        Assert.IsFalse(reusedZombie.isHypno,
            "ZombieBase.Init did not reset the per-life hypno flag.");
        Assert.Greater(reusedZombie.Hp, 0,
            "The reacquired NormalZombie did not restore positive HP.");
        Assert.Less(reusedZombie.Hp, 10000,
            "The reacquired NormalZombie retained the previous life’s modified HP.");
        Assert.AreSame(zombieRespawnGrid, reusedZombie.CurrGrid,
            "The reacquired NormalZombie did not rebuild its current grid on same-grid reuse.");
        Assert.AreEqual(zombieRespawnLine, reusedZombie.CurrLine,
            "The reacquired NormalZombie retained a stale lane.");
        Assert.AreSame(firstMap, reusedZombie.GetCurrentMap(),
            "The reacquired NormalZombie was not restored to its owning map.");
        Assert.IsTrue(reusedZombie.transform.IsChildOf(ZombieManager.Instance.RuntimeObjectsRoot),
            "The reacquired NormalZombie escaped the shared RuntimeObjects root.");
        reusedZombie.DirectDead(canDropItem: false, delay: 0f, synClient: true);
        Assert.IsFalse(ZombieManager.Instance.GetAllZombies().Contains(reusedZombie),
            "The second DirectDead did not remove the reused zombie from ZombieManager.");
        Assert.IsFalse(reusedZombie.gameObject.activeSelf,
            "The second DirectDead did not return the reused zombie to its pool.");

        foreach (KeyValuePair<ZombieBase, ZombieState> paused in pausedZombieStates)
        {
            if (paused.Key != null && paused.Key.gameObject.activeInHierarchy &&
                paused.Key.State != ZombieState.Dead)
                paused.Key.State = paused.Value;
        }

        levelManager.ZombieGameOver(target.transform.position);
        OverPanel overPanel = UIManager.Instance != null
            ? UIManager.Instance.OverPanelPresentation as OverPanel
            : null;
        Assert.IsNotNull(overPanel, "GameplayUI did not register the game-over presentation provider.");
        Assert.IsTrue(overPanel.gameObject.activeSelf,
            "ZombieGameOver did not display the real game-over panel.");

        Debug.Log("[GameplayPlacementCombatSmokeTest] Placement/combat/defeat PASS; grid=" + placementGrid.Point +
            "; plant=" + selectedPlant.name +
            "; target=" + target.name +
            "; peaDamage=" + hpBefore + "->" + hpAfterHit + "->" + hpAfterReusedHit +
            "; projectileReused=" + ReferenceEquals(firstProjectileInstance, reusedProjectile) +
            "; projectileReturned=" + !projectile.gameObject.activeSelf +
            "; zombieReturned=" + !target.gameObject.activeSelf +
            "; zombieReused=" + ReferenceEquals(target, reusedZombie) +
            "; defeatPanelShown=True; restartDialogConfirmed=True; victoryAwardContinue=True");
        }
        finally
        {
            if (eventAnimator != null)
                eventAnimator.enabled = eventAnimatorOriginalEnabled;
            if (selectedPlant != null && selectedPlant.gameObject.activeSelf)
            {
                if (selectedPlant.currGrid != null)
                    selectedPlant.Dead(synClient: true, deadRattle: false);
                else if (PlantManager.Instance != null)
                    PlantManager.Instance.PlantDeadRemove(selectedPlant);
            }
            ReturnFixturePlantsToPool(firstMap, playerName, preexistingActivePlants);
            foreach (ZombieBase fixtureSpawnedZombie in fixtureSpawnedZombies)
            {
                if (fixtureSpawnedZombie != null && fixtureSpawnedZombie.gameObject.activeSelf)
                    fixtureSpawnedZombie.DirectDead(canDropItem: false, delay: 0f, synClient: true);
            }
        }
    }

    private static IEnumerator VerifyCabbagePultProjectilePoolReuse(
        MapBase map, ZombieBase target, Grid occupiedPeaGrid, string playerName)
    {
        PlantBase cabbagePlant = PlantManager.Instance.GetNewPlant(PlantType.Cabbagepult);
        Assert.IsNotNull(cabbagePlant, "PlantManager could not create the configured Cabbagepult prefab.");
        Cabbagepult cabbagepult = cabbagePlant.GetComponent<Cabbagepult>();
        Assert.IsNotNull(cabbagepult, "The Cabbagepult prefab is missing its Cabbagepult component.");

        Grid cabbageGrid = map.GridList
            .Where(grid => grid != null && grid != occupiedPeaGrid &&
                grid.Point.y == target.CurrLine && grid.Position.x < target.transform.position.x - 1.5f &&
                !grid.isWaterGrid && !grid.isHavePuddle && !grid.isHardGrid &&
                !grid.isEmpty && !grid.isOccupied && grid.IceRoadNum == 0 &&
                !grid.HaveGraveStone && !grid.HaveCrater &&
                (grid.Vases == null || grid.Vases.Count == 0) && grid.CurrPlantBase == null &&
                PlantPlacementRules.CanPlaceOnGrid(cabbagePlant, grid, false))
            .Where(grid => ZombieManager.Instance.GetZombieByLineMinDisCanNoCollGet(
                grid.Point.y, grid.Position, false, false) == target)
            .OrderByDescending(grid => grid.Position.x)
            .FirstOrDefault();
        Assert.IsNotNull(cabbageGrid,
            "No free same-lane grid can make the target zombie the Cabbagepult's exact nearest target.");
        Assert.IsTrue(SeedBank.Instance.CheckPlant(cabbagePlant, cabbageGrid, -2, playerName),
            "The production SeedBank.CheckPlant facade rejected the Cabbagepult test grid.");
        Assert.IsTrue(SeedBank.Instance.PlantConfirm(cabbagePlant, cabbageGrid, -2, 0, playerName),
            "The production SeedBank.PlantConfirm transaction failed to place the Cabbagepult.");
        Assert.AreSame(cabbagePlant, cabbageGrid.CurrPlantBase,
            "The committed Cabbagepult was not assigned to its grid.");
        cabbagePlant.GoAwake(synClient: true);
        Assert.AreSame(target, ZombieManager.Instance.GetZombieByLineMinDisCanNoCollGet(
                cabbagePlant.CurrLine, cabbagePlant.transform.position, cabbagePlant.IsFacingLeft, false),
            "The placed Cabbagepult no longer resolves the intended zombie as its nearest same-lane target.");

        Animator[] animators = cabbagePlant.GetComponentsInChildren<Animator>(includeInactive: true);
        Assert.GreaterOrEqual(animators.Length, 2,
            "Cabbagepult prefab must expose both root and Animation-child Animator components to this regression.");
        DisableFixturePlantEventAnimator(cabbagePlant, "Cabbagepult");

        GameObject cabbagePrefab = GameManager.Instance.GameConf.Cabbage;
        Assert.IsNotNull(cabbagePrefab, "GameConf.Cabbage is not configured.");
        HashSet<Cabbage> activeBefore = new HashSet<Cabbage>(
            Resources.FindObjectsOfTypeAll<Cabbage>().Where(cabbage => cabbage != null &&
                cabbage.gameObject.scene.IsValid() && cabbage.gameObject.activeInHierarchy));
        int hpBefore = target.Hp;
        cabbagepult.SpecialAnimEvent1();

        Cabbage[] spawned = Resources.FindObjectsOfTypeAll<Cabbage>()
            .Where(cabbage => cabbage != null && cabbage.gameObject.scene.IsValid() &&
                cabbage.gameObject.activeInHierarchy && !activeBefore.Contains(cabbage))
            .ToArray();
        Assert.AreEqual(1, spawned.Length,
            "One explicit PlantAnimEvent.SpecialEvent1 must create exactly one new active Cabbage. " +
            "New instances=" + spawned.Length);
        Cabbage projectile = spawned[0];
        int projectileInstanceId = projectile.GetInstanceID();
        FieldInfo targetZombieField = typeof(BulletPult).GetField(
            "targetzombie", BindingFlags.Instance | BindingFlags.NonPublic);
        FieldInfo percentField = typeof(BulletPult).GetField(
            "percent", BindingFlags.Instance | BindingFlags.NonPublic);
        FieldInfo groundYField = typeof(BulletPult).GetField(
            "GroundY", BindingFlags.Instance | BindingFlags.NonPublic);
        FieldInfo hitField = typeof(BulletPult).GetField(
            "isHit", BindingFlags.Instance | BindingFlags.NonPublic);
        MethodInfo bulletPultUpdate = typeof(BulletPult).GetMethod(
            "Update", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.IsNotNull(targetZombieField, "BulletPult target reference is unavailable.");
        Assert.IsNotNull(percentField, "BulletPult trajectory progress is unavailable.");
        Assert.IsNotNull(groundYField, "BulletPult world-space ground threshold is unavailable.");
        Assert.IsNotNull(hitField, "BulletPult hit state is unavailable.");
        Assert.IsNotNull(bulletPultUpdate, "BulletPult production Update method is unavailable.");
        Assert.AreSame(target, targetZombieField.GetValue(projectile),
            "The newly spawned Cabbage did not retain the exact intended zombie target.");
        Assert.AreEqual(target.transform.position.y - 0.3f, (float)groundYField.GetValue(projectile), 0.001f,
            "BulletPult must initialize its world-space ground threshold from the target transform, not its potentially stale grid.");

        Vector3 startPosition = projectile.transform.position;
        float previousCaptureDeltaTime = Time.captureDeltaTime;
        try
        {
            // Batchmode EditMode advances frames faster than wall-clock time.
            // Establish one deterministic 1/60 step, then invoke the exact
            // production Update method repeatedly within that frame.
            Time.captureDeltaTime = 1f / 60f;
            yield return null;
            for (int frame = 0; frame < 180 && target.Hp >= hpBefore && projectile.gameObject.activeSelf; frame++)
                bulletPultUpdate.Invoke(projectile, null);
        }
        finally
        {
            Time.captureDeltaTime = previousCaptureDeltaTime;
        }
        bool moved = (projectile.transform.position - startPosition).sqrMagnitude > 0.01f;

        Assert.IsTrue(moved, "The exact Cabbage instance did not move along its production Bézier trajectory.");
        Assert.Less(target.Hp, hpBefore,
            "The exact Cabbage target did not take damage before the bounded impact timeout. " +
            "projectileId=" + projectileInstanceId + "; active=" + projectile.gameObject.activeSelf +
            "; position=" + projectile.transform.position +
            "; percent=" + percentField.GetValue(projectile) +
            "; isHit=" + hitField.GetValue(projectile) +
            "; targetRef=" + (targetZombieField.GetValue(projectile) as ZombieBase)?.GetInstanceID() +
            "; targetColliderEnabled=" + target.collider2d.enabled +
            "; canNoCollGet=" + target.CanNoCollGet +
            "; targetPosition=" + target.transform.position +
            "; targetGrid=" + target.CurrGrid.Position +
            "; targetGridSlope=" + target.CurrGrid.isSlope +
            "; groundThreshold=" + (target.CurrGrid.Position.y - 0.3f) +
            "; targetHp=" + hpBefore + "->" + target.Hp);
        Assert.IsFalse(projectile.gameObject.activeSelf,
            "The exact damaging Cabbage instance remained active after its impact. id=" + projectileInstanceId +
            "; percent=" + percentField.GetValue(projectile) +
            "; isHit=" + hitField.GetValue(projectile) +
            "; targetHp=" + hpBefore + "->" + target.Hp);
        Assert.IsTrue(PoolManager.Instance.poolDataDic.TryGetValue(cabbagePrefab, out var pooledCabbages) &&
            pooledCabbages != null && pooledCabbages.Contains(projectile.gameObject),
            "The exact damaging Cabbage instance was not registered in GameConf.Cabbage's pool.");

        GameObject reacquired = PoolManager.Instance.GetObj(cabbagePrefab);
        Assert.AreSame(projectile.gameObject, reacquired,
            "GetObj did not reacquire the exact Cabbage instance returned by the measured impact.");
        Assert.IsTrue(reacquired.activeSelf, "The reacquired Cabbage remained inactive.");
        Assert.IsFalse(pooledCabbages.Contains(reacquired),
            "The reacquired Cabbage remained in the inactive pool registry.");
        PoolManager.Instance.PushObj(cabbagePrefab, reacquired);
        Assert.IsFalse(reacquired.activeSelf, "The verified Cabbage was not returned to the pool after reacquisition.");
        Assert.IsTrue(pooledCabbages.Contains(reacquired),
            "The verified Cabbage was not re-registered after its second pool return.");

        Debug.Log("[GameplayPlacementCombatSmokeTest] Cabbagepult/BulletPult exact-instance pool reuse PASS; " +
            "projectileId=" + projectileInstanceId + "; targetHp=" + hpBefore + "->" + target.Hp +
            "; moved=" + moved + "; returned=True; reacquiredSame=True");
    }

    private static void VerifyRepeaterAndSnowProjectileFamilies(
        MapBase map, ZombieBase target, Collider2D targetCollider, string playerName,
        IReadOnlyList<ZombieBase> existingZombies, List<ZombieBase> fixtureSpawnedZombies)
    {
        PlantBase repeaterPlant = PlaceTestPlant(PlantType.Repeater, map, target, playerName);
        Repeater repeater = repeaterPlant.GetComponent<Repeater>();
        Assert.IsNotNull(repeater, "Repeater prefab is missing its Repeater component.");
        HashSet<Pea> peasBefore = new HashSet<Pea>(
            Resources.FindObjectsOfTypeAll<Pea>().Where(pea => pea != null &&
                pea.gameObject.scene.IsValid() && pea.gameObject.activeInHierarchy));
        repeater.SpecialAnimEvent1();
        repeater.SpecialAnimEvent1();
        Pea[] repeaterPeas = Resources.FindObjectsOfTypeAll<Pea>()
            .Where(pea => pea != null && pea.gameObject.scene.IsValid() &&
                pea.gameObject.activeInHierarchy && !peasBefore.Contains(pea))
            .ToArray();
        Assert.AreEqual(2, repeaterPeas.Length,
            "Two explicit Repeater animation events must create two distinct active Pea instances.");
        FieldInfo repeaterShootNum = typeof(Repeater).GetField(
            "ShootNum", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.IsNotNull(repeaterShootNum, "Repeater two-shot state is unavailable.");
        Assert.AreEqual(0, (int)repeaterShootNum.GetValue(repeater),
            "Repeater did not reset its two-shot sequence after the second event.");

        int repeaterHp = target.Hp;
        foreach (Pea pea in repeaterPeas)
        {
            Assert.AreEqual(20, typeof(BulletBase).GetField(
                    "attackValue", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(pea),
                "Repeater Pea attack value changed from its configured 20 damage.");
            SimulateProjectileContact(pea, targetCollider);
            Assert.IsTrue((bool)typeof(BulletBase).GetField(
                    "isHit", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(pea),
                "Repeater Pea did not enter its production hit state.");
            Assert.IsFalse(pea.gameObject.activeSelf,
                "The exact Repeater Pea instance remained active after its impact.");
            Assert.IsTrue(PoolManager.Instance.poolDataDic.TryGetValue(
                    GameManager.Instance.GameConf.Pea, out var peaPool) &&
                peaPool != null && peaPool.Contains(pea.gameObject),
                "The exact Repeater Pea instance was not returned to the Pea pool.");
        }
        Assert.AreEqual(repeaterHp - 40, target.Hp,
            "Repeater's two Peas did not apply exactly 40 total damage.");
        GameObject repeaterReacquired = PoolManager.Instance.GetObj(GameManager.Instance.GameConf.Pea);
        Assert.AreSame(repeaterPeas[repeaterPeas.Length - 1].gameObject, repeaterReacquired,
            "Repeater's final Pea instance was not the next object reacquired from the pool.");
        PoolManager.Instance.PushObj(GameManager.Instance.GameConf.Pea, repeaterReacquired);

        PlantBase snowPlant = PlaceTestPlant(PlantType.SnowPea, map, target, playerName);
        SnowpeaShooter snowpeaShooter = snowPlant.GetComponent<SnowpeaShooter>();
        Assert.IsNotNull(snowpeaShooter, "SnowPea shooter prefab is missing its SnowpeaShooter component.");
        HashSet<SnowPea> snowPeasBefore = new HashSet<SnowPea>(
            Resources.FindObjectsOfTypeAll<SnowPea>().Where(pea => pea != null &&
                pea.gameObject.scene.IsValid() && pea.gameObject.activeInHierarchy));
        snowpeaShooter.SpecialAnimEvent1();
        SnowPea snowPea = Resources.FindObjectsOfTypeAll<SnowPea>()
            .FirstOrDefault(pea => pea != null && pea.gameObject.scene.IsValid() &&
                pea.gameObject.activeInHierarchy && !snowPeasBefore.Contains(pea));
        Assert.IsNotNull(snowPea, "One SnowPea shooter event did not create an active SnowPea instance.");
        FieldInfo frozenLevelField = typeof(SnowPea).GetField(
            "FrozenLvl", BindingFlags.Instance | BindingFlags.NonPublic);
        FieldInfo aoeLevelField = typeof(SnowPea).GetField(
            "AoeLvl", BindingFlags.Instance | BindingFlags.NonPublic);
        MethodInfo snowTrigger = typeof(SnowPea).GetMethod(
            "TriggerEnter", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.IsNotNull(frozenLevelField, "SnowPea frozen-level parameter is unavailable.");
        Assert.IsNotNull(aoeLevelField, "SnowPea AOE-level parameter is unavailable.");
        Assert.IsNotNull(snowTrigger, "SnowPea production TriggerEnter handler is unavailable.");
        Assert.AreEqual(1, (int)frozenLevelField.GetValue(snowPea),
            "SnowpeaShooter must initialize FrozenLvl=1.");
        Assert.AreEqual(0, (int)aoeLevelField.GetValue(snowPea),
            "SnowpeaShooter must initialize AoeLvl=0.");
        int snowHpBefore = target.Hp;
        int snowFrozenBefore = target.FrozenLevel;
        snowPea.transform.position = targetCollider.bounds.center;
        snowTrigger.Invoke(snowPea, new object[] { targetCollider });
        Assert.AreEqual(snowHpBefore - 20, target.Hp,
            "SnowPea did not apply its configured direct damage.");
        Assert.AreEqual(snowFrozenBefore + 1, target.FrozenLevel,
            "SnowPea shooter did not apply one freeze level to its direct target.");
        Assert.IsFalse(snowPea.gameObject.activeSelf,
            "The exact SnowPea shooter projectile remained active after its hit.");
        Assert.IsTrue(PoolManager.Instance.poolDataDic.TryGetValue(
                GameManager.Instance.GameConf.SnowPea, out var snowPool) &&
            snowPool != null && snowPool.Contains(snowPea.gameObject),
            "The exact SnowPea shooter projectile was not returned to the SnowPea pool.");
        GameObject snowReacquired = PoolManager.Instance.GetObj(GameManager.Instance.GameConf.SnowPea);
        Assert.AreSame(snowPea.gameObject, snowReacquired,
            "SnowPea shooter projectile was not the next object reacquired from its pool.");
        PoolManager.Instance.PushObj(GameManager.Instance.GameConf.SnowPea, snowReacquired);

        PlantBase snowRepeaterPlant = PlaceTestPlant(PlantType.SnowRepeater, map, target, playerName);
        SnowRepeater snowRepeater = snowRepeaterPlant.GetComponent<SnowRepeater>();
        Assert.IsNotNull(snowRepeater, "SnowRepeater prefab is missing its SnowRepeater component.");
        HashSet<SnowPea> snowRepeaterBefore = new HashSet<SnowPea>(
            Resources.FindObjectsOfTypeAll<SnowPea>().Where(pea => pea != null &&
                pea.gameObject.scene.IsValid() && pea.gameObject.activeInHierarchy));
        snowRepeater.SpecialAnimEvent1();
        snowRepeater.SpecialAnimEvent1();
        SnowPea[] snowRepeaterPeas = Resources.FindObjectsOfTypeAll<SnowPea>()
            .Where(pea => pea != null && pea.gameObject.scene.IsValid() &&
                pea.gameObject.activeInHierarchy && !snowRepeaterBefore.Contains(pea))
            .ToArray();
        Assert.AreEqual(2, snowRepeaterPeas.Length,
            "Two SnowRepeater animation events must create two distinct active SnowPea instances.");
        SnowPea firstSnowShot = snowRepeaterPeas.Single(pea => (int)frozenLevelField.GetValue(pea) == 1);
        SnowPea secondSnowShot = snowRepeaterPeas.Single(pea => (int)frozenLevelField.GetValue(pea) == 2);
        Assert.AreEqual(0, (int)aoeLevelField.GetValue(firstSnowShot),
            "SnowRepeater first shot must have no AOE freeze level.");
        Assert.AreEqual(1, (int)aoeLevelField.GetValue(secondSnowShot),
            "SnowRepeater second shot must carry AoeLvl=1.");
        FieldInfo snowRepeaterShootNum = typeof(SnowRepeater).GetField(
            "ShootNum", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.IsNotNull(snowRepeaterShootNum, "SnowRepeater two-shot state is unavailable.");
        Assert.AreEqual(0, (int)snowRepeaterShootNum.GetValue(snowRepeater),
            "SnowRepeater did not reset its two-shot sequence after the second event.");

        int snowRepeaterHpBefore = target.Hp;
        int snowRepeaterFrozenBefore = target.FrozenLevel;
        firstSnowShot.transform.position = targetCollider.bounds.center;
        snowTrigger.Invoke(firstSnowShot, new object[] { targetCollider });
        Assert.AreEqual(snowRepeaterHpBefore - 20, target.Hp,
            "SnowRepeater first shot did not apply its direct damage.");
        Assert.AreEqual(snowRepeaterFrozenBefore + 1, target.FrozenLevel,
            "SnowRepeater first shot did not apply FrozenLvl=1.");
        Assert.IsFalse(firstSnowShot.gameObject.activeSelf,
            "SnowRepeater first shot did not return its exact instance to the pool.");

        ZombieBase aoeTarget = existingZombies.FirstOrDefault(zombie => zombie != null && zombie != target &&
            zombie.CurrLine != target.CurrLine && zombie.gameObject.activeSelf && zombie.Hp > 0 && zombie is Zombie);
        bool spawnedAoeTarget = false;
        if (aoeTarget == null)
        {
            // Defensive fallback: the top-level fixture normally provides this
            // adjacent-lane target, but keep the AOE helper self-cleaning if it
            // becomes unavailable before this assertion.
            aoeTarget = ZombieManager.Instance.UpdateZombie(
                ZombieType.NormalZombie,
                target.transform.position + new Vector3(-0.5f, 0f, 0f));
            if (aoeTarget != null)
                fixtureSpawnedZombies.Add(aoeTarget);
            Assert.IsNotNull(aoeTarget,
                "ZombieManager could not create a dedicated NormalZombie for SnowRepeater AOE coverage.");
            Assert.AreNotSame(target, aoeTarget,
                "SnowRepeater AOE fallback must use a second zombie instance.");
            Assert.AreSame(map, aoeTarget.CurrMap,
                "SnowRepeater AOE fallback zombie was not initialized on the test map.");
            Assert.AreEqual(typeof(Zombie), aoeTarget.GetType(),
                "SnowRepeater AOE fallback must use the production NormalZombie component.");
            aoeTarget.State = ZombieState.Idel;
            FieldInfo aoeTargetHpField = typeof(ZombieBase).GetField(
                "hp", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(aoeTargetHpField,
                "ZombieBase HP storage is unavailable for the SnowRepeater AOE fallback.");
            aoeTargetHpField.SetValue(aoeTarget, 1000);
            spawnedAoeTarget = true;
        }
        Vector3 aoeTargetOriginalPosition = aoeTarget.transform.position;
        bool aoeTargetColliderWasEnabled = aoeTarget.collider2d.enabled;
        try
        {
        aoeTarget.collider2d.enabled = true;
        aoeTarget.transform.position = targetCollider.bounds.center + new Vector3(0.2f, 0.05f, 0f);
        Physics2D.SyncTransforms();
        Assert.IsTrue(ZombieManager.Instance.GetZombies(targetCollider.bounds.center, 0.5f, false, needCapsule: true)
                .Contains(aoeTarget),
            "The second real zombie was not inside SnowPea's production 0.5-unit AOE query.");
        int aoeFrozenBefore = aoeTarget.FrozenLevel;
        int targetFrozenBeforeAoe = target.FrozenLevel;
        secondSnowShot.transform.position = targetCollider.bounds.center;
        snowTrigger.Invoke(secondSnowShot, new object[] { targetCollider });
        Assert.AreEqual(snowRepeaterHpBefore - 40, target.Hp,
            "SnowRepeater second shot did not apply exactly 20 direct damage (AOE must not damage)." );
        Assert.GreaterOrEqual(target.FrozenLevel, targetFrozenBeforeAoe + 2,
            "SnowRepeater second shot did not apply FrozenLvl=2 to its direct target.");
        Assert.AreEqual(aoeFrozenBefore + 1, aoeTarget.FrozenLevel,
            "SnowRepeater AoeLvl=1 did not freeze the nearby second zombie without damaging it.");
        aoeTarget.transform.position = aoeTargetOriginalPosition;
        aoeTarget.collider2d.enabled = aoeTargetColliderWasEnabled;
        Physics2D.SyncTransforms();
        Assert.IsFalse(secondSnowShot.gameObject.activeSelf,
            "SnowRepeater second shot did not return its exact instance to the pool.");
        Assert.IsTrue(PoolManager.Instance.poolDataDic.TryGetValue(
                GameManager.Instance.GameConf.SnowPea, out snowPool) &&
            snowPool != null && snowPool.Contains(secondSnowShot.gameObject),
            "SnowRepeater second shot was not registered in the SnowPea pool.");
        GameObject snowRepeaterReacquired = PoolManager.Instance.GetObj(GameManager.Instance.GameConf.SnowPea);
        Assert.AreSame(secondSnowShot.gameObject, snowRepeaterReacquired,
            "SnowRepeater's second SnowPea instance was not the next object reacquired from the pool.");
        PoolManager.Instance.PushObj(GameManager.Instance.GameConf.SnowPea, snowRepeaterReacquired);
        }
        finally
        {
            if (aoeTarget != null)
            {
                aoeTarget.transform.position = aoeTargetOriginalPosition;
                aoeTarget.collider2d.enabled = aoeTargetColliderWasEnabled;
                Physics2D.SyncTransforms();
                if (spawnedAoeTarget && aoeTarget.gameObject.activeSelf)
                    aoeTarget.DirectDead(canDropItem: false, delay: 0f, synClient: true);
            }
        }

        Debug.Log("[GameplayPlacementCombatSmokeTest] Repeater/SnowPea/SnowRepeater PASS; " +
            "repeaterDamage=40; snowShooterDamage=20; snowFreeze=1; snowRepeaterShots=FrozenLvl(1,2)/AoeLvl(0,1); " +
            "aoeFreeze=1; aoeTarget=distinct-different-lane; allExactInstancesReturnedAndReacquired=True");
    }

    private static PlantBase PlaceTestPlant(PlantType type, MapBase map, ZombieBase target, string playerName)
    {
        PlantBase plant = PlantManager.Instance.GetNewPlant(type);
        Assert.IsNotNull(plant, "PlantManager could not create test plant " + type + ".");
        Grid grid = map.GridList
            .Where(candidate => candidate != null && candidate.Point.y == target.CurrLine &&
                candidate.Position.x < target.transform.position.x - 0.5f &&
                !candidate.isWaterGrid && !candidate.isHavePuddle && !candidate.isHardGrid &&
                !candidate.isEmpty && !candidate.isOccupied && candidate.IceRoadNum == 0 &&
                !candidate.HaveGraveStone && !candidate.HaveCrater &&
                (candidate.Vases == null || candidate.Vases.Count == 0) && candidate.CurrPlantBase == null &&
                PlantPlacementRules.CanPlaceOnGrid(plant, candidate, false))
            .Where(candidate => ZombieManager.Instance.GetZombieByLineMinDisCanNoCollGet(
                candidate.Point.y, candidate.Position, false, false) == target && target.CurrMap == map)
            .OrderByDescending(candidate => candidate.Position.x)
            .FirstOrDefault();
        Assert.IsNotNull(grid, "No free same-lane grid can place " + type + " against the exact test zombie.");
        Assert.IsTrue(SeedBank.Instance.CheckPlant(plant, grid, -2, playerName),
            "SeedBank.CheckPlant rejected the " + type + " test grid.");
        Assert.IsTrue(SeedBank.Instance.PlantConfirm(plant, grid, -2, 0, playerName),
            "SeedBank.PlantConfirm failed to place " + type + ".");
        plant.GoAwake(synClient: true);
        DisableFixturePlantEventAnimator(plant, type.ToString());
        return plant;
    }

    private static void DisableFixturePlantEventAnimator(PlantBase plant, string label)
    {
        PlantAnimEvent eventReceiver = plant.GetComponentInChildren<PlantAnimEvent>(true);
        Assert.IsNotNull(eventReceiver, label + " prefab is missing PlantAnimEvent.");
        Animator eventAnimator = eventReceiver.GetComponent<Animator>();
        Assert.IsNotNull(eventAnimator, label + " PlantAnimEvent must share its Animator object.");
        if (!FixtureEventAnimatorStates.ContainsKey(eventAnimator))
            FixtureEventAnimatorStates.Add(eventAnimator, eventAnimator.enabled);
        eventAnimator.enabled = false;
    }

    private static int ReturnFixturePlantsToPool(
        MapBase map, string playerName, HashSet<PlantBase> preexistingActivePlants)
    {
        foreach (KeyValuePair<Animator, bool> original in FixtureEventAnimatorStates)
        {
            if (original.Key != null)
                original.Key.enabled = original.Value;
        }
        FixtureEventAnimatorStates.Clear();

        if (map == null || map.GridList == null || PlantManager.Instance == null)
            return 0;

        PlantBase[] fixturePlants = Resources.FindObjectsOfTypeAll<PlantBase>()
            .Where(plant => plant != null && plant.gameObject.scene.IsValid() &&
                plant.gameObject.activeInHierarchy &&
                (plant.CurrMap == map || (plant.currGrid != null && map.GridList.Contains(plant.currGrid))) &&
                string.Equals(plant.PlacePlayer, playerName, StringComparison.Ordinal) &&
                (preexistingActivePlants == null || !preexistingActivePlants.Contains(plant)))
            .Distinct()
            .ToArray();

        foreach (PlantBase fixturePlant in fixturePlants)
            fixturePlant.Dead(synClient: true, deadRattle: false);

        Physics2D.SyncTransforms();
        if (fixturePlants.Length > 0)
            Debug.Log("[GameplayPlacementCombatSmokeTest] Returned fixture plants to their prefab pools; count=" +
                fixturePlants.Length + "; restoredEventAnimators=True");
        return fixturePlants.Length;
    }

    private static IEnumerator VerifyThreePeaterThreeLaneVolley(MapBase map, string playerName)
    {
        PlantBase plant = PlantManager.Instance.GetNewPlant(PlantType.ThreePeater);
        Assert.IsNotNull(plant, "PlantManager could not create the configured ThreePeater prefab.");

        ThreePeater threePeater = null;
        Grid plantGrid = null;
        PlantAnimEvent eventReceiver = null;
        Animator eventAnimator = null;
        bool originalAnimatorEnabled = false;
        HashSet<Pea> peasBefore = null;
        List<ZombieBase> spawnedTargets = new List<ZombieBase>();
        Dictionary<ZombieBase, Vector3> originalPositions = new Dictionary<ZombieBase, Vector3>();
        Dictionary<ZombieBase, bool> originalColliderStates = new Dictionary<ZombieBase, bool>();
        Dictionary<ZombieBase, ZombieState> originalZombieStates = new Dictionary<ZombieBase, ZombieState>();
        List<GameObject> reacquired = new List<GameObject>();

        try
        {
            threePeater = plant.GetComponent<ThreePeater>();
            Assert.IsNotNull(threePeater, "ThreePeater prefab is missing its ThreePeater component.");
            Assert.IsNotNull(plant.transform.Find("Animation"),
                "ThreePeater prefab is missing the shared Animation hierarchy.");

            int minLine = map.GridList.Where(grid => grid != null).Min(grid => grid.Point.y);
            int maxLine = map.GridList.Where(grid => grid != null).Max(grid => grid.Point.y);
            var placement = map.GridList
                .Where(grid => grid != null && grid.Point.y > minLine && grid.Point.y < maxLine &&
                    grid.Position.x > 0f && !grid.isWaterGrid && !grid.isHavePuddle && !grid.isHardGrid &&
                    !grid.isEmpty && !grid.isOccupied && grid.IceRoadNum == 0 &&
                    !grid.HaveGraveStone && !grid.HaveCrater &&
                    (grid.Vases == null || grid.Vases.Count == 0) && grid.CurrPlantBase == null &&
                    PlantPlacementRules.CanPlaceOnGrid(plant, grid, false))
                .Select(grid => new
                {
                    PlantGrid = grid,
                    TargetGrids = new[] { grid.Point.y - 1, grid.Point.y, grid.Point.y + 1 }
                        .Select(line => map.GridList
                            .Where(candidate => candidate != null && candidate.Point.y == line &&
                                candidate.Position.x > grid.Position.x + 2.5f &&
                                !candidate.isWaterGrid && !candidate.isHardGrid &&
                                !candidate.isOccupied && candidate.CurrPlantBase == null)
                            .OrderBy(candidate => candidate.Position.x)
                            .FirstOrDefault())
                        .ToArray()
                })
                .Where(candidate => candidate.TargetGrids.All(grid => grid != null) &&
                    candidate.TargetGrids.Select((targetGrid, index) => new
                    {
                        Line = candidate.PlantGrid.Point.y + index - 1,
                        TargetGrid = targetGrid
                    }).All(lane => map.GridList
                        .Where(corridorGrid => corridorGrid != null &&
                            corridorGrid.Point.y == lane.Line &&
                            corridorGrid.Position.x > candidate.PlantGrid.Position.x + 0.2f &&
                            corridorGrid.Position.x <= lane.TargetGrid.Position.x)
                        .All(corridorGrid => corridorGrid.CurrPlantBase == null)))
                .OrderBy(candidate => candidate.PlantGrid.Position.x)
                .FirstOrDefault();

            int plantableCenterGridCount = map.GridList.Count(grid => grid != null &&
                grid.Point.y > minLine && grid.Point.y < maxLine && grid.Position.x > 0f &&
                !grid.isWaterGrid && !grid.isHavePuddle && !grid.isHardGrid &&
                !grid.isEmpty && !grid.isOccupied && grid.IceRoadNum == 0 &&
                !grid.HaveGraveStone && !grid.HaveCrater &&
                (grid.Vases == null || grid.Vases.Count == 0) && grid.CurrPlantBase == null &&
                PlantPlacementRules.CanPlaceOnGrid(plant, grid, false));
            string occupiedPlantGrids = string.Join(",", map.GridList
                .Where(grid => grid != null && grid.CurrPlantBase != null)
                .Select(grid => grid.Point + "@" + grid.Position.x.ToString("F2") + ":" +
                    grid.CurrPlantBase.GetPlantType()));
            string rowSummary = string.Join(";", map.GridList.Where(grid => grid != null)
                .GroupBy(grid => grid.Point.y).OrderBy(group => group.Key)
                .Select(group => "y" + group.Key + " cells=" + group.Count() +
                    " free=" + group.Count(grid => !grid.isOccupied && !grid.isWaterGrid &&
                        !grid.isHardGrid && grid.CurrPlantBase == null) +
                    " occupied=" + group.Count(grid => grid.isOccupied) +
                    " plants=" + group.Count(grid => grid.CurrPlantBase != null)));
            Debug.Log("[GameplayPlacementCombatSmokeTest] ThreePeater placement; map=" + map.name +
                "; placementFound=" + (placement != null) +
                "; plantableCenterGridCount=" + plantableCenterGridCount +
                "; occupiedPlants=" + occupiedPlantGrids + "; rows=" + rowSummary);
            if (placement == null)
            {
                Assert.Fail("ThreePeater requires one valid plant grid with three free target lanes (y-1, y, y+1) to its right; " +
                    "map=" + map.name + "; gridCount=" + map.GridList.Count +
                    "; minLine=" + minLine + "; maxLine=" + maxLine +
                    "; plantableCenterGridCount=" + plantableCenterGridCount +
                    "; occupiedPlants=" + occupiedPlantGrids + "; rows=" + rowSummary);
            }
            plantGrid = placement.PlantGrid;
            Assert.IsTrue(SeedBank.Instance.CheckPlant(plant, plantGrid, -2, playerName),
                "SeedBank.CheckPlant rejected the deterministic ThreePeater grid.");
            Assert.IsTrue(SeedBank.Instance.PlantConfirm(plant, plantGrid, -2, 0, playerName),
                "SeedBank.PlantConfirm failed to place ThreePeater.");
            Assert.AreSame(plant, plantGrid.CurrPlantBase,
                "ThreePeater was not committed to its selected grid.");
            Assert.AreSame(plantGrid, plant.currGrid,
                "ThreePeater did not retain its committed grid reference.");
            Assert.IsFalse(threePeater.IsFacingLeft,
                "The right-facing ThreePeater fixture must fire all three shots to the right.");

            if (plant.isSleeping)
                plant.GoAwake(synClient: true);
            FieldInfo iceTrapField = typeof(PlantBase).GetField(
                "isIcetrap", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(iceTrapField, "PlantBase ice-trap state is unavailable for ThreePeater.");
            if ((bool)iceTrapField.GetValue(plant))
                plant.BurnEvent();
            Assert.IsFalse(plant.isSleeping, "ThreePeater remained asleep before its volley event.");
            Assert.IsFalse((bool)iceTrapField.GetValue(plant), "ThreePeater remained frozen before its volley event.");

            int[] targetLines = { plantGrid.Point.y - 1, plantGrid.Point.y, plantGrid.Point.y + 1 };
            List<ZombieBase> existingZombies = ZombieManager.Instance.GetAllZombies()
                .Concat(ZombieManager.Instance.GetAllHypZombies())
                .Where(zombie => zombie != null && zombie.collider2d != null && zombie.CurrMap == map &&
                    targetLines.Any(line => zombie.ContainLine(line)))
                .ToList();
            foreach (ZombieBase zombie in existingZombies)
            {
                originalPositions[zombie] = zombie.transform.position;
                originalColliderStates[zombie] = zombie.collider2d.enabled;
                originalZombieStates[zombie] = zombie.State;
                zombie.collider2d.enabled = false;
                zombie.State = ZombieState.Idel;
                zombie.transform.position = new Vector3(-100f, zombie.transform.position.y,
                    zombie.transform.position.z);
            }
            Physics2D.SyncTransforms();

            FieldInfo zombieHpField = typeof(ZombieBase).GetField(
                "hp", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(zombieHpField, "ZombieBase HP storage is unavailable for ThreePeater targets.");
            for (int index = 0; index < targetLines.Length; index++)
            {
                ZombieBase target = ZombieManager.Instance.UpdateZombie(
                    ZombieType.NormalZombie, placement.TargetGrids[index].Position);
                Assert.IsNotNull(target,
                    "ZombieManager could not create a deterministic NormalZombie in ThreePeater lane " + targetLines[index] + ".");
                spawnedTargets.Add(target);
                Assert.AreEqual(targetLines[index], target.CurrLine,
                    "ThreePeater target initialized on the wrong lane.");
                Assert.AreSame(map, target.CurrMap,
                    "ThreePeater target initialized in a different map.");
                Assert.AreEqual(typeof(Zombie), target.GetType(),
                    "ThreePeater targets must use the production NormalZombie component.");
                Assert.IsNotNull(target.collider2d, "ThreePeater target is missing its production collider.");
                Assert.AreSame(target.gameObject, target.collider2d.gameObject,
                    "ThreePeater target collider must belong to the spawned Zombie instance.");
                Assert.IsTrue(target.collider2d.enabled, "ThreePeater target collider was not enabled by initialization.");
                Assert.IsTrue(target.gameObject.activeInHierarchy,
                    "ThreePeater target lane " + targetLines[index] +
                    " must be active immediately after ZombieManager.UpdateZombie; activeSelf=" +
                    target.gameObject.activeSelf + "; parent=" +
                    (target.transform.parent != null ? target.transform.parent.name : "<root>") +
                    "; parentActive=" +
                    (target.transform.parent != null && target.transform.parent.gameObject.activeInHierarchy) + ".");
                Assert.AreSame(ZombieManager.Instance.RuntimeObjectsRoot, target.transform.parent,
                    "ThreePeater target lane " + targetLines[index] + " must remain under ZombieManager.RuntimeObjectsRoot after spawn.");
                target.State = ZombieState.Idel;
                Assert.AreEqual(ZombieState.Idel, target.State,
                    "ThreePeater target lane " + targetLines[index] + " did not enter the requested idle state.");
                zombieHpField.SetValue(target, 1000);
            }
            Physics2D.SyncTransforms();

            eventReceiver = plant.GetComponentInChildren<PlantAnimEvent>(true);
            Assert.IsNotNull(eventReceiver, "ThreePeater prefab is missing its PlantAnimEvent receiver.");
            eventAnimator = eventReceiver.GetComponent<Animator>();
            Assert.IsNotNull(eventAnimator, "ThreePeater PlantAnimEvent must share its child Animator.");
            originalAnimatorEnabled = eventAnimator.enabled;
            eventAnimator.enabled = false;
            yield return null;
            Assert.IsFalse(eventReceiver.EventDisable,
                "ThreePeater animation-event receiver is disabled in the production prefab.");

            FieldInfo peaLine = typeof(BulletBase).GetField(
                "CurrLine", BindingFlags.Instance | BindingFlags.NonPublic);
            FieldInfo peaDirection = typeof(BulletBase).GetField(
                "Dirction", BindingFlags.Instance | BindingFlags.NonPublic);
            FieldInfo peaHit = typeof(BulletBase).GetField(
                "isHit", BindingFlags.Instance | BindingFlags.NonPublic);
            PropertyInfo finalDamage = typeof(BulletBase).GetProperty(
                "FinalDamage", BindingFlags.Instance | BindingFlags.NonPublic);
            MethodInfo peaTrigger = typeof(BulletBase).GetMethod(
                "TriggerEnter", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(peaLine, "BulletBase CurrLine is unavailable for ThreePeater.");
            Assert.IsNotNull(peaDirection, "BulletBase Dirction is unavailable for ThreePeater.");
            Assert.IsNotNull(peaHit, "BulletBase hit state is unavailable for ThreePeater.");
            Assert.IsNotNull(finalDamage, "BulletBase FinalDamage is unavailable for ThreePeater.");
            Assert.IsNotNull(peaTrigger, "BulletBase production TriggerEnter is unavailable for ThreePeater.");

            peasBefore = new HashSet<Pea>(Resources.FindObjectsOfTypeAll<Pea>()
                .Where(pea => pea != null && pea.gameObject.scene.IsValid() && pea.gameObject.activeInHierarchy));
            eventReceiver.SpecialEvent1();
            Pea[] volley = Resources.FindObjectsOfTypeAll<Pea>()
                .Where(pea => pea != null && pea.gameObject.scene.IsValid() &&
                    pea.gameObject.activeInHierarchy && !peasBefore.Contains(pea))
                .OrderBy(pea => (int)peaLine.GetValue(pea))
                .ToArray();
            Assert.AreEqual(3, volley.Length,
                "One production SpecialEvent1 must create exactly three independent pooled Pea instances.");

            int[] expectedLines = { targetLines[0], targetLines[1], targetLines[2] };
            for (int index = 0; index < volley.Length; index++)
            {
                Pea pea = volley[index];
                Assert.AreEqual(expectedLines[index], (int)peaLine.GetValue(pea),
                    "ThreePeater volley projectile was initialized for the wrong adjacent lane.");
                Assert.AreEqual(Vector2.right, (Vector2)peaDirection.GetValue(pea),
                    "ThreePeater must fire each projectile to the right on this map.");
                Assert.AreEqual(20, (int)finalDamage.GetValue(pea),
                    "ThreePeater projectile FinalDamage must remain 20.");
                Assert.AreEqual(map.gameObject.scene, pea.gameObject.scene,
                    "ThreePeater projectile was not moved into its map's owning scene.");
            }
            Assert.AreEqual(plant.transform.position.y + 0.45f, volley[0].transform.position.y, 0.01f,
                "ThreePeater lower-lane Pea must retain its production +0.45 launch offset.");
            Assert.AreEqual(plant.transform.position.y + 0.2f, volley[1].transform.position.y, 0.01f,
                "ThreePeater middle-lane Pea must retain its production +0.2 launch offset.");
            Assert.AreEqual(plant.transform.position.y - 0.12f, volley[2].transform.position.y, 0.01f,
                "ThreePeater upper-lane Pea must retain its production -0.12 launch offset.");

            Assert.GreaterOrEqual(Time.timeScale, 0.1f,
                "ThreePeater trajectory smoke requires Time.timeScale >= 0.1 so the 1.4-unit move at 5 units/second can finish within the 5-realtime-second watchdog; the test must not change global time.");
            Pea lowerPea = volley[0];
            Pea middlePea = volley[1];
            Pea upperPea = volley[2];
            float upperStartY = upperPea.transform.position.y;
            float middleStartY = middlePea.transform.position.y;
            float lowerStartY = lowerPea.transform.position.y;
            bool[] originalTargetColliderStates = spawnedTargets
                .Select(target => target.collider2d.enabled)
                .ToArray();
            string[] isolatedProjectileTags = { "Wall", "Obstacle", "Torchwood", "ZombieTorch" };
            Collider2D[] mapProjectileBlockers = map.GetComponentsInChildren<Collider2D>(true)
                .Where(collider => collider != null && isolatedProjectileTags.Any(collider.CompareTag))
                .ToArray();
            bool[] originalMapProjectileBlockerStates = mapProjectileBlockers
                .Select(collider => collider.enabled)
                .ToArray();
            bool trajectoryComplete = false;
            float trajectoryStartRealtime = Time.realtimeSinceStartup;
            float trajectoryDeadline = trajectoryStartRealtime + 5f;
            try
            {
                foreach (ZombieBase target in spawnedTargets)
                    target.collider2d.enabled = false;
                foreach (Collider2D blocker in mapProjectileBlockers)
                    blocker.enabled = false;
                Physics2D.SyncTransforms();

                while (!trajectoryComplete && Time.realtimeSinceStartup < trajectoryDeadline)
                {
                    yield return null;
                    trajectoryComplete = lowerPea.transform.position.y >= lowerStartY + 1.4f &&
                        upperPea.transform.position.y <= upperStartY - 1.1f;
                }

                Assert.IsTrue(trajectoryComplete,
                    "ThreePeater outer Peas did not complete their +1.4/-1.1 vertical trajectories within 5 realtime seconds; " +
                    "lowerDelta=" + (lowerPea.transform.position.y - lowerStartY) +
                    ", upperDelta=" + (upperPea.transform.position.y - upperStartY) +
                    ", elapsedRealtime=" + (Time.realtimeSinceStartup - trajectoryStartRealtime) +
                    ", timeScale=" + Time.timeScale + ".");
                Assert.AreEqual(middleStartY, middlePea.transform.position.y, 0.01f,
                    "ThreePeater middle-lane Pea must not receive outer-shot vertical movement.");
                Assert.IsTrue(lowerPea.gameObject.activeInHierarchy,
                    "ThreePeater lower-lane +1.4 outer Pea became inactive before its trajectory was verified.");
                Assert.IsTrue(upperPea.gameObject.activeInHierarchy,
                    "ThreePeater upper-lane -1.1 outer Pea became inactive before its trajectory was verified.");
                Assert.IsFalse((bool)peaHit.GetValue(lowerPea),
                    "ThreePeater lower-lane +1.4 outer Pea was hit before its trajectory was verified.");
                Assert.IsFalse((bool)peaHit.GetValue(upperPea),
                    "ThreePeater upper-lane -1.1 outer Pea was hit before its trajectory was verified.");
            }
            finally
            {
                try
                {
                    for (int index = 0; index < spawnedTargets.Count; index++)
                        spawnedTargets[index].collider2d.enabled = originalTargetColliderStates[index];
                }
                finally
                {
                    try
                    {
                        for (int index = 0; index < mapProjectileBlockers.Length; index++)
                            mapProjectileBlockers[index].enabled = originalMapProjectileBlockerStates[index];
                    }
                    finally
                    {
                        Physics2D.SyncTransforms();
                    }
                }
            }

            for (int index = 0; index < volley.Length; index++)
            {
                ZombieBase target = spawnedTargets[index];
                Pea pea = volley[index];
                Assert.AreEqual(ZombieState.Idel, target.State,
                    "ThreePeater target lane " + targetLines[index] + " left the requested idle state before impact.");
                Assert.AreSame(ZombieManager.Instance.RuntimeObjectsRoot, target.transform.parent,
                    "ThreePeater target lane " + targetLines[index] + " left ZombieManager.RuntimeObjectsRoot before impact.");
                Assert.IsTrue(target.gameObject.activeInHierarchy,
                    "ThreePeater target lane " + targetLines[index] +
                    " became inactive before the production Pea trigger; activeSelf=" +
                    target.gameObject.activeSelf + "; parent=" +
                    (target.transform.parent != null ? target.transform.parent.name : "<root>") +
                    "; parentActive=" +
                    (target.transform.parent != null && target.transform.parent.gameObject.activeInHierarchy) + ".");
                int hpBefore = target.Hp;
                pea.transform.position = target.collider2d.bounds.center;
                peaTrigger.Invoke(pea, new object[] { target.collider2d });
                Assert.AreEqual(hpBefore - 20, target.Hp,
                    "ThreePeater lane " + targetLines[index] + " did not receive exactly 20 direct damage.");
                Assert.IsTrue((bool)peaHit.GetValue(pea),
                    "ThreePeater projectile did not enter the production Pea hit state.");
                Assert.IsFalse(pea.gameObject.activeSelf,
                    "ThreePeater projectile remained active after its measured impact.");
                Assert.IsTrue(PoolManager.Instance.poolDataDic.TryGetValue(
                        GameManager.Instance.GameConf.Pea, out var peaPool) &&
                    peaPool != null && peaPool.Contains(pea.gameObject),
                    "ThreePeater projectile was not returned to the configured Pea pool.");
            }

            HashSet<GameObject> expectedPooled = new HashSet<GameObject>(volley.Select(pea => pea.gameObject));
            for (int index = 0; index < volley.Length; index++)
            {
                GameObject reacquiredObject = PoolManager.Instance.GetObj(GameManager.Instance.GameConf.Pea);
                reacquired.Add(reacquiredObject);
                Assert.IsTrue(expectedPooled.Remove(reacquiredObject),
                    "ThreePeater pool reacquisition did not return one of the exact three fired projectiles.");
            }
            Assert.IsEmpty(expectedPooled,
                "All three ThreePeater projectile identities must be reacquired independent of pool ordering.");

            Debug.Log("[GameplayPlacementCombatSmokeTest] ThreePeater three-lane volley PASS; " +
                "event=SpecialEvent1; lanes=" + string.Join(",", targetLines) +
                "; damage=20,20,20; exactPoolReuse=True");
        }
        finally
        {
            if (eventAnimator != null)
                eventAnimator.enabled = originalAnimatorEnabled;

            if (peasBefore != null && PoolManager.Instance != null && GameManager.Instance != null &&
                GameManager.Instance.GameConf != null)
            {
                GameObject peaPrefab = GameManager.Instance.GameConf.Pea;
                PoolManager.Instance.poolDataDic.TryGetValue(peaPrefab, out var peaPool);
                foreach (Pea pea in Resources.FindObjectsOfTypeAll<Pea>())
                {
                    if (pea == null || !pea.gameObject.scene.IsValid() || !pea.gameObject.activeSelf ||
                        peasBefore.Contains(pea) || reacquired.Contains(pea.gameObject) ||
                        (peaPool != null && peaPool.Contains(pea.gameObject)))
                        continue;
                    PoolManager.Instance.PushObj(peaPrefab, pea.gameObject);
                }
            }

            for (int index = reacquired.Count - 1; PoolManager.Instance != null &&
                 GameManager.Instance != null && GameManager.Instance.GameConf != null && index >= 0; index--)
            {
                if (reacquired[index] != null)
                    PoolManager.Instance.PushObj(GameManager.Instance.GameConf.Pea, reacquired[index]);
            }

            foreach (ZombieBase target in spawnedTargets)
            {
                if (target != null && target.gameObject.activeSelf)
                    target.DirectDead(canDropItem: false, delay: 0f, synClient: true);
            }

            if (plant != null && plant.gameObject.activeSelf)
            {
                if (plant.currGrid != null)
                    plant.Dead(synClient: true, deadRattle: false);
                else if (PoolManager.Instance != null && GameManager.Instance != null &&
                         GameManager.Instance.GameConf != null)
                    PoolManager.Instance.PushObj(GameManager.Instance.GameConf.ThreePeater, plant.gameObject);
            }

            foreach (KeyValuePair<ZombieBase, Vector3> original in originalPositions)
            {
                if (original.Key != null)
                {
                    original.Key.transform.position = original.Value;
                    original.Key.GetCurrentMap();
                }
            }
            foreach (KeyValuePair<ZombieBase, ZombieState> original in originalZombieStates)
            {
                if (original.Key != null && original.Key.gameObject.activeInHierarchy)
                    original.Key.State = original.Value;
            }
            foreach (KeyValuePair<ZombieBase, bool> original in originalColliderStates)
            {
                if (original.Key != null && original.Key.collider2d != null)
                    original.Key.collider2d.enabled = original.Value;
            }
            Physics2D.SyncTransforms();
        }
    }

    private static IEnumerator VerifySplitPeaBackShots(MapBase map, string playerName)
    {
        PlantBase splitPlant = PlantManager.Instance.GetNewPlant(PlantType.SplitPea);
        Assert.IsNotNull(splitPlant, "PlantManager could not create the SplitPea prefab.");
        SplitPea splitPea = null;
        Grid splitGrid = null;
        Grid zombieSpawnGrid = null;
        Dictionary<ZombieBase, bool> sameLaneColliderStates = new Dictionary<ZombieBase, bool>();
        ZombieBase target = null;
        Collider2D targetCollider = null;
        ZombieBase splashProbe = null;
        Animator splitEventAnimator = null;
        bool splitEventAnimatorOriginalEnabled = false;
        HashSet<Pea> peasBeforeBackShotEvents = null;
        int splashProbeOriginalHp = 0;
        int splashProbeOriginalFrozen = 0;

        try
        {
            splitPea = splitPlant.GetComponent<SplitPea>();
            Assert.IsNotNull(splitPea, "SplitPea prefab is missing its SplitPea component.");

            var placement = map.GridList
                .Where(plantGrid => plantGrid != null && plantGrid.Position.x > 0f &&
                    !plantGrid.isWaterGrid && !plantGrid.isHavePuddle && !plantGrid.isHardGrid &&
                    !plantGrid.isEmpty && !plantGrid.isOccupied && plantGrid.IceRoadNum == 0 &&
                    !plantGrid.HaveGraveStone && !plantGrid.HaveCrater &&
                    (plantGrid.Vases == null || plantGrid.Vases.Count == 0) && plantGrid.CurrPlantBase == null &&
                    PlantPlacementRules.CanPlaceOnGrid(splitPlant, plantGrid, false))
                .SelectMany(plantGrid => map.GridList
                    .Where(spawnGrid => spawnGrid != null && spawnGrid.Point.y == plantGrid.Point.y &&
                        spawnGrid.Position.x < plantGrid.Position.x - 1.5f &&
                        !spawnGrid.isWaterGrid && !spawnGrid.isHardGrid &&
                        !spawnGrid.isOccupied && spawnGrid.CurrPlantBase == null)
                    .Select(spawnGrid => new { PlantGrid = plantGrid, SpawnGrid = spawnGrid }))
                .OrderBy(candidate => candidate.PlantGrid.Position.x)
                .ThenByDescending(candidate => candidate.SpawnGrid.Position.x)
                .FirstOrDefault();
            Assert.IsNotNull(placement,
                "SplitPea back-shot regression requires a free same-lane spawn grid and a valid plant grid at least 1.5 units to its right.");

            splitGrid = placement.PlantGrid;
            zombieSpawnGrid = placement.SpawnGrid;
            List<ZombieBase> sameLaneZombies = ZombieManager.Instance.GetAllZombies()
                .Where(zombie => zombie != null && zombie.collider2d != null &&
                    zombie.CurrMap == map && zombie.ContainLine(zombieSpawnGrid.Point.y))
                .ToList();
            sameLaneColliderStates = sameLaneZombies
                .ToDictionary(zombie => zombie, zombie => zombie.collider2d != null && zombie.collider2d.enabled);

            foreach (ZombieBase sameLaneZombie in sameLaneZombies)
                sameLaneZombie.collider2d.enabled = false;
            target = ZombieManager.Instance.UpdateZombie(ZombieType.NormalZombie, zombieSpawnGrid.Position);
            Assert.IsNotNull(target,
                "ZombieManager could not create the deterministic NormalZombie behind SplitPea's selected grid.");
            Assert.AreEqual(zombieSpawnGrid.Point.y, target.CurrLine,
                "The deterministic SplitPea target did not initialize on the selected grid line.");
            Assert.AreSame(map, target.CurrMap,
                "The deterministic SplitPea target did not initialize in the same map.");
            Assert.AreEqual(typeof(Zombie), target.GetType(),
                "The deterministic target must use the real NormalZombie component from GameConf.Zombie.");
            Assert.IsTrue(target.collider2d.enabled,
                "The deterministic SplitPea target did not enable its production collider.");
            Assert.Greater(target.Hp, 40,
                "The deterministic NormalZombie must survive both 20-damage SplitPea back-shots.");
            Assert.AreSame(target, ZombieManager.Instance.GetZombieByLineMinDisNoDir(
                    splitGrid.Point.y, splitGrid.Position, false, needCapsule: true),
                "The exact spawned NormalZombie must be the nearest live same-lane target behind SplitPea.");
            targetCollider = target.collider2d;

            splashProbe = ZombieManager.Instance.UpdateZombie(
                ZombieType.NormalZombie, zombieSpawnGrid.Position);
            Assert.IsNotNull(splashProbe,
                "ZombieManager could not create the disposable same-lane probe for SplitPea's no-AOE assertion.");
            Assert.AreEqual(target.CurrLine, splashProbe.CurrLine,
                "SplitPea's AOE probe must share the direct target's lane.");
            Assert.AreSame(map, splashProbe.CurrMap,
                "SplitPea's AOE probe must share the direct target's map.");
            splashProbeOriginalHp = splashProbe.Hp;
            splashProbeOriginalFrozen = splashProbe.FrozenLevel;

            Assert.IsTrue(SeedBank.Instance.CheckPlant(splitPlant, splitGrid, -2, playerName),
                "SeedBank.CheckPlant rejected the valid SplitPea back-shot grid.");
            Assert.IsTrue(SeedBank.Instance.PlantConfirm(splitPlant, splitGrid, -2, 0, playerName),
                "SeedBank.PlantConfirm failed to place SplitPea behind its target.");
            Assert.AreSame(splitPlant, splitGrid.CurrPlantBase,
                "SplitPea was not committed to its selected grid.");
            Assert.IsFalse(splitPea.IsFacingLeft,
                "The right-facing map fixture must leave SplitPea facing right so SpecialEvent2 fires backward.");

            splitPlant.GoAwake(synClient: true);
            FieldInfo iceTrapField = typeof(PlantBase).GetField(
                "isIcetrap", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(iceTrapField, "PlantBase ice-trap state is unavailable for SplitPea.");
            if (splitPlant.isSleeping)
                splitPlant.GoAwake(synClient: true);
            if ((bool)iceTrapField.GetValue(splitPlant))
                splitPlant.BurnEvent();
            Assert.IsFalse(splitPlant.isSleeping, "SplitPea remained asleep before its back-shot event.");
            Assert.IsFalse((bool)iceTrapField.GetValue(splitPlant), "SplitPea remained frozen before its back-shot event.");

            PlantAnimEvent eventReceiver = splitPlant.GetComponentInChildren<PlantAnimEvent>(true);
            Assert.IsNotNull(eventReceiver, "SplitPea prefab is missing its animation-event receiver.");
            splitEventAnimator = eventReceiver.GetComponent<Animator>();
            Assert.IsNotNull(splitEventAnimator, "SplitPea PlantAnimEvent must share its child Animator.");
            splitEventAnimatorOriginalEnabled = splitEventAnimator.enabled;
            splitEventAnimator.enabled = false;
            yield return null;
            Assert.IsFalse(eventReceiver.EventDisable, "SplitPea animation-event receiver is disabled in the production prefab.");

            FieldInfo shootNum = typeof(SplitPea).GetField(
                "ShootNum", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            FieldInfo peaLine = typeof(BulletBase).GetField(
                "CurrLine", BindingFlags.Instance | BindingFlags.NonPublic);
            FieldInfo peaDirection = typeof(BulletBase).GetField(
                "Dirction", BindingFlags.Instance | BindingFlags.NonPublic);
            FieldInfo peaHit = typeof(BulletBase).GetField(
                "isHit", BindingFlags.Instance | BindingFlags.NonPublic);
            PropertyInfo finalDamage = typeof(BulletBase).GetProperty(
                "FinalDamage", BindingFlags.Instance | BindingFlags.NonPublic);
            MethodInfo peaTrigger = typeof(BulletBase).GetMethod(
                "TriggerEnter", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(shootNum, "SplitPea two-loop ShootNum state is unavailable.");
            Assert.IsNotNull(peaLine, "BulletBase CurrLine is unavailable for SplitPea.");
            Assert.IsNotNull(peaDirection, "BulletBase Dirction is unavailable for SplitPea.");
            Assert.IsNotNull(peaHit, "BulletBase isHit is unavailable for SplitPea.");
            Assert.IsNotNull(finalDamage, "BulletBase FinalDamage is unavailable for SplitPea.");
            Assert.IsNotNull(peaTrigger, "BulletBase production TriggerEnter is unavailable for SplitPea.");
            Assert.AreEqual(0, (int)shootNum.GetValue(splitPea),
                "SplitPea must begin its two-event back-shot sequence at ShootNum=0.");

            peasBeforeBackShotEvents = new HashSet<Pea>(Resources.FindObjectsOfTypeAll<Pea>()
                .Where(pea => pea != null && pea.gameObject.scene.IsValid() && pea.gameObject.activeInHierarchy));
            eventReceiver.SpecialEvent2();
            Assert.AreEqual(1, (int)shootNum.GetValue(splitPea),
                "The first real SpecialEvent2 clip event must advance ShootNum from 0 to 1.");
            Pea firstBackShot = Resources.FindObjectsOfTypeAll<Pea>().FirstOrDefault(pea =>
                pea != null && pea.gameObject.scene.IsValid() && pea.gameObject.activeInHierarchy &&
                !peasBeforeBackShotEvents.Contains(pea));
            Assert.IsNotNull(firstBackShot, "SplitPea first SpecialEvent2 did not create its back-shot Pea.");

            eventReceiver.SpecialEvent2();
            Assert.AreEqual(0, (int)shootNum.GetValue(splitPea),
                "The second real SpecialEvent2 clip event must reset ShootNum from 1 to 0.");
            Pea[] newBackShots = Resources.FindObjectsOfTypeAll<Pea>()
                .Where(pea => pea != null && pea.gameObject.scene.IsValid() &&
                    pea.gameObject.activeInHierarchy && !peasBeforeBackShotEvents.Contains(pea) && !ReferenceEquals(pea, firstBackShot))
                .ToArray();
            Assert.AreEqual(1, newBackShots.Length,
                "The second SplitPea clip loop must create exactly one additional, distinct Pea instance.");
            Pea secondBackShot = newBackShots[0];
            Assert.AreNotSame(firstBackShot, secondBackShot,
                "SplitPea must acquire two independent projectile instances for the two clip loops.");

            Pea[] backShots = { firstBackShot, secondBackShot };
            foreach (Pea pea in backShots)
            {
                Assert.AreEqual(target.CurrLine, (int)peaLine.GetValue(pea),
                    "SplitPea back-shot projectile was initialized for a different lane than its exact target.");
                Assert.AreEqual(Vector2.left, (Vector2)peaDirection.GetValue(pea),
                    "SplitPea SpecialEvent2 must fire backward (left) on a right-facing map.");
                Assert.AreEqual(20, (int)finalDamage.GetValue(pea),
                    "SplitPea back-shot FinalDamage must remain 20 at the immediate production speed.");
            }

            targetCollider.enabled = true;
            splashProbe.collider2d.enabled = true;
            splashProbe.transform.position = targetCollider.bounds.center + new Vector3(0.1f, 0.05f, 0f);
            Physics2D.SyncTransforms();
            int hpBefore = target.Hp;
            int frozenBefore = target.FrozenLevel;
            foreach (Pea pea in backShots)
            {
                pea.transform.position = targetCollider.bounds.center;
                peaTrigger.Invoke(pea, new object[] { targetCollider });
                Assert.IsTrue((bool)peaHit.GetValue(pea),
                    "SplitPea back-shot did not enter the production Pea hit state.");
                Assert.IsFalse(pea.gameObject.activeSelf,
                    "The exact SplitPea back-shot instance remained active after its measured impact.");
                Assert.IsTrue(PoolManager.Instance.poolDataDic.TryGetValue(
                        GameManager.Instance.GameConf.Pea, out var peaPool) &&
                    peaPool != null && peaPool.Contains(pea.gameObject),
                    "The exact SplitPea back-shot instance was not returned to GameConf.Pea.");
            }
            Assert.AreEqual(hpBefore - 40, target.Hp,
                "Two SplitPea SpecialEvent2 loops must apply exactly 40 direct damage (20 per Pea).");
            Assert.AreEqual(frozenBefore, target.FrozenLevel,
                "SplitPea's plain Pea projectiles must not apply freeze status.");
            Assert.AreEqual(splashProbeOriginalHp, splashProbe.Hp,
                "SplitPea back-shots must not damage an adjacent disposable NormalZombie; Pea has no AOE.");
            Assert.AreEqual(splashProbeOriginalFrozen, splashProbe.FrozenLevel,
                "SplitPea back-shots must not apply status to an adjacent zombie.");

            HashSet<GameObject> expectedPooledInstances = new HashSet<GameObject>(backShots.Select(pea => pea.gameObject));
            GameObject firstReacquired = null;
            GameObject secondReacquired = null;
            try
            {
                firstReacquired = PoolManager.Instance.GetObj(GameManager.Instance.GameConf.Pea);
                secondReacquired = PoolManager.Instance.GetObj(GameManager.Instance.GameConf.Pea);
                Assert.IsTrue(expectedPooledInstances.Remove(firstReacquired),
                    "First SplitPea pool reacquisition was not one of the exact two returned instances.");
                Assert.IsTrue(expectedPooledInstances.Remove(secondReacquired),
                    "Second SplitPea pool reacquisition did not return the other exact instance.");
                Assert.IsEmpty(expectedPooledInstances,
                    "Both exact SplitPea projectile instances must be reacquired, independent of pool ordering.");
            }
            finally
            {
                if (firstReacquired != null)
                    PoolManager.Instance.PushObj(GameManager.Instance.GameConf.Pea, firstReacquired);
                if (secondReacquired != null)
                    PoolManager.Instance.PushObj(GameManager.Instance.GameConf.Pea, secondReacquired);
            }

            Debug.Log("[GameplayPlacementCombatSmokeTest] SplitPea two-loop back-shot PASS; " +
                "clipEvent=SpecialEvent2; shootNum=0->1->0; directions=left,left; " +
                "damage=20+20; noFreeze=True; noAoe=True; bothExactPeasReturnedAndReacquired=True");
        }
        finally
        {
            if (splitEventAnimator != null)
                splitEventAnimator.enabled = splitEventAnimatorOriginalEnabled;
            if (peasBeforeBackShotEvents != null && PoolManager.Instance != null)
            {
                GameObject peaPrefab = GameManager.Instance.GameConf.Pea;
                PoolManager.Instance.poolDataDic.TryGetValue(peaPrefab, out var peaPool);
                foreach (Pea pea in Resources.FindObjectsOfTypeAll<Pea>())
                {
                    if (pea == null || !pea.gameObject.scene.IsValid() || !pea.gameObject.activeSelf ||
                        peasBeforeBackShotEvents.Contains(pea) || (peaPool != null && peaPool.Contains(pea.gameObject)))
                        continue;
                    PoolManager.Instance.PushObj(peaPrefab, pea.gameObject);
                }
            }
            if (splitPlant != null && splitPlant.gameObject.activeSelf)
            {
                if (splitPlant.currGrid != null)
                    splitPlant.Dead(synClient: true, deadRattle: false);
                else
                    PoolManager.Instance.PushObj(GameManager.Instance.GameConf.SplitPea, splitPlant.gameObject);
            }
            if (target != null && target.gameObject.activeSelf)
                target.DirectDead(canDropItem: false, delay: 0f, synClient: true);
            if (splashProbe != null && splashProbe.gameObject.activeSelf)
                splashProbe.DirectDead(canDropItem: false, delay: 0f, synClient: true);
            foreach (KeyValuePair<ZombieBase, bool> colliderState in sameLaneColliderStates)
            {
                if (colliderState.Key != null && colliderState.Key.collider2d != null)
                    colliderState.Key.collider2d.enabled = colliderState.Value;
            }
            Physics2D.SyncTransforms();
        }
    }

    private static IEnumerator VerifyMelonPultFamily(
        MapBase map, ZombieBase target, Collider2D targetCollider, string playerName,
        IReadOnlyList<ZombieBase> existingZombies)
    {
        ZombieBase aoeTarget = existingZombies.FirstOrDefault(zombie => zombie != null && zombie != target &&
            zombie.CurrLine != target.CurrLine && zombie.gameObject.activeSelf && zombie.Hp > 0 && zombie is Zombie);
        Assert.IsNotNull(aoeTarget,
            "Melon/Wintermelon splash regression requires a second live normal zombie from the real level.");
        Vector3 aoeOriginalPosition = aoeTarget.transform.position;
        bool aoeOriginalColliderEnabled = aoeTarget.collider2d.enabled;
        try
        {
        aoeTarget.collider2d.enabled = true;
        aoeTarget.transform.position = targetCollider.bounds.center + new Vector3(1f, 0.05f, 0f);
        Physics2D.SyncTransforms();

        PlantBase melonPlant = PlaceTestPlant(PlantType.Melonpult, map, target, playerName);
        Melonpult melonpult = melonPlant.GetComponent<Melonpult>();
        Assert.IsNotNull(melonpult, "Melonpult prefab is missing its Melonpult component.");
        HashSet<Melon> melonsBefore = new HashSet<Melon>(
            Resources.FindObjectsOfTypeAll<Melon>().Where(melon => melon != null &&
                melon.gameObject.scene.IsValid() && melon.gameObject.activeInHierarchy));
        melonpult.SpecialAnimEvent1();
        Melon melon = Resources.FindObjectsOfTypeAll<Melon>()
            .FirstOrDefault(candidate => candidate != null && candidate.gameObject.scene.IsValid() &&
                candidate.gameObject.activeInHierarchy && !melonsBefore.Contains(candidate));
        Assert.IsNotNull(melon, "Melonpult event did not create one active Melon projectile.");
        FieldInfo pultTarget = typeof(BulletPult).GetField(
            "targetzombie", BindingFlags.Instance | BindingFlags.NonPublic);
        FieldInfo pultAttackValue = typeof(BulletPult).GetField(
            "attackValue", BindingFlags.Instance | BindingFlags.NonPublic);
        MethodInfo pultUpdate = typeof(BulletPult).GetMethod(
            "Update", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.IsNotNull(pultTarget, "BulletPult target reference is unavailable for Melon.");
        Assert.IsNotNull(pultAttackValue, "BulletPult attack value is unavailable for Melon.");
        Assert.IsNotNull(pultUpdate, "BulletPult Update method is unavailable for Melon.");
        Assert.AreSame(target, pultTarget.GetValue(melon),
            "Melonpult did not select the exact intended zombie as its direct target.");
        int melonDamage = (int)pultAttackValue.GetValue(melon);
        Assert.AreEqual(80, melonDamage, "Melonpult's direct attack value changed from 80.");
        int targetHpBeforeMelon = target.Hp;
        int aoeHpBeforeMelon = aoeTarget.Hp;
        Vector3 melonStart = melon.transform.position;
        yield return StepPultToImpact(melon, pultUpdate, target, targetHpBeforeMelon);
        Assert.Less(target.Hp, targetHpBeforeMelon,
            "Melonpult did not damage its exact direct target at the end of the trajectory.");
        Assert.AreEqual(targetHpBeforeMelon - melonDamage, target.Hp,
            "Melonpult direct target damage did not match its configured attack value.");
        Assert.AreEqual(aoeHpBeforeMelon - melonDamage / 2, aoeTarget.Hp,
            "Melonpult splash did not apply half damage to the nearby second zombie.");
        Assert.Greater((melon.transform.position - melonStart).sqrMagnitude, 0.01f,
            "Melon projectile did not traverse its ballistic trajectory.");
        Assert.IsFalse(melon.gameObject.activeSelf,
            "The exact Melon instance remained active after its direct/splash impact.");
        Assert.IsTrue(PoolManager.Instance.poolDataDic.TryGetValue(
                GameManager.Instance.GameConf.Melon, out var melonPool) &&
            melonPool != null && melonPool.Contains(melon.gameObject),
            "The exact Melon instance was not returned to GameConf.Melon's pool.");
        GameObject melonReacquired = PoolManager.Instance.GetObj(GameManager.Instance.GameConf.Melon);
        Assert.AreSame(melon.gameObject, melonReacquired,
            "Melonpult's exact projectile instance was not reacquired from its pool.");
        PoolManager.Instance.PushObj(GameManager.Instance.GameConf.Melon, melonReacquired);

        PlantBase winterPlant = PlaceTestPlant(PlantType.Wintermelonpult, map, target, playerName);
        WinterMelonpult wintermelonpult = winterPlant.GetComponent<WinterMelonpult>();
        Assert.IsNotNull(wintermelonpult, "Wintermelonpult prefab is missing its WinterMelonpult component.");
        HashSet<Wintermelon> wintermelonsBefore = new HashSet<Wintermelon>(
            Resources.FindObjectsOfTypeAll<Wintermelon>().Where(projectile => projectile != null &&
                projectile.gameObject.scene.IsValid() && projectile.gameObject.activeInHierarchy));
        wintermelonpult.SpecialAnimEvent1();
        Wintermelon wintermelon = Resources.FindObjectsOfTypeAll<Wintermelon>()
            .FirstOrDefault(candidate => candidate != null && candidate.gameObject.scene.IsValid() &&
                candidate.gameObject.activeInHierarchy && !wintermelonsBefore.Contains(candidate));
        Assert.IsNotNull(wintermelon, "Wintermelonpult event did not create one active Wintermelon projectile.");
        Assert.AreSame(target, pultTarget.GetValue(wintermelon),
            "Wintermelonpult did not select the exact intended zombie as its direct target.");
        int wintermelonDamage = (int)pultAttackValue.GetValue(wintermelon);
        Assert.GreaterOrEqual(wintermelonDamage, 80,
            "Wintermelonpult's weather-adjusted direct attack value fell below its base 80.");
        int targetHpBeforeWintermelon = target.Hp;
        int aoeHpBeforeWintermelon = aoeTarget.Hp;
        int targetFrozenBeforeWintermelon = target.FrozenLevel;
        int aoeFrozenBeforeWintermelon = aoeTarget.FrozenLevel;
        Vector3 wintermelonStart = wintermelon.transform.position;
        yield return StepPultToImpact(wintermelon, pultUpdate, target, targetHpBeforeWintermelon);
        Assert.AreEqual(targetHpBeforeWintermelon - wintermelonDamage, target.Hp,
            "Wintermelon direct target damage did not match its weather-adjusted attack value.");
        Assert.AreEqual(aoeHpBeforeWintermelon - wintermelonDamage / 2, aoeTarget.Hp,
            "Wintermelon splash did not apply half damage to the nearby second zombie.");
        Assert.GreaterOrEqual(target.FrozenLevel, targetFrozenBeforeWintermelon + 5,
            "Wintermelon direct target did not receive five freeze levels.");
        Assert.GreaterOrEqual(aoeTarget.FrozenLevel, aoeFrozenBeforeWintermelon + 3,
            "Wintermelon splash target did not receive three freeze levels.");
        Assert.Greater((wintermelon.transform.position - wintermelonStart).sqrMagnitude, 0.01f,
            "Wintermelon projectile did not traverse its ballistic trajectory.");
        Assert.IsFalse(wintermelon.gameObject.activeSelf,
            "The exact Wintermelon instance remained active after its direct/splash impact.");
        Assert.IsTrue(PoolManager.Instance.poolDataDic.TryGetValue(
                GameManager.Instance.GameConf.Wintermelon, out var wintermelonPool) &&
            wintermelonPool != null && wintermelonPool.Contains(wintermelon.gameObject),
            "The exact Wintermelon instance was not returned to GameConf.Wintermelon's pool.");
        GameObject wintermelonReacquired = PoolManager.Instance.GetObj(GameManager.Instance.GameConf.Wintermelon);
        Assert.AreSame(wintermelon.gameObject, wintermelonReacquired,
            "Wintermelonpult's exact projectile instance was not reacquired from its pool.");
        PoolManager.Instance.PushObj(GameManager.Instance.GameConf.Wintermelon, wintermelonReacquired);

        Debug.Log("[GameplayPlacementCombatSmokeTest] Melonpult/Wintermelonpult PASS; " +
            "melonDirect=" + melonDamage + "; melonSplash=" + (melonDamage / 2) +
            "; wintermelonDirect=" + wintermelonDamage + "; wintermelonSplash=" + (wintermelonDamage / 2) +
            "; freezeLevels=(5,3); exactPoolReuse=True");
        }
        finally
        {
            if (aoeTarget != null)
            {
                aoeTarget.transform.position = aoeOriginalPosition;
                aoeTarget.collider2d.enabled = aoeOriginalColliderEnabled;
                Physics2D.SyncTransforms();
            }
        }
    }

    private static IEnumerator StepPultToImpact(
        BulletPult projectile, MethodInfo updateMethod, ZombieBase target, int targetHpBefore)
    {
        // Deterministically advance the production ballistic Update path. This
        // does not simulate Unity's Physics2D trigger scheduler/OnTriggerEnter2D.
        float previousCaptureDeltaTime = Time.captureDeltaTime;
        try
        {
            Time.captureDeltaTime = 1f / 60f;
            yield return null;
            for (int frame = 0; frame < 180 && target.Hp >= targetHpBefore && projectile.gameObject.activeSelf; frame++)
                updateMethod.Invoke(projectile, null);
        }
        finally
        {
            Time.captureDeltaTime = previousCaptureDeltaTime;
        }
    }

    private static IEnumerator VerifyCornpultButterAndKernal(
        MapBase map, ZombieBase primaryTarget, string playerName, List<ZombieBase> fixtureSpawnedZombies)
    {
        PlantBase cornPlant = null;
        Cornpult cornpult = null;
        ZombieBase cornpultTarget = null;
        Animator eventAnimator = null;
        bool eventAnimatorOriginalEnabled = false;
        bool eventAnimatorCaptured = false;
        GameObject butterPrefab = null;
        GameObject kernalPrefab = null;
        HashSet<Butter> butterBefore = null;
        HashSet<Kernal> kernalBefore = null;
        List<Butter> spawnedButterInstances = new List<Butter>();
        List<Kernal> spawnedKernalInstances = new List<Kernal>();
        List<GameObject> reacquiredButter = new List<GameObject>();
        List<GameObject> reacquiredKernal = new List<GameObject>();
        Dictionary<ZombieBase, Vector3> sameLaneOriginalPositions = new Dictionary<ZombieBase, Vector3>();
        Dictionary<ZombieBase, bool> sameLaneColliderStates = new Dictionary<ZombieBase, bool>();
        Dictionary<ZombieBase, ZombieState> sameLaneZombieStates = new Dictionary<ZombieBase, ZombieState>();

        FieldInfo hpField = typeof(ZombieBase).GetField("hp", BindingFlags.Instance | BindingFlags.NonPublic);
        FieldInfo targetZombieField = typeof(BulletPult).GetField("targetzombie", BindingFlags.Instance | BindingFlags.NonPublic);
        FieldInfo targetPlantField = typeof(BulletPult).GetField("targetplant", BindingFlags.Instance | BindingFlags.NonPublic);
        FieldInfo attackValueField = typeof(BulletPult).GetField("attackValue", BindingFlags.Instance | BindingFlags.NonPublic);
        PropertyInfo finalDamageProperty = typeof(BulletPult).GetProperty("FinalDamage", BindingFlags.Instance | BindingFlags.NonPublic);
        MethodInfo pultUpdate = typeof(BulletPult).GetMethod("Update", BindingFlags.Instance | BindingFlags.NonPublic);
        FieldInfo isButterField = typeof(ZombieBase).GetField("isButter", BindingFlags.Instance | BindingFlags.NonPublic);
        MethodInfo unButterMethod = typeof(ZombieBase).GetMethod("UnButter", BindingFlags.Instance | BindingFlags.NonPublic);

        try
        {
            Assert.IsNotNull(map, "Cornpult fixture requires the active test map.");
            Assert.IsNotNull(map.GridList, "Cornpult fixture map is missing its grid list.");
            Assert.IsNotNull(primaryTarget, "Cornpult fixture requires the live primary zombie target.");
            Assert.IsNotNull(fixtureSpawnedZombies, "Cornpult fixture requires the top-level spawned-zombie cleanup list.");
            Assert.IsNotNull(GameManager.Instance, "Cornpult fixture requires the active GameManager.");
            Assert.IsNotNull(GameManager.Instance.GameConf, "Cornpult fixture requires the active GameConf.");
            Assert.IsNotNull(MapManager.Instance, "Cornpult fixture requires the active MapManager.");
            Assert.IsNotNull(ZombieManager.Instance, "Cornpult fixture requires the active ZombieManager.");
            Assert.IsNotNull(PlantManager.Instance, "Cornpult fixture requires the active PlantManager.");
            Assert.IsNotNull(SeedBank.Instance, "Cornpult fixture requires the active SeedBank.");
            Assert.IsNotNull(PoolManager.Instance, "Cornpult fixture requires the active PoolManager.");
            Assert.IsNotNull(LVManager.Instance, "Cornpult fixture requires the active LVManager.");
            Assert.IsNotNull(LVManager.Instance.RuntimeObjectsRoot,
                "Cornpult fixture requires the active gameplay RuntimeObjectsRoot.");
            Assert.IsNotNull(ZombieManager.Instance.RuntimeObjectsRoot,
                "Cornpult fixture requires the zombie RuntimeObjectsRoot.");
            Assert.IsNotNull(MapManager.Instance.mapList, "Cornpult fixture requires the active map registry.");
            Assert.IsTrue(MapManager.Instance.mapList.Contains(map),
                "Cornpult fixture map is not registered in MapManager.");
            int[] mapLines = map.GridList.Where(grid => grid != null).Select(grid => grid.Point.y).Distinct().ToArray();
            Assert.GreaterOrEqual(mapLines.Length, 3,
                "Cornpult fixture requires at least three initialized map lanes.");
            Assert.IsTrue(map.GridList.Any(grid => grid != null),
                "Cornpult fixture map contains no initialized grid cells.");
            Assert.IsFalse(map.IsFacingLeft,
                "The level-10014 Cornpult fixture expects the production map to face right.");
            Assert.AreSame(map, primaryTarget.CurrMap,
                "Cornpult primary target must belong to the active test map.");
            Assert.AreSame(map, primaryTarget.GetCurrentMap(),
                "Cornpult primary target world position does not resolve to the active test map.");
            Assert.IsTrue(primaryTarget.gameObject.activeInHierarchy && primaryTarget.Hp > 0 &&
                primaryTarget.State != ZombieState.Dead,
                "Cornpult primary target must be active and alive before lane isolation.");
            Assert.IsNotNull(primaryTarget.collider2d,
                "Cornpult primary target is missing its production collider.");
            Assert.IsTrue(primaryTarget.collider2d.enabled,
                "Cornpult primary target collider must be enabled before lane isolation.");
            Assert.IsFalse(primaryTarget.isHypno,
                "Cornpult fixture expects a normal hostile target for the production non-hypno query.");
            Assert.IsTrue(mapLines.Contains(primaryTarget.CurrLine),
                "Cornpult primary target lane is outside the active map grid range.");

            cornPlant = PlantManager.Instance.GetNewPlant(PlantType.Cornpult);
            Assert.IsNotNull(cornPlant, "PlantManager could not create the Cornpult prefab.");
            cornpult = cornPlant.GetComponent<Cornpult>();
            Assert.IsNotNull(cornpult, "Cornpult prefab is missing its Cornpult component.");
            Assert.IsNotNull(cornpult.ButterRenderer, "Cornpult prefab is missing its ButterRenderer.");
            Assert.IsNotNull(hpField, "ZombieBase HP storage is unavailable for Cornpult target isolation.");
            Assert.IsNotNull(targetZombieField, "BulletPult targetzombie storage is unavailable.");
            Assert.IsNotNull(targetPlantField, "BulletPult targetplant storage is unavailable.");
            Assert.IsNotNull(attackValueField, "BulletPult attackValue storage is unavailable.");
            Assert.IsNotNull(finalDamageProperty, "BulletPult FinalDamage property is unavailable.");
            Assert.IsNotNull(pultUpdate, "BulletPult.Update is unavailable for deterministic projectile stepping.");
            Assert.IsNotNull(isButterField, "ZombieBase butter status storage is unavailable.");
            Assert.IsNotNull(unButterMethod, "ZombieBase.UnButter is unavailable for deterministic status reset.");

            butterPrefab = GameManager.Instance.GameConf.Butter;
            kernalPrefab = GameManager.Instance.GameConf.Kernal;
            Assert.IsNotNull(butterPrefab, "GameConf.Butter prefab is unavailable.");
            Assert.IsNotNull(kernalPrefab, "GameConf.Kernal prefab is unavailable.");
            var placementCandidates = map.GridList
                .Where(plantGrid => plantGrid != null && plantGrid.Point.y != primaryTarget.CurrLine &&
                    plantGrid.Position.x > 0f && !plantGrid.isWaterGrid && !plantGrid.isHavePuddle &&
                    !plantGrid.isHardGrid && !plantGrid.isEmpty && !plantGrid.isOccupied &&
                    plantGrid.IceRoadNum == 0 && !plantGrid.HaveGraveStone && !plantGrid.HaveCrater &&
                    (plantGrid.Vases == null || plantGrid.Vases.Count == 0) && plantGrid.CurrPlantBase == null &&
                    PlantPlacementRules.CanPlaceOnGrid(cornPlant, plantGrid, false))
                .SelectMany(plantGrid => map.GridList
                    .Where(spawnGrid => spawnGrid != null && spawnGrid.Point.y == plantGrid.Point.y &&
                        spawnGrid.Position.x > plantGrid.Position.x + 2.5f && spawnGrid.CanPlaceZombie &&
                        !spawnGrid.isWaterGrid && !spawnGrid.isHardGrid && !spawnGrid.isEmpty &&
                        !spawnGrid.isOccupied && spawnGrid.CurrPlantBase == null &&
                        !map.GridList.Any(corridorGrid => corridorGrid != null &&
                            corridorGrid.Point.y == plantGrid.Point.y &&
                            corridorGrid.Position.x > plantGrid.Position.x &&
                            corridorGrid.Position.x < spawnGrid.Position.x &&
                            corridorGrid.CurrPlantBase != null))
                    .Select(spawnGrid => new { PlantGrid = plantGrid, SpawnGrid = spawnGrid }))
                .Where(candidate =>
                {
                    PlantBase nearestPlant = MapManager.Instance.GetMinDisPlant(
                        candidate.PlantGrid.Position, candidate.PlantGrid.Point.y,
                        cornPlant.IsFacingLeft, !cornPlant.isHypno);
                    return nearestPlant == null ||
                        Vector2.Distance(candidate.PlantGrid.Position, nearestPlant.transform.position) >
                        Vector2.Distance(candidate.PlantGrid.Position, candidate.SpawnGrid.Position);
                })
                .OrderByDescending(candidate => candidate.PlantGrid.Position.x)
                .ThenBy(candidate => candidate.SpawnGrid.Position.x - candidate.PlantGrid.Position.x)
                .ToArray();
            var placement = placementCandidates.FirstOrDefault();
            Assert.IsNotNull(placement,
                "Cornpult Butter/Kernal regression requires a fresh same-lane plant/spawn grid pair on a non-primary line.");
            Grid plantGrid = placement.PlantGrid;
            Grid spawnGrid = placement.SpawnGrid;

            foreach (ZombieBase sameLaneZombie in ZombieManager.Instance.GetAllZombies())
            {
                if (sameLaneZombie == null ||
                    sameLaneZombie.CurrMap != map || !sameLaneZombie.gameObject.activeInHierarchy ||
                    sameLaneZombie.Hp <= 0 || !sameLaneZombie.ContainLine(spawnGrid.Point.y))
                    continue;

                sameLaneOriginalPositions[sameLaneZombie] = sameLaneZombie.transform.position;
                sameLaneColliderStates[sameLaneZombie] = sameLaneZombie.collider2d != null && sameLaneZombie.collider2d.enabled;
                sameLaneZombieStates[sameLaneZombie] = sameLaneZombie.State;
                if (sameLaneZombie.collider2d != null)
                    sameLaneZombie.collider2d.enabled = false;
                sameLaneZombie.transform.position = new Vector3(-100f,
                    sameLaneZombie.transform.position.y, sameLaneZombie.transform.position.z);
                sameLaneZombie.State = ZombieState.Idel;
            }
            Physics2D.SyncTransforms();

            cornpultTarget = ZombieManager.Instance.UpdateZombie(ZombieType.NormalZombie, spawnGrid.Position);
            if (cornpultTarget != null)
                fixtureSpawnedZombies.Add(cornpultTarget);
            Assert.IsNotNull(cornpultTarget,
                "ZombieManager could not create the dedicated NormalZombie for Cornpult Butter/Kernal coverage.");
            Assert.AreEqual(typeof(Zombie), cornpultTarget.GetType(),
                "Cornpult direct-hit fixture must use the production NormalZombie component.");
            Assert.AreSame(map, cornpultTarget.CurrMap,
                "Cornpult target was not initialized on the test map.");
            Assert.AreEqual(spawnGrid.Point.y, cornpultTarget.CurrLine,
                "Cornpult target spawned on a different lane from its plant grid.");
            Assert.IsTrue(cornpultTarget.gameObject.activeInHierarchy,
                "Cornpult target must remain active while the pult projectiles are stepped.");
            Assert.IsNotNull(cornpultTarget.collider2d,
                "Cornpult target is missing its production Collider2D.");
            Assert.AreSame(cornpultTarget.gameObject, cornpultTarget.collider2d.gameObject,
                "Cornpult target collider must belong to the target GameObject.");
            Assert.IsTrue(cornpultTarget.collider2d.enabled,
                "Cornpult target collider must be enabled for the production target query.");
            Assert.AreSame(LVManager.Instance.RuntimeObjectsRoot, cornpultTarget.transform.parent,
                "Cornpult target must be parented beneath the active gameplay RuntimeObjectsRoot.");
            cornpultTarget.State = ZombieState.Idel;
            hpField.SetValue(cornpultTarget, 1000);

            Assert.IsTrue(SeedBank.Instance.CheckPlant(cornPlant, plantGrid, -2, playerName),
                "SeedBank rejected the reserved Cornpult plant grid.");
            Assert.IsTrue(SeedBank.Instance.PlantConfirm(cornPlant, plantGrid, -2, 0, playerName),
                "SeedBank could not place Cornpult on the reserved grid.");
            cornPlant.GoAwake(synClient: true);
            Assert.AreSame(map, cornPlant.CurrMap, "Cornpult did not initialize on the test map.");
            Assert.AreEqual(plantGrid.Point.y, cornPlant.CurrLine,
                "Cornpult was not placed on the reserved target lane.");
            Assert.Greater(cornpultTarget.transform.position.x, cornPlant.transform.position.x + 2.5f,
                "Cornpult target must be in front of the plant on the right-facing level.");

            Assert.IsFalse(cornPlant.IsFacingLeft,
                "Cornpult on the right-facing map must query hostile targets to its right.");
            Assert.IsTrue(ZombieManager.Instance.GetAllZombies().Contains(cornpultTarget),
                "The dedicated Cornpult target must be registered in ZombieManager's hostile list.");
            Assert.IsTrue(cornpultTarget.ContainLine(cornPlant.CurrLine),
                "The dedicated Cornpult target must occupy the plant's exact query line.");
            Assert.AreSame(map, MapManager.Instance.GetCurrMap(cornPlant.transform.position),
                "MapManager's world-position query did not resolve Cornpult's selected map.");
            Assert.AreSame(map, cornpultTarget.GetCurrentMap(),
                "ZombieBase's world-position query did not resolve the dedicated target's selected map.");
            ZombieBase selectedTarget = ZombieManager.Instance.GetZombieByLineMinDisCanNoCollGet(
                cornPlant.CurrLine, cornPlant.transform.position, cornPlant.IsFacingLeft, cornPlant.isHypno);
            Assert.AreSame(cornpultTarget, selectedTarget,
                "Cornpult's production line query did not select the dedicated target.");
            PlantBase nearestPlant = MapManager.Instance.GetMinDisPlant(
                cornPlant.transform.position, cornPlant.CurrLine, cornPlant.IsFacingLeft, !cornPlant.isHypno);
            Assert.IsTrue(nearestPlant == null ||
                Vector2.Distance(cornPlant.transform.position, nearestPlant.transform.position) >
                Vector2.Distance(cornPlant.transform.position, cornpultTarget.transform.position),
                "A plant ahead of Cornpult is closer than the dedicated zombie target.");

            PlantAnimEvent eventReceiver = cornPlant.GetComponentInChildren<PlantAnimEvent>(true);
            Assert.IsNotNull(eventReceiver, "Cornpult prefab is missing its PlantAnimEvent receiver.");
            eventAnimator = eventReceiver.GetComponent<Animator>();
            Assert.IsNotNull(eventAnimator, "Cornpult PlantAnimEvent receiver is missing its Animator.");
            eventAnimatorOriginalEnabled = eventAnimator.enabled;
            eventAnimatorCaptured = true;
            eventAnimator.enabled = false;
            cornpult.ButterRenderer.enabled = false;

            butterBefore = new HashSet<Butter>(Resources.FindObjectsOfTypeAll<Butter>()
                .Where(projectile => projectile != null && projectile.gameObject.scene.IsValid() &&
                    projectile.gameObject.activeInHierarchy));
            cornpult.ButterRenderer.enabled = true;
            cornpult.SpecialAnimEvent1();
            Butter[] spawnedButters = Resources.FindObjectsOfTypeAll<Butter>()
                .Where(projectile => projectile != null && projectile.gameObject.scene.IsValid() &&
                    projectile.gameObject.activeInHierarchy && !butterBefore.Contains(projectile))
                .ToArray();
            spawnedButterInstances.AddRange(spawnedButters);
            Assert.IsFalse(cornpult.ButterRenderer.enabled,
                "Cornpult did not reset ButterRenderer after creating the Butter projectile.");
            Assert.AreEqual(1, spawnedButters.Length,
                "Cornpult's forced Butter animation event must create exactly one active Butter projectile.");
            Butter butter = spawnedButters[0];
            Assert.AreSame(cornpultTarget, targetZombieField.GetValue(butter),
                "Butter projectile did not retain the exact dedicated zombie target.");
            Assert.IsNull(targetPlantField.GetValue(butter),
                "Butter projectile unexpectedly selected a plant instead of the zombie target.");
            int butterAttackValue = (int)attackValueField.GetValue(butter);
            Assert.AreEqual(40, butterAttackValue, "Cornpult Butter base damage changed.");
            int butterFinalDamage = (int)finalDamageProperty.GetValue(butter);
            Assert.Greater(butterFinalDamage, 0, "Cornpult Butter final damage must remain positive under the current wind.");
            int hpBeforeButter = cornpultTarget.Hp;
            Vector3 butterStart = butter.transform.position;
            yield return StepPultToImpact(butter, pultUpdate, cornpultTarget, hpBeforeButter);
            Assert.AreEqual(hpBeforeButter - butterFinalDamage, cornpultTarget.Hp,
                "Butter direct-hit damage did not match the projectile's captured wind-adjusted FinalDamage.");
            Assert.Greater((butter.transform.position - butterStart).sqrMagnitude, 0.01f,
                "Butter projectile did not traverse its ballistic trajectory.");
            Assert.IsTrue((bool)isButterField.GetValue(cornpultTarget),
                "Butter projectile did not apply the production ZombieBase.Butter status.");
            Assert.IsFalse(butter.gameObject.activeSelf,
                "The exact Butter instance remained active after its impact.");
            Assert.IsTrue(PoolManager.Instance.poolDataDic.TryGetValue(butterPrefab, out List<GameObject> butterPool) &&
                butterPool != null && butterPool.Contains(butter.gameObject),
                "The exact Butter instance was not returned to GameConf.Butter's pool.");
            GameObject butterReacquired = PoolManager.Instance.GetObj(butterPrefab);
            reacquiredButter.Add(butterReacquired);
            Assert.AreSame(butter.gameObject, butterReacquired,
                "Cornpult's exact Butter instance was not reacquired from its pool.");
            PoolManager.Instance.PushObj(butterPrefab, butterReacquired);
            reacquiredButter.Remove(butterReacquired);

            unButterMethod.Invoke(cornpultTarget, null);
            Assert.IsFalse((bool)isButterField.GetValue(cornpultTarget),
                "The deterministic UnButter reset did not clear the target's Butter state before Kernal coverage.");

            kernalBefore = new HashSet<Kernal>(Resources.FindObjectsOfTypeAll<Kernal>()
                .Where(projectile => projectile != null && projectile.gameObject.scene.IsValid() &&
                    projectile.gameObject.activeInHierarchy));
            cornpult.ButterRenderer.enabled = false;
            cornpult.SpecialAnimEvent1();
            Kernal[] spawnedKernals = Resources.FindObjectsOfTypeAll<Kernal>()
                .Where(projectile => projectile != null && projectile.gameObject.scene.IsValid() &&
                    projectile.gameObject.activeInHierarchy && !kernalBefore.Contains(projectile))
                .ToArray();
            spawnedKernalInstances.AddRange(spawnedKernals);
            Assert.IsFalse(cornpult.ButterRenderer.enabled,
                "Cornpult unexpectedly re-enabled ButterRenderer while creating the Kernal projectile.");
            Assert.AreEqual(1, spawnedKernals.Length,
                "Cornpult's non-butter animation event must create exactly one active Kernal projectile.");
            Kernal kernal = spawnedKernals[0];
            Assert.AreSame(cornpultTarget, targetZombieField.GetValue(kernal),
                "Kernal projectile did not retain the exact dedicated zombie target.");
            Assert.IsNull(targetPlantField.GetValue(kernal),
                "Kernal projectile unexpectedly selected a plant instead of the zombie target.");
            int kernalAttackValue = (int)attackValueField.GetValue(kernal);
            Assert.AreEqual(20, kernalAttackValue, "Cornpult Kernal base damage must remain half of Butter (20).");
            int kernalFinalDamage = (int)finalDamageProperty.GetValue(kernal);
            Assert.Greater(kernalFinalDamage, 0, "Cornpult Kernal final damage must remain positive under the current wind.");
            int hpBeforeKernal = cornpultTarget.Hp;
            Vector3 kernalStart = kernal.transform.position;
            yield return StepPultToImpact(kernal, pultUpdate, cornpultTarget, hpBeforeKernal);
            Assert.AreEqual(hpBeforeKernal - kernalFinalDamage, cornpultTarget.Hp,
                "Kernal direct-hit damage did not match the projectile's captured wind-adjusted FinalDamage.");
            Assert.Greater((kernal.transform.position - kernalStart).sqrMagnitude, 0.01f,
                "Kernal projectile did not traverse its ballistic trajectory.");
            Assert.IsFalse((bool)isButterField.GetValue(cornpultTarget),
                "Kernal projectile unexpectedly applied the Butter status after it was explicitly reset.");
            Assert.IsFalse(kernal.gameObject.activeSelf,
                "The exact Kernal instance remained active after its impact.");
            Assert.IsTrue(PoolManager.Instance.poolDataDic.TryGetValue(kernalPrefab, out List<GameObject> kernalPool) &&
                kernalPool != null && kernalPool.Contains(kernal.gameObject),
                "The exact Kernal instance was not returned to GameConf.Kernal's pool.");
            GameObject kernalReacquired = PoolManager.Instance.GetObj(kernalPrefab);
            reacquiredKernal.Add(kernalReacquired);
            Assert.AreSame(kernal.gameObject, kernalReacquired,
                "Cornpult's exact Kernal instance was not reacquired from its pool.");
            PoolManager.Instance.PushObj(kernalPrefab, kernalReacquired);
            reacquiredKernal.Remove(kernalReacquired);

            Debug.Log("[GameplayPlacementCombatSmokeTest] Cornpult Butter/Kernal PASS; " +
                "butterDamage=" + butterFinalDamage + "; kernalDamage=" + kernalFinalDamage +
                "; butterStatusAppliedAndReset=True; exactPoolReuse=True; " +
                "projectileStepper=direct-Update; physicsTriggerSimulation=False");
        }
        finally
        {
            if (cornpult != null && cornpult.ButterRenderer != null)
                cornpult.ButterRenderer.enabled = false;
            if (eventAnimatorCaptured && eventAnimator != null)
                eventAnimator.enabled = eventAnimatorOriginalEnabled;

            if (butterPrefab != null && PoolManager.Instance != null)
            {
                foreach (Butter projectile in spawnedButterInstances)
                {
                    if (projectile == null || !projectile.gameObject.scene.IsValid() ||
                        !projectile.gameObject.activeSelf ||
                        reacquiredButter.Contains(projectile.gameObject))
                        continue;
                    if (PoolManager.Instance.poolDataDic.TryGetValue(butterPrefab, out List<GameObject> butterPool) &&
                        butterPool != null && butterPool.Contains(projectile.gameObject))
                        continue;
                    PoolManager.Instance.PushObj(butterPrefab, projectile.gameObject);
                }
                for (int i = reacquiredButter.Count - 1; i >= 0; i--)
                {
                    if (reacquiredButter[i] != null && reacquiredButter[i].activeSelf)
                        PoolManager.Instance.PushObj(butterPrefab, reacquiredButter[i]);
                }
            }

            if (kernalPrefab != null && PoolManager.Instance != null)
            {
                foreach (Kernal projectile in spawnedKernalInstances)
                {
                    if (projectile == null || !projectile.gameObject.scene.IsValid() ||
                        !projectile.gameObject.activeSelf ||
                        reacquiredKernal.Contains(projectile.gameObject))
                        continue;
                    if (PoolManager.Instance.poolDataDic.TryGetValue(kernalPrefab, out List<GameObject> kernalPool) &&
                        kernalPool != null && kernalPool.Contains(projectile.gameObject))
                        continue;
                    PoolManager.Instance.PushObj(kernalPrefab, projectile.gameObject);
                }
                for (int i = reacquiredKernal.Count - 1; i >= 0; i--)
                {
                    if (reacquiredKernal[i] != null && reacquiredKernal[i].activeSelf)
                        PoolManager.Instance.PushObj(kernalPrefab, reacquiredKernal[i]);
                }
            }

            if (cornpultTarget != null && cornpultTarget.gameObject.activeSelf)
            {
                if (isButterField != null && unButterMethod != null && (bool)isButterField.GetValue(cornpultTarget))
                    unButterMethod.Invoke(cornpultTarget, null);
                cornpultTarget.DirectDead(canDropItem: false, delay: 0f, synClient: true);
            }

            if (cornPlant != null && cornPlant.gameObject.activeSelf)
            {
                if (cornPlant.currGrid != null)
                    cornPlant.Dead(synClient: true, deadRattle: false);
                else if (GameManager.Instance != null && GameManager.Instance.GameConf.Cornpult != null)
                    PoolManager.Instance.PushObj(GameManager.Instance.GameConf.Cornpult, cornPlant.gameObject);
            }

            foreach (KeyValuePair<ZombieBase, Vector3> original in sameLaneOriginalPositions)
            {
                ZombieBase sameLaneZombie = original.Key;
                if (sameLaneZombie == null || !sameLaneZombie.gameObject.activeSelf)
                    continue;
                sameLaneZombie.transform.position = original.Value;
                sameLaneZombie.GetCurrentMap();
                if (sameLaneZombie.collider2d != null && sameLaneColliderStates.TryGetValue(sameLaneZombie, out bool colliderWasEnabled))
                    sameLaneZombie.collider2d.enabled = colliderWasEnabled;
                if (sameLaneZombieStates.TryGetValue(sameLaneZombie, out ZombieState originalState))
                    sameLaneZombie.State = originalState;
            }
            Physics2D.SyncTransforms();
        }
    }

    private static IEnumerator VerifyGatlingPeaSixShot(MapBase map, ZombieBase primaryTarget, string playerName)
    {
        PlantBase gatlingPlant = PlantManager.Instance.GetNewPlant(PlantType.GatlingPea);
        Assert.IsNotNull(gatlingPlant, "PlantManager could not create the GatlingPea prefab.");
        GatlingPea gatling = null;
        Grid gatlingGrid = null;
        Grid zombieSpawnGrid = null;
        Dictionary<ZombieBase, bool> sameLaneColliderStates = new Dictionary<ZombieBase, bool>();
        Dictionary<ZombieBase, Vector3> sameLaneOriginalPositions = new Dictionary<ZombieBase, Vector3>();
        ZombieBase gatlingTarget = null;
        Animator eventAnimator = null;
        bool eventAnimatorOriginalEnabled = false;
        HashSet<Pea> peasBefore = null;
        List<GameObject> reacquired = new List<GameObject>();

        try
        {
            gatling = gatlingPlant.GetComponent<GatlingPea>();
            Assert.IsNotNull(gatling, "GatlingPea prefab is missing its GatlingPea component.");
            var placement = map.GridList
                .Where(plantGrid => plantGrid != null && plantGrid.Point.y != primaryTarget.CurrLine &&
                    plantGrid.Position.x > 0f && !plantGrid.isWaterGrid && !plantGrid.isHavePuddle &&
                    !plantGrid.isHardGrid && !plantGrid.isEmpty && !plantGrid.isOccupied &&
                    plantGrid.IceRoadNum == 0 && !plantGrid.HaveGraveStone && !plantGrid.HaveCrater &&
                    (plantGrid.Vases == null || plantGrid.Vases.Count == 0) && plantGrid.CurrPlantBase == null &&
                    PlantPlacementRules.CanPlaceOnGrid(gatlingPlant, plantGrid, false))
                .SelectMany(plantGrid => map.GridList
                    .Where(spawnGrid => spawnGrid != null && spawnGrid.Point.y == plantGrid.Point.y &&
                        spawnGrid.Position.x > plantGrid.Position.x + 1.5f &&
                        !spawnGrid.isWaterGrid && !spawnGrid.isHardGrid &&
                        !spawnGrid.isOccupied && spawnGrid.CurrPlantBase == null)
                    .Select(spawnGrid => new { PlantGrid = plantGrid, SpawnGrid = spawnGrid }))
                .OrderBy(candidate => candidate.PlantGrid.Position.x)
                .ThenBy(candidate => candidate.SpawnGrid.Position.x)
                .FirstOrDefault();
            Assert.IsNotNull(placement,
                "GatlingPea regression requires a free plant grid and a same-lane zombie spawn grid to its right on a different line from the primary target.");

            gatlingGrid = placement.PlantGrid;
            zombieSpawnGrid = placement.SpawnGrid;
            List<ZombieBase> sameLaneZombies = ZombieManager.Instance.GetAllZombies()
                .Where(zombie => zombie != null && zombie.collider2d != null &&
                    zombie.CurrMap == map && zombie.ContainLine(zombieSpawnGrid.Point.y))
                .ToList();
            sameLaneColliderStates = sameLaneZombies
                .ToDictionary(zombie => zombie, zombie => zombie.collider2d != null && zombie.collider2d.enabled);
            sameLaneOriginalPositions = sameLaneZombies
                .ToDictionary(zombie => zombie, zombie => zombie.transform.position);
            foreach (ZombieBase sameLaneZombie in sameLaneZombies)
            {
                sameLaneZombie.collider2d.enabled = false;
                sameLaneZombie.transform.position = new Vector3(-100f, sameLaneZombie.transform.position.y,
                    sameLaneZombie.transform.position.z);
            }
            Physics2D.SyncTransforms();

            gatlingTarget = ZombieManager.Instance.UpdateZombie(ZombieType.NormalZombie, zombieSpawnGrid.Position);
            Assert.IsNotNull(gatlingTarget,
                "ZombieManager could not create the deterministic NormalZombie for GatlingPea.");
            Assert.AreEqual(zombieSpawnGrid.Point.y, gatlingTarget.CurrLine,
                "GatlingPea target did not initialize on the selected line.");
            Assert.AreSame(map, gatlingTarget.CurrMap,
                "GatlingPea target did not initialize in the same map.");
            Assert.AreEqual(typeof(Zombie), gatlingTarget.GetType(),
                "GatlingPea target must use the real NormalZombie component.");
            Assert.Greater(gatlingTarget.Hp, 120,
                "GatlingPea's disposable NormalZombie must survive six 20-damage projectiles.");
            Assert.AreSame(gatlingTarget, ZombieManager.Instance.GetZombieByLineMinDistance(
                    gatlingGrid.Point.y, gatlingGrid.Position, gatling.IsFacingLeft, false),
                "The exact spawned NormalZombie must be the nearest forward target for GatlingPea.");

            Assert.IsTrue(SeedBank.Instance.CheckPlant(gatlingPlant, gatlingGrid, -2, playerName),
                "SeedBank.CheckPlant rejected the deterministic GatlingPea grid.");
            Assert.IsTrue(SeedBank.Instance.PlantConfirm(gatlingPlant, gatlingGrid, -2, 0, playerName),
                "SeedBank.PlantConfirm failed to place GatlingPea.");
            Assert.AreSame(gatlingPlant, gatlingGrid.CurrPlantBase,
                "GatlingPea was not committed to its selected grid.");
            Assert.IsFalse(gatling.IsFacingLeft,
                "GatlingPea must face right toward the deterministic target.");
            gatlingPlant.GoAwake(synClient: true);
            FieldInfo iceTrapField = typeof(PlantBase).GetField(
                "isIcetrap", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(iceTrapField, "PlantBase ice-trap state is unavailable for GatlingPea.");
            if ((bool)iceTrapField.GetValue(gatlingPlant))
                gatlingPlant.BurnEvent();
            Assert.IsFalse(gatlingPlant.isSleeping, "GatlingPea remained asleep before its six-shot events.");
            Assert.IsFalse((bool)iceTrapField.GetValue(gatlingPlant), "GatlingPea remained frozen before its six-shot events.");

            PlantAnimEvent eventReceiver = gatlingPlant.GetComponentInChildren<PlantAnimEvent>(true);
            Assert.IsNotNull(eventReceiver, "GatlingPea prefab is missing PlantAnimEvent.");
            eventAnimator = eventReceiver.GetComponent<Animator>();
            Assert.IsNotNull(eventAnimator, "GatlingPea PlantAnimEvent must share its Animator object.");
            eventAnimatorOriginalEnabled = eventAnimator.enabled;
            eventAnimator.enabled = false;
            yield return null;
            Assert.IsFalse(eventReceiver.EventDisable,
                "GatlingPea animation-event receiver is disabled in the production prefab.");

            peasBefore = new HashSet<Pea>(Resources.FindObjectsOfTypeAll<Pea>()
                .Where(pea => pea != null && pea.gameObject.scene.IsValid() && pea.gameObject.activeInHierarchy));
            for (int shot = 0; shot < 6; shot++)
                eventReceiver.SpecialEvent1();
            Pea[] sixPeas = Resources.FindObjectsOfTypeAll<Pea>()
                .Where(pea => pea != null && pea.gameObject.scene.IsValid() &&
                    pea.gameObject.activeInHierarchy && !peasBefore.Contains(pea))
                .ToArray();
            Assert.AreEqual(6, sixPeas.Length,
                "Six explicit GatlingPea animation events must create six distinct active Pea instances.");

            FieldInfo shootNum = typeof(GatlingPea).GetField(
                "ShootNum", BindingFlags.Instance | BindingFlags.NonPublic);
            FieldInfo peaCurrLine = typeof(BulletBase).GetField(
                "CurrLine", BindingFlags.Instance | BindingFlags.NonPublic);
            FieldInfo peaDirection = typeof(BulletBase).GetField(
                "Dirction", BindingFlags.Instance | BindingFlags.NonPublic);
            FieldInfo peaHit = typeof(BulletBase).GetField(
                "isHit", BindingFlags.Instance | BindingFlags.NonPublic);
            PropertyInfo finalDamage = typeof(BulletBase).GetProperty(
                "FinalDamage", BindingFlags.Instance | BindingFlags.NonPublic);
            MethodInfo peaTrigger = typeof(BulletBase).GetMethod(
                "TriggerEnter", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(shootNum, "GatlingPea six-shot counter is unavailable.");
            Assert.IsNotNull(peaCurrLine, "BulletBase current line is unavailable for GatlingPea verification.");
            Assert.IsNotNull(peaDirection, "BulletBase direction is unavailable for GatlingPea verification.");
            Assert.IsNotNull(peaHit, "BulletBase hit state is unavailable for GatlingPea verification.");
            Assert.IsNotNull(finalDamage, "BulletBase FinalDamage is unavailable for GatlingPea verification.");
            Assert.IsNotNull(peaTrigger, "BulletBase production TriggerEnter handler is unavailable for GatlingPea.");
            Assert.AreEqual(0, (int)shootNum.GetValue(gatling),
                "GatlingPea did not reset ShootNum after its sixth shot.");

            int hpBefore = gatlingTarget.Hp;
            int frozenBefore = gatlingTarget.FrozenLevel;
            foreach (Pea pea in sixPeas)
            {
                Assert.AreEqual(gatlingTarget.CurrLine, (int)peaCurrLine.GetValue(pea),
                    "GatlingPea emitted a projectile on the wrong line.");
                Assert.AreEqual(Vector2.right, (Vector2)peaDirection.GetValue(pea),
                    "GatlingPea must fire forward on a right-facing map.");
                Assert.AreEqual(20, (int)finalDamage.GetValue(pea),
                    "GatlingPea projectile FinalDamage must remain 20.");
                Assert.IsTrue(pea.gameObject.activeSelf,
                    "A GatlingPea projectile was deactivated before its exact target impact was measured.");
                pea.transform.position = gatlingTarget.collider2d.bounds.center;
                peaTrigger.Invoke(pea, new object[] { gatlingTarget.collider2d });
                Assert.IsTrue((bool)peaHit.GetValue(pea),
                    "GatlingPea projectile did not enter its production hit state.");
                Assert.IsFalse(pea.gameObject.activeSelf,
                    "A GatlingPea projectile remained active after its measured impact.");
                Assert.IsTrue(PoolManager.Instance.poolDataDic.TryGetValue(
                        GameManager.Instance.GameConf.Pea, out var peaPool) &&
                    peaPool != null && peaPool.Contains(pea.gameObject),
                    "A GatlingPea projectile was not returned to the Pea pool.");
            }
            Assert.AreEqual(hpBefore - 120, gatlingTarget.Hp,
                "GatlingPea's six projectiles did not apply exactly 120 total damage.");
            Assert.AreEqual(frozenBefore, gatlingTarget.FrozenLevel,
                "GatlingPea's plain Pea projectiles must not apply freeze status.");

            HashSet<GameObject> expectedPooledInstances = new HashSet<GameObject>(sixPeas.Select(pea => pea.gameObject));
            for (int shot = 0; shot < sixPeas.Length; shot++)
            {
                GameObject reacquiredObject = PoolManager.Instance.GetObj(GameManager.Instance.GameConf.Pea);
                reacquired.Add(reacquiredObject);
                Assert.IsTrue(expectedPooledInstances.Remove(reacquiredObject),
                    "GatlingPea pool reacquisition did not return one of the exact six fired instances.");
            }
            Assert.IsEmpty(expectedPooledInstances,
                "All six exact GatlingPea projectile instances must be reacquired independent of pool order.");

            Debug.Log("[GameplayPlacementCombatSmokeTest] GatlingPea six-shot PASS; " +
                "shots=6; totalDamage=120; shootNumReset=True; exactPoolReuse=True");
        }
        finally
        {
            if (eventAnimator != null)
                eventAnimator.enabled = eventAnimatorOriginalEnabled;
            if (peasBefore != null && PoolManager.Instance != null)
            {
                GameObject peaPrefab = GameManager.Instance.GameConf.Pea;
                PoolManager.Instance.poolDataDic.TryGetValue(peaPrefab, out var peaPool);
                foreach (Pea pea in Resources.FindObjectsOfTypeAll<Pea>())
                {
                    if (pea == null || !pea.gameObject.scene.IsValid() || !pea.gameObject.activeSelf ||
                        peasBefore.Contains(pea) || (peaPool != null && peaPool.Contains(pea.gameObject)) ||
                        reacquired.Contains(pea.gameObject))
                        continue;
                    PoolManager.Instance.PushObj(peaPrefab, pea.gameObject);
                }
            }
            for (int i = reacquired.Count - 1; i >= 0; i--)
            {
                if (reacquired[i] != null)
                    PoolManager.Instance.PushObj(GameManager.Instance.GameConf.Pea, reacquired[i]);
            }
            if (gatlingPlant != null && gatlingPlant.gameObject.activeSelf)
            {
                if (gatlingPlant.currGrid != null)
                    gatlingPlant.Dead(synClient: true, deadRattle: false);
                else
                    PoolManager.Instance.PushObj(GameManager.Instance.GameConf.GatlingPea, gatlingPlant.gameObject);
            }
            if (gatlingTarget != null && gatlingTarget.gameObject.activeSelf)
                gatlingTarget.DirectDead(canDropItem: false, delay: 0f, synClient: true);
            foreach (KeyValuePair<ZombieBase, bool> colliderState in sameLaneColliderStates)
            {
                if (colliderState.Key != null && colliderState.Key.collider2d != null)
                {
                    if (sameLaneOriginalPositions.TryGetValue(colliderState.Key, out Vector3 originalPosition))
                    {
                        colliderState.Key.transform.position = originalPosition;
                        colliderState.Key.GetCurrentMap();
                    }
                    colliderState.Key.collider2d.enabled = colliderState.Value;
                }
            }
            Physics2D.SyncTransforms();
        }
    }

    private static void SimulateProjectileContact(Pea projectile, Collider2D targetCollider)
    {
        SimulationMode2D previousMode = Physics2D.simulationMode;
        try
        {
            Physics2D.simulationMode = SimulationMode2D.Script;
            projectile.transform.position = targetCollider.bounds.center;
            Physics2D.SyncTransforms();
            Assert.IsTrue(Physics2D.Simulate(Time.fixedDeltaTime),
                "Physics2D.Simulate did not execute the deterministic projectile-contact step.");
        }
        finally
        {
            Physics2D.simulationMode = previousMode;
        }
    }

}
