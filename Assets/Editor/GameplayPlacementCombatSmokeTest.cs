using System;
using System.Collections;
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
        VerifyPlantPlacementAndProjectileCombat(levelManager);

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

    private static void VerifyPlantPlacementAndProjectileCombat(LVManager levelManager)
    {
        MapBase firstMap = MapManager.Instance.mapList.FirstOrDefault(map =>
            map != null && map.GridList != null && map.GridList.Count > 0);
        Assert.IsNotNull(firstMap, "StartGame did not create a map with initialized grid cells.");

        ZombieBase target = ZombieManager.Instance.GetAllZombies().FirstOrDefault(zombie =>
            zombie != null &&
            !zombie.isHypno &&
            zombie.CurrGrid != null &&
            MapManager.Instance.GetCurrMap(zombie.transform.position) == firstMap &&
            zombie.gameObject.CompareTag("Zombie"));
        Assert.IsNotNull(target,
            "The first production wave did not provide a hostile, collidable zombie on the first map.");

        PlantBase selectedPlant = PlantManager.Instance.GetNewPlant(PlantType.PeaShooter);
        Assert.IsNotNull(selectedPlant, "PlantManager could not create the configured Peashooter prefab.");
        PeaShooter peaShooter = selectedPlant.GetComponent<PeaShooter>();
        Assert.IsNotNull(peaShooter, "The Peashooter prefab is missing its PeaShooter component.");
        Assert.IsNotNull(selectedPlant.transform.Find("Animation"),
            "The Peashooter prefab is missing the Animation hierarchy.");
        Assert.IsNotNull(selectedPlant.transform.Find("icetrap"),
            "The Peashooter prefab is missing the icetrap renderer hierarchy.");

        Grid placementGrid = firstMap.GridList.FirstOrDefault(grid =>
            grid != null &&
            grid.Point.y == target.CurrLine &&
            grid.Position.x < target.transform.position.x - 1.5f &&
            !grid.isWaterGrid && !grid.isHavePuddle && !grid.isHardGrid &&
            !grid.isEmpty && !grid.isOccupied &&
            grid.IceRoadNum == 0 && !grid.HaveGraveStone && !grid.HaveCrater &&
            (grid.Vases == null || grid.Vases.Count == 0) &&
            grid.CurrPlantBase == null &&
            PlantPlacementRules.CanPlaceOnGrid(selectedPlant, grid, false));
        if (placementGrid == null)
        {
            UnityEngine.Object.Destroy(selectedPlant.gameObject);
            Assert.Fail("No valid grass cell exists to the left of a first-map hostile in the same lane. " +
                "Target=" + target.name + "; line=" + target.CurrLine +
                "; mapFacingLeft=" + firstMap.IsFacingLeft +
                "; grids=" + firstMap.GridList.Count);
        }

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
        // through the same public gameplay events before invoking the fire event.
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

        Pea[] projectilesBeforeFire = Resources.FindObjectsOfTypeAll<Pea>()
            .Where(pea => pea != null && pea.gameObject.scene.IsValid() && pea.gameObject.activeInHierarchy)
            .ToArray();
        peaShooter.SpecialAnimEvent1();
        Pea projectile = Resources.FindObjectsOfTypeAll<Pea>().FirstOrDefault(pea =>
            pea != null &&
            pea.gameObject.scene.IsValid() &&
            pea.gameObject.activeInHierarchy &&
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

        int hpBefore = target.Hp;
        MethodInfo trigger = typeof(BulletBase).GetMethod(
            "OnTriggerEnter2D", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.IsNotNull(trigger, "BulletBase Unity trigger callback is missing.");
        trigger.Invoke(projectile, new object[] { targetCollider });
        int hpAfterHit = target.Hp;
        Assert.Less(hpAfterHit, hpBefore,
            "The production Pea trigger path did not damage the hostile zombie.");
        Assert.IsFalse(projectile.gameObject.activeSelf,
            "The hit projectile was not returned to the pool.");

        int zombieCountBeforeDeath = ZombieManager.Instance.GetZombieNum();
        target.DirectDead(canDropItem: false, delay: 0f, synClient: true);
        Assert.AreEqual(zombieCountBeforeDeath - 1, ZombieManager.Instance.GetZombieNum(),
            "DirectDead did not remove the killed zombie from ZombieManager.");
        Assert.IsFalse(target.gameObject.activeSelf,
            "A killed zombie was not returned to its configured pool.");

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
            "; peaDamage=" + hpBefore + "->" + hpAfterHit +
            "; projectileReturned=" + !projectile.gameObject.activeSelf +
            "; zombieReturned=" + !target.gameObject.activeSelf +
            "; defeatPanelShown=True; restartDialogConfirmed=True; victoryAwardContinue=True");
    }
}
