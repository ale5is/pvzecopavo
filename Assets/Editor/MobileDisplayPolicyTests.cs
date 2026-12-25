using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public sealed class MobileDisplayPolicyTests
{
    public static void RunBatch()
    {
        var tests = new MobileDisplayPolicyTests();
        tests.SixteenByNineUsesTheWholeViewport();
        tests.UltrawideScreenIsPillarboxedInsteadOfRevealingMoreWorld();
        tests.FourByThreeScreenIsLetterboxed();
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
    public void SixteenByNineUsesTheWholeViewport()
    {
        Rect rect = MobileAspectCamera.CalculateViewportRect(16f / 9f, MobileAspectCamera.TargetAspect);

        AssertRect(rect, 0f, 0f, 1f, 1f);
    }

    [Test]
    public void UltrawideScreenIsPillarboxedInsteadOfRevealingMoreWorld()
    {
        Rect rect = MobileAspectCamera.CalculateViewportRect(20f / 9f, MobileAspectCamera.TargetAspect);

        AssertRect(rect, 0.1f, 0f, 0.8f, 1f);
    }

    [Test]
    public void FourByThreeScreenIsLetterboxed()
    {
        Rect rect = MobileAspectCamera.CalculateViewportRect(4f / 3f, MobileAspectCamera.TargetAspect);

        AssertRect(rect, 0f, 0.125f, 1f, 0.75f);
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

    private static void AssertRect(Rect actual, float x, float y, float width, float height)
    {
        Assert.That(actual.x, Is.EqualTo(x).Within(0.0001f));
        Assert.That(actual.y, Is.EqualTo(y).Within(0.0001f));
        Assert.That(actual.width, Is.EqualTo(width).Within(0.0001f));
        Assert.That(actual.height, Is.EqualTo(height).Within(0.0001f));
    }
}
