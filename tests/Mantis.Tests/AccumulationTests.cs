using System.Numerics;
using System.Text;
using Mantis.Cli;
using Mantis.Game;
using Mantis.Rendering;
using Xunit;
using Stage = Mantis.Rendering.FrameStage;

namespace Mantis.Tests;

public sealed class AccumulationTests
{
    // A minimal valid fragment module. These tests never create a device.
    private const string Wgsl = "@fragment fn main() -> @location(0) vec4f { return vec4f(1.0); }";
    private const string Function = "void resolve(inout vec4 color, ResolveInput i) {}";

    private static ResolveShader Shader(params string[] names) => new("falls", names,
        names.Select((_, i) => new Vector4(i + 1, 0, 0, 0)).ToArray(), Wgsl, Function);

    private static readonly Mesh Physical = new(Geometry.Cube.Vertices, Geometry.Cube.Indices)
    {
        Material = new PbrMaterial(Vector4.One, 0, 1)
    };

    private static Batch Splats(float soft = 0) => new(Geometry.Cube, [new Instance(Matrix4x4.Identity, new(1, 2, 3, 4))])
    {
        Passes = RenderPass.Accumulate, SoftDistance = soft
    };

    private static Scene Lit()
    {
        var scene = new Scene
        {
            Lighting = new Lighting(Matrix4x4.Identity, new(1, 2, 3, 4.5f), new(0, 1, 0, .8f), default, default),
            ViewProjection = Matrix4x4.CreateLookAt(new(1, 2, 3), Vector3.Zero, Vector3.UnitY)
                * Matrix4x4.CreatePerspectiveFieldOfView(1, 1.5f, .1f, 100),
            Resolve = Shader("flow").CreateEffect()
        };
        scene.Add(Physical, Matrix4x4.Identity, Vector4.One);
        return scene;
    }

