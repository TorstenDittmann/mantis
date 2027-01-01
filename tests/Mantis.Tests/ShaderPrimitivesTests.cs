using System.Numerics;
using Mantis.Cli;
using Xunit;
using static Mantis.Rendering.ShaderPrimitives;

namespace Mantis.Tests;

public sealed class ShaderPrimitivesTests
{
    [Fact]
    public void BandedLightIntegratesAllTheCutsInOnePixel()
    {
        Vector3 cuts = new(.25f, .5f, .75f);
        Vector4 tones = new(.1f, .3f, 1, .6f);
        Assert.Equal(.1f, BandedDiffuse(-1, cuts, tones));
        Assert.Equal(.3f, BandedDiffuse(.25f, cuts, tones));
        Assert.Equal(.6f, BandedDiffuse(1, cuts, tones));
        Assert.Equal(.2f, BandedDiffuse(.25f, cuts, tones, .1f), 6);
        Assert.Equal(.5f, BandedDiffuse(.5f, cuts, tones, 1), 6);
    }

    [Fact]
    public void WarmCoolUsesBothSidesAndKeepsHdr()
    {
        Assert.Equal(new Vector3(.25f, 0, .55f), WarmCoolTone(-1, Vector3.UnitX));
        Assert.True(Vector3.Distance(new(.525f, .15f, .275f), WarmCoolTone(0, Vector3.UnitX)) < 1e-6f);
        Assert.Equal(new Vector3(.8f, .3f, 0), WarmCoolTone(1, Vector3.UnitX));
        Assert.Equal(new Vector3(3, 3, 2), WarmCoolTone(1, new Vector3(2), Vector4.One));
    }

    [Theory]
    [InlineData(2)]
    [InlineData(5)]
    [InlineData(256)]
    public void StepsAverageEachThresholdAcrossThePixel(int levels)
    {
        Assert.Equal(0, SteppedGradient(-1, levels));
        Assert.Equal(1, SteppedGradient(2, levels));
        Assert.Equal(1f / (levels - 1), SteppedGradient(.5f / (levels - 1), levels));
        foreach (float width in new[] { .03125f, .3f, 1.5f })
            for (int i = -8; i <= 40; i++)
            {
                float value = i / 32f;
                double expected = Enumerable.Range(1, levels - 1)
                    .Average(k => Math.Clamp(.5 + (value - (k - .5) / (levels - 1)) / width, 0, 1));
                Assert.InRange(Math.Abs(expected - SteppedGradient(value, levels, width)), 0, .000001);
            }
    }

    [Fact]
    public void PointAndNarrowPixelDifferAtTheExactStep()
    {
        Assert.Equal(0, SteppedGradient(float.BitDecrement(.5f), 2));
        Assert.Equal(1, SteppedGradient(.5f, 2));
        Assert.Equal(.5f, SteppedGradient(.5f, 2, 1e-9f));
    }

    [Fact]
    public void StripesWrapInBothDirectionsAndFadeToTheirMean()
    {
        Assert.Equal(1, StripeMask(-1));
        Assert.Equal(0, StripeMask(-.5f));
        Assert.Equal(.5f, StripeMask(1, .25f, .125f));
        Assert.Equal(.25f, StripeMask(-.0625f, .25f, .25f));
        Assert.Equal(.75f, StripeMask(.25f, .5f, .375f));
        Assert.Equal(.3f, StripeMask(-1.5f, .3f, .5f));
        Assert.Equal(.3f, StripeMask(.1f, .3f, 20));
        Assert.Equal(0, StripeMask(0, 0, .1f));
        Assert.Equal(1, StripeMask(0, 1, .1f));
    }

