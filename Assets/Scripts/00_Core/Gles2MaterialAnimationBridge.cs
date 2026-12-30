using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Copies animated SpriteRenderer material properties from Unity's per-renderer
/// property block into the Sun's unique material instances on Android GLES2.
/// This keeps the existing Animator clips but avoids depending on GLES2's
/// per-renderer material-property override path for the custom vertex shader.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Animator))]
public sealed class Gles2MaterialAnimationBridge : MonoBehaviour
{
    private static readonly int[] AnimatedProperties =
    {
        Shader.PropertyToID("_AngleX"),
        Shader.PropertyToID("_AngleY"),
        Shader.PropertyToID("_ScaleX"),
        Shader.PropertyToID("_ScaleY"),
        Shader.PropertyToID("_Alpha"),
        Shader.PropertyToID("_IsVisible")
    };

    private SpriteRenderer[] spriteRenderers;
    private MaterialPropertyBlock propertyBlock;
    private bool loggedFirstCopy;

    private void Awake()
    {
        if (!ShouldRunOn(SystemInfo.graphicsDeviceType, Application.isMobilePlatform))
        {
            enabled = false;
            return;
        }

        EnsureInitialized();
#if DEVELOPMENT_BUILD
        Debug.Log("[Gles2MaterialAnimationBridge] Active on " + SystemInfo.graphicsDeviceName +
            " (" + SystemInfo.graphicsDeviceVersion + "); sprite parts=" + spriteRenderers.Length + ".");
#endif
    }

    private void LateUpdate()
    {
        CopyAnimatedPropertiesNow();
    }

    public static bool ShouldRunOn(GraphicsDeviceType deviceType, bool isMobilePlatform)
    {
        return isMobilePlatform && deviceType == GraphicsDeviceType.OpenGLES2;
    }

    /// <summary>
    /// Public for deterministic Editor regression tests; runtime calls this in LateUpdate.
    /// </summary>
    public void CopyAnimatedPropertiesNow()
    {
        EnsureInitialized();
        if (spriteRenderers == null || propertyBlock == null)
            return;

        for (int i = 0; i < spriteRenderers.Length; i++)
        {
            SpriteRenderer renderer = spriteRenderers[i];
            if (renderer == null || renderer.sharedMaterial == null)
                continue;

            propertyBlock.Clear();
            renderer.GetPropertyBlock(propertyBlock);
            if (propertyBlock.isEmpty)
                continue;

            Material material = renderer.sharedMaterial;
            for (int propertyIndex = 0; propertyIndex < AnimatedProperties.Length; propertyIndex++)
            {
                int propertyId = AnimatedProperties[propertyIndex];
                if (material.HasProperty(propertyId))
                    material.SetFloat(propertyId, propertyBlock.GetFloat(propertyId));
            }

            renderer.SetPropertyBlock(null);

#if DEVELOPMENT_BUILD
            if (!loggedFirstCopy)
            {
                loggedFirstCopy = true;
                Debug.Log("[Gles2MaterialAnimationBridge] First Animator material-property copy completed for " +
                    renderer.name + "; AngleY=" + material.GetFloat(Shader.PropertyToID("_AngleY")) + ".");
            }
#endif
        }
    }

    private void EnsureInitialized()
    {
        if (spriteRenderers == null)
            spriteRenderers = GetComponentsInChildren<SpriteRenderer>(true);
        if (propertyBlock == null)
            propertyBlock = new MaterialPropertyBlock();
    }
}
