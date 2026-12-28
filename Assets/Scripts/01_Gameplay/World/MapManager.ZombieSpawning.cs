using UnityEngine;

public partial class MapManager : MonoBehaviour
{

	public void AllGraveOutZombie()
	{
		var level = LV.Instance;
		var zombieManager = ZombieManager.Instance;

		if (mapList == null ||
			level == null ||
			level.GraveZombie == null ||
			level.GraveZombie.Count == 0 ||
			zombieManager == null)
			return;

			foreach (MapZombieSpawnQueryService.SpawnRequest spawn in
				MapZombieSpawnQueryService.GetGraveStoneSpawnRequests(mapList, level.GraveZombie))
		{
			zombieManager.OutGround(
					spawn.ZombieType,
					spawn.Grid.Position,
				null,
				needArm: true,
				isHyp: false,
				purple: false);
		}
	}

	public void AllMapWaterOutZombie()
	{
		var level = LV.Instance;
		var zombieManager = ZombieManager.Instance;

		if (mapList == null ||
			level == null ||
			level.WaterZombieNum <= 0 ||
			level.WaterZombie == null ||
			level.WaterZombie.Count == 0 ||
			zombieManager == null)
			return;

			foreach (MapZombieSpawnQueryService.SpawnRequest spawn in
				MapZombieSpawnQueryService.GetWaterSpawnRequests(mapList, level.WaterZombieNum, level.WaterZombie))
			{
				zombieManager.OutGround(
					spawn.ZombieType,
					spawn.Grid.Position,
					null,
					needArm: true,
					isHyp: false,
					purple: false);
			}
	}
}
