using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public sealed class MobileDisplayPolicyTests
{
    public static void RunBatch()
    {
        var tests = new MobileDisplayPolicyTests();
        tests.SixteenByNineKeepsReferenceOrthographicSize();
        tests.UltrawideKeepsFullViewportAndRevealsMoreWorld();
        tests.FourByThreeExpandsVerticalFramingWithoutCropping();
        tests.MobileRenderScaleOptionsMapToExpectedScale(960, 540, 0.5f);
        tests.MobileRenderScaleOptionsMapToExpectedScale(1200, 675, 0.625f);
        tests.MobileRenderScaleOptionsMapToExpectedScale(1440, 810, 0.75f);
        tests.MobileRenderScaleOptionsMapToExpectedScale(1680, 945, 0.875f);
        tests.MobileRenderScaleOptionsMapToExpectedScale(1920, 1080, 1f);
        tests.InvalidScreenDimensionsFallBackToNativeScale();
        tests.MobileOptionsContainFiveUniqueSixteenByNineScales();
        tests.TryApplyUpdatesTheActiveUrpAsset();
        tests.RenderScaleLabelPreservesHalfPercent();
        Debug.Log("[MobileDisplayPolicyTests] PASS: 12 mobile display policy checks.");
    }

    [Test]
    public void SixteenByNineKeepsReferenceOrthographicSize()
    {
        float size = MobileAspectCamera.CalculateOrthographicSize(5f, 16f / 9f, MobileAspectCamera.TargetAspect);

        AssertSize(size, 5f);
    }

    [Test]
    public void UltrawideKeepsFullViewportAndRevealsMoreWorld()
    {
        float size = MobileAspectCamera.CalculateOrthographicSize(5f, 20f / 9f, MobileAspectCamera.TargetAspect);

        // The camera rect remains full-screen; retaining the reference height
        // reveals more horizontal world instead of pillarboxing the display.
        AssertSize(size, 5f);
    }

    [Test]
    public void FourByThreeExpandsVerticalFramingWithoutCropping()
    {
        float expected = 5f * (16f / 9f) / (4f / 3f);
        float size = MobileAspectCamera.CalculateOrthographicSize(5f, 4f / 3f, MobileAspectCamera.TargetAspect);

        AssertSize(size, expected);
    }

    [TestCase(960, 540, 0.5f)]
    [TestCase(1200, 675, 0.625f)]
    [TestCase(1440, 810, 0.75f)]
    [TestCase(1680, 945, 0.875f)]
    [TestCase(1920, 1080, 1f)]
    public void MobileRenderScaleOptionsMapToExpectedScale(int width, int height, float expected)
    {
        Assert.That(MobileDisplayResolution.GetRenderScale(width, height), Is.EqualTo(expected).Within(0.0001f));
    }

    [Test]
    public void InvalidScreenDimensionsFallBackToNativeScale()
    {
        Assert.That(MobileDisplayResolution.GetRenderScale(0, 1080), Is.EqualTo(1f));
        Assert.That(MobileDisplayResolution.GetRenderScale(4000, 2200), Is.EqualTo(1f));
    }

    [Test]
    public void MobileOptionsContainFiveUniqueSixteenByNineScales()
    {
        var options = new System.Collections.Generic.List<Vector2Int>();
        MobileDisplayResolution.AppendOptions(options);
        MobileDisplayResolution.AppendOptions(options);

        Assert.That(options.Count, Is.EqualTo(5));
        foreach (Vector2Int option in options)
            Assert.That(option.x / (float)option.y, Is.EqualTo(16f / 9f).Within(0.0001f));
    }

    [Test]
    public void TryApplyUpdatesTheActiveUrpAsset()
    {
        var pipeline = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        Assert.That(pipeline, Is.Not.Null, "The project must have an active URP asset on Android.");

        float originalScale = pipeline.renderScale;
        try
        {
            Assert.That(MobileDisplayResolution.TryApply(1440, 810, out string error), Is.True, error);
            Assert.That(pipeline.renderScale, Is.EqualTo(0.75f).Within(0.0001f));
        }
        finally
        {
            pipeline.renderScale = originalScale;
        }
    }

    [Test]
    public void RenderScaleLabelPreservesHalfPercent()
    {
        Assert.That(MobileDisplayResolution.FormatLabel(0.625f), Is.EqualTo("62.5%"));
        Assert.That(MobileDisplayResolution.FormatLabel(1f), Is.EqualTo("100%"));
    }

    private static void AssertSize(float actual, float expected)
    {
        Assert.That(actual, Is.EqualTo(expected).Within(0.0001f));
    }
}
