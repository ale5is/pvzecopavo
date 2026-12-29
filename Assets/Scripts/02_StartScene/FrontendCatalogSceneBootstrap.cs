using System;
using System.Collections.Generic;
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
    public const string StartSceneName = "FrontendStart";
    public const string AlmanacSceneName = "FrontendAlmanac";
    public const string StoreSceneName = "FrontendStore";
    public const string CustomSceneName = "FrontendCustom";
    public const string AwardSceneName = "FrontendAward";
    public const string MultiplayerSceneName = "Multiplayer";
    public const string WorldLightingSceneName = "WorldLighting";

    private static bool isRequired;
    public static bool IsRequired =>
        isRequired || IsSceneLoaded("Boot") || IsSceneLoaded(GameplaySceneName);
    public static bool IsReady { get; private set; }
    public static string LoadError { get; private set; }

    private static readonly Dictionary<string, List<Action<bool, string>>> optionalSceneCallbacks =
        new Dictionary<string, List<Action<bool, string>>>();
    private static readonly HashSet<string> optionalSceneUnloadRequested =
        new HashSet<string>();
    private static readonly Dictionary<string, List<Action>> optionalSceneUnloadCallbacks =
        new Dictionary<string, List<Action>>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void RegisterSceneLifecycle()
    {
        isRequired = false;
        IsReady = false;
        LoadError = string.Empty;
        optionalSceneCallbacks.Clear();
        optionalSceneUnloadRequested.Clear();
        optionalSceneUnloadCallbacks.Clear();
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneUnloaded -= OnSceneUnloaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        SceneManager.sceneUnloaded += OnSceneUnloaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name == CoreServicesSceneName || scene.name == WorldRuntimeSceneName || scene.name == GameplayWorldSceneName || scene.name == GameplayEffectsSceneName || scene.name == CameraPresentationSceneName || scene.name == GameplayUISceneName || scene.name == CatalogSceneName || scene.name == StartSceneName || scene.name == AwardSceneName ||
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
                                EnsureRequiredSceneLoaded(StartSceneName);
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

    /// <summary>
    /// Loads a non-startup frontend scene on first use. Concurrent requests for
    /// the same scene share one additive load operation and all receive its result.
    /// Optional failures never block the required gameplay startup barrier.
    /// </summary>
    public static void EnsureOptionalSceneLoaded(
        string sceneName,
        Action onLoaded,
        Action<string> onFailed = null)
    {
        Action<bool, string> completion = (success, error) =>
        {
            if (success)
                onLoaded?.Invoke();
            else if (onFailed != null)
                onFailed(error);
            else
                Debug.LogError("[FrontendCatalogSceneBootstrap] Optional scene load failed: " + error);
        };

        if (string.IsNullOrWhiteSpace(sceneName))
        {
            completion(false, "Optional scene name is empty.");
            return;
        }

        Scene existing = SceneManager.GetSceneByName(sceneName);
        if (existing.IsValid() && existing.isLoaded)
        {
            completion(true, string.Empty);
            return;
        }

        if (optionalSceneCallbacks.TryGetValue(sceneName, out List<Action<bool, string>> pending))
        {
            pending.Add(completion);
            return;
        }

        pending = new List<Action<bool, string>> { completion };
        optionalSceneCallbacks.Add(sceneName, pending);

        try
        {
            AsyncOperation operation = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Additive);
            if (operation == null)
            {
                CompleteOptionalSceneLoad(sceneName, false,
                    "SceneManager.LoadSceneAsync returned null for " + sceneName + ".");
                return;
            }

            operation.completed += _ =>
            {
                Scene loaded = SceneManager.GetSceneByName(sceneName);
                bool success = loaded.IsValid() && loaded.isLoaded;
                CompleteOptionalSceneLoad(sceneName, success,
                    success ? string.Empty : "The optional " + sceneName + " scene did not become loaded.");
            };
        }
        catch (Exception exception)
        {
            CompleteOptionalSceneLoad(sceneName, false,
                "Could not load optional scene " + sceneName + ": " + exception.Message);
        }
    }

    /// <summary>Unloads an optional scene after its owning UI has closed.</summary>
    public static void UnloadOptionalScene(string sceneName, Action onUnloaded = null)
    {
        if (optionalSceneCallbacks.ContainsKey(sceneName))
        {
            optionalSceneUnloadRequested.Add(sceneName);
            if (onUnloaded != null)
            {
                if (!optionalSceneUnloadCallbacks.TryGetValue(sceneName, out List<Action> callbacks))
                {
                    callbacks = new List<Action>();
                    optionalSceneUnloadCallbacks.Add(sceneName, callbacks);
                }
                callbacks.Add(onUnloaded);
            }
            return;
        }

        Scene existing = SceneManager.GetSceneByName(sceneName);
        if (!existing.IsValid() || !existing.isLoaded)
        {
            onUnloaded?.Invoke();
            return;
        }

        try
        {
            AsyncOperation operation = SceneManager.UnloadSceneAsync(existing);
            if (operation == null)
            {
                Debug.LogError("[FrontendCatalogSceneBootstrap] Could not unload optional scene " + sceneName + ".");
                return;
            }
            operation.completed += _ => onUnloaded?.Invoke();
        }
        catch (Exception exception)
        {
            Debug.LogError("[FrontendCatalogSceneBootstrap] Optional scene unload failed for " +
                sceneName + ": " + exception.Message);
        }
    }

    private static void CompleteOptionalSceneLoad(string sceneName, bool success, string error)
    {
        if (!optionalSceneCallbacks.TryGetValue(sceneName, out List<Action<bool, string>> callbacks))
            return;

        optionalSceneCallbacks.Remove(sceneName);
        for (int i = 0; i < callbacks.Count; i++)
        {
            try
            {
                callbacks[i]?.Invoke(success, error);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
            }
        }

        if (optionalSceneUnloadRequested.Remove(sceneName))
        {
            optionalSceneUnloadCallbacks.TryGetValue(sceneName, out List<Action> unloadCallbacks);
            optionalSceneUnloadCallbacks.Remove(sceneName);
            UnloadOptionalScene(sceneName, () =>
            {
                if (unloadCallbacks == null)
                    return;
                for (int i = 0; i < unloadCallbacks.Count; i++)
                    unloadCallbacks[i]?.Invoke();
            });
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
        Scene startScene = SceneManager.GetSceneByName(StartSceneName);
        Scene multiplayer = SceneManager.GetSceneByName(MultiplayerSceneName);
        Scene worldLighting = SceneManager.GetSceneByName(WorldLightingSceneName);
        IsReady = coreServices.IsValid() && coreServices.isLoaded &&
                  worldRuntime.IsValid() && worldRuntime.isLoaded &&
                  gameplayWorld.IsValid() && gameplayWorld.isLoaded &&
                  gameplayEffects.IsValid() && gameplayEffects.isLoaded &&
                  cameraPresentation.IsValid() && cameraPresentation.isLoaded &&
                  gameplayUI.IsValid() && gameplayUI.isLoaded &&
                  catalog.IsValid() && catalog.isLoaded &&
                  startScene.IsValid() && startScene.isLoaded &&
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
        if (scene.name == CoreServicesSceneName || scene.name == WorldRuntimeSceneName || scene.name == GameplayWorldSceneName || scene.name == GameplayEffectsSceneName || scene.name == CameraPresentationSceneName || scene.name == GameplayUISceneName || scene.name == CatalogSceneName || scene.name == StartSceneName ||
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