    [Fact]
    public void InvalidInputsFailBeforeTheyReachAnImage()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => BandedDiffuse(0, new(.5f), Vector4.One));
        Assert.Throws<ArgumentOutOfRangeException>(() => BandedDiffuse(0, new(.2f, .3f, .4f), new(2)));
        Assert.Throws<ArgumentOutOfRangeException>(() => WarmCoolTone(0, new(float.NaN)));
        Assert.Throws<ArgumentOutOfRangeException>(() => SteppedGradient(0, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => SteppedGradient(0, 257));
        Assert.Throws<ArgumentOutOfRangeException>(() => SteppedGradient(0, 2, -1));
        Assert.Throws<ArgumentOutOfRangeException>(() => StripeMask(0, 1.1f));
        Assert.Throws<ArgumentOutOfRangeException>(() => StripeMask(0, .5f, float.PositiveInfinity));
    }

    [Fact]
    public void OnlyNamedHelpersAreLinkedOnceAndInStableOrder()
    {
        Assert.Empty(VgpuFunctions.For("// vgpuStripeMask(x, y)\n/* vgpuBandedDiffuse() */ float vgpuWarmCoolTone;"));
        string code = VgpuFunctions.For("vgpuSteppedGradient(x, 3) + vgpuStripeMask(y, d) + vgpuStripeMask(z, d)");
        Assert.Contains("Copyright (c) 2025 Vercel, Inc.", code);
        Assert.Contains("float vgpuSteppedGradient(", code);
        Assert.Contains("float vgpuStripeMask(", code);
        Assert.DoesNotContain("vgpuBandedDiffuse", code);
        Assert.Equal(code, VgpuFunctions.For("vgpuStripeMask(y, d) + vgpuSteppedGradient(x, 3)"));
        Assert.Equal(code, VgpuFunctions.For("float vgpuBandedDiffuse(float x) { return vgpuStripeMask(x, .2) + vgpuSteppedGradient(x, 3); }"));
    }

    // Reference values from the double-precision vGPU TypeScript implementations.
    [Fact]
    public void BlackbodyCanSeparateColorFromRadiance()
    {
        AssertClose(new(1.910532f, .811543f, .190710f), BlackbodyColor(2700));
        AssertClose(BlackbodyColor(2700), BlackbodyColor(2700, 2700));
        AssertClose(new(.546604f, .092914f, 0), BlackbodyColor(1600, 1800));
        Assert.True(BlackbodyColor(10000).Z > BlackbodyColor(10000).X);
        Assert.Throws<ArgumentOutOfRangeException>(() => BlackbodyColor(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => BlackbodyColor(3000, float.NaN));
    }

    [Fact]
    public void RoomHitHandlesParallelRaysAndPrefersBackThenSideAtCorners()
    {
        Assert.Equal(new InteriorHit(new(0, .5f, 2), new(0, .5f), 0), InteriorMapping(new(0, .5f), default, 2));
        Vector2 center = new(.5f);
        Assert.Equal(0, InteriorMapping(center, center).Face);
        Assert.Equal(new InteriorHit(new(0, 1, .5f), new(.25f, 1), 1), InteriorMapping(center, new(-1, 1), 2));
        Assert.Equal(2, InteriorMapping(center, Vector2.UnitX).Face);
        Assert.Equal(3, InteriorMapping(center, -Vector2.UnitY).Face);
        Assert.Equal(new InteriorHit(new(.5f, 1, .5f), new(.5f, .25f), 4), InteriorMapping(center, Vector2.UnitY, 2));
        Assert.Throws<ArgumentOutOfRangeException>(() => InteriorMapping(new(-1), default));
        Assert.Throws<ArgumentOutOfRangeException>(() => InteriorMapping(center, default, 0));
    }

    [Fact]
    public void AirySumHandlesWaterMetalAndTotalInternalReflection()
    {
        AssertClose(new(.04f), ThinFilmFresnel(1, 0, 1.33f, 1.5f));
        AssertClose(new(.174739f, .126266f, .082568f), ThinFilmFresnel(.45f, 370, 1.55f, 1.33f));
        AssertClose(new(.948244f, .768230f, .319624f), ThinFilmFresnel(.7f, 220, 1.45f, new(.2f, .4f, .9f), new(3.4f, 2.4f, 1.9f)));
        Assert.Equal(Vector3.One, ThinFilmFresnel(.1f, 350, .8f, 1.33f));
        Assert.Throws<ArgumentOutOfRangeException>(() => ThinFilmFresnel(.2f, -1, 1.4f, 1.5f));
        Assert.Throws<ArgumentOutOfRangeException>(() => ThinFilmFresnel(.2f, 70, 1.4f, 0));
    }

    [Fact]
    public void SeededCurlHasNearZeroDivergenceEvenAcrossCellBoundaries()
    {
        AssertClose(new(-2.144606f, -1.29282f, -1.228244f), CurlNoise(new(-.25f, .5f, 2.75f), .75f, uint.MaxValue));
        Assert.Equal(new Vector3(-1), CurlNoise(Vector3.UnitX));
        foreach (var p in new[] { Vector3.Zero, new Vector3(-1, .3f, .87f), new Vector3(.15f, .25f, -.35f) })
        {
            const float h = .001f;
            float Difference(Vector3 axis) => Vector3.Dot(axis, CurlNoise(p + axis * h) - CurlNoise(p - axis * h)) / (2 * h);
            Assert.InRange(MathF.Abs(Difference(Vector3.UnitX) + Difference(Vector3.UnitY) + Difference(Vector3.UnitZ)), 0, .005f);
        }
        Assert.Throws<ArgumentOutOfRangeException>(() => CurlNoise(default, float.NaN));
    }

    [Fact]
    public void BrushStrokesRunAcrossTheSlopeAndFadeAtTheAxis()
    {
        Vector3 p = new(-.25f, .5f, 2.75f), f = new(5, 2, .25f);
        Assert.True(Vector4.Distance(new(1.222101f, -.916576f, 1.441279f, .04857f), BrushedGrain(p, new Vector2(3, 4), f, 117)) < .00003f);
        Assert.True(Vector4.Distance(new(.306584f, -.613169f, .377212f, -.172817f), BrushedGrain(p, f, 117)) < .00003f);
        Assert.Equal(BrushedGrain(p, Vector2.Zero, f), BrushedGrain(p, Vector2.UnitX, f));
        var center = BrushedGrain(Vector3.UnitZ, f);
        Assert.Equal(0, center.X);
        Assert.Equal(0, center.Y);
        Assert.Throws<ArgumentOutOfRangeException>(() => BrushedGrain(p, new Vector3(-1)));
    }

    [Fact]
    public void NoiseFunctionsShareOneLattice()
    {
        string code = VgpuFunctions.For("vgpuCurlNoise(p, t, seed) + vgpuBrushedGrain(p, f, seed).xyz");
        Assert.Equal(2, code.Split("uint vgpuPcg(").Length);
        Assert.DoesNotContain("vgpuPcg", VgpuFunctions.For("vgpuBlackbodyColor(t)"));
        Assert.Contains("Melissa O'Neill", code);
        Assert.Contains("JournalOfComputerGraphicsTechniques", VgpuFunctions.For("vgpuThinFilmFresnel(c, d, n, m)"));
    }

    [Fact]
    public void DetailMovesTheCutInsteadOfBlendingTwoBands()
    {
        Vector3 low = new(.1f, .3f, .7f), high = new(.1f, .6f, .7f);
        Vector4 levels = new(0, 0, 1, 1);
        Assert.Equal(1, ToneRamp(.4f, .2f, low, levels, high, levels));
        Assert.Equal(0, ToneRamp(.4f, .5f, low, levels, high, levels));
        string code = VgpuFunctions.For("vgpuToneRamp(x,d,a,b,c,e) + vgpuBandedDiffuse(x,a,b)");
        Assert.Equal(3, code.Split("float vgpuBandedDiffuse(").Length);
        Assert.DoesNotContain("vgpuBandedDiffuse", VgpuFunctions.For("float vgpuToneRamp(float x){return x;}"));
    }

    [Fact]
    public void SignedOklabRoundTripsOutsideTheGamut()
    {
        AssertClose(new(.6279554f, .2248631f, .1258463f), OklabFromLinear(Vector3.UnitX));
        Vector3 wide = new(-.4f, -.1f, 1.4f);
        AssertClose(wide, LinearFromOklab(OklabFromLinear(wide)));
        AssertClose(new(.125f), OklabMix(Vector3.Zero, Vector3.One, .5f));
        AssertClose(new(8), OklabMix(Vector3.Zero, Vector3.One, 2));
        var code = VgpuFunctions.For("vgpuOklabMix(a,b,t) + vgpuOklabFromLinear(c)");
        Assert.Equal(2, code.Split("vec3 vgpuOklabFromLinear(").Length);
        Assert.Contains("Ottosson", code);
    }

    [Fact]
    public void HighlightsUseAStableFrameAtThePoleAndNoOpposingLight()
    {
        var y = Vector3.UnitY;
        Assert.Equal(1, StylisedHighlight(y, y, y, y, default, default, default, 0, 0, .1f));
        Assert.Equal(0, StylisedHighlight(y, y, -y, y, default, default, default, 0, 0, .1f));
        Assert.Equal(.5f, StylisedHighlight(y, default, y, y, default, default, default, 0, 0, 0, .1f));
        Assert.Equal(0, StylisedHighlight(y, default, y, y, default, default, new(.4f), 0, 0, .01f));
        Assert.Throws<ArgumentOutOfRangeException>(() => StylisedHighlight(default, y, y, y, default, default, default, 0, 0, .1f));
    }

    [Fact]
    public void SignedResponseSurvivesUntilTheThreshold()
    {
        Assert.Equal(-1, XdogSharpen(.5f, 1, 3));
        Assert.Equal(1, XdogThreshold(.45f, .45f, 8));
        Assert.Equal(.238406f, XdogThreshold(-.125f, 0, 8), 6);
    }

    [Fact]
    public void EveryScaleKeepsAllPreviousInk()
    {
        var map = Mantis.Rendering.TonalArtMap.Build(2);
        var light = map.Light.Prepared!.Fallback;
        var dark = map.Dark.Prepared!.Fallback;
        Assert.Equal(64, light.Width);
        Assert.Equal(light.Data, Mantis.Rendering.TonalArtMap.Build(2).Light.Prepared!.Fallback.Data);
        for (int p = 0; p < light.Bytes; p += 4)
        {
            byte[] ink = [.. light.Data.AsSpan(p, 3), .. dark.Data.AsSpan(p, 3)];
            Assert.True(ink.SequenceEqual(ink.Order()));
        }
        for (int i = 0; i < 3; i++)
        {
            Assert.InRange(light.Level(light.Levels - 1)[i], 35 + i * 35, 44 + i * 36);
            Assert.InRange(dark.Level(dark.Levels - 1)[i], 142 + i * 35, 151 + i * 36);
        }
        Assert.Equal(1, TonalHatching(0, Vector3.One, Vector3.One));
        Assert.Equal(.5f, TonalHatching(1f / 12, Vector3.One, Vector3.One));
        Assert.Equal(.25f, TonalHatching(1, default, new(0, 0, .75f)));
        Assert.Throws<ArgumentOutOfRangeException>(() => Mantis.Rendering.TonalArtMap.Build(6));
    }

    private static void AssertClose(Vector3 expected, Vector3 actual) =>
        Assert.True(Vector3.Distance(expected, actual) < .00003f, $"Expected {expected}, got {actual}");
}
