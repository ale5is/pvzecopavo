using System.Collections.Generic;
using UnityEngine;

/// <summary>Applies global day/night light state to the map's local light GameObjects.</summary>
public static class MapLightPresenter
{
    public static void UpdateLights(
        IList<GameObject> mapLights,
        IGlobalLightContext globalLightContext,
        bool isDay)
    {
        if (mapLights == null || mapLights.Count == 0 ||
            globalLightContext == null || !globalLightContext.HasLight)
        {
            return;
        }

        bool shouldOpen = !isDay || globalLightContext.Intensity < 0.5f;
        GameObject firstValidLight = null;
        for (int i = 0; i < mapLights.Count; i++)
        {
            if (mapLights[i] != null)
            {
                firstValidLight = mapLights[i];
                break;
            }
        }

        if (firstValidLight == null)
            return;

        // Preserve legacy behavior: only synchronize the rest when the first live light changes.
        if (shouldOpen == firstValidLight.activeSelf)
            return;

        for (int i = 0; i < mapLights.Count; i++)
        {
            if (mapLights[i] != null)
                mapLights[i].SetActive(shouldOpen);
        }
    }
}
