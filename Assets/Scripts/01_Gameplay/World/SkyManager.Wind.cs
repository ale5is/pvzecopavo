using System.Collections;
using System.Collections.Generic;
using SocketSave;
using UnityEngine;
using UnityEngine.Rendering.Universal;

public partial class SkyManager
{

    public void SetWindScale(int scale)
    {
        WindScale = scale;
    }

    private void UpdateWind()
    {
        if (WindScale <= 0)
        {
            return;
        }

        if (WindTime == 0)
        {
            WindTime = Random.Range(20, 40);
            CurrWindTime += WindTime;
        }

        if (CurrWindTime > 0)
        {
            CurrWindTime--;

            if (CurrWindTime == 0)
            {
                CurrWindTime = -WindTime;
                SetWindToward(false);
            }
        }
        else if (CurrWindTime < 0)
        {
            CurrWindTime++;

            if (CurrWindTime == 0)
            {
                WindTime = 0;
                SetWindToward(true);
            }
        }
    }

    private void SetWindToward(
        bool isRight,
        bool synClient = false)
    {
        if (gameManager == null)
            return;

        if (synClient || !gameManager.isClient)
        {
            windTowardRight = isRight;

            if (mapManager != null && mapManager.mapList != null)
            {
                for (int i = 0; i < mapManager.mapList.Count; i++)
                {
                    if (mapManager.mapList[i] != null)
                        mapManager.mapList[i].WindDirectionReset();
                }
            }

            if (gameManager.isServer && NetworkCommands != null)
            {
                WeatherChange weatherChange =
                    new WeatherChange();

                weatherChange.type =
                    WeatherType.Wind;

                weatherChange.WeSc =
                    windScale;

                weatherChange.isTud =
                    WindTowardRight;

                NetworkCommands.SendWeatherCmd(
                    weatherChange
                );
            }
        }
    }

    private void WindScaleReSet()
    {
        WeatherPresentation?.UpdateWeather();

        if (mapManager != null && mapManager.mapList != null)
        {
            for (int i = 0; i < mapManager.mapList.Count; i++)
            {
                if (mapManager.mapList[i] != null)
                    mapManager.mapList[i].WindScaleReset();
            }
        }

        WeatherAudio?.SetWindVolume(
            WindScale > 0,
            true,
            WindScale
        );
    }

    public void AffectWind(
        bool facingLeft,
        int intensity)
    {
        if (gameManager.isClient ||
            WindScale == 0)
        {
            return;
        }

        intensity =
            (int)(
                intensity *
                (2f -
                 WindScale * 0.2f)
            );

        if (facingLeft)
        {
            int num =
                CurrWindTime -
                intensity;

            if (num < 0 &&
                CurrWindTime > 0)
            {
                CurrWindTime =
                    num -
                    WindTime;

                SetWindToward(false);
            }
            else
            {
                CurrWindTime = num;
            }
        }
        else
        {
            int num =
                CurrWindTime +
                intensity;

            if (num >= 0 &&
                CurrWindTime < 0)
            {
                CurrWindTime = num;

                SetWindToward(true);

                WindTime = 0;
            }
            else
            {
                CurrWindTime = num;
            }
        }

        if (CurrWindTime > 50)
        {
            CurrWindTime = 50;
        }
        else if (CurrWindTime < -50)
        {
            CurrWindTime = -50;
        }
    }

    private IEnumerator WaitLightning()
    {
        int last = -10;

        canLightning = false;

        int waitTime =
            45 -
            mapManager.mapList.Count * 10;

        WaitForSeconds wait =
            new WaitForSeconds(1f);

        for (int i = 0;
            i < waitTime;
            i++)
        {
            yield return wait;

            if (Random.Range(0, 7) > 5 &&
                i - last > 3)
            {
                last = i;

                if (Random.Range(0, 2) == 0)
                {
                    WeatherAudio?.PlayEFAudio(
                        gameManager.AudioConf.Thunder3,
                        transform.position,
                        isAll: true
                    );
                }
                else
                {
                    WeatherAudio?.PlayEFAudio(
                        gameManager.AudioConf.Thunder4,
                        transform.position,
                        isAll: true
                    );
                }

                StartCoroutine(
                    NormalLightningLight()
                );
            }
        }

        canLightning = true;
    }

    private IEnumerator NormalLightningLight()
    {
        GameObject lightning = NormalLightning;
        if (lightning == null)
            yield break;

        lightning.SetActive(true);

        yield return new WaitForSeconds(0.8f);

        if (lightning == null) yield break;
        lightning.SetActive(false);

        yield return new WaitForSeconds(0.6f);

        if (lightning == null) yield break;
        lightning.SetActive(true);

        yield return new WaitForSeconds(0.6f);

        if (lightning != null) lightning.SetActive(false);
    }

    public void ClientLightningThis(
        Grid grid)
    {
        Lightning lightningPresentation = lightning;
        if (lightningPresentation == null)
            return;

        lightningPresentation.gameObject
            .SetActive(true);

        lightningPresentation.LightGrid(
            grid,
            null
        );
    }
}
