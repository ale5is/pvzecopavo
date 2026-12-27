using System.Collections;
using System.Collections.Generic;
using SocketSave;
using UnityEngine;
using UnityEngine.Rendering.Universal;

public partial class SkyManager
{

    public bool TryGetCurrentTemperature(out float temperature)
    {
        MapBase currentMap = MapFocusRegistry.FocusedMap;
        if (currentMap == null && mapManager != null)
            currentMap = mapManager.GetCurrMap(Vector3.zero);

        if (currentMap == null)
        {
            temperature = 0f;
            return false;
        }

        temperature = currentMap.CurrTempt;
        return true;
    }

    public void UpdateWeatherReport()
    {
        WeatherPresentation?.UpdateWeatherReport();
    }

    public void RefreshGlobalEffects()
    {
        GlobalEffectStateRegistry.RefreshFromWeather(this);
    }

    public void OnFocusedMapChanged()
    {
        RefreshGlobalEffects();
        clickedSunNum = 0;
    }

    public void RefreshPerformanceWeatherParticles()
    {
        BindWeatherParticleModules();

        if (RainParticle != null)
        {
            int rainRate = HailScale > 0
                ? HailScale * 20
                : RainScale * 30;
            RainEmissionModule.rateOverTime =
                new ParticleSystem.MinMaxCurve(rainRate);
        }

        if (SnowParticle != null)
        {
            SnowEmissionModule.rateOverTime =
                new ParticleSystem.MinMaxCurve(
                    Mathf.Max(0, (SnowScale - 1) * 30)
                );
        }

        if (HailParticle != null)
        {
            int hailRate = HailScale > 0
                ? HailScale * 30 + 100
                : 0;
            HailEmissionModule.rateOverTime =
                new ParticleSystem.MinMaxCurve(hailRate);
        }
    }

    public int GetWeatherTempt()
    {
        return SkyWeatherPolicy.GetTemperatureContribution(RainScale, SnowScale, HailScale);
    }

    public void SetRainScale(
        int scale,
        bool isDirect,
        bool synClient = false)
    {
        scale = Mathf.Clamp(scale, 0, 10);

        if (gameManager == null || lvManager == null)
            return;

        if (RainParticle == null || WeatherAudio == null)
        {
            Debug.LogWarning("[SkyManager] Rain cannot be changed because its particle or audio reference is missing.");
            return;
        }

        BindWeatherParticleModules();

        if (scale == RainScale ||
            (!synClient &&
             gameManager.isClient) ||
            !lvManager.InGame)
        {
            return;
        }

        if (scale > 0)
        {
            if (SnowScale > 0)
            {
                SetSnowScale(
                    0,
                    isDirect: false
                );
            }

            if (HailScale > 0)
            {
                SetHailScale(
                    0,
                    isDirect: false
                );
            }
        }

        RainScale = scale;

        if (RainScale == 0 &&
            isDirect)
        {
            RainParticle.gameObject
                .SetActive(false);
        }
        else
        {
            RainParticle.gameObject
                .SetActive(true);
        }

        WeatherAudio.SetRainVolume(
            scale > 0,
            !isDirect,
            RainScale
        );

        if (isDirect)
        {
            RainEmissionModule.rateOverTime =
                new ParticleSystem.MinMaxCurve(
                    scale * 30
                );

            if (!isRainFog)
            {
                if (scale > 6)
                {
                    if (ScrollFog != null && ScrollFog.material != null)
                    {
                        ScrollFog.enabled = true;
                        ScrollFog.material.SetFloat(
                        "_FogIntensity",
                        (scale - 6) *
                        0.05f -
                        0.1f
                        );
                    }
                }
                else if (ScrollFog != null)
                {
                    ScrollFog.enabled = false;
                }
            }
        }
        else
        {
            if (RainChangeCoroutine != null)
            {
                StopCoroutine(
                    RainChangeCoroutine
                );
            }

            RainChangeCoroutine =
                StartCoroutine(
                    ChangeRain(scale)
                );
        }

        WindScaleReSet();

        GlobalLightContextRegistry.Current?.RainScaleChange(!isDirect);

        if (gameManager.isServer && NetworkCommands != null)
        {
            WeatherChange weatherChange =
                new WeatherChange();

            weatherChange.type =
                WeatherType.Rain;

            weatherChange.WeSc =
                RainScale;

            weatherChange.isTud =
                IsThunder;

            weatherChange.isNoFade =
                isDirect;

            NetworkCommands.SendWeatherCmd(
                weatherChange
            );
        }
    }

