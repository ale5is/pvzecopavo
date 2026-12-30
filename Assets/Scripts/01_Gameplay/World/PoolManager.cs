using System.Collections.Generic;
using UnityEngine;

public class PoolManager
{
	private static PoolManager instance;
    private readonly PoolRegistry poolRegistry;

    // Compatibility surface used by existing gameplay and Editor smoke tests.
    public Dictionary<GameObject, List<GameObject>> poolDataDic;

    public PoolManager()
    {
        poolRegistry = new PoolRegistry();
        poolDataDic = poolRegistry.PoolData;
    }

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
		return poolRegistry.GetObj(prefab, activeParent);
	}

	public static GameObject AttachToRuntimeRoot(GameObject runtimeObject)
	{
		if (runtimeObject != null && LVManager.Instance != null)
			PoolSceneParenting.ParentToScene(runtimeObject, LVManager.Instance.RuntimeObjectsRoot);
		return runtimeObject;
	}

	public static GameObject AttachToMapRoot(GameObject runtimeObject, MapBase map)
	{
		if (runtimeObject != null && map != null)
			PoolSceneParenting.ParentToScene(runtimeObject, map.transform);
		return runtimeObject;
	}

	public void PushObj(GameObject prefab, GameObject obj)
	{
		poolRegistry.PushObj(prefab, obj);
	}

	public void ClearPool()
	{
		poolRegistry.ClearPool();
	}
}
