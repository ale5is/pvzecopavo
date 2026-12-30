using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Moves pooled runtime objects into the scene that owns their active parent.</summary>
public static class PoolSceneParenting
{
    public static void ParentToScene(GameObject instanceObject, Transform activeParent)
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
}
