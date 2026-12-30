using System.Collections.Generic;
using UnityEngine;

/// <summary>Owns prefab-keyed pooled instances and their activation lifecycle.</summary>
public sealed class PoolRegistry
{
    private GameObject poolObj;
    private readonly HashSet<GameObject> pendingPush = new HashSet<GameObject>();
    private readonly HashSet<GameObject> pooledInstances = new HashSet<GameObject>();
    private readonly Dictionary<GameObject, Transform> poolBuckets = new Dictionary<GameObject, Transform>();

    public Dictionary<GameObject, List<GameObject>> PoolData { get; } =
        new Dictionary<GameObject, List<GameObject>>();

    public GameObject GetObj(GameObject prefab, Transform activeParent = null)
    {
        if (prefab == null)
        {
            Debug.LogError("[PoolManager] Cannot get an object from a null prefab.");
            return null;
        }

        GameObject instanceObject = null;
        if (PoolData.TryGetValue(prefab, out List<GameObject> pooledObjects))
        {
            if (pooledObjects == null)
            {
                pooledObjects = new List<GameObject>();
                PoolData[prefab] = pooledObjects;
            }

            while (pooledObjects.Count > 0 && instanceObject == null)
            {
                int lastIndex = pooledObjects.Count - 1;
                instanceObject = pooledObjects[lastIndex];
                pooledObjects.RemoveAt(lastIndex);
                pooledInstances.Remove(instanceObject);
            }
        }

        if (instanceObject == null)
        {
            instanceObject = Object.Instantiate(prefab);
            if (instanceObject == null)
            {
                Debug.LogError("[PoolManager] Failed to instantiate prefab: " + prefab.name);
                return null;
            }
            instanceObject.name = prefab.name;
        }

        // Never expose the hidden pool bucket to OnEnable. Runtime effects are
        // moved into the owning scene and attached before activation.
        if (activeParent != null)
            PoolSceneParenting.ParentToScene(instanceObject, activeParent);
        else
            instanceObject.transform.SetParent(null);
        instanceObject.SetActive(true);
        PerformanceMode.ApplyTo(instanceObject);
        return instanceObject;
    }

    public void PushObj(GameObject prefab, GameObject obj)
    {
        if (prefab == null || obj == null)
        {
            Debug.LogWarning("[PoolManager] Ignored an attempt to return a null prefab or object to the pool.");
            return;
        }

        if (pendingPush.Contains(obj) || pooledInstances.Contains(obj))
            return;

        pendingPush.Add(obj);
        try
        {
            // Keep the object out of the pool registry while OnDisable runs.
            // A re-entrant PushObj for the same instance is rejected by pendingPush.
            obj.SetActive(false);
            if (obj == null)
                return;

            if (poolObj == null)
                poolObj = new GameObject("PoolObj");

            if (!PoolData.TryGetValue(prefab, out List<GameObject> pooledObjects) ||
                pooledObjects == null)
            {
                pooledObjects = new List<GameObject>();
                PoolData[prefab] = pooledObjects;
            }

            if (!poolBuckets.TryGetValue(prefab, out Transform bucket) || bucket == null)
            {
                bucket = poolObj.transform.Find(prefab.name);
                if (bucket == null)
                {
                    GameObject bucketObject = new GameObject(prefab.name);
                    bucket = bucketObject.transform;
                    bucket.SetParent(poolObj.transform, false);
                }
                poolBuckets[prefab] = bucket;
            }

            obj.transform.SetParent(bucket, false);
            if (pooledInstances.Add(obj))
                pooledObjects.Add(obj);
        }
        finally
        {
            pendingPush.Remove(obj);
        }
    }

    public void ClearPool()
    {
        foreach (KeyValuePair<GameObject, List<GameObject>> item in PoolData)
        {
            if (item.Value == null) continue;
            for (int i = 0; i < item.Value.Count; i++)
            {
                if (item.Value[i] != null)
                {
                    if (Application.isPlaying)
                        Object.Destroy(item.Value[i]);
                    else
                        Object.DestroyImmediate(item.Value[i]);
                }
            }
            item.Value.Clear();
        }

        PoolData.Clear();
        pooledInstances.Clear();
        poolBuckets.Clear();
        if (poolObj != null)
        {
            if (Application.isPlaying)
                Object.Destroy(poolObj);
            else
                Object.DestroyImmediate(poolObj);
            poolObj = null;
        }
    }
}
