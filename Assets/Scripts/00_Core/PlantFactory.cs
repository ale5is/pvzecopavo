using UnityEngine;

/// <summary>Creates configured plant variants from catalog prefabs and the runtime pool.</summary>
public static class PlantFactory
{
    public static PlantBase Create(GameConf config, PoolManager poolManager, Transform runtimeObjectsRoot, PlantType type)
    {
        if (type == PlantType.Nope || config == null || poolManager == null)
            return null;

        GameObject prefab = PlantCatalog.GetPrefab(config, type);
        if (prefab == null)
        {
            Debug.LogError("[PlantFactory] No prefab configured for plant type: " + type);
            return null;
        }

        GameObject plantObject = poolManager.GetRuntimeObj(prefab);
        if (plantObject == null)
            return null;

        PlantBase component = plantObject.GetComponent<PlantBase>();
        if (component == null)
        {
            Debug.LogError("[PlantFactory] Plant prefab has no PlantBase component: " + prefab.name);
            Object.Destroy(plantObject);
            return null;
        }

        if (type == PlantType.ExplodeNut || type == PlantType.HugeNut || type == PlantType.WallNut)
        {
            WallNut wallNut = component.GetComponent<WallNut>();
            if (wallNut == null)
            {
                Debug.LogError("[PlantFactory] WallNut prefab is missing WallNut component: " + prefab.name);
                Object.Destroy(plantObject);
                return null;
            }
            wallNut.SetType(type);
        }

        if (type == PlantType.Repeater || type == PlantType.RepeaterReverse)
        {
            Repeater repeater = component.GetComponent<Repeater>();
            if (repeater == null)
            {
                Debug.LogError("[PlantFactory] Repeater prefab is missing Repeater component: " + prefab.name);
                Object.Destroy(plantObject);
                return null;
            }
            repeater.SetType(type);
        }

        component.PlacePlayer = null;
        component.transform.SetParent(runtimeObjectsRoot);
        component.SetPlantType(type);
        return component;
    }
}
