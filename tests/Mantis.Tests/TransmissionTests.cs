using System.Numerics;
using System.Runtime.InteropServices;
using System.Text;
using Mantis.Game;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

[Collection(nameof(AllocationTests))]
public sealed class TransmissionTests
{
    private static readonly PbrMaterial Clear = new(new(.8f, .9f, 1, .3f), 0, .1f);

    private static Mesh Pane(SurfaceMaps maps) => new(Geometry.Cube.Vertices, Geometry.Cube.Indices)
    {
        Material = Clear, Maps = maps, Uv1 = new Vector2[Geometry.Cube.Vertices.Length]
    };

    private static Scene Lit(params Batch[] batches)
    {
        var scene = new Scene { Lighting = new Lighting() };
        scene.Batches.AddRange(batches);
        return scene;
    }

    private static Batch At(Mesh mesh, Vector3 position, RenderPass passes = RenderPass.Transparent) =>
        new(mesh, [new(Matrix4x4.CreateTranslation(position), Vector4.One)]) { Passes = passes };

    [Fact]
    public void TransmissiveMaterialsCopyTheOpaqueWorldBeforeTheTransparentPass()
    {
        var glass = new SurfaceMaps(Alpha: AlphaMode.Blend) { Transmission = 1, Ior = 1.33f, Thickness = .02f };
        var plan = RenderGraph.ForScene(Lit(At(Pane(glass), Vector3.Zero)));
        Assert.True(plan.Produces(FrameResource.RefractionColor));
        // The post pass presents the offscreen world that the copy reads.
        Assert.Equal(new[] { FrameStage.Shadow, FrameStage.Opaque, FrameStage.Transparent, FrameStage.PostProcess },
            plan.Stages.ToArray());
        var opaque = plan.Nodes[1];
        var transparent = plan.Nodes[2];
        Assert.Equal(FrameResource.RefractionColor, opaque.Writes & FrameResource.RefractionColor);
        Assert.Equal(FrameResource.RefractionColor, transparent.Reads & FrameResource.RefractionColor);

        // Blended glass without transmission keeps the plan without a copy or post pass.
        var blended = RenderGraph.ForScene(Lit(At(Pane(new SurfaceMaps(Alpha: AlphaMode.Blend)), Vector3.Zero)));
        Assert.False(blended.Produces(FrameResource.RefractionColor));
        Assert.False(blended.Has(FrameStage.PostProcess));
        // A hidden transmissive batch costs nothing.
        var hidden = RenderGraph.ForScene(Lit(At(Pane(glass), Vector3.Zero) with { Instances = [] }));
        Assert.False(hidden.Produces(FrameResource.RefractionColor));
    }

    [Fact]
    public void TransmissionRequiresTheTransparentPassAndValidFactors()
    {
        // An opaque or masked transmissive material is translucent and draws without shadows.
        foreach (var alpha in new[] { AlphaMode.Opaque, AlphaMode.Mask, AlphaMode.Blend })
        {
            var maps = new SurfaceMaps(Alpha: alpha) { Transmission = .5f };
            Assert.True(maps.Translucent);
            RenderGraph.ForScene(Lit(At(Pane(maps), Vector3.Zero)));
            Assert.Throws<ArgumentException>(() => RenderGraph.ForScene(Lit(At(Pane(maps), Vector3.Zero, RenderPass.Both))));
            Assert.Throws<ArgumentException>(() =>
                RenderGraph.ForScene(Lit(At(Pane(maps), Vector3.Zero, RenderPass.Transparent | RenderPass.Shadow))));
        }
        Assert.False(new SurfaceMaps(Alpha: AlphaMode.Mask).Translucent);
        SurfaceMaps[] invalid =
        [
            new() { Transmission = -.1f }, new() { Transmission = 1.1f }, new() { Transmission = float.NaN },
            new() { Transmission = 1, Ior = .9f }, new() { Transmission = 1, Ior = 3.1f },
            new() { Transmission = 1, Ior = float.NaN }, new() { Transmission = 1, Thickness = -1 },
            new() { Transmission = 1, Thickness = float.PositiveInfinity }
        ];
        foreach (var maps in invalid)
            Assert.Throws<ArgumentException>(() => RenderGraph.ForScene(Lit(At(Pane(maps), Vector3.Zero))));
    }

