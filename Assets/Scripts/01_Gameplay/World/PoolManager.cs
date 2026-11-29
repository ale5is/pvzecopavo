using System.Collections.Generic;
using UnityEngine;

public class PoolManager
{
    private static PoolManager instance;

    private GameObject poolObj;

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
        if (prefab == null)
        {
            Debug.LogWarning("PoolManager.GetObj recibió un prefab nulo.");
            return null;
        }

        GameObject gameObject = null;

        if (poolDataDic.TryGetValue(prefab, out List<GameObject> pooledObjects))
        {
            while (pooledObjects.Count > 0 && gameObject == null)
            {
                gameObject = pooledObjects[0];
                pooledObjects.RemoveAt(0);
            }
        }

        if (gameObject == null)
        {
            gameObject = Object.Instantiate(prefab);
            if (gameObject == null)
                return null;

            gameObject.name = prefab.name;
        }

        gameObject.SetActive(true);
        gameObject.transform.SetParent(null);
        return gameObject;
    }

    public void PushObj(GameObject prefab, GameObject obj)
    {
        if (prefab == null || obj == null)
            return;

        if (poolObj == null)
            poolObj = new GameObject("PoolObj");

        if (!poolDataDic.TryGetValue(prefab, out List<GameObject> pooledObjects))
        {
            pooledObjects = new List<GameObject>();
            poolDataDic.Add(prefab, pooledObjects);
        }

        if (!pooledObjects.Contains(obj))
            pooledObjects.Add(obj);

        Transform container = poolObj.transform.Find(prefab.name);
        if (container == null)
        {
            GameObject containerObject = new GameObject(prefab.name);
            container = containerObject.transform;
            container.SetParent(poolObj.transform, false);
        }

        obj.SetActive(false);
        obj.transform.SetParent(container, false);
    }

    public void ClearPool()
    {
        foreach (KeyValuePair<GameObject, List<GameObject>> item in poolDataDic)
        {
            foreach (GameObject pooledObject in item.Value)
            {
                if (pooledObject != null)
                    Object.Destroy(pooledObject);
            }

            item.Value.Clear();
        }

        poolDataDic.Clear();

        if (poolObj != null)
        {
            Object.Destroy(poolObj);
            poolObj = null;
        }
    }
}
