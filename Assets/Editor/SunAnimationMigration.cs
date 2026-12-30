using System.Linq;
using UnityEditor;
using UnityEngine;

public static class SunAnimationMigration
{
    private const string SunPrefabPath = "Assets/GameObject/Sun.prefab";

    [MenuItem("Pavo/Apply Sun GLES2 Animation Bridge")]
    public static void Apply()
    {
        GameObject prefab = PrefabUtility.LoadPrefabContents(SunPrefabPath);
        try
        {
            Animator animator = prefab.GetComponentInChildren<Animator>(true);
            if (animator == null)
                throw new System.InvalidOperationException("Sun prefab has no Animator.");

            SpriteRenderer[] parts = animator.GetComponentsInChildren<SpriteRenderer>(true)
                .Where(renderer => renderer != null && renderer.name.StartsWith("SUN"))
                .ToArray();
            if (parts.Length != 3)
                throw new System.InvalidOperationException("Expected SUN1, SUN2 and SUN3; found " + parts.Length + ".");

            foreach (SpriteRenderer part in parts)
            {
                if (part.sharedMaterial == null || part.sharedMaterial.shader == null ||
                    part.sharedMaterial.shader.name != "LitPlantShader2")
                {
                    throw new System.InvalidOperationException(
                        part.name + " does not use the expected LitPlantShader2 radians material.");
                }
            }

            if (animator.GetComponent<Gles2MaterialAnimationBridge>() == null)
                animator.gameObject.AddComponent<Gles2MaterialAnimationBridge>();

            PrefabUtility.SaveAsPrefabAsset(prefab, SunPrefabPath);
            Debug.Log("[SunAnimationMigration] GLES2 material animation bridge applied to the three Sun sprite parts.");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(prefab);
        }
    }
}