    [Fact]
    public void UniformsCarryTransmissionAfterTheRegionInTheSharedLayout()
    {
        Assert.Equal(80, Marshal.SizeOf<PbrUniforms>());
        Assert.Equal(64, (int)Marshal.OffsetOf<PbrUniforms>("<Transmission>k__BackingField"));
        var maps = new SurfaceMaps(Alpha: AlphaMode.Blend) { Transmission = .75f, Ior = 1.45f, Thickness = .2f };
        var packed = maps.Uniforms(Clear);
        Assert.Equal(new Vector4(.75f, 1.45f, .2f, 0), packed.Transmission);
        Assert.Equal(new SurfaceMaps(Alpha: AlphaMode.Blend).Uniforms(Clear) with { Transmission = packed.Transmission }, packed);
        // Other materials leave the vector at zero, so the shader skips transmission.
        Assert.Equal(Vector4.Zero, Clear.Uniforms.Transmission);
        Assert.Equal(Vector4.Zero, (maps with { Transmission = 0 }).Uniforms(Clear).Transmission);
    }

    [Fact]
    public void CamerasProjectWithoutCascadesAndViewsUseTheirOwnMatrices()
    {
        var camera = new CameraPose(new(0, 1, 4), Vector3.Zero, .9f).ViewProjection(1.5f, .1f, 30);
        var scene = new Scene { ViewProjection = camera, Lighting = new Lighting() };
        var buffer = new CascadeBuffer();
        buffer.Update(scene);
        Assert.Equal(0, buffer.Count);
        Assert.Equal(ReversedDepth.Of(camera), buffer.Matrix(5));
        ReversedDepth.Inverse(camera, out var inverse);
        Assert.Equal(inverse, buffer.Matrix(4));
        var view = new CameraPose(new(3, 2, 1), Vector3.Zero, 1.2f).ViewProjection(1, .1f, 10);
        var copy = new float[CascadeBuffer.Floats];
        buffer.CopyForView(copy, new(0, 1, 4), new(3, 2, 1), view);
        Assert.Equal(ReversedDepth.Of(view), MemoryMarshal.Cast<float, Matrix4x4>(copy.AsSpan())[5]);
        buffer.Update(new Scene { ViewProjection = camera });
        Assert.All(buffer.Data, value => Assert.Equal(0, value));

        var lights = new LocalLightBuffer();
        lights.Update(scene, refraction: true);
        Assert.Equal(1, lights.Data[11]);
        lights.Update(scene);
        Assert.Equal(0, lights.Data[11]);
    }

    [Fact]
    public void SortingMovesOnlyTransparentBatchesFromFarToNearAndKeepsTies()
    {
        var pane = Pane(new SurfaceMaps(Alpha: AlphaMode.Blend));
        var wall = Pane(new SurfaceMaps());
        Batch near = At(pane, new(0, 0, 1)) with { Id = "near" }, far = At(pane, new(0, 0, -6)) with { Id = "far" };
        Batch middle = At(pane, new(0, 0, -2)) with { Id = "middle" }, twin = At(pane, new(0, 0, -2)) with { Id = "twin" };
        Batch solid = At(wall, new(0, 0, -9), RenderPass.Both) with { Id = "wall" };
        var scene = Lit(near, solid, middle, twin, far);
        Assert.True(scene.SortTransparent(new(0, 0, 4)));
        Assert.Equal(new[] { "far", "wall", "middle", "twin", "near" }, scene.Batches.Select(b => b.Id));
        Assert.False(scene.SortTransparent(new(0, 0, 4)));
        // Crossing the window reverses the layers.
        Assert.True(scene.SortTransparent(new(0, 0, -12)));
        Assert.Equal(new[] { "near", "wall", "middle", "twin", "far" }, scene.Batches.Select(b => b.Id));

        // Instances average their bounding-box centers in world space.
        var pair = new Batch(pane, [new(Matrix4x4.CreateTranslation(-4, 0, 0), Vector4.One),
            new(Matrix4x4.CreateTranslation(2, 2, 0), Vector4.One)]);
        Assert.Equal(new Vector3(-1, 1, 0), TransparentOrder.Position(pair));
        Assert.Throws<ArgumentException>(() => scene.SortTransparent(new(float.NaN, 0, 0)));
    }

