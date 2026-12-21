using Unity.Netcode;
using UnityEngine;

/// <summary>
/// Keeps the authoritative in-scene NetworkObject alive across additive NGO
/// synchronization and rejects duplicate server roots before NetworkObject
/// and OnlineNetworkServer initialization.
/// </summary>
[DefaultExecutionOrder(-32000)]
[DisallowMultipleComponent]
[RequireComponent(typeof(NetworkObject))]
[RequireComponent(typeof(OnlineNetworkServer))]
public sealed class OnlineNetworkServerSingletonGuard : MonoBehaviour
{
    private static OnlineNetworkServerSingletonGuard persistentOwner;

    private void Awake()
    {
        OnlineNetworkServer localServer = GetComponent<OnlineNetworkServer>();
        OnlineNetworkServer existingServer = OnlineNetworkServer.Instance;

        if ((persistentOwner != null && persistentOwner != this) ||
            (existingServer != null && existingServer != localServer))
        {
            Debug.LogWarning("[OnlineNetworkServerSingletonGuard] Duplicate authoritative server scene root rejected; keeping the persistent owner.");
            enabled = false;
            gameObject.SetActive(false);
            if (Application.isPlaying)
                Destroy(gameObject);
            return;
        }

        persistentOwner = this;
        if (Application.isPlaying)
        {
            if (transform.parent != null)
                transform.SetParent(null, true);
            DontDestroyOnLoad(gameObject);
        }
        if (LanNetworkSmokeOptions.Current != null)
            Debug.Log("[PAVO_LAN_SMOKE] ONLINE_SERVER_GUARD_OWNER id=" + GetInstanceID() +
                " server=" + (localServer != null ? localServer.GetInstanceID().ToString() : "missing") +
                " scene=" + gameObject.scene.name);
    }

    private void OnDestroy()
    {
        if (persistentOwner == this)
        {
            persistentOwner = null;
            if (LanNetworkSmokeOptions.Current != null)
                Debug.LogWarning("[PAVO_LAN_SMOKE] ONLINE_SERVER_GUARD_OWNER_DESTROYED id=" + GetInstanceID());
        }
    }
}
