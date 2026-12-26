using System.Collections.Generic;
using SocketSave;
using UnityEngine;

public partial class SkyManager
{
    public void RemoveSun(Sun sun)
    {
        if (sunList != null && sun != null)
            sunList.Remove(sun);
    }

    public Sun GetARandomSun(
        MapBase map)
    {
        Sun result = null;

        int validCount = 0;

        for (int i = 0;
            i < sunList.Count;
            i++)
        {
            Sun sun = sunList[i];
            if (sun == null)
                continue;

            if (!sun.CanGet)
            {
                continue;
            }

            if (mapManager == null || mapManager.GetCurrMap(
                    sun.transform.position) != map)
            {
                continue;
            }

            validCount++;

            if (Random.Range(
                    0,
                    validCount) == 0)
            {
                result = sun;
            }
        }

        return result;
    }

    public void CollectAllSun()
    {
        if (gameManager == null || gameManager.isClient || sunList == null)
            return;

        List<Sun> activeSuns = new List<Sun>(sunList);
        for (int i = 0; i < activeSuns.Count; i++)
        {
            if (activeSuns[i] != null)
                activeSuns[i].CollectSun();
        }
    }

    public void OnlineCollectSun(
        ClickedSun sun,
        string requestingPlayerName = null)
    {
        if (sun == null || sunList == null)
            return;

        for (int i = 0;
            i < sunList.Count;
            i++)
        {
            Sun target = sunList[i];
            if (target != null &&
                target.OnlineSunId == sun.OnlineSunId)
            {
                // The server must not let an opposing team consume a plant
                // sun. The client-side guard is only presentation; this is
                // the authoritative check for untrusted collection requests.
                if (gameManager != null &&
                    gameManager.isServer &&
                    lv != null &&
                    lv.CurrLVType == LVType.PvP &&
                    (string.IsNullOrWhiteSpace(requestingPlayerName) ||
                     string.IsNullOrWhiteSpace(target.OwnerPlayer) ||
                     PvpTeams == null || !PvpTeams.IsReady ||
                     !PvpTeams.IsSameTeam(
                         target.OwnerPlayer,
                         requestingPlayerName)))
                {
                    return;
                }

                // A client can replay the same collection packet. Only the
                // first request may consume a sun; later packets must not
                // re-run CollectSun(synClient: true) and award resources again.
                if (target.CanGet)
                    target.OnlineSyn(sun);

                break;
            }
        }
    }

    public void ClientSpawnSun(
        SunSpawn spawn)
    {
        if (spawn == null)
            return;

        if (!spawn.isSkySun &&
            (SpectatorState == null || lv == null || PvpTeams == null || !PvpTeams.IsReady))
        {
            Debug.LogError("[SkyManager] Cannot spawn a plant sun without player and level services.");
            return;
        }

        if (PoolManager.Instance == null)
        {
            Debug.LogError(
                "SkyManager: PoolManager no est asignado."
            );
            return;
        }

        if (gameManager == null)
        {
            Debug.LogError(
                "SkyManager: GameManager no est asignado."
            );
            return;
        }

        if (gameManager.GameConf == null)
        {
            Debug.LogError(
                "SkyManager: GameConf es NULL."
            );
            return;
        }

        if (gameManager.GameConf.Sun == null)
        {
            Debug.LogError(
                "SkyManager: GameConf.Sun es NULL."
            );
            return;
        }

        GameObject sunObject =
            PoolManager.Instance.GetObj(
                gameManager.GameConf.Sun
            );

        if (sunObject == null)
        {
            Debug.LogError(
                "SkyManager: PoolManager.GetObj() devolvi NULL para GameConf.Sun."
            );
            return;
        }

        Sun component =
            sunObject.GetComponent<Sun>();

        if (component == null)
        {
            Debug.LogError(
                "SkyManager: el prefab GameConf.Sun no tiene componente Sun."
            );
            Object.Destroy(sunObject);
            return;
        }

        component.transform.SetParent(RuntimeObjectsRoot);

        if (spawn.isSkySun)
        {
            component.InitForSky(
                spawn.Afloat,
                spawn.Pos,
                spawn.type
            );
        }
        else
        {
            if (!SpectatorState.LocalIsSpectator &&
                lv.CurrLVType == LVType.PvP &&
                !PvpTeams.IsSameTeam(
                    gameManager.HostName
                ))
            {
                spawn.Pos =
                    new Vector2(
                        -spawn.Pos.x,
                        spawn.Pos.y
                    );
            }

            component.InitForPlant(
                spawn.Pos,
                spawn.Afloat,
                spawn.type,
                spawn.Player
            );
        }

        component.OnlineSunId =
            spawn.OnlineId;
        sunList.Add(component);
    }

