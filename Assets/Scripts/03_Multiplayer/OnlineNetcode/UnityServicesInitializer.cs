using System;
using Unity.Services.Authentication;
using Unity.Services.Core;
using UnityEngine;

public class UnityServicesInitializer : MonoBehaviour
{
    public static UnityServicesInitializer Instance;

    public bool IsInitialized { get; private set; }
    private System.Threading.Tasks.Task<bool> initializationTask;
    public bool IsAuthenticated =>
        AuthenticationService.Instance != null &&
        AuthenticationService.Instance.IsSignedIn;

    public string PlayerId =>
        IsAuthenticated
            ? AuthenticationService.Instance.PlayerId
            : "";

    private async void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        await InitializeServices();
    }

    public System.Threading.Tasks.Task<bool> InitializeServices()
    {
        if (IsInitialized &&
            AuthenticationService.Instance != null &&
            AuthenticationService.Instance.IsSignedIn)
        {
            return System.Threading.Tasks.Task.FromResult(true);
        }

        if (initializationTask != null)
            return initializationTask;

        var completion = new System.Threading.Tasks.TaskCompletionSource<bool>();
        System.Threading.Tasks.Task<bool> task = completion.Task;
        initializationTask = task;
        _ = InitializeServicesCore(completion);
        return task;
    }

    private async System.Threading.Tasks.Task InitializeServicesCore(
        System.Threading.Tasks.TaskCompletionSource<bool> completion)
    {
        bool initialized = false;
        try
        {
            if (UnityServices.State != ServicesInitializationState.Initialized)
            {
                await UnityServices.InitializeAsync();
            }

            if (!AuthenticationService.Instance.IsSignedIn)
            {
                await AuthenticationService.Instance
                    .SignInAnonymouslyAsync();
            }

            initialized = true;

            Debug.Log(
                "[UnityServicesInitializer] " +
                "Unity Services inicializados correctamente.");

            Debug.Log(
                "[UnityServicesInitializer] PlayerId: " +
                AuthenticationService.Instance.PlayerId);

        }
        catch (AuthenticationException ex)
        {
            Debug.LogError(
                "[UnityServicesInitializer] " +
                "Error de Authentication: " +
                ex);

        }
        catch (RequestFailedException ex)
        {
            Debug.LogError(
                "[UnityServicesInitializer] " +
                "Error de Unity Services: " +
                ex);

        }
        catch (Exception ex)
        {
            Debug.LogError(
                "[UnityServicesInitializer] " +
                "Error inicializando Unity Services: " +
                ex);

        }
        finally
        {
            IsInitialized = initialized;
            initializationTask = null;
            completion.TrySetResult(initialized);
        }
    }
}
