using System.Collections.Generic;
using UnityEngine;

/// <summary>Spatial queries over active and hypnotized zombies, independent of manager ownership.</summary>
public static class ZombieSpatialQueryService
{
    public static ZombieBase GetLastZombieByLine(
        List<ZombieBase> zombies, List<ZombieBase> hypnoZombies, int lineNum,
        Vector3 pos, MapBase currentMap, bool getRight, bool getHyp)
    {
        List<ZombieBase> list = !getHyp ? zombies : hypnoZombies;
        ZombieBase result = null;
        float maxSqrDistance = 0f;
        for (int i = 0; i < list.Count; i++)
        {
            ZombieBase zombie = list[i];
            if (zombie == null) continue;
            Vector3 zombieWorldPosition = zombie.transform.position;
            MapBase zombieMap = zombie.GetCurrentMap();
            if (currentMap != zombieMap) continue;
            float sqrDistance = ((Vector2)pos - (Vector2)zombieWorldPosition).sqrMagnitude;
            if (getRight)
            {
                if (zombie.ContainLine(lineNum) && zombie.collider2d.enabled &&
                    zombie.transform.position.x >= pos.x && sqrDistance >= maxSqrDistance && zombie.Hp > 0)
                {
                    maxSqrDistance = sqrDistance;
                    result = zombie;
                }
            }
            else if (zombie.ContainLine(lineNum) && zombie.collider2d.enabled &&
                zombie.transform.position.x <= pos.x && sqrDistance >= maxSqrDistance && zombie.Hp > 0)
            {
                maxSqrDistance = sqrDistance;
                result = zombie;
            }
        }
        return result;
    }

    public static ZombieBase GetZombieByLineMinDistance(
        List<ZombieBase> zombies, List<ZombieBase> hypnoZombies, int lineNum,
        Vector3 pos, MapBase currentMap, bool getLeft, bool getHyp, bool needCapsule)
    {
        List<ZombieBase> list = !getHyp ? zombies : hypnoZombies;
        ZombieBase result = null;
        float minSqrDistance = 10000f * 10000f;
        for (int i = 0; i < list.Count; i++)
        {
            ZombieBase zombie = list[i];
            if (zombie == null) continue;
            Vector3 zombieWorldPosition = zombie.transform.position;
            if (currentMap != zombie.GetCurrentMap() || (needCapsule && !zombie.collider2d.enabled))
                continue;
            float sqrDistance = ((Vector2)pos - (Vector2)zombieWorldPosition).sqrMagnitude;
            if (getLeft)
            {
                if (zombie.transform.position.x > pos.x) continue;
            }
            else if (zombie.transform.position.x < pos.x)
                continue;
            if (zombie.ContainLine(lineNum) && sqrDistance < minSqrDistance && zombie.Hp > 0)
            {
                minSqrDistance = sqrDistance;
                result = zombie;
            }
        }
        return result;
    }

    public static ZombieBase GetZombieByLineMinDisCanNoCollGet(
        List<ZombieBase> zombies, List<ZombieBase> hypnoZombies, int lineNum,
        Vector3 pos, MapBase currentMap, bool getLeft, bool getHyp)
    {
        List<ZombieBase> list = !getHyp ? zombies : hypnoZombies;
        ZombieBase result = null;
        float minSqrDistance = 10000f * 10000f;
        for (int i = 0; i < list.Count; i++)
        {
            ZombieBase zombie = list[i];
            if (zombie == null) continue;
            Vector3 zombieWorldPosition = zombie.transform.position;
            if (currentMap != zombie.GetCurrentMap() || (!zombie.CanNoCollGet && !zombie.collider2d.enabled))
                continue;
            float sqrDistance = ((Vector2)pos - (Vector2)zombieWorldPosition).sqrMagnitude;
            if (getLeft)
            {
                if (zombie.transform.position.x > pos.x) continue;
            }
            else if (zombie.transform.position.x < pos.x)
                continue;
            if (zombie.ContainLine(lineNum) && sqrDistance < minSqrDistance && zombie.Hp > 0)
            {
                minSqrDistance = sqrDistance;
                result = zombie;
            }
        }
        return result;
    }

    public static ZombieBase GetZombieByLineMinDisNoDir(
        List<ZombieBase> zombies, List<ZombieBase> hypnoZombies, int lineNum,
        Vector3 pos, MapBase currentMap, bool getHyp, bool needCapsule)
    {
        List<ZombieBase> list = !getHyp ? zombies : hypnoZombies;
        ZombieBase result = null;
        float minSqrDistance = 10000f * 10000f;
        for (int i = 0; i < list.Count; i++)
        {
            ZombieBase zombie = list[i];
            if (zombie == null) continue;
            Vector3 zombieWorldPosition = zombie.transform.position;
            if (currentMap == zombie.GetCurrentMap() &&
                (!needCapsule || zombie.collider2d.enabled) &&
                zombie.ContainLine(lineNum) && zombie.Hp > 0)
            {
                float sqrDistance = ((Vector2)pos - (Vector2)zombieWorldPosition).sqrMagnitude;
                if (sqrDistance < minSqrDistance)
                {
                    minSqrDistance = sqrDistance;
                    result = zombie;
                }
            }
        }
        return result;
    }

