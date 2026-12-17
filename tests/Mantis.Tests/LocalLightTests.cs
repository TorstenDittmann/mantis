using System.Numerics;
using System.Runtime.InteropServices;
using Mantis.Core;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

[CollectionDefinition(nameof(LocalLightTests), DisableParallelization = true)]
public sealed class LocalLightAllocationCollection { }

[Collection(nameof(LocalLightTests))]
public sealed class LocalLightTests
{
    private static readonly LocalLight Point = LocalLight.Point(new(3, -2, 5), new(9, 8, 7), 14, shadows: true);
    private static readonly LocalLight Spot = LocalLight.Spot(new(-4, 5, 6), new(1, 2, 3), 18,
        new(0, -4, 0), .2f, .6f, shadows: true);

    private static Scene Lit(params LocalLight[] lights) => new()
    {
        Lighting = new Lighting(Matrix4x4.Identity, default, default, default, default),
        LocalLights = lights
    };

    [Fact]
    public void LocalLightsRequireLightingAndFitFourRowsOfSixShadowFaces()
    {
        var scene = new Scene();
        Assert.Empty(scene.LocalLights);
        scene.LocalLights = [Point];
        Assert.Throws<ArgumentException>(() => RenderGraph.ForScene(scene));
        scene = Lit();
        var sun = RenderGraph.ForScene(scene);
        scene.LocalLights = [Point, Point, Point, Point];
        Assert.Same(sun, RenderGraph.ForScene(scene));
        var buffer = new LocalLightBuffer();
        buffer.Update(scene);
        Assert.Equal(24, buffer.ShadowFaces);
        Assert.Equal(Enumerable.Range(0, 24), buffer.Tiles);
        scene.LocalLights = [Point, Point, Point, Point, Point];
        Assert.Throws<ArgumentException>(() => RenderGraph.ForScene(scene));
        scene.LocalLights = null!;
        Assert.Throws<ArgumentNullException>(() => RenderGraph.ForScene(scene));
    }

    [Fact]
    public void FrameValidationChecksEveryLightEvenWhenItHasNoShadow()
    {
        LocalLight[] invalid =
        [
            default,
            Point with { Position = new(1, float.NaN, 0) },
            Point with { Intensity = new(0, 0, -.01f) },
            Point with { Intensity = new(float.PositiveInfinity, 0, 0) },
            Point with { Range = MathF.BitDecrement(.01f) },
            Point with { Range = float.NaN },
            Point with { Range = float.PositiveInfinity },
            Spot with { Direction = Vector3.Zero },
            Spot with { Direction = new(1, 1, float.NegativeInfinity) },
            Spot with { InnerAngle = -.1f },
            Spot with { InnerAngle = float.NaN },
            Spot with { InnerAngle = Spot.OuterAngle },
            Spot with { OuterAngle = .1f },
            Spot with { OuterAngle = MathF.PI / 2 },
            Spot with { InnerAngle = 0, OuterAngle = 1e-7f } // Both cosines round to 1.
        ];
        var scene = Lit(Point, Spot, Point with { Range = .01f }, Spot with { InnerAngle = 0 });
        RenderGraph.ForScene(scene);
        foreach (var light in invalid)
        {
            scene.LocalLights[3] = light with { Shadows = false };
            Assert.ThrowsAny<ArgumentException>(() => RenderGraph.ForScene(scene));
        }
    }

