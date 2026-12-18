using System.Numerics;
using System.Text;
using Mantis.Cli;
using Mantis.Game;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public sealed class ScreenShaderTests
{
    // A minimal valid header. These tests never create a device.
    private static readonly byte[] Spirv = [0x03, 0x02, 0x23, 0x07, 0, 0, 1, 0, 0, 0, 0, 0, 1, 0, 0, 0, 0, 0, 0, 0];

    private static ScreenShader Shader(params string[] names) => new("crt", names,
        names.Select((_, i) => new Vector4(i + 1, 0, 0, 0)).ToArray(), Spirv, "fragment main0",
        "void screen(inout vec3 color, ScreenInput i) {}");

    [Fact]
    public void EffectsAreImmutableAndCarryEightParameters()
    {
        var shader = Shader("grade", "brightness");
        var effect = shader.CreateEffect();
        var brighter = effect.With("brightness", 1.4f);
        Assert.Equal(new Vector4(2, 0, 0, 0), effect["brightness"]);
        Assert.Equal(new Vector4(1.4f, 0, 0, 0), brighter["brightness"]);
        Assert.Equal(new Vector4(1, 0, 0, 0), brighter["grade"]);
        Assert.Same(shader, brighter.Shader);
        Assert.Equal(ScreenShader.ParameterLimit, effect.Values.Length);
        Assert.Equal(Vector4.Zero, effect.Values[7]);
        Assert.Throws<KeyNotFoundException>(() => effect.With("Brightness", 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => effect.With("grade", float.NaN));
        Assert.Throws<ArgumentException>(() => new ScreenShader("x", Enumerable.Range(0, 9).Select(i => $"p{i}").ToArray(),
            new Vector4[9], Spirv, "m", "g"));
        Assert.Throws<ArgumentException>(() => new ScreenShader("x", ["a"], [Vector4.Zero], [1, 2, 3, 4], "m", "g"));
    }

    [Fact]
    public void PreparedFilesRoundTripAndLoadThroughTheManifest()
    {
        var shader = Shader("grade", "grain");
        using var file = new MemoryStream();
        shader.Save(file);
        var bytes = file.ToArray();
        Assert.Contains("mantis.screen/1", Encoding.UTF8.GetString(bytes));
        using var manifest = new MemoryStream("""{"screens":{"crt":"Prepared/a.screen","cctv":"Prepared/a.screen"}}"""u8.ToArray());
        var assets = Assets.Load(manifest, _ => new MemoryStream(bytes));
        var loaded = assets.Screen("crt");
        Assert.Same(loaded, assets.Screen("cctv"));
        Assert.Equal(shader.Parameters, loaded.Parameters);
        Assert.Equal(new Vector4(2, 0, 0, 0), loaded.Default("grain"));
        Assert.Equal(shader.Spirv.ToArray(), loaded.Spirv.ToArray());
        Assert.Equal(shader.Glsl, loaded.Glsl);
        Assert.Equal(["grade", "grain"], assets.Metadata.Single(a => a.Id == "crt").Parameters);

        // A surface file is not a screen file.
        using var surface = new MemoryStream();
        new SurfaceShader("copper", [], [], Spirv, "m", "g").Save(surface);
        using var wrong = new MemoryStream("""{"screens":{"crt":"Prepared/b.screen"}}"""u8.ToArray());
        var error = Assert.Throws<InvalidDataException>(() => Assets.Load(wrong, _ => new MemoryStream(surface.ToArray())));
        Assert.Contains("Asset 'crt'", error.Message);
    }

    [Fact]
    public void LensRowsFollowTheOutputHeight()
    {
        var rows = new Lens { Rows = 360 };
        Assert.Equal(3, rows.BlockSize(1080));
        Assert.Equal(2, rows.BlockSize(720));
        Assert.Equal(1, rows.BlockSize(200));
        Assert.Equal(-360, rows.Uniforms.X);
        Assert.Equal(4, new Lens(4).BlockSize(1080));
        Assert.Equal(4, new Lens(4).Uniforms.X);

        var scene = new Scene { Lens = new Lens { Rows = 360, Screen = Shader().CreateEffect(), Time = 2.5f } };
        Assert.True(RenderGraph.ForScene(scene).Has(FrameStage.PostProcess));
        foreach (var bad in new[] { new Lens(3) { Rows = 360 }, new Lens { Rows = -1 }, new Lens { Rows = Lens.MaxRows + 1 },
                     new Lens { Time = float.NaN } })
        {
            scene.Lens = bad;
            Assert.ThrowsAny<ArgumentException>(() => RenderGraph.ForScene(scene));
        }
    }

    [Fact]
    public void SourceChecksUseTheScreenTemplate()
    {
        const string ok = "void screen(inout vec3 color, ScreenInput i) { color *= 2.; }\n";
        Assert.Equal(ok, ShaderTools.ValidateSource(Encoding.ASCII.GetBytes(ok), "crt.glsl", ShaderKind.Screen));
        var error = Assert.Throws<InvalidDataException>(() => ShaderTools.ValidateSource(
            Encoding.ASCII.GetBytes("void surface(inout Surface s, SurfaceInput i) {}"), "crt.glsl", ShaderKind.Screen));
        Assert.Contains("void screen(inout vec3 color, ScreenInput i)", error.Message);
        Assert.Throws<InvalidDataException>(() => ShaderTools.ValidateSource(
            Encoding.ASCII.GetBytes("#version 450\n" + ok), "crt.glsl", ShaderKind.Screen));

        string body = ShaderTools.Body(ok, ["grade", "grain"], ShaderKind.Screen);
        Assert.StartsWith("#define grade screenParameters[0]\n#define grain screenParameters[1]\n#line 1 1\n", body);
        Assert.Contains("lens", ShaderKind.Screen.ReservedNames);
        Assert.Contains("screenColor", ShaderKind.Screen.ReservedNames);
        Assert.DoesNotContain("brightness", ShaderKind.Screen.ReservedNames);
        Assert.NotEqual(ShaderKind.Surface.TemplateDigest, ShaderKind.Screen.TemplateDigest);
    }
}
