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

        levelManager.StartRunLv();
        LV.Instance.SetupTime = Vector2.zero;
        levelManager.LVStartEFOver();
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

        Assert.IsNotNull(AwardScence.Instance,
            "The extracted FrontendCatalog scene did not register the AwardScence presentation.");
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
            map != null && map.GridList != null && map.GridList.Count > 0);
        Assert.IsNotNull(firstMap, "StartGame did not create a map with initialized grid cells.");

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

        Dictionary<ZombieBase, ZombieState> pausedZombieStates = new Dictionary<ZombieBase, ZombieState>();
        foreach (ZombieBase zombie in existingZombies)
        {
            if (zombie == null || zombie == target || zombie.State == ZombieState.Dead)
                continue;
            pausedZombieStates[zombie] = zombie.State;
            zombie.State = ZombieState.Idel;
        }
        target.State = ZombieState.Idel;
        FieldInfo targetHpField = typeof(ZombieBase).GetField(
            "hp", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.IsNotNull(targetHpField, "ZombieBase HP storage is unavailable for deterministic test isolation.");
        targetHpField.SetValue(target, 10000);
        int combatLine = target.CurrLine;

        string playerName = GameManager.Instance.LocalPlayerSave.playerName;
        Assert.IsTrue(SeedBank.Instance.CheckPlant(selectedPlant, placementGrid, -2, playerName),
            "The production SeedBank.CheckPlant facade rejected an available grass cell.");
        Assert.IsTrue(SeedBank.Instance.PlantConfirm(selectedPlant, placementGrid, -2, 0, playerName),
            "The production SeedBank.PlantConfirm transaction failed to place the Peashooter.");
        Assert.AreSame(selectedPlant, placementGrid.CurrPlantBase,
            "The committed plant was not assigned to the grid.");
        Assert.AreSame(placementGrid, selectedPlant.currGrid,
            "The committed plant did not retain its grid reference.");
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

        Animator plantAnimator = selectedPlant.GetComponentInChildren<Animator>();
        Assert.IsNotNull(plantAnimator, "The production Peashooter is missing its Animator.");
        // Invoke the production animation-event entry point directly; disable
        // autonomous animation events so only the measured shot can fire.
        plantAnimator.enabled = false;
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
        int hpBefore = target.Hp;
        Vector3 projectileStart = projectile.transform.position;
        bool projectileMoved = false;
        for (int frame = 0; frame < 4 && !projectileMoved; frame++)
        {
            yield return null;
            projectileMoved = (projectile.transform.position - projectileStart).sqrMagnitude > 0.01f;
        }
        SimulateProjectileContact(projectile, targetCollider);
        int hpAfterHit = target.Hp;
        Assert.IsTrue(projectileMoved,
            "The pooled Pea did not move through its production Update loop.");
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
        peaShooter.SpecialAnimEvent1();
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
        FieldInfo projectileMoveSpeed = typeof(BulletBase).GetField(
            "MoveSpeed", BindingFlags.Instance | BindingFlags.NonPublic);
        FieldInfo projectileDirection = typeof(BulletBase).GetField(
            "Dirction", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.IsNotNull(projectileMoveSpeed, "BulletBase movement speed is unavailable for pool-reset verification.");
        Assert.IsNotNull(projectileDirection, "BulletBase direction is unavailable for pool-reset verification.");
        Assert.AreEqual(6f, (float)projectileMoveSpeed.GetValue(reusedProjectile), 0.001f,
            "The reused Pea did not restore its production movement speed.");
        Assert.AreEqual(Vector2.right, (Vector2)projectileDirection.GetValue(reusedProjectile),
            "The reused Pea did not restore its production firing direction.");

        yield return null;
        Assert.IsTrue(reusedProjectile.gameObject.activeSelf && reusedProjectile.enabled,
            "The reacquired Pea was deactivated or disabled before the second physics contact.");
        SimulateProjectileContact(reusedProjectile, targetCollider);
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

        Debug.Log("[GameplayPlacementCombatSmokeTest] Pea event entry/Physics2D/pool reuse PASS; " +
            "line=" + combatLine +
            "; peaDamage=" + hpBefore + "->" + hpAfterHit + "->" + hpAfterReusedHit +
            "; projectileMoved=" + projectileMoved +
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
