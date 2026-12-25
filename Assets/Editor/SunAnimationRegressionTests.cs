using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public sealed class SunAnimationRegressionTests
{
    private const string SunPrefabPath = "Assets/GameObject/Sun.prefab";
    private const string IdleClipPath = "Assets/AnimationClip/anim_idel.anim";

    public static void RunBatch()
    {
        var tests = new SunAnimationRegressionTests();
        tests.BridgeIsRestrictedToAndroidGles2();
        tests.SunPrefabUsesThreeRadiansShaderPartsAndBridge();
        tests.AnimatorCurvesReachUniqueMaterialsThroughBridge();
        Debug.Log("[SunAnimationRegressionTests] PASS: 3 Sun animation regression checks.");
    }

    [Test]
    public void BridgeIsRestrictedToAndroidGles2()
    {
        Assert.That(Gles2MaterialAnimationBridge.ShouldRunOn(GraphicsDeviceType.OpenGLES2, true), Is.True);
        Assert.That(Gles2MaterialAnimationBridge.ShouldRunOn(GraphicsDeviceType.OpenGLES3, true), Is.False);
        Assert.That(Gles2MaterialAnimationBridge.ShouldRunOn(GraphicsDeviceType.OpenGLES2, false), Is.False);
    }

    [Test]
    public void SunPrefabUsesThreeRadiansShaderPartsAndBridge()
    {
        GameObject prefab = PrefabUtility.LoadPrefabContents(SunPrefabPath);
        try
        {
            Animator animator = prefab.GetComponentInChildren<Animator>(true);
            Assert.That(animator, Is.Not.Null);
            Assert.That(animator.GetComponent<Gles2MaterialAnimationBridge>(), Is.Not.Null);

            SpriteRenderer[] parts = animator.GetComponentsInChildren<SpriteRenderer>(true)
                .Where(renderer => renderer != null && renderer.name.StartsWith("SUN"))
                .OrderBy(renderer => renderer.name)
                .ToArray();
            Assert.That(parts.Length, Is.EqualTo(3));
            foreach (SpriteRenderer part in parts)
            {
                Assert.That(part.sharedMaterial, Is.Not.Null);
                Assert.That(part.sharedMaterial.shader.name, Is.EqualTo("LitPlantShader2"));
                Assert.That(part.sharedMaterial.HasProperty("_AngleX"), Is.True);
                Assert.That(part.sharedMaterial.HasProperty("_AngleY"), Is.True);
            }
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(prefab);
        }
    }

    [Test]
    public void AnimatorCurvesReachUniqueMaterialsThroughBridge()
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(SunPrefabPath);
        AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(IdleClipPath);
        Assert.That(prefab, Is.Not.Null);
        Assert.That(clip, Is.Not.Null);

        GameObject instance = PrefabUtility.InstantiatePrefab(prefab) as GameObject;
        Assert.That(instance, Is.Not.Null);
        try
        {
            Animator animator = instance.GetComponentInChildren<Animator>(true);
            Gles2MaterialAnimationBridge bridge = animator.GetComponent<Gles2MaterialAnimationBridge>();
            SpriteRenderer[] parts = animator.GetComponentsInChildren<SpriteRenderer>(true)
                .Where(renderer => renderer != null && renderer.name.StartsWith("SUN"))
                .OrderBy(renderer => renderer.name)
                .ToArray();

            // Match UniqueMaterialController.Awake: one material instance per part.
            foreach (SpriteRenderer part in parts)
                part.sharedMaterial = new Material(part.sharedMaterial);

            animator.Play(0, 0, 0.1f);
            animator.Update(0.01f);
            bridge.CopyAnimatedPropertiesNow();
            float sun2AtStart = parts.First(part => part.name == "SUN2").sharedMaterial.GetFloat("_AngleY");
            float sun3AtStart = parts.First(part => part.name == "SUN3").sharedMaterial.GetFloat("_AngleY");

            animator.Play(0, 0, 0.75f);
            animator.Update(0.01f);
            bridge.CopyAnimatedPropertiesNow();
            float sun2AtEnd = parts.First(part => part.name == "SUN2").sharedMaterial.GetFloat("_AngleY");
            float sun3AtEnd = parts.First(part => part.name == "SUN3").sharedMaterial.GetFloat("_AngleY");

            Assert.That(sun2AtEnd, Is.Not.EqualTo(sun2AtStart));
            Assert.That(sun3AtEnd, Is.Not.EqualTo(sun3AtStart));
            Assert.That(parts.First(part => part.name == "SUN1").sharedMaterial.GetFloat("_AngleY"), Is.EqualTo(0f).Within(0.0001f));

            foreach (SpriteRenderer part in parts)
            {
                var block = new MaterialPropertyBlock();
                part.GetPropertyBlock(block);
                Assert.That(block.isEmpty, Is.True, part.name + " retained an animated property block.");
            }
        }
        finally
        {
            Object.DestroyImmediate(instance);
        }
    }
}
