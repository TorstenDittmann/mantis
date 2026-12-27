using System.Numerics;
using System.Text;
using Mantis.Cli;
using Mantis.Game;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public sealed class ScreenShaderTests
{
    // A minimal valid fragment module. These tests never create a device.
    private const string Wgsl = "@fragment fn main() -> @location(0) vec4f { return vec4f(1.0); }";

    private static ScreenShader Shader(params string[] names) => new("crt", names,
        names.Select((_, i) => new Vector4(i + 1, 0, 0, 0)).ToArray(), Wgsl,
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
            new Vector4[9], Wgsl, "g"));
        Assert.Throws<ArgumentException>(() => new ScreenShader("x", ["a"], [Vector4.Zero], "fn other() {}", "g"));
    }

    [Theory]
    [InlineData("void screen(inout vec3 color, ScreenInput i) { color = screenColor(i.uv); }", true)]
    [InlineData("void screen(inout vec3 color, ScreenInput i) { color *= .5; }", false)]
    [InlineData("void screen(inout vec3 color, ScreenInput i) { color = screenColor(i.uv) + mantisGrade(vec3(1.), i.uv); }", false)]
    public void OnlyFunctionsThatReadFinishedNeighborsGetThePictureGradedOnce(string glsl, bool reads) =>
        Assert.Equal(reads, new ScreenShader("x", [], [], Wgsl, glsl).ReadsPicture);

    [Fact]
    public void EffectsCarryTexturesThatSurviveThePreparedFile()
    {
        var shader = new ScreenShader("dirt", ["amount"], [Vector4.One], Wgsl, "g",
            [new("smudge", MaterialTextureKind.Color), new("lut", MaterialTextureKind.Volume)]);
        using var file = new MemoryStream();
        shader.Save(file);
        file.Position = 0;
        var loaded = ScreenShader.Load(file);
        Assert.Equal(shader.Textures, loaded.Textures);

        var plain = loaded.CreateEffect();
        var feed = new RenderTexture(8, 8);
        var smudge = new TextureMap(feed.Image);
        var effect = plain.With("smudge", smudge).With("lut", VolumeTexture.White).With("amount", .5f);
        Assert.Null(plain.Texture("smudge"));
        Assert.Same(smudge, effect.Texture("smudge"));
        Assert.Same(VolumeTexture.White, effect.TextureAt(1));
        Assert.Null(effect.With("smudge", (TextureMap?)null).Texture("smudge"));
        Assert.Throws<ArgumentException>(() => plain.With("lut", smudge));
        Assert.Throws<ArgumentException>(() => plain.With("smudge", VolumeTexture.White));
        Assert.Throws<KeyNotFoundException>(() => plain.With("amount", smudge));

        // A view cannot read the texture it is drawing.
        var view = CameraView.Look(feed, new CameraPose(Vector3.UnitZ, Vector3.Zero, 1)) with { Lens = new Lens { Screen = effect } };
        Assert.Throws<ArgumentException>(view.Validate);
        (view with { Target = new RenderTexture(8, 8) }).Validate();

        MaterialTextureSlot Slot(string name) => new(name, MaterialTextureKind.Data);
        ScreenShader With(params MaterialTextureSlot[] slots) => new("x", ["amount"], [Vector4.One], Wgsl, "g", slots);
        Assert.Throws<ArgumentException>(() => With(Slot("amount")));
        Assert.Throws<ArgumentException>(() => With(Slot("a"), Slot("a")));
        Assert.Throws<ArgumentException>(() => With([.. "abcde".Select(c => Slot($"{c}"))]));
    }

    [Fact]
    public void PreparedFilesRoundTripAndLoadThroughTheManifest()
    {
        var shader = Shader("grade", "grain");
        using var file = new MemoryStream();
        shader.Save(file);
        var bytes = file.ToArray();
        Assert.Contains("mantis.screen/2", Encoding.UTF8.GetString(bytes));
        using var manifest = new MemoryStream("""{"screens":{"crt":"Prepared/a.screen","cctv":"Prepared/a.screen"}}"""u8.ToArray());
        var assets = Assets.Load(manifest, _ => new MemoryStream(bytes));
        var loaded = assets.Screen("crt");
        Assert.Same(loaded, assets.Screen("cctv"));
        Assert.Equal(shader.Parameters, loaded.Parameters);
        Assert.Equal(new Vector4(2, 0, 0, 0), loaded.Default("grain"));
        Assert.Equal(shader.Wgsl, loaded.Wgsl);
        Assert.Equal(shader.Glsl, loaded.Glsl);
        Assert.Equal(["grade", "grain"], assets.Metadata.Single(a => a.Id == "crt").Parameters);

        // A surface file is not a screen file.
        using var surface = new MemoryStream();
        new SurfaceShader("copper", [], [], Wgsl, "g").Save(surface);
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
