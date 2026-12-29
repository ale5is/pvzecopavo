using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class FadeEffectPresentationMigration
{
    public static void ValidateCurrentProject()
    {
        if (!typeof(IFadeEffectPresentation).IsAssignableFrom(typeof(FadeEffPanel)))
            throw new InvalidOperationException("FadeEffPanel must implement IFadeEffectPresentation.");

        string uiManager = System.IO.File.ReadAllText(System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "Scripts/00_Core/UIManager.cs")));
        string resolver = System.IO.File.ReadAllText(System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "Scripts/00_Core/UIManager.PresentationResolution.cs")));
        string fade = System.IO.File.ReadAllText(System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "Scripts/05_UI/FadeEffPanel.cs")));
        string mapSwitch = System.IO.File.ReadAllText(System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "Scripts/01_Gameplay/World/GoOtherMap.cs")));
        string waves = System.IO.File.ReadAllText(System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "Scripts/01_Gameplay/World/LVManager.Waves.cs")));
        if (!uiManager.Contains("GetComponentsInChildren") && !resolver.Contains("GetComponentsInChildren<MonoBehaviour>(true)"))
            throw new InvalidOperationException("UIManager must resolve the fade provider through inactive Canvas descendants.");
        if (!uiManager.Contains("IFadeEffectPresentation FadeEffectPresentation") ||
            !uiManager.Contains("ResolveFadeEffectPresentation();") ||
            !resolver.Contains("OfType<IFadeEffectPresentation>().ToArray()"))
            throw new InvalidOperationException("UIManager must own exactly one inactive-safe fade presentation provider.");
        if (!fade.Contains("base.gameObject.SetActive(true)") ||
            !fade.Contains("base.gameObject.SetActive(false)") ||
            !fade.Contains("yield return routine;") ||
            fade.Contains("static FadeEffPanel Instance"))
            throw new InvalidOperationException("FadeEffPanel must activate for a fade, deactivate after completion, and not own a singleton.");
        if (mapSwitch.Contains("FadeEffPanel.Instance") || waves.Contains("FadeEffPanel.Instance") ||
            !mapSwitch.Contains("FadeEffectPresentation?.FadeIn()") ||
            !waves.Contains("FadeEffectPresentation.FadeOutIn("))
            throw new InvalidOperationException("Map switching and wave skipping must use the presentation capability, not the concrete singleton.");

        Scene scene = EditorSceneManager.OpenScene("Assets/Scenes/GameplayUI.unity", OpenSceneMode.Additive);
        try
        {
            FadeEffPanel[] providers = Resources.FindObjectsOfTypeAll<FadeEffPanel>()
                .Where(item => item != null && item.gameObject.scene == scene).ToArray();
            if (providers.Length != 1)
                throw new InvalidOperationException("GameplayUI must contain exactly one FadeEffPanel provider; found " + providers.Length + ".");
            FadeEffPanel provider = providers[0];
            if (provider.gameObject.activeSelf)
                throw new InvalidOperationException("FadeEffPanel must retain its inactive-at-start scene state.");
            if (provider.GetComponent<UnityEngine.UI.Image>() == null)
                throw new InvalidOperationException("FadeEffPanel must retain its same-object Image.");
            Debug.Log("[FadeEffectPresentationMigration] PASS: inactive GameplayUI provider is resolved by UIManager; fades activate/deactivate the existing Image without a singleton.");
        }
        finally
        {
            if (scene.IsValid() && scene.isLoaded)
                EditorSceneManager.CloseScene(scene, true);
        }
    }
}