    [Fact]
    public void UniformsUseOneHeaderFourVectorsPerLightAndFixedMatrixSlots()
    {
        var scene = Lit(Point, Spot with { Shadows = false }, Spot, Point with { Intensity = Vector3.Zero });
        var buffer = new LocalLightBuffer();
        buffer.Update(scene);
        Assert.Equal(68 + 24 * 16, buffer.Data.Length);
        var fields = MemoryMarshal.Cast<float, Vector4>(buffer.Data.AsSpan(0, 68));
        Assert.Equal(new Vector4(4, -1, 0, 0), fields[0]);
        Assert.Equal(new Vector4(3, -2, 5, 14), fields[1]);
        Assert.Equal(new Vector4(9, 8, 7, 0), fields[2]);
        Assert.Equal(Vector4.Zero, fields[3]);
        Assert.Equal(new Vector4(0, 1, 0, 0), fields[4]);
        Assert.Equal(0f, fields[8].Y);
        Assert.Equal(new Vector4(-4, 5, 6, 18), fields[9]);
        Assert.Equal(new Vector4(1, 2, 3, 1), fields[10]);
        Assert.Equal(new Vector4(0, -1, 0, MathF.Cos(.6f)), fields[11]);
        Assert.Equal(new Vector4(MathF.Cos(.2f), 1, 0, 0), fields[12]);
        Assert.Equal(0f, fields[16].Y);
        Assert.Equal(new[] { 0, 1, 2, 3, 4, 5, 12 }, buffer.Tiles[..buffer.ShadowFaces]);
        var matrices = MemoryMarshal.Cast<float, Matrix4x4>(buffer.Data.AsSpan(68));
        Assert.Equal(buffer.Matrix(12), matrices[12]);
        AssertCentered(matrices[12], Spot.Position - 3 * Vector3.UnitY);

        scene.LocalLights = [];
        buffer.Update(scene);
        Assert.Equal(0f, buffer.Data[0]);
        Assert.Equal(0, buffer.ShadowFaces);
        scene.LocalLights = [Spot];
        buffer.Update(scene);
        Assert.Equal(1f, buffer.Data[0]);
        Assert.Equal(new[] { 0 }, buffer.Tiles[..buffer.ShadowFaces]);
        AssertCentered(buffer.Matrix(0), Spot.Position - 3 * Vector3.UnitY);
    }

    private static void AssertCentered(Matrix4x4 matrix, Vector3 point)
    {
        var clip = Vector4.Transform(new Vector4(point, 1), matrix);
        Assert.True(clip.W > 0);
        Assert.InRange(MathF.Abs(clip.X / clip.W), 0, 1e-5f);
        Assert.InRange(MathF.Abs(clip.Y / clip.W), 0, 1e-5f);
        Assert.InRange(clip.Z / clip.W, 0, 1);
    }

    [Fact]
    public void PointFacesCoverSignedCardinalAxesInShaderOrderWithNinetyDegreeFieldsOfView()
    {
        Vector3[] axes = [Vector3.UnitX, -Vector3.UnitX, Vector3.UnitY, -Vector3.UnitY, Vector3.UnitZ, -Vector3.UnitZ];
        var buffer = new LocalLightBuffer();
        buffer.Update(Lit(Point));
        for (int i = 0; i < axes.Length; i++)
        {
            var matrix = buffer.Matrix(i);
            var axis = axes[i];
            var side = axes[(i + 2) % axes.Length];
            AssertCentered(matrix, Point.Position + axis * 3);
            bool Inside(Vector3 offset)
            {
                var p = Point.Position + offset;
                return Geometry.Visible(p, p, matrix);
            }
            Assert.True(Inside(axis + .99f * side));
            Assert.False(Inside(axis + 1.01f * side));
            Assert.False(Inside(-axis));
            Assert.False(Inside(axis * (Point.Range + 1)));
        }
    }