    private IEnumerator ChangeRain(int scale)
    {
        int direction = 1;

        float target =
            scale * 30f;

        if (target <
            RainEmissionModule
                .rateOverTime
                .constant)
        {
            direction = -1;
        }

        if (ScrollFog != null && ScrollFog.material != null)
        {
            if (scale > 6 && !isRainFog)
            {
                if (!ScrollFog.enabled)
                    ScrollFog.material.SetFloat("_FogIntensity", -0.2f);
                ScrollFog.enabled = true;
            }
            else
            {
                ScrollFog.enabled = false;
            }
        }

        WaitForSeconds wait =
            new WaitForSeconds(0.05f);

        while (
            RainEmissionModule
                .rateOverTime
                .constant != target)
        {
            yield return wait;

            float current =
                RainEmissionModule
                    .rateOverTime
                    .constant;

            float next =
                current + direction;

            if (direction > 0 &&
                next > target)
            {
                next = target;
            }
            else if (
                direction < 0 &&
                next < target)
            {
                next = target;
            }

            RainEmissionModule.rateOverTime =
                new ParticleSystem.MinMaxCurve(
                    next
                );
        }

        if (!isRainFog && ScrollFog != null && ScrollFog.material != null)
        {
            float fog = ScrollFog.material.GetFloat("_FogIntensity");

            float goal =
                (scale - 6) *
                0.05f -
                0.1f;

            WaitForSeconds fogWait =
                new WaitForSeconds(0.1f);

            while (Mathf.Abs(fog - goal) > 0.001f)
            {
                yield return fogWait;

                fog =
                    Mathf.MoveTowards(
                        fog,
                        goal,
                        0.01f
                    );

                ScrollFog.material.SetFloat(
                    "_FogIntensity",
                    fog
                );
            }
        }

        RainChangeCoroutine = null;
    }

    public void SetSnowScale(
        int scale,
        bool isDirect,
        bool synClient = false)
    {
        scale = Mathf.Clamp(scale, 0, 10);

        if (gameManager == null ||
            (!synClient && gameManager.isClient))
        {
            return;
        }

        if (SnowParticle == null)
        {
            Debug.LogWarning("[SkyManager] Snow cannot be changed because its particle reference is missing.");
            return;
        }

        BindWeatherParticleModules();

        SnowScale = scale;

        if (SnowScale > 0)
        {
            if (RainScale > 0)
            {
                SetRainScale(
                    0,
                    isDirect: false
                );
            }

            if (HailScale > 0)
            {
                SetHailScale(
                    0,
                    isDirect: false
                );
            }
        }

        GlobalLightContextRegistry.Current?.SnowScaleChange(!isDirect);

        if (SnowScale == 0 &&
            isDirect)
        {
            SnowParticle.gameObject
                .SetActive(false);
        }
        else
        {
            SnowParticle.gameObject
                .SetActive(true);
        }

        if (isDirect)
        {
            SnowEmissionModule.rateOverTime =
                new ParticleSystem.MinMaxCurve(
                    Mathf.Max(0, (scale - 1) * 30)
                );

            if (mapManager != null && mapManager.mapList != null)
            {
                for (int i = 0; i < mapManager.mapList.Count; i++)
                {
                    if (mapManager.mapList[i] != null)
                        mapManager.mapList[i].SnowInit();
                }
            }
        }
        else
        {
            if (SnowChangeCoroutine != null)
            {
                StopCoroutine(
                    SnowChangeCoroutine
                );
            }

            SnowChangeCoroutine =
                StartCoroutine(
                    ChangeSnow(
                        Mathf.Max(0, (snowScale - 1) * 30)
                    )
                );
        }

        if (gameManager.isServer && NetworkCommands != null)
        {
            WeatherChange weatherChange =
                new WeatherChange();

            weatherChange.type =
                WeatherType.Snow;

            weatherChange.WeSc =
                SnowScale;

            weatherChange.isTud =
                IsThunder;

            weatherChange.isNoFade =
                isDirect;

            NetworkCommands.SendWeatherCmd(
                weatherChange
            );
        }
    }

    private IEnumerator ChangeSnow(int scale)
    {
        int direction = 1;

        float target = scale;

        if (target <
            SnowEmissionModule
                .rateOverTime
                .constant)
        {
            direction = -1;
        }

        WaitForSeconds wait =
            new WaitForSeconds(0.05f);

        while (
            SnowEmissionModule
                .rateOverTime
                .constant != target)
        {
            yield return wait;

            float current =
                SnowEmissionModule
                    .rateOverTime
                    .constant;

            float next =
                current + direction;

            if (direction > 0 &&
                next > target)
            {
                next = target;
            }
            else if (
                direction < 0 &&
                next < target)
            {
                next = target;
            }

            SnowEmissionModule.rateOverTime =
                new ParticleSystem.MinMaxCurve(
                    next
                );
        }

        SnowChangeCoroutine = null;
    }