    public void CreateSkySun(
        Vector2 SpawnPos,
        float DownY,
        SunType type)
    {
        if (gameManager == null)
        {
            Debug.LogError(
                "SkyManager: GameManager no est asignado."
            );
            return;
        }

        if (gameManager.isClient)
        {
            return;
        }

        if (lv == null)
        {
            Debug.LogError(
                "SkyManager: LV no est asignado."
            );
            return;
        }

        if (lv.CurrLVType != LVType.Normal)
        {
            return;
        }

        if (PoolManager.Instance == null)
        {
            Debug.LogError(
                "SkyManager: PoolManager no est asignado."
            );
            return;
        }

        if (gameManager.GameConf == null)
        {
            Debug.LogError(
                "SkyManager: GameConf es NULL."
            );
            return;
        }

        if (gameManager.GameConf.Sun == null)
        {
            Debug.LogError(
                "SkyManager: GameConf.Sun es NULL."
            );
            return;
        }

        GameObject sunObject =
            PoolManager.Instance.GetObj(
                gameManager.GameConf.Sun
            );

        if (sunObject == null)
        {
            Debug.LogError(
                "SkyManager: PoolManager.GetObj() devolvi NULL para GameConf.Sun."
            );
            return;
        }

        Sun component =
            sunObject.GetComponent<Sun>();

        if (component == null)
        {
            Debug.LogError(
                "SkyManager: el prefab GameConf.Sun no tiene componente Sun."
            );
            Object.Destroy(sunObject);
            return;
        }

        component.transform.SetParent(RuntimeObjectsRoot);

        component.InitForSky(
            DownY,
            SpawnPos,
            type
        );
        sunList.Add(component);

        if (gameManager.isServer)
        {
            if (NetworkCommands == null)
            {
                Debug.LogError(
                    "SkyManager: OnlineNetworkServer no est asignado."
                );
                return;
            }

            SunSpawn sunSpawn =
                new SunSpawn();

            sunSpawn.OnlineId =
                OnlineSunId;

            sunSpawn.Player = null;

            component.OnlineSunId =
                sunSpawn.OnlineId;

            sunSpawn.Pos =
                SpawnPos;

            sunSpawn.type =
                type;

            sunSpawn.isSkySun =
                true;

            sunSpawn.Afloat =
                DownY;

            NetworkCommands.SpawnSun(
                sunSpawn
            );
        }
    }

    public void CreatePlantSun(
        Vector2 pos,
        float SunNum,
        SunType type,
        string Player)
    {
        if (gameManager == null)
        {
            Debug.LogError(
                "SkyManager: GameManager no est asignado."
            );
            return;
        }

        if (gameManager.isClient)
        {
            return;
        }

        if (PoolManager.Instance == null)
        {
            Debug.LogError(
                "SkyManager: PoolManager no est asignado."
            );
            return;
        }

        if (gameManager.GameConf == null)
        {
            Debug.LogError(
                "SkyManager: GameConf es NULL."
            );
            return;
        }

        if (gameManager.GameConf.Sun == null)
        {
            Debug.LogError(
                "SkyManager: GameConf.Sun es NULL."
            );
            return;
        }

        GameObject sunObject =
            PoolManager.Instance.GetObj(
                gameManager.GameConf.Sun
            );

        if (sunObject == null)
        {
            Debug.LogError(
                "SkyManager: PoolManager.GetObj() devolvi NULL para GameConf.Sun."
            );
            return;
        }

        Sun component =
            sunObject.GetComponent<Sun>();

        if (component == null)
        {
            Debug.LogError(
                "SkyManager: el prefab GameConf.Sun no tiene componente Sun."
            );
            Object.Destroy(sunObject);
            return;
        }

        component.transform.SetParent(RuntimeObjectsRoot);

        component.InitForPlant(
            pos,
            SunNum,
            type,
            Player
        );
        sunList.Add(component);

        if (gameManager.isServer)
        {
            if (NetworkCommands == null)
            {
                Debug.LogError(
                    "SkyManager: OnlineNetworkServer no est asignado."
                );
                return;
            }

            SunSpawn sunSpawn =
                new SunSpawn();

            sunSpawn.OnlineId =
                OnlineSunId;

            sunSpawn.Player =
                Player;

            component.OnlineSunId =
                sunSpawn.OnlineId;

            sunSpawn.Pos =
                pos;

            sunSpawn.type =
                type;

            sunSpawn.isSkySun =
                false;

            sunSpawn.Afloat =
                SunNum;

            NetworkCommands.SpawnSun(
                sunSpawn
            );
        }
    }

}
