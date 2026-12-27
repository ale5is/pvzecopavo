using System.Collections;
using System.Collections.Generic;
using SocketSave;
using UnityEngine;
using UnityEngine.Rendering.Universal;

public partial class SkyManager
{

    public void StartTime()
    {
        if (TimeCoroutine != null)
        {
            StopCoroutine(TimeCoroutine);
        }

        TimeCoroutine =
            StartCoroutine(TimeAdd());
    }

    public void StopTime()
    {
        if (TimeCoroutine != null)
        {
            StopCoroutine(TimeCoroutine);
            TimeCoroutine = null;
        }
    }

    private IEnumerator TimeAdd()
    {
        WaitForSeconds wait =
            new WaitForSeconds(1f);

        while (true)
        {
            yield return wait;

            if (lv == null || gameManager == null || lvManager == null)
                yield break;

            if (lv.CurrLVType != LVType.IZombie &&
                lv.CurrLVType != LVType.VaseBreaker)
            {
                if (!gameManager.isClient)
                    Time++;

                if (gameManager.isServer && NetworkCommands != null)
                {
                    TimeCmd timeCmd = new TimeCmd();
                    timeCmd.time = Time;
                    NetworkCommands.SendTimeCmd(timeCmd);
                }
            }

            lvManager.PassTime++;
            lvManager.LvTotalTime--;
        }
    }

    public void DirectSetTime(
        int time,
        bool synClient = false)
    {
        if (gameManager == null || mapManager == null)
            return;

        if (!gameManager.isClient ||
            synClient)
        {
            bool dayLightCycle =
                DayLightCycle;

            DayLightCycle = true;

            int num = time;

            if (time < 0)
            {
                num = -time;
            }

            if (time >= 1440)
            {
                num = time % 1440;
            }

            Time = num;

            if (mapManager.mapList != null)
            {
                for (int i = 0; i < mapManager.mapList.Count; i++)
                {
                    if (mapManager.mapList[i] == null)
                        continue;

                    mapManager.mapList[i].TimeInitMap(Time);
                    mapManager.mapList[i].BaseTimeChange(Time);
                }
            }

            GlobalLightContextRegistry.Current?.InitIntensity();

            DayLightCycle =
                dayLightCycle;

            if (gameManager.isServer && NetworkCommands != null)
            {
                TimeCmd timeCmd =
                    new TimeCmd();

                timeCmd.time =
                    10000 + num;

                NetworkCommands.SendTimeCmd(
                    timeCmd
                );
            }
        }
    }

    public bool GetIsDay()
    {
        return GetIsDay(Time);
    }

    public bool GetIsDay(int time)
    {
        return SkyWeatherPolicy.IsDay(time);
    }
}
