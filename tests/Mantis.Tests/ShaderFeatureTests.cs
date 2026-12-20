using System.Text;
using System.Text.RegularExpressions;
using Mantis.Graphics;
using Xunit;

namespace Mantis.Tests;

public sealed class ShaderFeatureTests
{
    private static string Embedded(string name)
    {
        using var stream = typeof(GpuHost).Assembly.GetManifestResourceStream($"Mantis.Graphics.Shaders.{name}.wgsl")!;
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }

    private static string Snake(string name) => Regex.Replace(name, "(?<!^)([A-Z])", "_$1").ToUpperInvariant();

    [Theory]
    [InlineData("lit.frag")]
    [InlineData("mapped.frag")]
    public void EveryFeatureConstantMatchesItsFlag(string shader)
    {
        var found = Regex.Matches(Embedded(shader), @"@id\((\d+)\) override NO_([A-Z_]+): bool = false;")
            .ToDictionary(m => int.Parse(m.Groups[1].Value), m => m.Groups[2].Value);
        var flags = Enum.GetValues<UnusedFeatures>().Where(f => f != UnusedFeatures.None).ToArray();
        Assert.Equal(flags.Length, found.Count);
        foreach (var flag in flags)
            Assert.Equal(Snake(flag.ToString()), found[System.Numerics.BitOperations.Log2((uint)flag)]);
    }

    [Fact]
    public void SpecializationTurnsEveryOverrideIntoAConstant()
    {
        byte[] code = Encoding.UTF8.GetBytes(Embedded("mapped.frag"));
        string text = Encoding.UTF8.GetString(
            GpuHost.SpecializeShader(code, UnusedFeatures.Weather | UnusedFeatures.DebugViews));
        Assert.DoesNotContain("override", text);
        Assert.Contains("const NO_WEATHER: bool = true;", text);
        Assert.Contains("const NO_DEBUG_VIEWS: bool = true;", text);
        Assert.Contains("const NO_CASCADES: bool = false;", text);
        // Shaders without feature constants, such as older prepared surfaces, stay as they are.
        byte[] plain = Encoding.UTF8.GetBytes(Embedded("post.frag"));
        Assert.Same(plain, GpuHost.SpecializeShader(plain, UnusedFeatures.Weather));
    }

    [Theory]
    [InlineData("lit.frag")]
    [InlineData("mapped.frag")]
    [InlineData("fog.frag")]
    public void LayeredSunUsesTheExistingTextureSlotForEachTap(string shader)
    {
        var code = Encoding.UTF8.GetBytes(Embedded(shader));
        string layered = Encoding.UTF8.GetString(
            GpuHost.SpecializeShader(code, UnusedFeatures.None, layeredSun: true));
        Assert.Contains("var shadowMapTexture: texture_2d_array<f32>;", layered);
        Assert.Contains("return min(fixedDepth, movingDepth);", layered);
        Assert.Contains("= sampleSunLayers(", layered);
        Assert.DoesNotContain("textureSample(shadowMapTexture,", layered);
        Assert.DoesNotContain("textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2", layered);
        string single = Encoding.UTF8.GetString(GpuHost.SpecializeShader(code, UnusedFeatures.None));
        Assert.Contains("var shadowMapTexture: texture_2d<f32>;", single);
        Assert.DoesNotContain("sampleSunLayers(", single);
    }
}
