using Unity.Netcode;
using UnityEngine;

/// <summary>
/// Keeps the scene-owned NGO transport root alive across additive scene
/// synchronization and rejects a second copy before NetworkManager.Awake.
/// </summary>
[DefaultExecutionOrder(-32000)]
[DisallowMultipleComponent]
[RequireComponent(typeof(NetworkManager))]
public sealed class NetworkManagerSingletonGuard : MonoBehaviour
{
    private static NetworkManagerSingletonGuard persistentOwner;

    private void Awake()
    {
        NetworkManager localManager = GetComponent<NetworkManager>();
        NetworkManager existingManager = NetworkManager.Singleton;

        if ((persistentOwner != null && persistentOwner != this) ||
            (existingManager != null && existingManager != localManager))
        {
            Debug.LogWarning("[NetworkManagerSingletonGuard] Duplicate NetworkManager scene root rejected; keeping the active persistent owner.");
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
            Debug.Log("[PAVO_LAN_SMOKE] NETWORK_MANAGER_GUARD_OWNER id=" + GetInstanceID() +
                " manager=" + (localManager != null ? localManager.GetInstanceID().ToString() : "missing") +
                " scene=" + gameObject.scene.name);
    }

    private void OnDestroy()
    {
        if (persistentOwner == this)
        {
            persistentOwner = null;
            if (LanNetworkSmokeOptions.Current != null)
                Debug.LogWarning("[PAVO_LAN_SMOKE] NETWORK_MANAGER_GUARD_OWNER_DESTROYED id=" + GetInstanceID());
        }
    }
}