    public static List<ZombieBase> GetZombiesByLine(
        List<ZombieBase> zombies, List<ZombieBase> hypnoZombies, int lineNum,
        Vector3 pos, MapBase currentMap, bool getLeft, bool getHyp, bool needCapsule)
    {
        List<ZombieBase> source = !getHyp ? zombies : hypnoZombies;
        List<ZombieBase> result = new List<ZombieBase>();
        for (int i = 0; i < source.Count; i++)
        {
            ZombieBase zombie = source[i];
            if (zombie == null) continue;
            if (currentMap != zombie.GetCurrentMap() || (needCapsule && !zombie.collider2d.enabled))
                continue;
            if (getLeft)
            {
                if (zombie.transform.position.x > pos.x) continue;
            }
            else if (zombie.transform.position.x < pos.x)
                continue;
            if (zombie.ContainLine(lineNum) && zombie.Hp > 0)
                result.Add(zombie);
        }
        return result;
    }

    public static List<ZombieBase> GetZombiesByLine(
        List<ZombieBase> zombies, List<ZombieBase> hypnoZombies, int lineNum,
        Vector2 targetPos, MapBase currentMap, float distance, bool needCapsule)
    {
        List<ZombieBase> result = new List<ZombieBase>();
        for (int i = 0; i < zombies.Count; i++)
        {
            ZombieBase zombie = zombies[i];
            if (zombie == null) continue;
            if (!needCapsule || zombie.collider2d.enabled)
            {
                if (currentMap == zombie.GetCurrentMap() && zombie.ContainLine(lineNum) &&
                    Mathf.Abs(targetPos.x - zombie.transform.position.x) < distance)
                    result.Add(zombie);
            }
        }
        for (int i = 0; i < hypnoZombies.Count; i++)
        {
            ZombieBase zombie = hypnoZombies[i];
            if (zombie == null) continue;
            if (!needCapsule || zombie.collider2d.enabled)
            {
                if (currentMap == zombie.GetCurrentMap() && zombie.ContainLine(lineNum) &&
                    Mathf.Abs(targetPos.x - zombie.transform.position.x) < distance)
                    result.Add(zombie);
            }
        }
        return result;
    }

    public static List<ZombieBase> GetZombiesByLine(
        List<ZombieBase> zombies, List<ZombieBase> hypnoZombies, int lineNum,
        Vector2 targetPos, MapBase currentMap, float distance, bool getHyp, bool needCapsule)
    {
        List<ZombieBase> source = !getHyp ? zombies : hypnoZombies;
        List<ZombieBase> result = new List<ZombieBase>();
        for (int i = 0; i < source.Count; i++)
        {
            ZombieBase zombie = source[i];
            if (zombie == null) continue;
            if (!needCapsule || zombie.collider2d.enabled)
            {
                if (currentMap == zombie.GetCurrentMap() && zombie.ContainLine(lineNum) &&
                    Mathf.Abs(targetPos.x - zombie.transform.position.x) < distance)
                    result.Add(zombie);
            }
        }
        return result;
    }

    public static List<ZombieBase> GetZombies(
        List<ZombieBase> zombies, List<ZombieBase> hypnoZombies,
        Vector2 targetPos, MapBase currentMap, float distance, bool getHyp, bool needCapsule)
    {
        List<ZombieBase> source = !getHyp ? zombies : hypnoZombies;
        List<ZombieBase> result = new List<ZombieBase>();
        if (distance <= 0f)
            return result;
        float maxSqrDistance = distance * distance;
        for (int i = 0; i < source.Count; i++)
        {
            ZombieBase zombie = source[i];
            if (zombie == null) continue;
            if (!needCapsule || zombie.collider2d.enabled)
            {
                Vector3 zombieWorldPosition = zombie.transform.position;
                float sqrDistance = ((Vector2)targetPos - (Vector2)zombieWorldPosition).sqrMagnitude;
                if (currentMap == zombie.GetCurrentMap() && sqrDistance < maxSqrDistance)
                    result.Add(zombie);
            }
        }
        return result;
    }

    public static List<ZombieBase> GetAllZombies(
        List<ZombieBase> zombies, List<ZombieBase> hypnoZombies,
        Vector2 pos, MapBase currentMap, bool getHyp, bool needCapsule)
    {
        List<ZombieBase> source = !getHyp ? zombies : hypnoZombies;
        List<ZombieBase> result = new List<ZombieBase>();
        for (int i = 0; i < source.Count; i++)
        {
            ZombieBase zombie = source[i];
            if (zombie == null) continue;
            if ((!needCapsule || zombie.collider2d.enabled) &&
                zombie.GetCurrentMap() == currentMap && zombie.Hp > 0)
                result.Add(zombie);
        }
        return result;
    }
}
