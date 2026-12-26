using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public static class MapLightPresenterMigration
{
    public static void ValidateCurrentProject()
    {
        string mapBasePath = Path.GetFullPath(Path.Combine(Application.dataPath, "Scripts/01_Gameplay/World/MapBase.cs"));
        string mapBaseSource = File.ReadAllText(mapBasePath);
        Require(mapBaseSource.Contains("MapLightPresenter.UpdateLights(MapLights, globalLightContext, GetIsDay())"),
            "MapBase.LightOpenClose no longer delegates local light presentation.");

        GameObject first = new GameObject("MapLightPresenterMigration-First");
        GameObject second = new GameObject("MapLightPresenterMigration-Second");
        try
        {
            List<GameObject> lights = new List<GameObject> { null, first, second };
            TestGlobalLightContext context = new TestGlobalLightContext();

            first.SetActive(true);
            second.SetActive(false);
            context.HasLight = false;
            MapLightPresenter.UpdateLights(lights, context, true);
            Require(first.activeSelf && !second.activeSelf,
                "Missing global light must leave map lights untouched.");

            context.HasLight = true;
            context.Intensity = 0.4f;
            MapLightPresenter.UpdateLights(lights, context, true);
            Require(first.activeSelf && !second.activeSelf,
                "If the first valid light already matches, legacy behavior must not normalize later lights.");

            first.SetActive(false);
            MapLightPresenter.UpdateLights(lights, context, true);
            Require(first.activeSelf && second.activeSelf,
                "Low global intensity during day must open every map light when the first changes.");

            context.Intensity = 0.8f;
            MapLightPresenter.UpdateLights(lights, context, true);
            Require(!first.activeSelf && !second.activeSelf,
                "Bright daytime must close every map light when the first changes.");

            MapLightPresenter.UpdateLights(lights, context, false);
            Require(first.activeSelf && second.activeSelf,
                "Night must open every map light.");

            MapLightPresenter.UpdateLights(new List<GameObject> { null, null }, context, false);
            MapLightPresenter.UpdateLights(null, context, false);
            MapLightPresenter.UpdateLights(lights, null, false);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(first);
            UnityEngine.Object.DestroyImmediate(second);
        }

        Debug.Log("[MapLightPresenterMigration] PASS: global-light guards, day/night thresholds and first-light synchronization behavior.");
    }

    private sealed class TestGlobalLightContext : IGlobalLightContext
    {
        public bool LightingNotDark { get; set; }
        public bool HasLight { get; set; }
        public float Intensity { get; set; }
        public void ResetAll() { }
        public void InitIntensity() { }
        public void TimeChange() { }
        public void ThunderChange() { }
        public void RainScaleChange(bool fade) { }
        public void SnowScaleChange(bool fade) { }
        public void HailScaleChange(bool fade) { }
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