    [Fact]
    public void EffectsAreImmutableAndCarryEightParameters()
    {
        var shader = Shader("flow", "foam");
        var effect = shader.CreateEffect();
        var faster = effect.With("flow", 2.5f);
        Assert.Equal(new Vector4(1, 0, 0, 0), effect["flow"]);
        Assert.Equal(new Vector4(2.5f, 0, 0, 0), faster["flow"]);
        Assert.Equal(new Vector4(2, 0, 0, 0), faster["foam"]);
        Assert.Same(shader, faster.Shader);
        Assert.Equal(ResolveShader.ParameterLimit, effect.Values.Length);
        Assert.Equal(Vector4.Zero, effect.Values[7]);
        Assert.Throws<KeyNotFoundException>(() => effect.With("Flow", 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => effect.With("foam", float.PositiveInfinity));
        Assert.Throws<ArgumentException>(() => new ResolveShader("x", Enumerable.Range(0, 9).Select(i => $"p{i}").ToArray(),
            new Vector4[9], Wgsl, "g"));
        Assert.Throws<ArgumentException>(() => new ResolveShader("x", ["a"], [Vector4.Zero], "fn other() {}", "g"));
    }

    [Fact]
    public void AnEffectKeepsItsDistanceChannels()
    {
        var effect = Shader("gain").CreateEffect();
        var scene = new Scene { Lighting = default(Lighting), Atmosphere = new(), Resolve = effect };
        Assert.Equal(0, Channels());
        // One plus the distance channel plus four times the weight channel.
        scene.Resolve = effect.AtDistance();
        Assert.Equal(2, Channels());
        scene.Resolve = effect.AtDistance(2, 3).With("gain", 2);
        Assert.Equal(15, Channels());
        Assert.Equal(2, scene.Resolve["gain"].X);
        Assert.Throws<ArgumentOutOfRangeException>(() => effect.AtDistance(4));
        Assert.Throws<ArgumentOutOfRangeException>(() => effect.AtDistance(1, -1));
        Assert.Throws<ArgumentException>(() => effect.AtDistance(1, 1));

        float Channels()
        {
            var fog = new AtmosphereBuffer();
            fog.Update(scene);
            return fog.Data[AtmosphereBuffer.SmokeOffset];
        }
    }

    [Fact]
    public void PreparedFilesRoundTripAndLoadThroughTheManifest()
    {
        var shader = Shader("flow", "foam");
        using var file = new MemoryStream();
        shader.Save(file);
        var bytes = file.ToArray();
        Assert.Contains("mantis.resolve/2", Encoding.UTF8.GetString(bytes));
        using var manifest = new MemoryStream("""{"resolves":{"falls":"Prepared/a.resolve","rapids":"Prepared/a.resolve"}}"""u8.ToArray());
        var assets = Assets.Load(manifest, _ => new MemoryStream(bytes));
        var loaded = assets.Resolve("falls");
        Assert.Same(loaded, assets.Resolve("rapids"));
        Assert.Equal(shader.Parameters, loaded.Parameters);
        Assert.Equal(new Vector4(2, 0, 0, 0), loaded.Default("foam"));
        Assert.Equal(shader.Wgsl, loaded.Wgsl);
        Assert.Equal(shader.Glsl, loaded.Glsl);
        Assert.Equal("resolve", assets.Metadata.Single(a => a.Id == "falls").Kind);
        Assert.Equal(["flow", "foam"], assets.Metadata.Single(a => a.Id == "falls").Parameters);

        // A screen file is not a resolve file.
        using var screen = new MemoryStream();
        new ScreenShader("crt", [], [], Wgsl, "g").Save(screen);
        using var wrong = new MemoryStream("""{"resolves":{"falls":"Prepared/b.resolve"}}"""u8.ToArray());
        var error = Assert.Throws<InvalidDataException>(() => Assets.Load(wrong, _ => new MemoryStream(screen.ToArray())));
        Assert.Contains("Asset 'falls'", error.Message);
    }

    [Fact]
    public void TheResolveRunsAfterTransparentDrawsAndBeforeTheAtmosphere()
    {
        var scene = Lit();
        scene.Batches.Add(Splats());
        var plan = RenderGraph.ForScene(scene);
        // Without a prepass the opaque pass copies its own depth for the later readers.
        Assert.Equal(new[] { Stage.Shadow, Stage.Opaque, Stage.Accumulate, Stage.Resolve }, plan.Stages.ToArray());
        Assert.Equal(0xcb21, plan.PackedStages);
        Assert.True(plan.Nodes[1].Writes.HasFlag(FrameResource.SceneDepth));
        Assert.True(RenderGraph.DepthCoversOpaque(scene));
        var accumulate = plan.Nodes[2];
        Assert.True(accumulate.Reads.HasFlag(FrameResource.SceneDepth));
        Assert.Equal(FrameResource.AccumulationLayer, accumulate.Writes);
        var resolve = plan.Nodes[3];
        Assert.True(resolve.Reads.HasFlag(FrameResource.AccumulationLayer));
        Assert.True(resolve.Reads.HasFlag(FrameResource.SceneDepth));
        Assert.True(resolve.Reads.HasFlag(FrameResource.OpaqueColor));
        Assert.Equal(FrameResource.ResolvedColor, resolve.Writes);

        scene.Batches.Add(new(Physical, [new Instance(Matrix4x4.Identity, new(1, 1, 1, .5f))]) { Passes = RenderPass.Transparent });
        scene.Batches.Add(new(Geometry.Cube, [new Instance(Matrix4x4.Identity, Vector4.One)]) { Passes = RenderPass.Overlay });
        scene.Atmosphere = new Atmosphere();
        scene.HdrExposure = 0;
        plan = RenderGraph.ForScene(scene);
        Assert.Equal(new[] { Stage.Shadow, Stage.Opaque, Stage.Transparent, Stage.Accumulate, Stage.Resolve,
            Stage.Atmosphere, Stage.PostProcess, Stage.Hud }, plan.Stages.ToArray());
        Assert.True(plan.Nodes[4].Reads.HasFlag(FrameResource.TransparentColor));
        Assert.True(plan.Nodes[5].Reads.HasFlag(FrameResource.ResolvedColor));
        Assert.Equal(0x548cb321, plan.PackedStages);
        Assert.Same(plan, RenderGraph.ForScene(scene));

        // Every stage at once still fits the packed nibbles.
        scene.Views.Add(new CameraView(new RenderTexture(8, 8), scene.ViewProjection, Vector3.One));
        scene.Temporal = new TemporalAntialiasing();
        scene.AmbientOcclusion = new AmbientOcclusion();
        scene.Splats.Add(new(SplatCloud.Build(new([default], [Quaternion.Identity], [Vector3.One], [1], [default]))));
        plan = RenderGraph.ForScene(scene);
        Assert.Equal((int)RenderGraph.LastStage - 1, plan.Stages.Length);

        // Without the resolve function nothing reads the layer, and the stages leave the plan.
        scene = Lit();
        scene.Resolve = null;
        Assert.False(RenderGraph.ForScene(scene).Has(Stage.Accumulate));
        Assert.False(RenderGraph.ForScene(scene).Has(Stage.Resolve));
        Assert.False(RenderGraph.DepthCoversOpaque(scene));
    }

    [Fact]
    public void AResolveWithoutAccumulationDrawsStillRunsOverAnEmptyLayer()
    {
        var scene = Lit();
        var plan = RenderGraph.ForScene(scene);
        Assert.True(plan.Has(Stage.Accumulate));
        Assert.True(plan.Has(Stage.Resolve));
        Assert.True(plan.Produces(FrameResource.SceneDepth));
    }

    [Fact]
    public void AccumulationDrawsAreValidated()
    {
        var scene = Lit();
        scene.Batches.Add(Splats(soft: 2));
        RenderGraph.ForScene(scene);

        scene.Resolve = null;
        Assert.Contains("Scene.Resolve", Assert.Throws<ArgumentException>(() => RenderGraph.ForScene(scene)).Message);

        scene = Lit();
        scene.Lighting = null;
        scene.Batches.Clear();
        Assert.Contains("Scene.Lighting", Assert.Throws<ArgumentException>(() => RenderGraph.ForScene(scene)).Message);

        foreach (var passes in new[] { RenderPass.Accumulate | RenderPass.Shadow, RenderPass.Accumulate | RenderPass.Color,
                     RenderPass.Accumulate | RenderPass.Transparent, RenderPass.Accumulate | RenderPass.Overlay })
        {
            scene = Lit();
            scene.Batches.Add(Splats() with { Passes = passes });
            Assert.Throws<ArgumentException>(() => RenderGraph.ForScene(scene));
        }

        scene = Lit();
        var mapped = new Mesh(Geometry.Cube.Vertices, Geometry.Cube.Indices)
        {
            Material = new PbrMaterial(Vector4.One, 0, 1),
            Shading = new SurfaceShader("copper", [], [], Wgsl, "g").CreateMaterial(new PbrMaterial(Vector4.One, 0, 1))
        };
        scene.Batches.Add(new(mapped, [new Instance(Matrix4x4.Identity, Vector4.One)]) { Passes = RenderPass.Accumulate });
        Assert.Contains("only a vertex function", Assert.Throws<ArgumentException>(() => RenderGraph.ForScene(scene)).Message);

        // A surface with a vertex function moves accumulation vertices and sets the value they add.
        const string vertexWgsl = "@vertex fn main() -> @builtin(position) vec4f { return vec4f(0.0); }";
        var moving = new SurfaceShader("parcels", [], [], Wgsl, "g", vertex: new SurfaceVertex(
            "void vertex(inout Vertex v, VertexInput i) {}", vertexWgsl, vertexWgsl, vertexWgsl, vertexWgsl,
            vertexWgsl, vertexWgsl, vertexWgsl));
        scene = Lit();
        var parcels = new Mesh(Geometry.Cube.Vertices, Geometry.Cube.Indices)
        {
            Shading = moving.CreateMaterial(new PbrMaterial(Vector4.One, 0, 1))
        };
        scene.Batches.Add(new(parcels, [new Instance(Matrix4x4.Identity, Vector4.One)]) { Passes = RenderPass.Accumulate });
        Assert.True(RenderGraph.ForScene(scene).Has(Stage.Accumulate));

        // Accumulation draws are not world draws, so an HDR scene accepts them without a PBR material.
        scene = Lit();
        scene.HdrExposure = 0;
        scene.Batches.Add(Splats());
        RenderGraph.ForScene(scene);
        scene.Batches.Add(Splats(soft: Batch.MaxSoftDistance + 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => RenderGraph.ForScene(scene));
    }

    [Fact]
    public void StaticGeometryKeepsVisibleAccumulationClusters()
    {
        var scene = Lit();
        var instances = Enumerable.Range(0, 64)
            .Select(i => new Instance(Matrix4x4.CreateTranslation(i % 8, 0, i / 8), Vector4.One)).ToArray();
        var world = new StaticGeometry([new Batch(Geometry.Cube, instances) { Passes = RenderPass.Accumulate }], 16);
        scene.Batches.Clear();
        world.AppendVisible(scene);
        Assert.NotEmpty(scene.Batches);
        Assert.All(scene.Batches, b => Assert.Equal(RenderPass.Accumulate, b.Passes));
        RenderGraph.ForScene(scene);
    }

    [Fact]
    public void SourceChecksUseTheResolveTemplate()
    {
        const string ok = "void resolve(inout vec4 color, ResolveInput i) { color = i.layer * noise3(i.ray); }\n";
        Assert.Equal(ok, ShaderTools.ValidateSource(Encoding.ASCII.GetBytes(ok), "falls.glsl", ShaderKind.Resolve));
        var error = Assert.Throws<InvalidDataException>(() => ShaderTools.ValidateSource(
            Encoding.ASCII.GetBytes("void screen(inout vec3 color, ScreenInput i) {}"), "falls.glsl", ShaderKind.Resolve));
        Assert.Contains("void resolve(inout vec4 color, ResolveInput i)", error.Message);

        string body = ShaderTools.Body(ok, ["flow", "foam"], ShaderKind.Resolve);
        Assert.StartsWith("#define flow resolveParameters[0]\n#define foam resolveParameters[1]\n#line 1 1\n", body);
        foreach (string name in new[] { "layerAt", "layerTexel", "sceneDistance", "scenePoint", "noise3", "noise33", "fbm3", "hash31" })
            Assert.Contains(name, ShaderKind.Resolve.ReservedNames);
        Assert.DoesNotContain("flow", ShaderKind.Resolve.ReservedNames);
        Assert.NotEqual(ShaderKind.Screen.TemplateDigest, ShaderKind.Resolve.TemplateDigest);
    }
}
