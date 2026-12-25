using System.Numerics;
using System.Text;
using Mantis.Cli;
using Mantis.Game;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public sealed class SurfaceShaderTests
{
    // A minimal valid fragment module. These tests never create a device.
    private const string Wgsl = "@fragment fn main() -> @location(0) vec4f { return vec4f(1.0); }";
    private const string MappedWgsl = "// mapped\n" + Wgsl;
    private static readonly PbrMaterial Copper = new(new(.955f, .637f, .538f, 1), 1, .3f);
    private static readonly Instance[] One = [new(Matrix4x4.Identity, Vector4.One)];

    private static SurfaceShader Shader(params string[] names) => new("copper", names,
        names.Select((_, i) => new Vector4(i + 1, 0, 0, 0)).ToArray(), Wgsl, "void surface(inout Surface s, SurfaceInput i) {}",
        MappedWgsl);

    // A file prepared before surface functions could read SurfaceMaps.
    private static SurfaceShader Unmapped() => new("old", [], [], Wgsl, "void surface(inout Surface s, SurfaceInput i) {}");

    [Fact]
    public void MaterialInstancesShareTheProgramAndNeverMutateEachOther()
    {
        var shader = Shader("patina", "grain");
        var polished = shader.CreateMaterial(Copper);
        var weathered = polished.With("patina", 1);
        Assert.Equal(new Vector4(1, 0, 0, 0), polished["patina"]);
        Assert.Equal(new Vector4(1, 0, 0, 0), weathered["patina"]);
        var flecked = weathered.With("grain", new Vector4(3, .4f, 0, 0));
        Assert.Equal(new Vector4(2, 0, 0, 0), weathered["grain"]);
        Assert.Equal(new Vector4(3, .4f, 0, 0), flecked["grain"]);
        Assert.Same(shader, flecked.Shader);
        Assert.Equal(SurfaceShader.ParameterLimit, polished.Values.Length);
        Assert.Equal(Vector4.Zero, polished.Values[3]);
        Assert.Equal(Copper with { Roughness = .5f }, polished.With(Copper with { Roughness = .5f }).Factors);
        Assert.Throws<KeyNotFoundException>(() => polished.With("Patina", 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => polished.With("patina", float.NaN));
        Assert.Throws<ArgumentOutOfRangeException>(() => shader.CreateMaterial(Copper with { Roughness = 2 }));
    }

    [Theory]
    [InlineData("vec3<f32>, 16", "16 vec3 (192 bytes)")]
    [InlineData("f32, 17", "17 float (68 bytes)")]
    [InlineData("mat2x2<f32>, 5", "5 mat2x2 (80 bytes)")]
    [InlineData("f32, 16", null)]
    public void LargeConstantTablesThatAShaderCopiesAreNamed(string type, string? expected)
    {
        // The second variable is one that a function declares for itself.
        string wgsl = $"fn main_1() {{\n    var indexable_1: array<{type}>;\n    var own: array<vec4<f32>, 64>;\n}}\n";
        Assert.Equal(expected == null ? [] : [expected], ShaderTools.CopiedTables(wgsl));
    }

    [Fact]
    public void VertexFunctionsThatReadDataDrawACopyOfTheInstances()
    {
        const string plain = "@vertex fn main() -> @builtin(position) vec4f { return vec4f(0.0); }";
        const string reads = "// mantisData\n" + plain;
        Mesh Moved(string code)
        {
            var vertex = new SurfaceVertex("g", code, code, code, code, code, code, code);
            var shader = new SurfaceShader("moved", [], [], Wgsl, "void surface(inout Surface s, SurfaceInput i) {}", vertex: vertex);
            return new Mesh(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Shading = shader.CreateMaterial(Copper) };
        }
        Instance[] placed = [new(Matrix4x4.CreateTranslation(1, 2, 3), Vector4.One), new(Matrix4x4.Identity, Vector4.Zero)];
        Vector4[] data = [new(1, 2, 3, 4), new(5, 6, 7, 8)];
        // Only a function that reads the data needs the copy.
        Assert.Same(placed, DataInstances.Of(new Batch(Moved(plain), placed) { Data = data }));
        Assert.Same(placed, DataInstances.Of(new Batch(Moved(reads), placed)));

        var batch = new Batch(Moved(reads), placed) { Data = data };
        var copy = DataInstances.Of(batch, out ulong first);
        var model = copy[0].Model;
        Assert.Equal(new Vector4(1, 2, 3, 4), new Vector4(model.M14, model.M24, model.M34, model.M44));
        Assert.Equal((new Vector3(1, 2, 3), Vector4.Zero), (model.Translation, copy[1].Color));
        Assert.Equal(1, placed[0].Model.M44);
        // The same arrays keep the copy, and a change of the data shows in its revision.
        Assert.Same(copy, DataInstances.Of(batch, out ulong same));
        Assert.Equal(first, same);
        data[1].X = 9;
        InstanceData.MarkChanged(data);
        Assert.Same(copy, DataInstances.Of(batch, out ulong changed));
        Assert.True(changed > first);
        Assert.Equal(9, copy[1].Model.M14);
        // So does a move. Another array of data has a copy of its own.
        var moving = new DynamicInstances(placed);
        var bound = moving.Bind(batch.Mesh) with { Data = data };
        copy = DataInstances.Of(bound, out first);
        moving[0] = new(Matrix4x4.CreateTranslation(4, 0, 0), Vector4.One);
        Assert.Same(copy, DataInstances.Of(bound, out changed));
        Assert.True(changed > first);
        Assert.Equal((4f, 4f), (copy[0].Model.M41, copy[0].Model.M44));
        Assert.NotSame(copy, DataInstances.Of(bound with { Data = [default, default] }));
    }

    [Fact]
    public void MeshesWrappingOneArrayKeepTheirOwnInstances()
    {
        var shader = Shader("patina");
        var source = Geometry.Cube;
        var bare = new Mesh(source.Vertices, source.Indices) { Shading = shader.CreateMaterial(Copper) };
        var green = new Mesh(source.Vertices, source.Indices) { Shading = bare.Shading!.With("patina", 1) };
        Assert.Same(bare.Vertices, green.Vertices);
        // Code that reads Material sees the starting factors of the shaded mesh.
        Assert.Equal(Copper, bare.Material);
        var copy = Geometry.RemoveDegenerateTriangles(new Mesh(source.Vertices, [0, 0, 1, .. source.Indices])
            { Shading = green.Shading });
        Assert.Same(green.Shading, copy.Shading);
    }

    [Fact]
    public void RenderGraphTreatsShadedMeshesAsLitPbr()
    {
        var shaded = new Mesh(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Shading = Shader().CreateMaterial(Copper) };
        var scene = new Scene { Lighting = new Lighting(), HdrExposure = 0 };
        scene.Add(shaded, One);
        RenderGraph.ForScene(scene);

        scene.Lighting = null;
        scene.HdrExposure = null;
        Assert.Throws<ArgumentException>(() => RenderGraph.ForScene(scene));

    }

    [Fact]
    public void ShadedMeshesCanSampleSurfaceMaps()
    {
        var feed = new RenderTexture(16, 8);
        var monitor = new SurfaceMaps(Emissive: new TextureMap(feed.Image), Alpha: AlphaMode.Mask);
        var uv1 = new Vector2[Geometry.Cube.Vertices.Length];
        var scene = new Scene { Lighting = new Lighting() };
        scene.Add(new Mesh(Geometry.Cube.Vertices, Geometry.Cube.Indices)
        {
            Shading = Shader("tint").CreateMaterial(Copper), Maps = monitor, Uv1 = uv1
        }, One);
        scene.Views.Add(CameraView.Look(feed, new CameraPose(new(0, 0, 5), Vector3.Zero, .9f)));
        RenderGraph.ForScene(scene);

        // The shader receives Instance.Color, so the mapped program leaves it out of the base color.
        Assert.Equal(1, (int)monitor.Uniforms(Copper).Region.W);
        Assert.Equal(1 + SurfaceMaps.ShadedInstance, (int)monitor.Uniforms(Copper, shaded: true).Region.W);

        var old = new Scene { Lighting = new Lighting() };
        old.Add(new Mesh(Geometry.Cube.Vertices, Geometry.Cube.Indices)
        {
            Shading = Unmapped().CreateMaterial(Copper), Maps = new SurfaceMaps(), Uv1 = uv1
        }, One);
        Assert.Contains("mantis prepare", Assert.Throws<ArgumentException>(() => RenderGraph.ForScene(old)).Message);

        // Surface maps still need factors without a packed atlas region.
        var packed = new Scene { Lighting = new Lighting() };
        packed.Add(new Mesh(Geometry.Cube.Vertices, Geometry.Cube.Indices)
        {
            Shading = Shader().CreateMaterial(Copper with { Region = new(0, 0, 1, 1) }), Maps = new SurfaceMaps(), Uv1 = uv1
        }, One);
        Assert.Throws<ArgumentException>(() => RenderGraph.ForScene(packed));
    }

    [Fact]
    public void ConstructorRejectsMalformedPreparedCode()
    {
        var defaults = new[] { Vector4.Zero };
        Assert.Throws<ArgumentException>(() => new SurfaceShader("x", ["a"], defaults, "fn other() {}", "g"));
        Assert.Throws<ArgumentException>(() => new SurfaceShader("x", ["Upper"], defaults, Wgsl, "g"));
        Assert.Throws<ArgumentException>(() => new SurfaceShader("x", ["mantisTint"], defaults, Wgsl, "g"));
        Assert.Throws<ArgumentException>(() => new SurfaceShader("x", ["a", "a"], [Vector4.Zero, Vector4.Zero], Wgsl, "g"));
        Assert.Throws<ArgumentException>(() => new SurfaceShader("x", ["a"], [], Wgsl, "g"));
        Assert.Throws<ArgumentException>(() => new SurfaceShader("x", ["a", "b", "c", "d", "e"],
            new Vector4[5], Wgsl, "g"));
        Assert.Throws<ArgumentOutOfRangeException>(() => new SurfaceShader("x", ["a"],
            [new Vector4(float.PositiveInfinity)], Wgsl, "g"));
        Assert.Throws<ArgumentException>(() => new SurfaceShader("x", [], [], Wgsl, "g", "fn other() {}"));
        Assert.Throws<ArgumentException>(() => new SurfaceShader("x", [], [], Wgsl, "g", " "));
    }

    [Fact]
    public void PreparedFilesRoundTripAndLoadThroughTheManifest()
    {
        var shader = Shader("patina", "grain");
        using var file = new MemoryStream();
        shader.Save(file);
        var bytes = file.ToArray();
        using var manifest = new MemoryStream("""{"surfaces":{"copper":"Prepared/a.surface","brass":"Prepared/a.surface"}}"""u8.ToArray());
        var assets = Assets.Load(manifest, _ => new MemoryStream(bytes));
        var loaded = assets.Surface("copper");
        Assert.Same(loaded, assets.Surface("brass"));
        Assert.Equal(shader.Parameters, loaded.Parameters);
        Assert.Equal(new Vector4(2, 0, 0, 0), loaded.Default("grain"));
        Assert.Equal(shader.Wgsl, loaded.Wgsl);
        Assert.Equal(shader.Glsl, loaded.Glsl);
        Assert.True(loaded.HasMappedVariant);
        Assert.Equal(shader.MappedWgsl, loaded.MappedWgsl);
        // Pipelines read the compressed copy.
        Assert.Equal(shader.Wgsl, System.Text.Encoding.UTF8.GetString(loaded.Program.Utf8()));

        // Files prepared before the mapped variant still load and draw without maps.
        using var legacy = new MemoryStream();
        Unmapped().Save(legacy);
        Assert.False(SurfaceShader.Load(new MemoryStream(legacy.ToArray())).HasMappedVariant);
        Assert.Equal(["patina", "grain"], assets.Metadata.Single(a => a.Id == "copper").Parameters);

        using var broken = new MemoryStream("""{"surfaces":{"copper":"Prepared/b.surface"}}"""u8.ToArray());
        var error = Assert.Throws<InvalidDataException>(() =>
            Assets.Load(broken, _ => new MemoryStream("""{"format":"other"}"""u8.ToArray())));
        Assert.Contains("Asset 'copper'", error.Message);
    }

    [Fact]
    public void SourceChecksRunBeforeAnyCompiler()
    {
        const string ok = "void surface(inout Surface s, SurfaceInput i) { s.metallic = 0.; }\n";
        Assert.Equal(ok, ShaderTools.ValidateSource([.. Encoding.UTF8.Preamble, .. Encoding.ASCII.GetBytes(ok)], "a.glsl"));
        Assert.Equal(ok, ShaderTools.ValidateSource(Encoding.ASCII.GetBytes(ok.Replace("\n", "\r\n")), "a.glsl"));
        foreach (string bad in new[] { "", "#version 450\n" + ok, "  #  extension GL_X : enable\n" + ok,
                     "#include \"x\"\n" + ok, ok + "#line 4\n", "void main() {}", ok + "// caf\u00e9" })
            Assert.Throws<InvalidDataException>(() => ShaderTools.ValidateSource(Encoding.UTF8.GetBytes(bad), "a.glsl"));
        Assert.Throws<InvalidDataException>(() => ShaderTools.ValidateSource(new byte[ShaderTools.MaxSourceBytes + 1], "a.glsl"));

        string body = ShaderTools.Body("void surface(inout Surface s, SurfaceInput i) {}", ["patina", "grain"]);
        Assert.StartsWith("#define patina surfaceParameters[0]\n#define grain surfaceParameters[1]\n#line 1 1\n", body);
        Assert.EndsWith("{}\n", body);
        Assert.Contains("camera", ShaderTools.ReservedNames);
        Assert.DoesNotContain("glow", ShaderTools.ReservedNames);
    }

    // A minimal valid vertex module and a vertex function with one module per engine program.
    private const string VertexWgsl = "@vertex fn main() -> @builtin(position) vec4f { return vec4f(0.0); }";

    private static SurfaceVertex Vertex() => new("void vertex(inout Vertex v, VertexInput i) {}",
        "// color\n" + VertexWgsl, "// mapped\n" + VertexWgsl, "// shadow\n" + VertexWgsl,
        "// cutout\n" + VertexWgsl, "// motion\n" + VertexWgsl, "// mapped motion\n" + VertexWgsl,
        "// accumulate\n" + VertexWgsl);

    [Fact]
    public void VertexFunctionsKeepCastersOutOfTheShadowCache()
    {
        Instance[] at = [new(Matrix4x4.Identity, Vector4.One)];
        var plain = new SurfaceShader("still", ["wind"], [Vector4.Zero], Wgsl,
            "void surface(inout Surface s, SurfaceInput i) {}", MappedWgsl);
        var moving = new SurfaceShader("sway", ["wind"], [Vector4.Zero], Wgsl,
            "void surface(inout Surface s, SurfaceInput i) {}", MappedWgsl, Vertex());
        var cube = Geometry.Cube;
        Assert.True(new Batch(new Mesh(cube.Vertices, cube.Indices) { Shading = plain.CreateMaterial(Copper) }, at).StaticShadow);
        // Only a declared motion contract can put a custom vertex program into the extended cache.
        var batch = new Batch(new Mesh(cube.Vertices, cube.Indices) { Shading = moving.CreateMaterial(Copper) }, at);
        Assert.False(batch.StaticShadow);
        Assert.False(Mantis.Graphics.GpuHost.CanCache(batch, true));
        Assert.False(Mantis.Graphics.GpuHost.CanCache(batch with { ShadowMotion = ShadowVertexMotion.Fixed }, false));
        Assert.True(Mantis.Graphics.GpuHost.CanCache(batch with { ShadowMotion = ShadowVertexMotion.Fixed }, true));
        Assert.True(Mantis.Graphics.GpuHost.CanCache(batch with { ShadowMotion = ShadowVertexMotion.Eye }, true));
    }

    [Fact]
    public void VertexFunctionsRoundTripAndStayOptional()
    {
        var vertex = Vertex();
        var shader = new SurfaceShader("sway", ["wind"], [new Vector4(.3f, 2, 0, 0)], Wgsl,
            "void surface(inout Surface s, SurfaceInput i) {}", MappedWgsl, vertex);
        using var file = new MemoryStream();
        shader.Save(file);
        var loaded = SurfaceShader.Load(new MemoryStream(file.ToArray()));
        Assert.NotNull(loaded.Vertex);
        Assert.Equal(vertex.Glsl, loaded.Vertex.Glsl);
        Assert.Equal(vertex.Color, loaded.Vertex.Color);
        Assert.Equal(vertex.Mapped, loaded.Vertex.Mapped);
        Assert.Equal(vertex.Shadow, loaded.Vertex.Shadow);
        Assert.Equal(vertex.Cutout, loaded.Vertex.Cutout);
        Assert.Equal(vertex.Motion, loaded.Vertex.Motion);
        Assert.Equal(vertex.MappedMotion, loaded.Vertex.MappedMotion);
        Assert.Equal(vertex.Accumulate, loaded.Vertex.Accumulate);

        // Without a vertex function the file has no vertex entry, so earlier files load unchanged.
        using var plain = new MemoryStream();
        Shader("patina").Save(plain);
        Assert.DoesNotContain("\"vertex\"", Encoding.UTF8.GetString(plain.ToArray()));
        Assert.Null(SurfaceShader.Load(new MemoryStream(plain.ToArray())).Vertex);

        // A fragment module is not a vertex stage, and every program is required.
        Assert.Throws<ArgumentException>(() => new SurfaceVertex("g", Wgsl, VertexWgsl, VertexWgsl, VertexWgsl, VertexWgsl, VertexWgsl, VertexWgsl));
        Assert.Throws<ArgumentException>(() => new SurfaceVertex("g", VertexWgsl, VertexWgsl, VertexWgsl, VertexWgsl, VertexWgsl, VertexWgsl, " "));
        var partial = Encoding.UTF8.GetString(file.ToArray()).Replace("\"mappedMotion\"", "\"other\"");
        Assert.Throws<InvalidDataException>(() => SurfaceShader.Load(new MemoryStream(Encoding.UTF8.GetBytes(partial))));
    }

    [Fact]
    public void VertexFunctionsBindOnlyTheTexturesTheyName()
    {
        MaterialTextureSlot[] own = [new("cloud", MaterialTextureKind.Volume), new("height", MaterialTextureKind.Data)];
        MaterialTextureSlot[] globals = [new("heat", MaterialTextureKind.Data), new("tint", MaterialTextureKind.Color)];
        Assert.Equal("", AssetPrep.VertexTextures("v.position.y += wind.x; // not height\n", own, globals));
        // The volume stays with the surface function.
        string text = AssetPrep.VertexTextures("textureLod(height, p, 0.) + textureLod(tint, p, 0.) + cloud", own, globals);
        Assert.Contains("binding=2) uniform texture2D mantisVertexTexture1;", text);
        Assert.Contains("#define height sampler2D(mantisVertexTexture1, mantisVertexSampler1)", text);
        Assert.Contains("binding=10) uniform texture2D mantisVertexTexture5;", text);
        Assert.DoesNotContain("cloud", text);
        Assert.DoesNotContain("heat ", text);

        Assert.False(Vertex().ReadsTextures);
        string reads = "@group(0) @binding(2) var t: texture_2d<f32>;\n" + VertexWgsl;
        Assert.True(new SurfaceVertex("g", reads, reads, reads, reads, reads, reads, reads).ReadsTextures);
    }

    [Fact]
    public void VertexSourceChecksRunBeforeAnyCompiler()
    {
        const string ok = "void vertex(inout Vertex v, VertexInput i) { v.position.y += .1; }\n";
        Assert.Equal(ok, ShaderTools.ValidateVertexSource(Encoding.ASCII.GetBytes(ok), "sway.glsl"));
        foreach (string bad in new[] { "", "#version 450\n" + ok, "void surface(inout Surface s, SurfaceInput i) {}",
                     "void vertex(inout Surface v, VertexInput i) {}", ok + "// caf\u00e9" })
            Assert.Throws<InvalidDataException>(() => ShaderTools.ValidateVertexSource(Encoding.UTF8.GetBytes(bad), "sway.glsl"));
        Assert.Contains("model", VertexTemplates.ReservedNames);
        Assert.DoesNotContain("wind", VertexTemplates.ReservedNames);
        Assert.Equal(7, VertexTemplates.Programs.Count);
    }

    [Fact]
    public void UnlitFunctionsRoundTripAndLitFilesKeepTheirBytes()
    {
        var unlit = new SurfaceShader("beam", ["tint"], [Vector4.One], Wgsl, "void unlit(inout Unlit u, SurfaceInput i) {}",
            MappedWgsl, Vertex(), unlit: true);
        using var file = new MemoryStream();
        unlit.Save(file);
        Assert.Contains("\"lighting\": \"unlit\"", Encoding.UTF8.GetString(file.ToArray()));
        var loaded = SurfaceShader.Load(new MemoryStream(file.ToArray()));
        Assert.True(loaded.Unlit);
        Assert.NotNull(loaded.Vertex);

        using var lit = new MemoryStream();
        Shader("patina").Save(lit);
        Assert.DoesNotContain("lighting", Encoding.UTF8.GetString(lit.ToArray()));
        Assert.False(SurfaceShader.Load(new MemoryStream(lit.ToArray())).Unlit);
        var other = Encoding.UTF8.GetString(file.ToArray()).Replace("\"unlit\"", "\"toon\"");
        Assert.Throws<InvalidDataException>(() => SurfaceShader.Load(new MemoryStream(Encoding.UTF8.GetBytes(other))));
    }

    [Fact]
    public void MaterialStateDefaultsKeepThePassAndFollowEveryInstance()
    {
        MaterialState pass = default;
        Assert.True(pass.IsPassDefault && pass.DepthTest && pass.Fog);
        Assert.Equal(MaterialBlend.Mix, pass.BlendIn(RenderPass.Color));
        Assert.True(pass.WritesDepth(RenderPass.Color));
        Assert.False(pass.WritesDepth(RenderPass.Transparent));
        Assert.False(new MaterialState { Blend = MaterialBlend.Add }.WritesDepth(RenderPass.Color));
        Assert.True(new MaterialState { Blend = MaterialBlend.Opaque }.WritesDepth(RenderPass.Color));
        Assert.True(new MaterialState { Blend = MaterialBlend.Add, DepthWrite = true }.WritesDepth(RenderPass.Transparent));
        Assert.False(new MaterialState { Cull = MaterialCull.Back }.IsPassDefault);
        // Fog and order change no pipeline.
        Assert.True(new MaterialState { Fog = false, Order = 3 }.IsPassDefault);

        var glow = new MaterialState { Blend = MaterialBlend.Add, DepthTest = false, Fog = false, Order = 2 };
        var material = Shader("patina").CreateMaterial(Copper, glow);
        Assert.Equal(glow, material.State);
        Assert.Equal(glow, material.With("patina", 1).State);
        Assert.Equal(glow, material.With(Copper with { Roughness = .5f }).State);
        Assert.Equal(default, material.With(default(MaterialState)).State);
        Assert.Throws<ArgumentOutOfRangeException>(() => material.With(new MaterialState { Blend = (MaterialBlend)9 }));
        Assert.Throws<ArgumentOutOfRangeException>(() => material.With(new MaterialState { Cull = (MaterialCull)9 }));
    }

    [Fact]
    public void TransparentOrderComesBeforeDistance()
    {
        var shader = Shader("patina");
        var cube = Geometry.Cube;
        Batch At(float z, int order, string id) => new(new Mesh(cube.Vertices, cube.Indices)
        {
            Shading = shader.CreateMaterial(Copper, new MaterialState { Order = order })
        }, [new(Matrix4x4.CreateTranslation(0, 0, z), Vector4.One)]) { Passes = RenderPass.Transparent, Id = id };
        // Without orders the far batch draws first. A higher order draws after every lower one, however far.
        var batches = new List<Batch> { At(-1, 0, "near"), At(-9, 0, "far"), At(-20, 1, "overlay"), At(-5, -1, "under") };
        Assert.True(TransparentOrder.Sort(batches, Vector3.Zero));
        Assert.Equal(["under", "far", "near", "overlay"], batches.Select(b => b.Id));
        Assert.False(TransparentOrder.Sort(batches, Vector3.Zero));
    }

    [Fact]
    public void UnlitSourceChecksNameTheUnlitSignature()
    {
        const string ok = "void unlit(inout Unlit u, SurfaceInput i) { u.alpha = 1.; }\n";
        Assert.Equal(ok, ShaderTools.ValidateSource(Encoding.ASCII.GetBytes(ok), "beam.glsl", ShaderKind.Unlit));
        var error = Assert.Throws<InvalidDataException>(() => ShaderTools.ValidateSource(
            Encoding.ASCII.GetBytes("void surface(inout Surface s, SurfaceInput i) {}"), "beam.glsl", ShaderKind.Unlit));
        Assert.Contains("void unlit(inout Unlit u, SurfaceInput i)", error.Message);
        Assert.Throws<InvalidDataException>(() => ShaderTools.ValidateSource(Encoding.ASCII.GetBytes(ok), "beam.glsl"));
    }

    [Fact]
    public void ARainMapNeedsCurrentShaderCode()
    {
        Scene With(string wgsl, bool unlit = false)
        {
            var shader = new SurfaceShader("patina", [], [], wgsl, unlit
                ? "void unlit(inout Unlit u, SurfaceInput i) {}" : "void surface(inout Surface s, SurfaceInput i) {}", unlit: unlit);
            var mesh = new Mesh(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Shading = shader.CreateMaterial(Copper) };
            return new()
            {
                Lighting = new Lighting(Matrix4x4.Identity, default, new(0, 1, 0, 1), default, default),
                Weather = new Weather { Rain = 1 }, Batches = { new(mesh, One) }
            };
        }
        // Rain with boxes alone keeps older assets working, and unlit functions stay dry.
        RenderGraph.ForScene(With(Wgsl));
        foreach (var scene in new[] { With("var<private> rainMap: f32; " + Wgsl), With(Wgsl, unlit: true), With(Wgsl) })
        {
            new RainMap(256).Update(scene, wait: true);
            if (scene.Batches[0].Mesh.Shading!.Shader is { Unlit: false, ReadsRainMap: false })
                Assert.Contains("Weather.Map", Assert.Throws<ArgumentException>(() => RenderGraph.ForScene(scene)).Message);
            else RenderGraph.ForScene(scene);
        }
    }

    [Fact]
    public void HazeColorsAndHighlightScalesNeedCurrentShaderCode()
    {
        const string current = "var<private> hazeColors: f32; " + Wgsl;
        Scene With(string wgsl, bool unlit = false, bool fog = true)
        {
            var shader = new SurfaceShader("patina", [], [], wgsl, unlit
                ? "void unlit(inout Unlit u, SurfaceInput i) {}" : "void surface(inout Surface s, SurfaceInput i) {}", unlit: unlit);
            var mesh = new Mesh(Geometry.Cube.Vertices, Geometry.Cube.Indices)
                { Shading = shader.CreateMaterial(Copper, new MaterialState { Fog = fog }) };
            return new()
            {
                Lighting = new Lighting(Matrix4x4.Identity, default, new(0, 1, 0, 1), default, new(.5f, .5f, .5f, .1f)),
                Batches = { new(mesh, One) }
            };
        }
        // Untouched defaults keep older assets working.
        RenderGraph.ForScene(With(Wgsl));
        foreach (bool unlit in new[] { false, true })
        {
            var old = With(Wgsl, unlit);
            old.HazeAway = new(.5f, .5f, .5f);
            Assert.Contains("Scene.HazeAway", Assert.Throws<ArgumentException>(() => RenderGraph.ForScene(old)).Message);
            old.Lighting = old.Lighting!.Value with { Haze = default };
            RenderGraph.ForScene(old);
            var ready = With(current, unlit);
            ready.HazeGlow = Vector3.Zero;
            RenderGraph.ForScene(ready);
        }
        var clear = With(Wgsl, unlit: true, fog: false);
        clear.HazeGlow = Vector3.Zero;
        RenderGraph.ForScene(clear);

        var dull = LocalLight.Point(default, Vector3.One, 2) with { Specular = 0 };
        var lamp = With(Wgsl);
        lamp.LocalLights = [dull with { Specular = 1, Scatter = 0 }];
        RenderGraph.ForScene(lamp);
        lamp.LocalLights = [dull];
        Assert.Contains("LocalLight.Specular", Assert.Throws<ArgumentException>(() => RenderGraph.ForScene(lamp)).Message);
        var effect = With(Wgsl, unlit: true);
        effect.LocalLights = [dull];
        RenderGraph.ForScene(effect);
        var now = With(current);
        now.LocalLights = [dull];
        RenderGraph.ForScene(now);

        foreach (var bad in new[] { new Vector3(-.1f, 0, 0), new Vector3(0, float.NaN, 0), new Vector3(0, 0, float.PositiveInfinity) })
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => RenderGraph.ForScene(new Scene { HazeAway = bad }));
            Assert.Throws<ArgumentOutOfRangeException>(() => RenderGraph.ForScene(new Scene { HazeGlow = bad }));
        }
    }

    [Fact]
    public void TexturesRoundTripBindByKindAndSceneReadsAreDetected()
    {
        MaterialTextureSlot[] slots = [new("ramp", MaterialTextureKind.Data), new("tint", MaterialTextureKind.Color),
            new("cloud", MaterialTextureKind.Volume)];
        const string body = "uniform highp sampler2D ramp;\n#line 1 1\n" +
            "void unlit(inout Unlit u, SurfaceInput i) { u.color = sceneColor(i.screen) * sceneDistance (i.screen); }\n";
        var shader = new SurfaceShader("haze", [], [], Wgsl, body, unlit: true, textures: slots);
        Assert.True(shader.ReadsSceneDepth && shader.ReadsSceneColor);
        Assert.False(Shader("patina").ReadsSceneDepth || Shader("patina").ReadsSceneColor);
        using var file = new MemoryStream();
        shader.Save(file);
        var loaded = SurfaceShader.Load(new MemoryStream(file.ToArray()));
        Assert.Equal(slots, loaded.Textures);
        Assert.True(loaded.ReadsSceneColor);
        // Own textures use the slots surface maps would need.
        Assert.Throws<ArgumentException>(() => new SurfaceShader("haze", [], [], Wgsl, body, MappedWgsl, textures: slots));
        using var plain = new MemoryStream();
        Shader("patina").Save(plain);
        Assert.DoesNotContain("textures", Encoding.UTF8.GetString(plain.ToArray()));

        var image = new TextureMap(Atlas.White);
        var volume = new VolumeTexture(2, 2, 2, new byte[32]);
        var material = shader.CreateMaterial(Copper).With("ramp", image).With("cloud", volume);
        Assert.Same(image, material.Texture("ramp"));
        Assert.Same(volume, material.Texture("cloud"));
        Assert.Null(material.Texture("tint"));
        Assert.Same(image, material.With(new MaterialState { Blend = MaterialBlend.Add }).Texture("ramp"));
        Assert.Throws<ArgumentException>(() => material.With("cloud", image));
        Assert.Throws<ArgumentException>(() => material.With("ramp", volume));
        Assert.Throws<KeyNotFoundException>(() => material.With("missing", image));
        Assert.Throws<ArgumentException>(() => new VolumeTexture(2, 2, 2, new byte[31]));
        Assert.Throws<ArgumentOutOfRangeException>(() => new VolumeTexture(257, 1, 1, new byte[257 * 4]));
        var slices = VolumeTexture.FromSlices(new Atlas(1, 4, new byte[16]), 2);
        Assert.Equal((1, 2, 2), (slices.Width, slices.Height, slices.Depth));
    }

    [Fact]
    public void GlobalsStartAtTheirDefaultsAndLoadFromTheManifest()
    {
        var globals = new MaterialGlobals(["wind", "wet"], [new(1, 0, 0, 0), Vector4.Zero],
            [new("heat", MaterialTextureKind.Data)]);
        Assert.Equal(new Vector4(1, 0, 0, 0), globals["wind"]);
        globals["wet"] = new(.5f, 0, 0, 0);
        Assert.Equal(new Vector4(.5f, 0, 0, 0), globals.Values[1]);
        Assert.Equal(MaterialGlobals.ValueLimit, globals.Values.Length);
        Assert.Throws<KeyNotFoundException>(() => globals["rain"]);
        Assert.Throws<ArgumentOutOfRangeException>(() => globals["wind"] = new(float.NaN, 0, 0, 0));
        var map = new TextureMap(Atlas.White);
        globals.SetTexture("heat", map);
        Assert.Same(map, globals.Texture("heat"));
        Assert.Throws<KeyNotFoundException>(() => globals.SetTexture("wind", map));
        Assert.Throws<ArgumentException>(() => new MaterialGlobals(["wind"], [Vector4.Zero], [new("wind", MaterialTextureKind.Data)]));
        Assert.Throws<ArgumentException>(() => new MaterialGlobals([], [], [new("fog3", MaterialTextureKind.Volume)]));

        var manifest = new MemoryStream(Encoding.UTF8.GetBytes("""{"globals": {"wind": [1, 2], "heat": "color"}}"""));
        var loaded = Assets.Load(manifest, _ => null).CreateGlobals();
        Assert.Equal(["wind"], loaded.Names);
        Assert.Equal(new Vector4(1, 2, 0, 0), loaded["wind"]);
        Assert.Equal([new MaterialTextureSlot("heat", MaterialTextureKind.Color)], loaded.Textures);
        var volume = new MemoryStream(Encoding.UTF8.GetBytes("""{"globals": {"heat": "3d"}}"""));
        Assert.Throws<InvalidDataException>(() => Assets.Load(volume, _ => null));
    }

    [Fact]
    public void InstanceDataMatchesTheInstancesAndOnlyUnlitFunctionsDrawTheSky()
    {
        var shader = Shader("patina");
        var lighting = new Lighting(Lighting.DirectionalShadow(Vector3.Zero, Vector3.UnitY, 8, 1024), new(0, 0, 5, 0),
            new(0, 0, 0, 1), default, default);
        Scene With(Batch batch) => new() { Lighting = lighting, Batches = { batch } };
        var cube = Geometry.Cube;
        var mesh = new Mesh(cube.Vertices, cube.Indices) { Shading = shader.CreateMaterial(Copper) };
        RenderGraph.ForScene(With(new Batch(mesh, One) { Data = [Vector4.One] }));
        var error = Assert.Throws<ArgumentException>(() => RenderGraph.ForScene(With(new Batch(mesh, One) { Data = [] })));
        Assert.Contains("Batch.Data", error.Message);

        var lit = new Mesh(cube.Vertices, cube.Indices) { Surface = Surface.Sky, Shading = shader.CreateMaterial(Copper) };
        Assert.Throws<ArgumentException>(() => RenderGraph.ForScene(With(new Batch(lit, One))));
        var unlit = new SurfaceShader("sky", [], [], Wgsl, "void unlit(inout Unlit u, SurfaceInput i) {}", unlit: true);
        var sky = new Mesh(cube.Vertices, cube.Indices) { Surface = Surface.Sky, Shading = unlit.CreateMaterial(Copper) };
        RenderGraph.ForScene(With(new Batch(sky, One)));

        // A transparent function that reads the camera depth or the opaque world schedules them.
        var reader = new SurfaceShader("fade", [], [], Wgsl,
            "#line 1 1\nvoid unlit(inout Unlit u, SurfaceInput i) { u.alpha = sceneDistance(i.screen); }", unlit: true);
        var fade = new Mesh(cube.Vertices, cube.Indices) { Shading = reader.CreateMaterial(Copper) };
        var plan = RenderGraph.ForScene(With(new Batch(fade, One) { Passes = RenderPass.Transparent }));
        Assert.True(plan.Produces(FrameResource.SceneDepth));
        Assert.False(RenderGraph.ForScene(With(new Batch(fade, One))).Produces(FrameResource.SceneDepth));
    }
}
