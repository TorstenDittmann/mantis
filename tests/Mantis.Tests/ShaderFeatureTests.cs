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
    [InlineData("lit", "custom", "legacy", "motion")]
    [InlineData("mapped", "custommapped", "legacymapped", "motionmapped")]
    public void PerDrawConstantsUseTheSharedUniformOnlyInNewPrograms(string lit, string custom, string legacy, string motion)
    {
        var fragment = Embedded(lit + ".frag");
        Assert.Contains("struct MantisDraw {", fragment);
        Assert.Contains("@group(1) @binding(0)", fragment);
        Assert.Contains("rasterProjection: mat4x4<f32>", Embedded(motion + ".vert"));
        foreach (int slot in new[] { 5, 6, 8, 9, 11, 12, 13 })
        {
            string field = $"@location({slot}) @interpolate(flat)";
            Assert.DoesNotContain(field, Embedded(lit + ".vert"));
            Assert.DoesNotContain(field, Embedded(custom + ".vert"));
            Assert.Contains(field, Embedded(legacy + ".vert"));
        }
    }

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

    // Windows checkouts can have the other line ends.
    [Theory]
    [InlineData("\n")]
    [InlineData("\r\n")]
    public void EveryProgramOfAResidentPageCanDissolve(string end)
    {
        string Embedded(string name) => ShaderFeatureTests.Embedded(name).ReplaceLineEndings(end);
        foreach (var (name, inputs) in new[]
        {
            ("lit", 1), ("mapped", 1), ("custom", 1), ("custommapped", 1), ("litbaked", 1), ("scene", 1), ("shadow", 1),
            ("cutout", 1), ("impostor", 1), ("impostordepth", 1), ("mappedbaked", 1), ("custombaked", 1),
            ("custommappedbaked", 1), ("motion", 2), ("motionmapped", 2), ("impostormotion", 2),
        })
        {
            string code = GpuHost.DissolveVertex(Embedded(name + ".vert"));
            Assert.True(Regex.Count(code, @"= vec4<f32>\((?:previousModel|model)[012]_\.xyz, 0f\);") == 3 * inputs, name);
            Assert.True(Regex.Count(code, @"@location\(13\) @interpolate\(flat\)") == 1, name);
            Assert.Contains(", vec3<f32>(model0_.w, model1_.w, model2_.w));", code);
        }
        foreach (string name in new[]
            { "lit", "mapped", "scene", "shadow", "cutout", "impostor", "impostordepth", "motion", "motionmapped", "impostormotion" })
        {
            string code = GpuHost.DissolveFragment(Embedded(name + ".frag"));
            Assert.Matches(@"fn main\(.*@location\(13\).*\{\r?\n    mantisDissolve\(\w+\.xy, mantisPart\);", code);
        }
        // Surfaces that were prepared for an early engine fill the slot.
        Assert.Throws<InvalidOperationException>(() => GpuHost.DissolveVertex(Embedded("legacy.vert")));
    }

    // An iPhone has no slot 15. See FitVaryings.
    [Fact]
    public void EveryProgramFitsTheVaryingsOfAnIPhone()
    {
        string[] names = [.. typeof(GpuHost).Assembly.GetManifestResourceNames()
            .Where(name => name.EndsWith(".wgsl", StringComparison.Ordinal) && !name.Contains(".legacy", StringComparison.Ordinal))];
        Assert.True(names.Length > 60);
        int moved = 0;
        foreach (string name in names)
        {
            using var reader = new StreamReader(typeof(GpuHost).Assembly.GetManifestResourceStream(name)!);
            string code = reader.ReadToEnd(), fitted = GpuHost.FitVaryings(code);
            if (fitted != code) moved++;
            var output = Regex.Match(fitted, @"struct VertexOutput \{(.*?)\n\}", RegexOptions.Singleline);
            var slots = Regex.Matches(output.Value, @"@location\((\d+)\)").Select(match => int.Parse(match.Groups[1].Value)).ToArray();
            Assert.True(slots.All(slot => slot < 15), name);
            Assert.True(slots.Distinct().Count() == slots.Length, name);
        }
        Assert.Equal(4, moved);
        Assert.Throws<InvalidOperationException>(() => GpuHost.FitVaryings(Embedded("legacy.vert")));
    }

    // Both stages of a card read one block, and the depth program skips what the color program reads before its numbers.
    [Theory]
    [InlineData("impostor")]
    [InlineData("impostordepth")]
    [InlineData("impostormotion")]
    public void StagesOfACardFindItsNumbersInTheSamePlace(string program)
    {
        int vertex = VectorsBefore("impostorCenter", Embedded(program + ".vert"));
        Assert.True(vertex > 8);
        Assert.Equal(vertex, VectorsBefore("impostorCenter", Embedded(program + ".frag")));

        static int VectorsBefore(string field, string code)
        {
            var block = Regex.Match(code, @"struct \w+ \{([^}]*?)\b" + field + ":");
            Assert.True(block.Success);
            return Regex.Matches(block.Groups[1].Value, @": (mat4x4<f32>|vec4<f32>|array<vec4<f32>, (\d+)>),")
                .Sum(m => m.Groups[2].Success ? int.Parse(m.Groups[2].Value) : m.Groups[1].Value[0] == 'm' ? 4 : 1);
        }
    }
}