    [Fact]
    public void RepeatedSortingAllocatesNothing()
    {
        var pane = Pane(new SurfaceMaps(Alpha: AlphaMode.Blend));
        var scene = Lit(Enumerable.Range(0, 24).Select(i => At(pane, new(0, 0, i))).ToArray());
        scene.SortTransparent(new(0, 0, -5));
        long start = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 32; i++) scene.SortTransparent(new(0, 0, i % 2 == 0 ? 40 : -40));
        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - start);
        // The last sort looked from z = -40, so the nearest layer at z = 0 draws last.
        Assert.Equal(0f, TransparentOrder.Position(scene.Batches[^1]).Z);
    }

    [Fact]
    public void GltfTransmissionIorAndVolumeThicknessImportIntoTheTransparentPass()
    {
        const string document = """
            {"asset":{"version":"2.0"},"extensionsUsed":["KHR_materials_transmission","KHR_materials_ior","KHR_materials_volume","KHR_materials_clearcoat"],
             "scene":0,"scenes":[{"nodes":[0,1]}],
             "nodes":[{"name":"Pane","mesh":0},{"name":"Frame","mesh":1}],
             "meshes":[{"primitives":[{"attributes":{"POSITION":0},"material":0}]},
                       {"primitives":[{"attributes":{"POSITION":0},"material":1}]}],
             "materials":[{"name":"Window","extensions":{"KHR_materials_transmission":{"transmissionFactor":0.9},
                "KHR_materials_ior":{"ior":1.4},"KHR_materials_volume":{"thicknessFactor":0.05}}},
                {"name":"Lens","extensions":{"KHR_materials_ior":{"ior":0},
                "KHR_materials_clearcoat":{"clearcoatFactor":0.8,"clearcoatRoughnessFactor":0.25}}}],
             "buffers":[{"byteLength":36}],"bufferViews":[{"buffer":0,"byteLength":36}],
             "accessors":[{"bufferView":0,"count":3,"componentType":5126,"type":"VEC3"}]}
            """;
        byte[] json = Encoding.UTF8.GetBytes(document.PadRight((document.Length + 3) / 4 * 4));
        using var stream = new MemoryStream();
        using (var writer = new BinaryWriter(stream, Encoding.UTF8, leaveOpen: true))
        {
            writer.Write(0x46546c67);
            writer.Write(2);
            writer.Write(28 + json.Length + 36);
            writer.Write(json.Length);
            writer.Write(0x4e4f534a);
            writer.Write(json);
            writer.Write(36);
            writer.Write(0x004e4942);
            foreach (var p in new[] { Vector3.Zero, Vector3.UnitX, Vector3.UnitY })
            {
                writer.Write(p.X);
                writer.Write(p.Y);
                writer.Write(p.Z);
            }
        }
        stream.Position = 0;
        var model = Assets.ReadScene(stream);
        Assert.Empty(model.Diagnostics);
        var window = model.Primitives[0].Mesh.Maps!;
        Assert.Equal((.9f, 1.4f, .05f, AlphaMode.Opaque), (window.Transmission, window.Ior, window.Thickness, window.Alpha));
        var lens = model.Primitives[1].Mesh.Maps!;
        Assert.Equal((0f, 1f, 0f), (lens.Transmission, lens.Ior, lens.Thickness));
        Assert.Equal((0f, 0f), (model.Primitives[0].Mesh.Material!.Value.ClearCoat, model.Primitives[0].Mesh.Material!.Value.ClearCoatRoughness));
        Assert.Equal((.8f, .25f), (model.Primitives[1].Mesh.Material!.Value.ClearCoat, model.Primitives[1].Mesh.Material!.Value.ClearCoatRoughness));
        var batches = model.Instantiate();
        Assert.Equal(new[] { RenderPass.Transparent, RenderPass.Both }, batches.Select(b => b.Passes));
        var scene = Lit(batches);
        Assert.True(RenderGraph.ForScene(scene).Produces(FrameResource.RefractionColor));
    }
}
