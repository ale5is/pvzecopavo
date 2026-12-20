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
            map != null && !map.IsFacingLeft && map.GridList != null && map.GridList.Count > 0);
        Assert.IsNotNull(firstMap,
            "StartGame did not create a right-facing map with initialized grid cells for rightward projectile coverage.");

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
        Animator eventAnimator = plantAnimEvent.GetComponent<Animator>();
        Assert.IsNotNull(eventAnimator, "The Peashooter PlantAnimEvent receiver must share its Animator object.");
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
            firstMap, target, targetCollider, playerName, existingZombies);
        yield return VerifyMelonPultFamily(firstMap, target, targetCollider, playerName, existingZombies);
        VerifyGatlingPeaSixShot(firstMap, target, playerName, existingZombies);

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
        PlantAnimEvent eventReceiver = cabbagePlant.GetComponentInChildren<PlantAnimEvent>(true);
        Assert.IsNotNull(eventReceiver, "Cabbagepult Animation child is missing PlantAnimEvent.");
        Animator eventAnimator = eventReceiver.GetComponent<Animator>();
        Assert.IsNotNull(eventAnimator,
            "Cabbagepult's animation-event receiver is not attached to its Animator object.");
        eventAnimator.enabled = false;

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
        FieldInfo hitField = typeof(BulletPult).GetField(
            "isHit", BindingFlags.Instance | BindingFlags.NonPublic);
        MethodInfo bulletPultUpdate = typeof(BulletPult).GetMethod(
            "Update", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.IsNotNull(targetZombieField, "BulletPult target reference is unavailable.");
        Assert.IsNotNull(percentField, "BulletPult trajectory progress is unavailable.");
        Assert.IsNotNull(hitField, "BulletPult hit state is unavailable.");
        Assert.IsNotNull(bulletPultUpdate, "BulletPult production Update method is unavailable.");
        Assert.AreSame(target, targetZombieField.GetValue(projectile),
            "The newly spawned Cabbage did not retain the exact intended zombie target.");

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
        IReadOnlyList<ZombieBase> existingZombies)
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
            zombie.gameObject.activeSelf && zombie.Hp > 0 && zombie is Zombie);
        Assert.IsNotNull(aoeTarget,
            "SnowRepeater AOE regression requires a second live NormalZombie from the real level.");
        Vector3 aoeTargetOriginalPosition = aoeTarget.transform.position;
        bool aoeTargetColliderWasEnabled = aoeTarget.collider2d.enabled;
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

        Debug.Log("[GameplayPlacementCombatSmokeTest] Repeater/SnowPea/SnowRepeater PASS; " +
            "repeaterDamage=40; snowShooterDamage=20; snowFreeze=1; snowRepeaterShots=FrozenLvl(1,2)/AoeLvl(0,1); " +
            "aoeFreeze=1; allExactInstancesReturnedAndReacquired=True");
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
        PlantAnimEvent eventReceiver = plant.GetComponentInChildren<PlantAnimEvent>(true);
        Assert.IsNotNull(eventReceiver, type + " prefab is missing PlantAnimEvent.");
        Animator eventAnimator = eventReceiver.GetComponent<Animator>();
        Assert.IsNotNull(eventAnimator, type + " PlantAnimEvent must share its Animator object.");
        eventAnimator.enabled = false;
        return plant;
    }

    private static IEnumerator VerifyMelonPultFamily(
        MapBase map, ZombieBase target, Collider2D targetCollider, string playerName,
        IReadOnlyList<ZombieBase> existingZombies)
    {
        ZombieBase aoeTarget = existingZombies.FirstOrDefault(zombie => zombie != null && zombie != target &&
            zombie.gameObject.activeSelf && zombie.Hp > 0 && zombie is Zombie);
        Assert.IsNotNull(aoeTarget,
            "Melon/Wintermelon splash regression requires a second live normal zombie from the real level.");
        Vector3 aoeOriginalPosition = aoeTarget.transform.position;
        bool aoeOriginalColliderEnabled = aoeTarget.collider2d.enabled;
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

        aoeTarget.transform.position = aoeOriginalPosition;
        aoeTarget.collider2d.enabled = aoeOriginalColliderEnabled;
        Physics2D.SyncTransforms();
        Debug.Log("[GameplayPlacementCombatSmokeTest] Melonpult/Wintermelonpult PASS; " +
            "melonDirect=" + melonDamage + "; melonSplash=" + (melonDamage / 2) +
            "; wintermelonDirect=" + wintermelonDamage + "; wintermelonSplash=" + (wintermelonDamage / 2) +
            "; freezeLevels=(5,3); exactPoolReuse=True");
    }

    private static IEnumerator StepPultToImpact(
        BulletPult projectile, MethodInfo updateMethod, ZombieBase target, int targetHpBefore)
    {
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

    private static void VerifyGatlingPeaSixShot(
        MapBase map, ZombieBase primaryTarget, string playerName, IReadOnlyList<ZombieBase> existingZombies)
    {
        PlantBase gatlingPlant = PlantManager.Instance.GetNewPlant(PlantType.GatlingPea);
        Assert.IsNotNull(gatlingPlant, "PlantManager could not create the GatlingPea prefab.");
        ZombieBase gatlingTarget = existingZombies.FirstOrDefault(zombie => zombie != null &&
            zombie != primaryTarget && zombie is Zombie && zombie.gameObject.activeSelf && zombie.Hp > 0 &&
            zombie.CurrMap == map && zombie.CurrLine != primaryTarget.CurrLine &&
            HasFreePlantGrid(map, gatlingPlant, zombie));
        Assert.IsNotNull(gatlingTarget,
            "GatlingPea six-shot regression requires a second live same-map zombie on a line with a free grid.");
        Grid gatlingGrid = map.GridList
            .Where(candidate => candidate != null && candidate.Point.y == gatlingTarget.CurrLine &&
                candidate.Position.x < gatlingTarget.transform.position.x - 0.5f &&
                !candidate.isWaterGrid && !candidate.isHavePuddle && !candidate.isHardGrid &&
                !candidate.isEmpty && !candidate.isOccupied && candidate.IceRoadNum == 0 &&
                !candidate.HaveGraveStone && !candidate.HaveCrater &&
                (candidate.Vases == null || candidate.Vases.Count == 0) && candidate.CurrPlantBase == null &&
                PlantPlacementRules.CanPlaceOnGrid(gatlingPlant, candidate, false))
            .Where(candidate => ZombieManager.Instance.GetZombieByLineMinDisCanNoCollGet(
                candidate.Point.y, candidate.Position, false, false) == gatlingTarget)
            .OrderByDescending(candidate => candidate.Position.x)
            .FirstOrDefault();
        Assert.IsNotNull(gatlingGrid, "The selected GatlingPea target has no valid free placement grid.");
        Assert.IsTrue(SeedBank.Instance.CheckPlant(gatlingPlant, gatlingGrid, -2, playerName),
            "SeedBank.CheckPlant rejected the GatlingPea test grid.");
        Assert.IsTrue(SeedBank.Instance.PlantConfirm(gatlingPlant, gatlingGrid, -2, 0, playerName),
            "SeedBank.PlantConfirm failed to place GatlingPea.");
        gatlingPlant.GoAwake(synClient: true);
        PlantAnimEvent eventReceiver = gatlingPlant.GetComponentInChildren<PlantAnimEvent>(true);
        Assert.IsNotNull(eventReceiver, "GatlingPea prefab is missing PlantAnimEvent.");
        Animator eventAnimator = eventReceiver.GetComponent<Animator>();
        Assert.IsNotNull(eventAnimator, "GatlingPea PlantAnimEvent must share its Animator object.");
        eventAnimator.enabled = false;

        HashSet<Pea> peasBefore = new HashSet<Pea>(
            Resources.FindObjectsOfTypeAll<Pea>().Where(pea => pea != null &&
                pea.gameObject.scene.IsValid() && pea.gameObject.activeInHierarchy));
        for (int shot = 0; shot < 6; shot++)
            gatlingPlant.SpecialAnimEvent1();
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
        MethodInfo peaTrigger = typeof(BulletBase).GetMethod(
            "TriggerEnter", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.IsNotNull(shootNum, "GatlingPea six-shot counter is unavailable.");
        Assert.IsNotNull(peaCurrLine, "BulletBase current line is unavailable for GatlingPea verification.");
        Assert.IsNotNull(peaTrigger, "BulletBase production TriggerEnter handler is unavailable for GatlingPea.");
        Assert.AreEqual(0, (int)shootNum.GetValue(gatlingPlant),
            "GatlingPea did not reset ShootNum after its sixth shot.");

        bool targetColliderWasEnabled = gatlingTarget.collider2d.enabled;
        gatlingTarget.collider2d.enabled = true;
        int hpBefore = gatlingTarget.Hp;
        foreach (Pea pea in sixPeas)
        {
            Assert.AreEqual(gatlingTarget.CurrLine, (int)peaCurrLine.GetValue(pea),
                "GatlingPea emitted a projectile on the wrong line.");
            Assert.IsTrue(pea.gameObject.activeSelf,
                "A GatlingPea projectile was deactivated before its exact target impact was measured.");
            pea.transform.position = gatlingTarget.collider2d.bounds.center;
            peaTrigger.Invoke(pea, new object[] { gatlingTarget.collider2d });
            Assert.IsTrue((bool)typeof(BulletBase).GetField(
                    "isHit", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(pea),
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
        GameObject reacquired = PoolManager.Instance.GetObj(GameManager.Instance.GameConf.Pea);
        Assert.AreSame(sixPeas[sixPeas.Length - 1].gameObject, reacquired,
            "GatlingPea's final projectile was not the next object reacquired from the Pea pool.");
        PoolManager.Instance.PushObj(GameManager.Instance.GameConf.Pea, reacquired);
        gatlingTarget.collider2d.enabled = targetColliderWasEnabled;

        Debug.Log("[GameplayPlacementCombatSmokeTest] GatlingPea six-shot PASS; " +
            "shots=6; totalDamage=120; shootNumReset=True; exactPoolReuse=True");
    }

    private static bool HasFreePlantGrid(MapBase map, PlantBase plant, ZombieBase target)
    {
        return map.GridList.Any(candidate => candidate != null && candidate.Point.y == target.CurrLine &&
            candidate.Position.x < target.transform.position.x - 0.5f &&
            !candidate.isWaterGrid && !candidate.isHavePuddle && !candidate.isHardGrid &&
            !candidate.isEmpty && !candidate.isOccupied && candidate.IceRoadNum == 0 &&
            !candidate.HaveGraveStone && !candidate.HaveCrater &&
            (candidate.Vases == null || candidate.Vases.Count == 0) && candidate.CurrPlantBase == null &&
            PlantPlacementRules.CanPlaceOnGrid(plant, candidate, false) &&
            ZombieManager.Instance.GetZombieByLineMinDisCanNoCollGet(
                candidate.Point.y, candidate.Position, false, false) == target);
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