    [Theory]
    [InlineData(2, -5, 4)]
    [InlineData(0, 3, 0)]
    [InlineData(.01f, -2, .03f)]
    public void SpotProjectionCentersTheAxisAndFitsTheOuterCone(float x, float y, float z)
    {
        var spot = Spot with { Direction = new(x, y, z) };
        var buffer = new LocalLightBuffer();
        buffer.Update(Lit(spot));
        Assert.Equal(1, buffer.ShadowFaces);
        var matrix = buffer.Matrix(0);
        var axis = Vector3.Normalize(spot.Direction);
        var center = spot.Position + axis * 4;
        AssertCentered(matrix, center);
        // Find one lateral edge in world space, independent of any up-vector fallback at the poles.
        var side = Vector3.Normalize(new Vector3(matrix.M11, matrix.M21, matrix.M31));
        var radius = 4 * MathF.Tan(spot.OuterAngle);
        var edge = Vector4.Transform(new Vector4(center + radius * side, 1), matrix);
        Assert.InRange(edge.X / edge.W, .9999f, 1.0001f);
        var beyond = center + radius * 1.1f * side;
        Assert.False(Geometry.Visible(beyond, beyond, matrix));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void StaticVoxelAndDetailCastersUseTheUnionOfSunAndShadowedLocalRanges(bool spot)
    {
        // The camera and sun initially see only x in [-1,1]. These three bounds all start at x=32.
        Batch full = new(Geometry.Cube, [new(Matrix4x4.CreateTranslation(32.5f, .5f, .5f), Vector4.One)]);
        var geometry = new StaticGeometry([full]);
        var lod = new LodGroup(full, new Mesh(Geometry.Cube.Vertices, Geometry.Cube.Indices), 1);
        var world = new VoxelWorld();
        world.Set(32, 0, 0, 1);
        using var voxels = new VoxelGeometry(world, _ => Vector4.One);
        var light = (spot ? Spot : Point) with { Position = new(31, .5f, .5f), Range = 1 };
        if (spot) light = light with { Direction = Vector3.UnitX };
        var scene = Lit(Point, light);

        void Check(bool retained)
        {
            scene.Batches.Clear();
            geometry.AppendVisible(scene);
            var decision = lod.AppendVisible(scene, Vector3.Zero);
            voxels.AppendVisible(scene);
            Assert.False(decision.Distant);
            Assert.Equal(retained ? RenderPass.Shadow : RenderPass.None, decision.Passes);
            if (!retained) Assert.Empty(scene.Batches);
            else
            {
                Assert.Equal(3, scene.Batches.Count);
                Assert.All(scene.Batches, batch => Assert.Equal(RenderPass.Shadow, batch.Passes));
                Assert.Same(full.Mesh, scene.Batches[1].Mesh);
            }
        }

        Check(true); // Tangent to the nearest face, outside the range of every center.
        scene.LocalLights[1] = light with { Shadows = false };
        Check(false);
        scene.LocalLights[1] = light with { Intensity = Vector3.Zero };
        Check(false);
        scene.LocalLights[1] = light with { Position = new(31.2f, -.8f, .5f) };
        Check(false); // Axis-aligned ranges overlap, but the sphere misses this corner.
        scene.Lighting = new Lighting(Matrix4x4.CreateTranslation(-32, 0, 0), default, default, default, default);
        Check(true);
    }

    [Fact]
    public async Task RepeatedCullingValidationAndUniformUpdatesDoNotAllocate()
    {
        // Keep test-runner work and continuations off the thread whose allocation counter we read.
        var result = await Task.Factory.StartNew(MeasureDraws, CancellationToken.None,
            TaskCreationOptions.LongRunning, TaskScheduler.Default);
        Assert.Equal(128 * (2 + 14), result.Total);
        Assert.Equal(0, result.Bytes);
    }

    private static (int Total, long Bytes) MeasureDraws()
    {
        var scene = Lit(Point, Spot, Point, Spot);
        Batch batch = new(Geometry.Cube, [new(Matrix4x4.CreateTranslation(Point.Position), Vector4.One)]);
        var geometry = new StaticGeometry([batch]);
        var lod = new LodGroup(batch);
        var buffer = new LocalLightBuffer();

        int Draw()
        {
            int total = 0;
            for (int i = 0; i < 128; i++)
            {
                scene.Batches.Clear();
                geometry.AppendVisible(scene);
                lod.AppendVisible(scene, Vector3.Zero);
                RenderGraph.ForScene(scene);
                buffer.Update(scene);
                total += scene.Batches.Count + buffer.ShadowFaces;
            }
            return total;
        }

        // Warm the same culling, validation and projection paths through tiered compilation.
        for (int i = 0; i < 16; i++)
            if (Draw() != 128 * (2 + 14)) throw new InvalidOperationException("Missing a batch or shadow face.");
        long start = GC.GetAllocatedBytesForCurrentThread();
        int actual = Draw();
        return (actual, GC.GetAllocatedBytesForCurrentThread() - start);
    }
}
