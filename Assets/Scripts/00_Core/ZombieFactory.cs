using UnityEngine;

/// <summary>Creates configured zombie variants from catalog mappings and pooled prefabs.</summary>
public static class ZombieFactory
{
    public static ZombieBase CreateFromPrefab(PoolManager poolManager, GameObject prefab)
    {
        if (prefab == null || poolManager == null)
            return null;

        GameObject zombieObject = poolManager.GetRuntimeObj(prefab);
        ZombieBase component = zombieObject != null ? zombieObject.GetComponent<ZombieBase>() : null;
        if (component == null)
        {
            if (zombieObject != null)
                UnityEngine.Object.Destroy(zombieObject);
            Debug.LogError("[ZombieFactory] Zombie prefab is missing ZombieBase: " + prefab.name);
            return null;
        }

        return component;
    }

    public static ZombieBase Create(
        GameManager gameManager,
        LVManager levelManager,
        MapManager mapManager,
        PoolManager poolManager,
        Transform runtimeObjectsRoot,
        ZombieType Type,
        Vector2 mapPos,
        bool needSpawnLimit,
        ref int updateLine)
    {
		if (gameManager == null || gameManager.GameConf == null ||
		    mapManager == null || poolManager == null)
			return null;

		GameObject requiredPrefab = ZombieCatalog.GetPrefab(gameManager.GameConf, Type);
		System.Type requiredComponent = ZombieCatalog.GetComponentType(Type);
		if (requiredPrefab == null || requiredComponent == null)
		{
			Debug.LogError("[ZombieManager] Missing prefab or component mapping for zombie type: " + Type);
			return null;
		}
		if (requiredPrefab.GetComponent(requiredComponent) == null)
		{
			Debug.LogError("[ZombieManager] Prefab '" + requiredPrefab.name +
			               "' does not contain " + requiredComponent.Name +
			               " required by zombie type " + Type + ".");
			return null;
		}

		ZombieBase zombieBase = null;
		switch (Type)
		{
		case ZombieType.PvPTarget:
			zombieBase = GetPooledComponent<ZombieBase>(poolManager, gameManager.GameConf.PvPTarget, Type);
			break;
		case ZombieType.IZombieBrain:
			zombieBase = GetPooledComponent<ZombieBase>(poolManager, gameManager.GameConf.IZombieBrain, Type);
			break;
		case ZombieType.NormalZombie:
		{
			Zombie component35 = GetPooledComponent<Zombie>(poolManager, gameManager.GameConf.Zombie, Type);
			if (component35 != null) component35.Type = NormalZombieType.Normal;
			zombieBase = component35;
			break;
		}
		case ZombieType.FlagZombie:
		{
			Zombie component32 = GetPooledComponent<Zombie>(poolManager, gameManager.GameConf.Zombie, Type);
			if (component32 != null) component32.Type = NormalZombieType.Flag;
			zombieBase = component32;
			break;
		}
		        case ZombieType.FlagConeZombie:
        {
            Zombie componentFlagCone = GetPooledComponent<Zombie>(poolManager, gameManager.GameConf.Zombie, Type);
            if (componentFlagCone != null) componentFlagCone.Type = NormalZombieType.FlagCone;
            zombieBase = componentFlagCone;
            break;
        }
case ZombieType.FlagBucketZombie:
		{
			Zombie component24 = GetPooledComponent<Zombie>(poolManager, gameManager.GameConf.Zombie, Type);
			if (component24 != null) component24.Type = NormalZombieType.FlagBucket;
			zombieBase = component24;
			break;
		}
		case ZombieType.TubeZombie:
		{
			Grid waterGrid8 = mapManager.GetWaterGrid(mapPos);
			Zombie component34 = GetPooledComponent<Zombie>(poolManager, gameManager.GameConf.Zombie, Type);
			if (component34 != null) component34.Type = NormalZombieType.Tube;
			zombieBase = component34;
			if (waterGrid8 != null)
			{
				updateLine = waterGrid8.Point.y;
			}
			break;
		}
		case ZombieType.TubeConeZombie:
		{
			Grid waterGrid6 = mapManager.GetWaterGrid(mapPos);
			Zombie component33 = GetPooledComponent<Zombie>(poolManager, gameManager.GameConf.Zombie, Type);
			if (component33 != null) component33.Type = NormalZombieType.TubeCone;
			zombieBase = component33;
			if (waterGrid6 != null)
			{
				updateLine = waterGrid6.Point.y;
			}
			break;
		}
		case ZombieType.TubeBucketZombie:
		{
			Grid waterGrid9 = mapManager.GetWaterGrid(mapPos);
			Zombie component41 = GetPooledComponent<Zombie>(poolManager, gameManager.GameConf.Zombie, Type);
			if (component41 != null) component41.Type = NormalZombieType.TubeBucket;
			zombieBase = component41;
			if (waterGrid9 != null)
			{
				updateLine = waterGrid9.Point.y;
			}
			break;
		}
		case ZombieType.TubeDoorZombie:
		{
			Grid waterGrid4 = mapManager.GetWaterGrid(mapPos);
			Zombie component27 = GetPooledComponent<Zombie>(poolManager, gameManager.GameConf.Zombie, Type);
			if (component27 != null) component27.Type = NormalZombieType.TubeDoor;
			zombieBase = component27;
			if (waterGrid4 != null)
			{
				updateLine = waterGrid4.Point.y;
			}
			break;
		}
		case ZombieType.TubeDoorConeZombie:
		{
			Grid waterGrid = mapManager.GetWaterGrid(mapPos);
			Zombie component14 = GetPooledComponent<Zombie>(poolManager, gameManager.GameConf.Zombie, Type);
			if (component14 != null) component14.Type = NormalZombieType.TubeDoorCone;
			zombieBase = component14;
			if (waterGrid != null)
			{
				updateLine = waterGrid.Point.y;
			}
			break;
		}
		case ZombieType.TubeDoorBucketZombie:
		{
			Grid waterGrid3 = mapManager.GetWaterGrid(mapPos);
			Zombie component26 = GetPooledComponent<Zombie>(poolManager, gameManager.GameConf.Zombie, Type);
			if (component26 != null) component26.Type = NormalZombieType.TubeDoorBucket;
			zombieBase = component26;
			if (waterGrid3 != null)
			{
				updateLine = waterGrid3.Point.y;
			}
			break;
		}
		case ZombieType.BobsledZombie:
		{
			BobsledZombie component43 = GetPooledComponent<BobsledZombie>(poolManager, gameManager.GameConf.BobsledZombie, Type);
			if (component43 != null) component43.Type = BobsledType.Normal;
			zombieBase = component43;
			break;
		}
		case ZombieType.BobsledZombieHelmet:
		{
			BobsledZombie component46 = GetPooledComponent<BobsledZombie>(poolManager, gameManager.GameConf.BobsledZombie, Type);
			if (component46 != null) component46.Type = BobsledType.Helmet;
			zombieBase = component46;
			break;
		}
		case ZombieType.BobsledZombieSled:
			if (levelManager != null && levelManager.CurrLVState == LVState.Fighting)
			{
				Grid haveIceFirstGrid = mapManager.GetHaveIceFirstGrid(mapPos);
				if (haveIceFirstGrid != null || !needSpawnLimit)
				{
					if (haveIceFirstGrid != null)
					{
						updateLine = haveIceFirstGrid.Point.y;
					}
					BobsledZombie component36 = GetPooledComponent<BobsledZombie>(poolManager, gameManager.GameConf.BobsledZombie, Type);
					if (component36 != null) component36.Type = BobsledType.Sled;
					zombieBase = component36;
				}
			}
			else
			{
				BobsledZombie component37 = GetPooledComponent<BobsledZombie>(poolManager, gameManager.GameConf.BobsledZombie, Type);
				if (component37 != null) component37.Type = BobsledType.Sled;
				zombieBase = component37;
			}
			break;
		case ZombieType.BobsledZombieHelmetSled:
			if (levelManager != null && levelManager.CurrLVState == LVState.Fighting)
			{
				Grid haveIceFirstGrid2 = mapManager.GetHaveIceFirstGrid(mapPos);
				if (haveIceFirstGrid2 != null || !needSpawnLimit)
				{
					if (haveIceFirstGrid2 != null)
					{
						updateLine = haveIceFirstGrid2.Point.y;
					}
					BobsledZombie component44 = GetPooledComponent<BobsledZombie>(poolManager, gameManager.GameConf.BobsledZombie, Type);
					if (component44 != null) component44.Type = BobsledType.HelmetAndSled;
					zombieBase = component44;
				}
			}
			else
			{
				BobsledZombie component45 = GetPooledComponent<BobsledZombie>(poolManager, gameManager.GameConf.BobsledZombie, Type);
				if (component45 != null) component45.Type = BobsledType.Helmet;
				zombieBase = component45;
			}
			break;
		case ZombieType.ImpZpmbie:
			zombieBase = GetPooledComponent<ImpZombie>(poolManager, gameManager.GameConf.ImpZombie, Type);
			break;
		case ZombieType.ConeZombie:
		{
			Zombie component42 = GetPooledComponent<Zombie>(poolManager, gameManager.GameConf.Zombie, Type);
			if (component42 != null) component42.Type = NormalZombieType.Cone;
			zombieBase = component42;
			break;
		}
		case ZombieType.Polevaulter:
			zombieBase = GetPooledComponent<Polevaulter>(poolManager, gameManager.GameConf.Polevaulter, Type);
			break;
		case ZombieType.PaperZombie:
			zombieBase = GetPooledComponent<PaperZombie>(poolManager, gameManager.GameConf.PaperZombie, Type);
			break;
		case ZombieType.DiggerZombie:
		{
			int noWaterGrid7 = mapManager.GetNoWaterGrid(mapPos, moveOnIce: false);
			if (noWaterGrid7 != -1 || !needSpawnLimit)
			{
				DiggerZombie component40 = GetPooledComponent<DiggerZombie>(poolManager, gameManager.GameConf.DiggerZombie, Type);
				updateLine = noWaterGrid7;
				zombieBase = component40;
			}
			break;
		}
		case ZombieType.BalloonZombie:
			zombieBase = GetPooledComponent<BalloonZombie>(poolManager, gameManager.GameConf.BalloonZombie, Type);
			break;
		case ZombieType.JacksonZombie:
			zombieBase = GetPooledComponent<JacksonZombie>(poolManager, gameManager.GameConf.JacksonZombie, Type);
			break;
		case ZombieType.DancerZombie:
			zombieBase = GetPooledComponent<DancerZombie>(poolManager, gameManager.GameConf.DancerZombie, Type);
			break;
		case ZombieType.SnorkleZombie:
		{
			Grid waterGrid7 = mapManager.GetWaterGrid(mapPos);
			if (waterGrid7 != null || !needSpawnLimit)
			{
				zombieBase = GetPooledComponent<SnorkleZombie>(poolManager, gameManager.GameConf.SnorkleZombie, Type);
				if (waterGrid7 != null)
				{
					updateLine = waterGrid7.Point.y;
				}
			}
			break;
		}
		case ZombieType.SnorkleZombieHelmet:
		{
			Grid waterGrid5 = mapManager.GetWaterGrid(mapPos);
			if (waterGrid5 != null || !needSpawnLimit)
			{
				SnorkleZombie component29 = GetPooledComponent<SnorkleZombie>(poolManager, gameManager.GameConf.SnorkleZombie, Type);
				if (component29 != null) component29.Type = SnorkleType.Helmet;
				zombieBase = component29;
				if (waterGrid5 != null)
				{
					updateLine = waterGrid5.Point.y;
				}
			}
			break;
		}
		case ZombieType.LadderZombie:
			zombieBase = GetPooledComponent<LadderZombie>(poolManager, gameManager.GameConf.LadderZombie, Type);
			break;
		case ZombieType.DolphinriderZombie:
		{
			Grid waterGrid2 = mapManager.GetWaterGrid(mapPos);
			if (waterGrid2 != null || !needSpawnLimit)
			{
				zombieBase = GetPooledComponent<DolphinriderZombie>(poolManager, gameManager.GameConf.DolphinriderZombie, Type);
				if (waterGrid2 != null)
				{
					updateLine = waterGrid2.Point.y;
				}
			}
			break;
		}
		case ZombieType.BucketZombie:
		{
			Zombie component21 = GetPooledComponent<Zombie>(poolManager, gameManager.GameConf.Zombie, Type);
			if (component21 != null) component21.Type = NormalZombieType.Bucket;
			zombieBase = component21;
			break;
		}
		case ZombieType.DoorZombie:
		{
			Zombie component22 = GetPooledComponent<Zombie>(poolManager, gameManager.GameConf.Zombie, Type);
			if (component22 != null) component22.Type = NormalZombieType.Door;
			zombieBase = component22;
			break;
		}
		case ZombieType.Yeti:
			zombieBase = GetPooledComponent<Yeti>(poolManager, gameManager.GameConf.Yeti, Type);
			break;
		case ZombieType.JackboxZombie:
			zombieBase = GetPooledComponent<JackboxZombie>(poolManager, gameManager.GameConf.JackboxZombie, Type);
			break;
		case ZombieType.PogoZombie:
			zombieBase = GetPooledComponent<PogoZombie>(poolManager, gameManager.GameConf.PogoZombie, Type);
			break;
		case ZombieType.DoorAndCone:
		{
			Zombie component16 = GetPooledComponent<Zombie>(poolManager, gameManager.GameConf.Zombie, Type);
			if (component16 != null) component16.Type = NormalZombieType.DoorAndCone;
			zombieBase = component16;
			break;
		}
		case ZombieType.FootballZombie:
		{
			FootballZombie component13 = GetPooledComponent<FootballZombie>(poolManager, gameManager.GameConf.Zombie_Football, Type);
			if (component13 != null) component13.Type = FootballZombieType.Normal;
			zombieBase = component13;
			break;
		}
		case ZombieType.Zomboni:
		{
			int noWaterGrid8 = mapManager.GetNoWaterGrid(mapPos, moveOnIce: true);
			if (noWaterGrid8 != -1 || !needSpawnLimit)
			{
				zombieBase = GetPooledComponent<Zamboni>(poolManager, gameManager.GameConf.ZamboniZombie, Type);
				updateLine = noWaterGrid8;
			}
			break;
		}
		case ZombieType.BungiZombie:
			if (needSpawnLimit)
			{
				Grid havePlantGrid2 = mapManager.GetHavePlantGrid(mapPos);
				if (havePlantGrid2 != null && !havePlantGrid2.isZombieSigned && havePlantGrid2.CurrPlantBase != null && havePlantGrid2.CurrPlantBase.GetPlantType() != PlantType.CobCannon && havePlantGrid2.Cage == null && (!(havePlantGrid2.CurrPlantBase.CarryPlant != null) || havePlantGrid2.CurrPlantBase.CarryPlant.GetPlantType() != PlantType.CobCannon))
				{
					BungiZombie component38 = GetPooledComponent<BungiZombie>(poolManager, gameManager.GameConf.BungiZombie, Type);
					if (component38 != null) component38.SpawnGrid = havePlantGrid2;
					if (component38 != null) component38.Type = BungiZombieType.Normal;
					zombieBase = component38;
				}
			}
			else
			{
				BungiZombie component39 = GetPooledComponent<BungiZombie>(poolManager, gameManager.GameConf.BungiZombie, Type);
				if (component39 != null) component39.Type = BungiZombieType.Normal;
				updateLine = 0;
				zombieBase = component39;
			}
			break;
		case ZombieType.HeavyBungiZombie:
			if (needSpawnLimit)
			{
				Grid havePlantGrid = mapManager.GetHavePlantGrid(mapPos);
				if (havePlantGrid != null && !havePlantGrid.isZombieSigned && !havePlantGrid.isNoIceWater && havePlantGrid.CurrPlantBase != null && havePlantGrid.CurrPlantBase.GetPlantType() != PlantType.CobCannon && havePlantGrid.Cage == null && (!(havePlantGrid.CurrPlantBase.CarryPlant != null) || havePlantGrid.CurrPlantBase.CarryPlant.GetPlantType() != PlantType.CobCannon))
				{
					BungiZombie component30 = GetPooledComponent<BungiZombie>(poolManager, gameManager.GameConf.BungiZombie, Type);
					if (component30 != null) component30.Type = BungiZombieType.Heavy;
					if (component30 != null) component30.SpawnGrid = havePlantGrid;
					zombieBase = component30;
				}
			}
			else
			{
				BungiZombie component31 = GetPooledComponent<BungiZombie>(poolManager, gameManager.GameConf.BungiZombie, Type);
				if (component31 != null) component31.Type = BungiZombieType.Heavy;
				updateLine = 0;
				zombieBase = component31;
			}
			break;
		case ZombieType.GargantuarInjured:
		{
			int noWaterGrid6 = mapManager.GetNoWaterGrid(mapPos, moveOnIce: true);
			if (noWaterGrid6 != -1 || !needSpawnLimit)
			{
				Gargantuar component28 = GetPooledComponent<Gargantuar>(poolManager, gameManager.GameConf.Gargantuar, Type);
				if (component28 != null) component28.Type = GargantuarType.Injured;
				zombieBase = component28;
				updateLine = noWaterGrid6;
			}
			break;
		}
		case ZombieType.CatapultZombie:
		{
			int noWaterGrid5 = mapManager.GetNoWaterGrid(mapPos, moveOnIce: true);
			if (noWaterGrid5 != -1 || !needSpawnLimit)
			{
				CatapultZombie component25 = GetPooledComponent<CatapultZombie>(poolManager, gameManager.GameConf.CatapultZombie, Type);
				if (component25 != null) component25.Type = CatapultZombieType.Normal;
				zombieBase = component25;
				updateLine = noWaterGrid5;
			}
			break;
		}
		case ZombieType.RockCatapultZombie:
		{
			int noWaterGrid4 = mapManager.GetNoWaterGrid(mapPos, moveOnIce: true);
			if (noWaterGrid4 != -1 || !needSpawnLimit)
			{
				CatapultZombie component23 = GetPooledComponent<CatapultZombie>(poolManager, gameManager.GameConf.CatapultZombie, Type);
				if (component23 != null) component23.Type = CatapultZombieType.Rockpult;
				zombieBase = component23;
				updateLine = noWaterGrid4;
			}
			break;
		}
		case ZombieType.RoadrollerZombie:
			if (updateLine > 0 || !needSpawnLimit)
			{
				zombieBase = GetPooledComponent<RoadrollerZombie>(poolManager, gameManager.GameConf.RoadrollerZombie, Type);
			}
			break;
		case ZombieType.DoorAndBucket:
		{
			Zombie component20 = GetPooledComponent<Zombie>(poolManager, gameManager.GameConf.Zombie, Type);
			if (component20 != null) component20.Type = NormalZombieType.DoorAndBucket;
			zombieBase = component20;
			break;
		}
		case ZombieType.BlackFootball:
		{
			FootballZombie component19 = GetPooledComponent<FootballZombie>(poolManager, gameManager.GameConf.Zombie_BlackFootball, Type);
			if (component19 != null) component19.Type = FootballZombieType.Black;
			zombieBase = component19;
			break;
		}
		case ZombieType.Gargantuar:
		{
			Gargantuar component18 = GetPooledComponent<Gargantuar>(poolManager, gameManager.GameConf.Gargantuar, Type);
			if (component18 != null) component18.Type = GargantuarType.Normal;
			zombieBase = component18;
			break;
		}
		case ZombieType.GargantuarRedeye:
		{
			int noWaterGrid3 = mapManager.GetNoWaterGrid(mapPos, moveOnIce: true);
			if (noWaterGrid3 != -1 || !needSpawnLimit)
			{
				Gargantuar component17 = GetPooledComponent<Gargantuar>(poolManager, gameManager.GameConf.Gargantuar, Type);
				if (component17 != null) component17.Type = GargantuarType.Redeye;
				zombieBase = component17;
				updateLine = noWaterGrid3;
			}
			break;
		}
		case ZombieType.GargantuarHelmet:
		{
			int noWaterGrid2 = mapManager.GetNoWaterGrid(mapPos, moveOnIce: true);
			if (noWaterGrid2 != -1 || !needSpawnLimit)
			{
				Gargantuar component15 = GetPooledComponent<Gargantuar>(poolManager, gameManager.GameConf.Gargantuar, Type);
				if (component15 != null) component15.Type = GargantuarType.Helmet;
				zombieBase = component15;
				updateLine = noWaterGrid2;
			}
			break;
		}
		case ZombieType.GargantuarHelmetRedeye:
		{
			int noWaterGrid = mapManager.GetNoWaterGrid(mapPos, moveOnIce: true);
			if (noWaterGrid != -1 || !needSpawnLimit)
			{
				Gargantuar component12 = GetPooledComponent<Gargantuar>(poolManager, gameManager.GameConf.Gargantuar, Type);
				if (component12 != null) component12.Type = GargantuarType.RedeyeAndHelmet;
				zombieBase = component12;
				updateLine = noWaterGrid;
			}
			break;
		}
		case ZombieType.SwampNormal:
		{
			SwampZombie component11 = GetPooledComponent<SwampZombie>(poolManager, gameManager.GameConf.SwampZombie, Type);
			if (component11 != null) component11.Type = SwampZombieType.Normal;
			zombieBase = component11;
			break;
		}
		case ZombieType.FlagSwampZombie:
		{
			SwampZombie component10 = GetPooledComponent<SwampZombie>(poolManager, gameManager.GameConf.SwampZombie, Type);
			if (component10 != null) component10.Type = SwampZombieType.Flag;
			zombieBase = component10;
			break;
		}
		        case ZombieType.FlagStoolZombie:
        {
            SwampZombie componentFlagStool = GetPooledComponent<SwampZombie>(poolManager, gameManager.GameConf.SwampZombie, Type);
            if (componentFlagStool != null) componentFlagStool.Type = SwampZombieType.FlagStool;
            zombieBase = componentFlagStool;
            break;
        }
        case ZombieType.FlagBucketSwampZombie:
        {
            SwampZombie componentFlagBucket = GetPooledComponent<SwampZombie>(poolManager, gameManager.GameConf.SwampZombie, Type);
            if (componentFlagBucket != null) componentFlagBucket.Type = SwampZombieType.FlagBucket;
            zombieBase = componentFlagBucket;
            break;
        }
case ZombieType.StoolZombie:
		{
			SwampZombie component9 = GetPooledComponent<SwampZombie>(poolManager, gameManager.GameConf.SwampZombie, Type);
			if (component9 != null) component9.Type = SwampZombieType.Stool;
			zombieBase = component9;
			break;
		}
		case ZombieType.SwampBucket:
		{
			SwampZombie component8 = GetPooledComponent<SwampZombie>(poolManager, gameManager.GameConf.SwampZombie, Type);
			if (component8 != null) component8.Type = SwampZombieType.Bucket;
			zombieBase = component8;
			break;
		}
		case ZombieType.SwampDoor:
		{
			SwampZombie component7 = GetPooledComponent<SwampZombie>(poolManager, gameManager.GameConf.SwampZombie, Type);
			if (component7 != null) component7.Type = SwampZombieType.Door;
			zombieBase = component7;
			break;
		}
		case ZombieType.SwampDoorAndStool:
		{
			SwampZombie component6 = GetPooledComponent<SwampZombie>(poolManager, gameManager.GameConf.SwampZombie, Type);
			if (component6 != null) component6.Type = SwampZombieType.DoorAndStool;
			zombieBase = component6;
			break;
		}
		case ZombieType.SwampDoorAndBucket:
		{
			SwampZombie component5 = GetPooledComponent<SwampZombie>(poolManager, gameManager.GameConf.SwampZombie, Type);
			if (component5 != null) component5.Type = SwampZombieType.DoorAndBucket;
			zombieBase = component5;
			break;
		}
		case ZombieType.Ghost:
			zombieBase = GetPooledComponent<Ghost>(poolManager, gameManager.GameConf.GhostZombie, Type);
			break;
		case ZombieType.Crocodile:
			zombieBase = GetPooledComponent<Crocodile>(poolManager, gameManager.GameConf.Crocodile, Type);
			break;
		case ZombieType.StarveZombie:
			zombieBase = GetPooledComponent<StarveZombie>(poolManager, gameManager.GameConf.StarveZombie, Type);
			break;
		case ZombieType.SlimeZombie:
			zombieBase = GetPooledComponent<SlimeZombie>(poolManager, gameManager.GameConf.SlimeZombie, Type);
			break;
		case ZombieType.SwampGargantuar:
		{
			SwampGargantuar component4 = GetPooledComponent<SwampGargantuar>(poolManager, gameManager.GameConf.SwampGargantuar, Type);
			if (component4 != null) component4.Type = SwampGargantuarType.Normal;
			zombieBase = component4;
			break;
		}
		case ZombieType.SwampGargantuarNoCro:
		{
			SwampGargantuar component3 = GetPooledComponent<SwampGargantuar>(poolManager, gameManager.GameConf.SwampGargantuar, Type);
			if (component3 != null) component3.Type = SwampGargantuarType.NoCrocodile;
			zombieBase = component3;
			break;
		}
		case ZombieType.SwampGargantuarBlueEye:
		{
			SwampGargantuar component2 = GetPooledComponent<SwampGargantuar>(poolManager, gameManager.GameConf.SwampGargantuar, Type);
			if (component2 != null) component2.Type = SwampGargantuarType.Blueeye;
			zombieBase = component2;
			break;
		}
		case ZombieType.SwampGargantuarBlueEyeNoCro:
		{
			SwampGargantuar component = GetPooledComponent<SwampGargantuar>(poolManager, gameManager.GameConf.SwampGargantuar, Type);
			if (component != null)
				component.Type = SwampGargantuarType.BlueeyeNoCrocodile;
			zombieBase = component;
			break;
		}
		case ZombieType.PeaShooterZombie:
			zombieBase = GetPooledComponent<PlantZombie>(poolManager, gameManager.GameConf.PeaShooterZombie, Type);
			break;
		case ZombieType.SnowpeaShooterZombie:
			zombieBase = GetPooledComponent<PlantZombie>(poolManager, gameManager.GameConf.SnowpeaShooterZombie, Type);
			break;
		case ZombieType.TorchwoodZombie:
			zombieBase = GetPooledComponent<PlantZombie>(poolManager, gameManager.GameConf.TorchwoodZombie, Type);
			break;
		case ZombieType.HyponShroomZombie:
			zombieBase = GetPooledComponent<PlantZombie>(poolManager, gameManager.GameConf.HyponShroomZombie, Type);
			break;
		case ZombieType.WallNutZombie:
			zombieBase = GetPooledComponent<PlantZombie>(poolManager, gameManager.GameConf.WallnutZombie, Type);
			break;
		case ZombieType.TallNutZombie:
			zombieBase = GetPooledComponent<PlantZombie>(poolManager, gameManager.GameConf.TallnutZombie, Type);
			break;
		case ZombieType.RepeaterZombie:
			zombieBase = GetPooledComponent<PlantZombie>(poolManager, gameManager.GameConf.RepeaterZombie, Type);
			break;
		case ZombieType.GatlingZombie:
			zombieBase = GetPooledComponent<PlantZombie>(poolManager, gameManager.GameConf.GatlingZombie, Type);
			break;
		case ZombieType.JalapenoZombie:
			zombieBase = GetPooledComponent<PlantZombie>(poolManager, gameManager.GameConf.JalapenoZombie, Type);
			break;
		case ZombieType.IceShroomZombie:
			zombieBase = GetPooledComponent<PlantZombie>(poolManager, gameManager.GameConf.IceShroomZombie, Type);
			break;
		case ZombieType.DoomShroomZombie:
			zombieBase = GetPooledComponent<PlantZombie>(poolManager, gameManager.GameConf.DoomShroomZombie, Type);
			break;
		case ZombieType.SnowRepeaterZombie:
			zombieBase = GetPooledComponent<PlantZombie>(poolManager, gameManager.GameConf.SnowRepeaterZombie, Type);
			break;
		case ZombieType.FumeShroomZombie:
			zombieBase = GetPooledComponent<PlantZombie>(poolManager, gameManager.GameConf.FumeShroomZombie, Type);
			break;
		case ZombieType.GloomShroomZombie:
			zombieBase = GetPooledComponent<PlantZombie>(poolManager, gameManager.GameConf.GloomShroomZombie, Type);
			break;
		case ZombieType.StarfruitZombie:
			zombieBase = GetPooledComponent<PlantZombie>(poolManager, gameManager.GameConf.StarfruitZombie, Type);
			break;
		case ZombieType.SunflowerZombie:
			zombieBase = GetPooledComponent<PlantZombie>(poolManager, gameManager.GameConf.SunflowerZombie, Type);
			break;
		case ZombieType.SquashZombie:
			zombieBase = GetPooledComponent<PlantZombie>(poolManager, gameManager.GameConf.SquashZombie, Type);
			break;
		case ZombieType.UmbrellaZombie:
			zombieBase = GetPooledComponent<PlantZombie>(poolManager, gameManager.GameConf.UmbrallaZombie, Type);
			break;
		case ZombieType.MelonpultZombie:
			zombieBase = GetPooledComponent<PlantZombie>(poolManager, gameManager.GameConf.WaterMelonZombie, Type);
			break;
		case ZombieType.WinterMelonZombie:
			zombieBase = GetPooledComponent<PlantZombie>(poolManager, gameManager.GameConf.WinterMelonZombie, Type);
			break;
		case ZombieType.CabbagepultZombie:
			zombieBase = GetPooledComponent<PlantZombie>(poolManager, gameManager.GameConf.CabbagepultZombie, Type);
			break;
		default:
			Debug.Log("æ— è¯¥ç±»åž‹åƒµå°¸:" + Type);
			break;
		}
		if (zombieBase != null)
		{
			zombieBase.SummonInit();
			zombieBase.PlacePlayer = null;
			zombieBase.zombieType = Type;
			zombieBase.transform.SetParent(runtimeObjectsRoot);
		}
		return zombieBase;

    }

    private static T GetPooledComponent<T>(PoolManager poolManager, GameObject prefab, ZombieType type) where T : Component
    {
		if (prefab == null || poolManager == null)
		{
			Debug.LogError("[ZombieManager] Cannot spawn " + type + ": prefab or pool manager is missing.");
			return null;
		}

		GameObject pooledObject = poolManager.GetRuntimeObj(prefab);
		if (pooledObject == null)
		{
			Debug.LogError("[ZombieManager] Pool failed to provide an instance for zombie type " + type + ".");
			return null;
		}

		T component = pooledObject.GetComponent<T>();
		if (component == null)
		{
			Debug.LogError("[ZombieManager] Pooled object '" + pooledObject.name +
			               "' is missing component " + typeof(T).Name + " for zombie type " + type + ".");
			UnityEngine.Object.Destroy(pooledObject);
			return null;
		}

		return component;

    }
}
