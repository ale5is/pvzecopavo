using System;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Loads gameplay services/world/presentation first, then the extracted frontend,
/// multiplayer and lighting scenes additively with level0. GameManager waits for all before startup.
/// </summary>
public static class FrontendCatalogSceneBootstrap
{
    public const string GameplaySceneName = "level0";
    public const string CoreServicesSceneName = "CoreServices";
    public const string WorldRuntimeSceneName = "WorldRuntime";
    public const string GameplayWorldSceneName = "GameplayWorld";
    public const string GameplayEffectsSceneName = "GameplayEffects";
    public const string CameraPresentationSceneName = "CameraPresentation";
    public const string GameplayUISceneName = "GameplayUI";
    public const string CatalogSceneName = "FrontendCatalog";
    public const string MultiplayerSceneName = "Multiplayer";
    public const string WorldLightingSceneName = "WorldLighting";

    private static bool isRequired;
    public static bool IsRequired =>
        isRequired || IsSceneLoaded("Boot") || IsSceneLoaded(GameplaySceneName);
    public static bool IsReady { get; private set; }
    public static string LoadError { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void RegisterSceneLifecycle()
    {
        isRequired = false;
        IsReady = false;
        LoadError = string.Empty;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneUnloaded -= OnSceneUnloaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        SceneManager.sceneUnloaded += OnSceneUnloaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name == CoreServicesSceneName || scene.name == WorldRuntimeSceneName || scene.name == GameplayWorldSceneName || scene.name == GameplayEffectsSceneName || scene.name == CameraPresentationSceneName || scene.name == GameplayUISceneName || scene.name == CatalogSceneName ||
            scene.name == MultiplayerSceneName || scene.name == WorldLightingSceneName)
        {
            UpdateReadiness();
            return;
        }

        if (scene.name != GameplaySceneName)
            return;

        isRequired = true;
        IsReady = false;
        LoadError = string.Empty;
        EnsureRequiredSceneLoaded(CoreServicesSceneName, () =>
        {
            EnsureRequiredSceneLoaded(WorldRuntimeSceneName, () =>
            {
                EnsureRequiredSceneLoaded(GameplayWorldSceneName, () =>
                {
                    EnsureRequiredSceneLoaded(GameplayEffectsSceneName, () =>
                    {
                        EnsureRequiredSceneLoaded(CameraPresentationSceneName, () =>
                        {
                            EnsureRequiredSceneLoaded(GameplayUISceneName, () =>
                            {
                                EnsureRequiredSceneLoaded(CatalogSceneName);
                                EnsureRequiredSceneLoaded(MultiplayerSceneName);
                                EnsureRequiredSceneLoaded(WorldLightingSceneName);
                                UpdateReadiness();
                            });
                        });
                    });
                });
            });
        });
    }

    private static void EnsureRequiredSceneLoaded(string sceneName, Action onCompleted = null)
    {
        Scene existing = SceneManager.GetSceneByName(sceneName);
        if (existing.IsValid() && existing.isLoaded)
        {
            onCompleted?.Invoke();
            return;
        }

        try
        {
            AsyncOperation operation = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Additive);
            if (operation == null)
            {
                SetLoadError("SceneManager.LoadSceneAsync returned null for " + sceneName + ".");
                return;
            }

            operation.completed += _ =>
            {
                Scene loaded = SceneManager.GetSceneByName(sceneName);
                if (!loaded.IsValid() || !loaded.isLoaded)
                    SetLoadError("The additive " + sceneName + " scene did not become loaded.");
                onCompleted?.Invoke();
                UpdateReadiness();
            };
        }
        catch (Exception exception)
        {
            SetLoadError("Could not load " + sceneName + ": " + exception.Message);
        }
    }

    private static void UpdateReadiness()
    {
        if (!IsRequired)
            return;

        Scene coreServices = SceneManager.GetSceneByName(CoreServicesSceneName);
        Scene worldRuntime = SceneManager.GetSceneByName(WorldRuntimeSceneName);
        Scene gameplayWorld = SceneManager.GetSceneByName(GameplayWorldSceneName);
        Scene gameplayEffects = SceneManager.GetSceneByName(GameplayEffectsSceneName);
        Scene cameraPresentation = SceneManager.GetSceneByName(CameraPresentationSceneName);
        Scene gameplayUI = SceneManager.GetSceneByName(GameplayUISceneName);
        Scene catalog = SceneManager.GetSceneByName(CatalogSceneName);
        Scene multiplayer = SceneManager.GetSceneByName(MultiplayerSceneName);
        Scene worldLighting = SceneManager.GetSceneByName(WorldLightingSceneName);
        IsReady = coreServices.IsValid() && coreServices.isLoaded &&
                  worldRuntime.IsValid() && worldRuntime.isLoaded &&
                  gameplayWorld.IsValid() && gameplayWorld.isLoaded &&
                  gameplayEffects.IsValid() && gameplayEffects.isLoaded &&
                  cameraPresentation.IsValid() && cameraPresentation.isLoaded &&
                  gameplayUI.IsValid() && gameplayUI.isLoaded &&
                  catalog.IsValid() && catalog.isLoaded &&
                  multiplayer.IsValid() && multiplayer.isLoaded &&
                  worldLighting.IsValid() && worldLighting.isLoaded;
        if (IsReady)
            LoadError = string.Empty;
    }

    private static void SetLoadError(string error)
    {
        LoadError = error;
        Debug.LogError("[FrontendCatalogSceneBootstrap] " + LoadError);
    }

    private static void OnSceneUnloaded(Scene scene)
    {
        if (scene.name == CoreServicesSceneName || scene.name == WorldRuntimeSceneName || scene.name == GameplayWorldSceneName || scene.name == GameplayEffectsSceneName || scene.name == CameraPresentationSceneName || scene.name == GameplayUISceneName || scene.name == CatalogSceneName ||
            scene.name == MultiplayerSceneName || scene.name == WorldLightingSceneName)
            IsReady = false;

        if (scene.name == GameplaySceneName)
        {
            isRequired = false;
            IsReady = false;
            LoadError = string.Empty;
        }
    }

    private static bool IsSceneLoaded(string sceneName)
    {
        Scene scene = SceneManager.GetSceneByName(sceneName);
        return scene.IsValid() && scene.isLoaded;
    }
}
