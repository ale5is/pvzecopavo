using System;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Loads the extracted catalog/presentation roots additively with level0.
/// GameManager waits for this scene before loading profile-dependent state so
/// legacy singleton consumers cannot observe a partially loaded frontend.
/// </summary>
public static class FrontendCatalogSceneBootstrap
{
    public const string GameplaySceneName = "level0";
    public const string CatalogSceneName = "FrontendCatalog";

    public static bool IsRequired { get; private set; }
    public static bool IsReady { get; private set; }
    public static string LoadError { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void RegisterSceneLifecycle()
    {
        IsRequired = false;
        IsReady = false;
        LoadError = string.Empty;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneUnloaded -= OnSceneUnloaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        SceneManager.sceneUnloaded += OnSceneUnloaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name == CatalogSceneName)
        {
            IsReady = true;
            LoadError = string.Empty;
            return;
        }

        if (scene.name != GameplaySceneName)
            return;

        IsRequired = true;
        Scene existingCatalog = SceneManager.GetSceneByName(CatalogSceneName);
        if (existingCatalog.IsValid() && existingCatalog.isLoaded)
        {
            IsReady = true;
            return;
        }

        try
        {
            AsyncOperation operation = SceneManager.LoadSceneAsync(
                CatalogSceneName,
                LoadSceneMode.Additive);
            if (operation == null)
            {
                LoadError = "SceneManager.LoadSceneAsync returned null for " + CatalogSceneName + ".";
                Debug.LogError("[FrontendCatalogSceneBootstrap] " + LoadError);
                return;
            }

            operation.completed += _ =>
            {
                Scene loadedCatalog = SceneManager.GetSceneByName(CatalogSceneName);
                IsReady = loadedCatalog.IsValid() && loadedCatalog.isLoaded;
                if (!IsReady)
                {
                    LoadError = "The additive catalog scene did not become loaded.";
                    Debug.LogError("[FrontendCatalogSceneBootstrap] " + LoadError);
                }
            };
        }
        catch (Exception exception)
        {
            LoadError = exception.Message;
            Debug.LogError("[FrontendCatalogSceneBootstrap] Could not load catalog scene: " + exception.Message);
        }
    }

    private static void OnSceneUnloaded(Scene scene)
    {
        if (scene.name == CatalogSceneName)
            IsReady = false;

        if (scene.name == GameplaySceneName)
        {
            IsRequired = false;
            IsReady = false;
            LoadError = string.Empty;
        }
    }
}
