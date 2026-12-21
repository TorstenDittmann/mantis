using System.Numerics;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public sealed class ScreenLodTests
{
    private static readonly BatchBounds Unit = new(new(-.5f), new(.5f));
    private static readonly Matrix4x4 Ortho = Matrix4x4.CreateOrthographic(8, 8, 1, 100);
    private static Instance At(float z, float scale = 1) =>
        new(Matrix4x4.CreateScale(scale) * Matrix4x4.CreateTranslation(0, 0, -z), Vector4.One);

    [Fact]
    public void PerspectiveUsesNearFaceZoomAndBothRenderDimensions()
    {
        var view = Matrix4x4.CreatePerspectiveFieldOfView(MathF.PI / 2, 2, 1, 100);
        Vector3 center = new(0, 0, -11), extent = Vector3.One;
        float Budget(Matrix4x4 m, int width, int height) =>
            LodProjection.Create(m, width, height, 2).AllowedError(new(center - extent, center + extent));
        Assert.Equal(.4f, Budget(view, 200, 100), 5);
        Assert.Equal(.2f, Budget(view, 400, 100), 5);
        Assert.Equal(.2f, Budget(view, 200, 200), 5);
        view.M31 = .23f;
        view.M32 = -.36f;
        Assert.Equal(.4f, Budget(view, 200, 100), 5);
        view.M22 *= 2;
        Assert.Equal(.2f, Budget(view, 200, 100), 5);
        var lod = LodProjection.Create(view, 200, 100, 2);
        Assert.Equal(0, lod.Limit(new(0, 0, -1.5f), extent));
        Assert.Equal(0, lod.Limit(new(0, 0, 5), extent));
        Assert.Equal(0, LodProjection.Create(view, 200, 100, 0).Limit(center, extent));
    }

    [Fact]
    public void OrthographicLimitAccountsForSignedScaleShearAndNearPlane()
    {
        var lod = LodProjection.Create(Ortho, 64, 64, 2);
        Assert.Equal(.25f, lod.Limit(new(0, 0, -32), Vector3.One));
        Assert.Equal(.25f, lod.Limit(new(0, 0, -4), Vector3.One));
        var m = Matrix4x4.CreateScale(-2, 4, 1) * Matrix4x4.CreateTranslation(0, 0, -4);
        Assert.Equal(.0625f, lod.LocalLimit(default, new(.5f), m));
        m.M12 = 3;
        Assert.True(lod.LocalLimit(default, new(.5f), m) < .0625f);
        m.M33 = -7;
        Assert.Equal(0, lod.LocalLimit(default, new(.5f), m));
    }

    [Fact]
    public void LocalSwitchesPartitionAlternatingRunsAcrossBlocksAndPickTheSelectedMesh()
    {
        var instances = Enumerable.Range(0, 129).Select(i => At(4, i % 2 == 0 ? 1 : 2)).ToArray();
        var pages = new ResidentScene();
        var batch = new Batch(Geometry.Cube, instances);
        pages.Add(batch with { Id = "full" }, [ResidentRange.Detail(Unit, 0, .125f, true)]);
        pages.Add(batch with { Id = "proxy" }, [ResidentRange.Detail(Unit, .125f, perInstance: true)]);
        var scene = new Scene { ViewProjection = Ortho };
        pages.AppendTo(scene);
        var lod = LodProjection.Create(Ortho, 64, 64, scene.LodPixelError);
        foreach (var b in scene.Batches)
        {
            var page = b.Resident!;
            var runs = new (int First, int Count)[page.MaxRuns];
            int n = page.Visible(Ortho, default, true, runs, lod);
            int parity = b.Id == "proxy" ? 0 : 1;
            Assert.Equal(65 - parity, n);
            for (int i = 0; i < n; i++) Assert.Equal((2 * i + parity, 1), runs[i]);
            Assert.Equal(parity, page.Visible(Ortho, default, true, runs));
            Assert.True(b.StaticShadow);
        }
        Assert.Equal("full", ScenePicker.Pick(scene, 64, 64, 32, 32).Hit?.Object.ObjectId);
        Assert.Equal("proxy", ScenePicker.Pick(scene, 32, 32, 16, 16).Hit?.Object.ObjectId);
        scene.LodPixelError = 0;
        Assert.Equal("full", ScenePicker.Pick(scene, 32, 32, 16, 16).Hit?.Object.ObjectId);
    }

    [Fact]
    public void MixedHierarchyKeepsDistanceReachAndRebuildsProjectionBoundsOnEdit()
    {
        var hierarchy = new LodHierarchy();
        Batch Box(float z, string id) => new(Geometry.Cube, [At(z)]) { Id = id };
        int leaf = hierarchy.Add(Box(8, "source"));
        int mid = hierarchy.GroupByError([leaf], .1f, _ => Box(8, "mid"));
        hierarchy.GroupByError([mid], .2f, _ => Box(8, "far"), until: 20);
        var scene = new Scene
        {
            ViewProjection = Matrix4x4.CreatePerspectiveFieldOfView(MathF.PI / 2, 1, 1, 100),
            Lighting = new Lighting()
        };
        string? Pick(int size)
        {
            scene.Batches.Clear();
            hierarchy.AppendTo(scene);
            return ScenePicker.Pick(scene, size, size, size / 2, size / 2).Hit?.Object.ObjectId;
        }
        Assert.Equal("source", Pick(160));
        Assert.Equal("mid", Pick(100));
        Assert.Equal("far", Pick(64));
        hierarchy.Replace(leaf, Box(3, "moved"));
        Assert.Equal("moved", Pick(64));
        hierarchy.Replace(leaf, Box(32, "gone"));
        Assert.Null(Pick(64));
    }

    [Fact]
    public void GridProxyMeasuresDisplacementAndKeepsSourceCornerAttributes()
    {
        Vertex V(float x, float y) => new(new(x, y, 0), Vector3.UnitZ, Vector4.One, new(x, y));
        var original = new Mesh([V(.25f, 0), V(1, 0), V(0, 1), V(.125f, 0)], [0, 1, 2, 0, 2, 3])
        {
            Uv1 = [Vector2.One, Vector2.UnitX, Vector2.UnitY, Vector2.Zero],
            Material = new PbrMaterial(Vector4.One, 0, .5f)
        };
        original.Describe(new("tile"));
        var result = LodProxy.SnapToGrid(original, 1);
        Assert.True(result.HasValue);
        var (proxy, error) = result.Value;
        Assert.Equal(.25f, error);
        Assert.Equal(3, proxy.Vertices.Length);
        Assert.Equal(new uint[] { 0, 1, 2 }, proxy.Indices);
        Assert.Equal(original.Uv1[..3], proxy.Uv1);
        Assert.Equal(original.Vertices[0] with { Position = Vector3.Zero }, proxy.Vertices[0]);
        Assert.Equal(original.Source, proxy.Source);
        Assert.Equal(original.Material, proxy.Material);
        Assert.Equal(.25f, original.Vertices[0].Position.X);
        Assert.Null(LodProxy.SnapToGrid(original, .125f));
        Assert.Null(LodProxy.SnapToGrid(original, 4));
        Assert.Throws<ArgumentOutOfRangeException>(() => LodProxy.SnapToGrid(original, 0));
        original.MarkVerticesChanged();
        Assert.Throws<ArgumentException>(() => LodProxy.SnapToGrid(original, 1));
    }

    [Fact]
    public void RejectsInvalidBudgetsAndThresholds()
    {
        var scene = new Scene();
        var hierarchy = new LodHierarchy();
        var box = new Batch(Geometry.Cube, [At(8)]);
        var leaf = hierarchy.Add(box);
        Assert.Throws<ArgumentOutOfRangeException>(() => LodProjection.Create(Ortho, 0, 64, 1));
        foreach (float value in new[] { -1, float.NaN, float.PositiveInfinity })
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => LodProjection.Create(Ortho, 64, 64, value));
            Assert.Throws<ArgumentOutOfRangeException>(() => scene.LodPixelError = value);
            Assert.Throws<ArgumentOutOfRangeException>(() => new SunShadows { LodTexelError = value }.Validate());
            Assert.Throws<ArgumentOutOfRangeException>(() => hierarchy.GroupByError([leaf], value, _ => box));
        }
        Assert.Throws<ArgumentException>(() => new ResidentScene().Add(box, [ResidentRange.Detail(Unit, 1, 1)]));
    }
}
