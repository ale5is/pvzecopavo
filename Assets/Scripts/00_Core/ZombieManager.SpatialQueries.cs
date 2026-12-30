using System.Collections.Generic;
using UnityEngine;

public partial class ZombieManager
{
public ZombieBase GetLastZombieByLine(int lineNum, Vector3 pos, bool getRight = false, bool getHyp = false)
{
		return ZombieSpatialQueryService.GetLastZombieByLine(
			zombies, hypnoZombies, lineNum, pos, MapManager.Instance.GetCurrMap(pos), getRight, getHyp);
}

public ZombieBase GetZombieByLineMinDisCanNoCollGet(int lineNum, Vector3 pos, bool getLeft, bool getHyp)
{
		return ZombieSpatialQueryService.GetZombieByLineMinDisCanNoCollGet(
			zombies, hypnoZombies, lineNum, pos, MapManager.Instance.GetCurrMap(pos), getLeft, getHyp);
}

public ZombieBase GetZombieByLineMinDisNoDir(int lineNum, Vector3 pos, bool getHyp, bool needCapsule = true)
{
		return ZombieSpatialQueryService.GetZombieByLineMinDisNoDir(
			zombies, hypnoZombies, lineNum, pos, MapManager.Instance.GetCurrMap(pos), getHyp, needCapsule);
}

public ZombieBase GetZombieByLineMinDistance(int lineNum, Vector3 pos, bool getLeft, bool getHyp, bool needCapsule = true)
{
		return ZombieSpatialQueryService.GetZombieByLineMinDistance(
			zombies, hypnoZombies, lineNum, pos, MapManager.Instance.GetCurrMap(pos), getLeft, getHyp, needCapsule);
}

public List<ZombieBase> GetZombies(Vector2 targetPos, float dis, bool getHyp, bool needCapsule)
{
		return ZombieSpatialQueryService.GetZombies(
			zombies, hypnoZombies, targetPos, MapManager.Instance.GetCurrMap(targetPos), dis, getHyp, needCapsule);
}

public List<ZombieBase> GetZombiesByLine(int lineNum, Vector3 pos, bool getLeft, bool getHyp, bool needCapsule = true)
{
		return ZombieSpatialQueryService.GetZombiesByLine(
			zombies, hypnoZombies, lineNum, pos, MapManager.Instance.GetCurrMap(pos), getLeft, getHyp, needCapsule);
}

public List<ZombieBase> GetZombiesByLine(int lineNum, Vector2 targetPos, float dis, bool needCapsule)
{
		return ZombieSpatialQueryService.GetZombiesByLine(
			zombies, hypnoZombies, lineNum, targetPos, MapManager.Instance.GetCurrMap(targetPos), dis, needCapsule);
}

public List<ZombieBase> GetZombiesByLine(int lineNum, Vector2 targetPos, float dis, bool getHyp, bool needCapsule)
{
		return ZombieSpatialQueryService.GetZombiesByLine(
			zombies, hypnoZombies, lineNum, targetPos, MapManager.Instance.GetCurrMap(targetPos), dis, getHyp, needCapsule);
}

public List<ZombieBase> GetAllZombies(Vector2 pos, bool getHyp, bool needCapsule = false)
{
		return ZombieSpatialQueryService.GetAllZombies(
			zombies, hypnoZombies, pos, MapManager.Instance.GetCurrMap(pos), getHyp, needCapsule);
}
}
