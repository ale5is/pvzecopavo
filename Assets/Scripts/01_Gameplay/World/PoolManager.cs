using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class PoolManager
{
	private static PoolManager instance;

	private GameObject poolObj;

	private readonly HashSet<GameObject> pendingPush = new HashSet<GameObject>();
	private readonly HashSet<GameObject> pooledInstances = new HashSet<GameObject>();
	private readonly Dictionary<GameObject, Transform> poolBuckets = new Dictionary<GameObject, Transform>();

	public Dictionary<GameObject, List<GameObject>> poolDataDic = new Dictionary<GameObject, List<GameObject>>();

	public static PoolManager Instance
	{
		get
		{
			if (instance == null)
				instance = new PoolManager();
			return instance;
		}
	}

	public GameObject GetObj(GameObject prefab)
	{
		return GetObj(prefab, null);
	}

	public GameObject GetRuntimeObj(GameObject prefab)
	{
		Transform runtimeRoot = LVManager.Instance != null ? LVManager.Instance.RuntimeObjectsRoot : null;
		return GetObj(prefab, runtimeRoot);
	}

	public GameObject GetObj(GameObject prefab, Transform activeParent)
	{
		if (prefab == null)
		{
			Debug.LogError("[PoolManager] Cannot get an object from a null prefab.");
			return null;
		}

		GameObject instanceObject = null;
		if (poolDataDic.TryGetValue(prefab, out List<GameObject> pooledObjects))
		{
			if (pooledObjects == null)
			{
				pooledObjects = new List<GameObject>();
				poolDataDic[prefab] = pooledObjects;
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
			ParentToScene(instanceObject, activeParent);
		else
			instanceObject.transform.SetParent(null);
		instanceObject.SetActive(true);
		PerformanceMode.ApplyTo(instanceObject);
		return instanceObject;
	}

	public static GameObject AttachToRuntimeRoot(GameObject runtimeObject)
	{
		if (runtimeObject != null && LVManager.Instance != null)
			ParentToScene(runtimeObject, LVManager.Instance.RuntimeObjectsRoot);
		return runtimeObject;
	}

	public static GameObject AttachToMapRoot(GameObject runtimeObject, MapBase map)
	{
		if (runtimeObject != null && map != null)
			ParentToScene(runtimeObject, map.transform);
		return runtimeObject;
	}

	private static void ParentToScene(GameObject instanceObject, Transform activeParent)
	{
		if (instanceObject == null || activeParent == null)
			return;

		Scene destinationScene = activeParent.gameObject.scene;
		if (destinationScene.IsValid() && destinationScene.isLoaded &&
			instanceObject.scene.IsValid() && instanceObject.scene != destinationScene)
		{
			// MoveGameObjectToScene accepts roots only. A pooled instance is usually
			// still parented beneath PoolObj, so detach while preserving its world pose.
			if (instanceObject.transform.parent != null)
				instanceObject.transform.SetParent(null, true);
			SceneManager.MoveGameObjectToScene(instanceObject, destinationScene);
		}

		if (instanceObject.transform.parent != activeParent)
			instanceObject.transform.SetParent(activeParent, true);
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

			if (!poolDataDic.TryGetValue(prefab, out List<GameObject> pooledObjects) ||
				pooledObjects == null)
			{
				pooledObjects = new List<GameObject>();
				poolDataDic[prefab] = pooledObjects;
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
		foreach (KeyValuePair<GameObject, List<GameObject>> item in poolDataDic)
		{
			if (item.Value == null) continue;
			for (int i = 0; i < item.Value.Count; i++)
			{
				if (item.Value[i] != null)
					Object.Destroy(item.Value[i]);
			}
			item.Value.Clear();
		}

		poolDataDic.Clear();
		pooledInstances.Clear();
		poolBuckets.Clear();
		if (poolObj != null)
		{
			Object.Destroy(poolObj);
			poolObj = null;
		}
	}
}