    public void SetHailScale(
        int scale,
        bool isDirect,
        bool synClient = false)
    {
        scale = Mathf.Clamp(scale, 0, 10);

        if (gameManager == null ||
            (!synClient && gameManager.isClient))
        {
            return;
        }

        if (HailParticle == null || RainParticle == null || WeatherAudio == null)
        {
            Debug.LogWarning("[SkyManager] Hail cannot be changed because its particle or audio references are missing.");
            return;
        }

        BindWeatherParticleModules();

        HailScale = scale;

        if (HailScale > 0)
        {
            if (SnowScale > 0)
            {
                SetSnowScale(
                    0,
                    isDirect: false
                );
            }

            if (RainScale > 0)
            {
                SetRainScale(
                    0,
                    isDirect: false
                );
            }
        }

        float num =
            HailScale * 30 + 100;

        if (scale == 0)
        {
            num = 0f;
        }

        if (HailScale == 0 &&
            isDirect)
        {
            HailParticle.gameObject
                .SetActive(false);
        }
        else
        {
            HailParticle.gameObject
                .SetActive(true);
        }

        WeatherAudio.SetHailVolume(
            scale > 0,
            !isDirect,
            HailScale
        );

        ParticleSystem.MainModule main =
            HailParticle.main;

        main.startSize =
            new ParticleSystem.MinMaxCurve(
                0.1f,
                0.1f +
                0.03f *
                HailScale
            );

        RainEmissionModule.rateOverTime =
            new ParticleSystem.MinMaxCurve(
                scale * 20
            );

        PlantWeatherEffects?.AllCheckWeather();

        if (isDirect)
        {
            HailEmissionModule.rateOverTime =
                new ParticleSystem.MinMaxCurve(
                    num
                );

            if (mapManager != null && mapManager.mapList != null)
            {
                for (int i = 0; i < mapManager.mapList.Count; i++)
                {
                    if (mapManager.mapList[i] != null)
                        mapManager.mapList[i].SnowInit();
                }
            }
        }
        else
        {
            if (HailChangeCoroutine != null)
            {
                StopCoroutine(
                    HailChangeCoroutine
                );
            }

            HailChangeCoroutine =
                StartCoroutine(
                    ChangeHail(num)
                );
        }

        GlobalLightContextRegistry.Current?.HailScaleChange(!isDirect);

        if (gameManager.isServer && NetworkCommands != null)
        {
            WeatherChange weatherChange =
                new WeatherChange();

            weatherChange.type =
                WeatherType.Hail;

            weatherChange.WeSc =
                HailScale;

            weatherChange.isNoFade =
                isDirect;

            NetworkCommands.SendWeatherCmd(
                weatherChange
            );
        }
    }

    private IEnumerator ChangeHail(float scale)
    {
        int direction = 5;

        if (scale <
            HailEmissionModule
                .rateOverTime
                .constant)
        {
            direction = -5;
        }

        WaitForSeconds wait =
            new WaitForSeconds(0.05f);

        while (
            HailEmissionModule
                .rateOverTime
                .constant != scale)
        {
            yield return wait;

            float current =
                HailEmissionModule
                    .rateOverTime
                    .constant;

            float next =
                current + direction;

            if (direction > 0 &&
                next > scale)
            {
                next = scale;
            }
            else if (
                direction < 0 &&
                next < scale)
            {
                next = scale;
            }

            HailEmissionModule.rateOverTime =
                new ParticleSystem.MinMaxCurve(
                    next
                );
        }

        HailChangeCoroutine = null;
    }

    public void ClientSynWeather(
        WeatherChange bag)
    {
        if (bag.type ==
            WeatherType.Rain)
        {
            SetRainScale(
                bag.WeSc,
                bag.isNoFade,
                synClient: true
            );
        }
        else if (
            bag.type ==
            WeatherType.Snow)
        {
            SetSnowScale(
                bag.WeSc,
                bag.isNoFade,
                synClient: true
            );
        }
        else if (
            bag.type ==
            WeatherType.Hail)
        {
            SetHailScale(
                bag.WeSc,
                bag.isNoFade,
                synClient: true
            );
        }
        else if (
            bag.type ==
            WeatherType.Wind)
        {
            WindScale = bag.WeSc;

            SetWindToward(
                bag.isTud,
                synClient: true
            );
        }

        IsThunder = bag.isTud;
    }

    public void ClearAllWeather(
        bool isDirect,
        bool synClient = false)
    {
        IsThunder = false;

        SetRainScale(
            0,
            isDirect,
            synClient
        );

        SetSnowScale(
            0,
            isDirect,
            synClient
        );

        SetHailScale(
            0,
            isDirect,
            synClient
        );

        WindScale = 0;
    }

    public void PlayWeather(
        FutureWeather weather)
    {
        if (weather == null || gameManager == null)
            return;

        if (!gameManager.isClient)
        {
            bool isDirect =
                weather.appearTime <= 0;

            switch (weather.type)
            {
                case WeatherType.Clear:
                    ClearAllWeather(
                        isDirect
                    );
                    break;

                case WeatherType.Rain:
                    SetRainScale(
                        weather.scale,
                        isDirect
                    );
                    break;

                case WeatherType.Thunder:
                    IsThunder = true;

                    SetRainScale(
                        10,
                        isDirect
                    );
                    break;

                case WeatherType.Snow:
                    SetSnowScale(
                        weather.scale,
                        isDirect
                    );
                    break;

                case WeatherType.Wind:
                    WindScale =
                        weather.scale;
                    break;

                case WeatherType.Hail:
                    SetHailScale(
                        weather.scale,
                        isDirect
                    );
                    break;
            }
        }
    }

    public int GetShadowNum(
        Grid grid)
    {
        if (grid == null)
        {
            return 0;
        }
        return SkyWeatherPolicy.GetShadowCount(GetIsDay(), RainScale, grid.isShadow);
    }
}
