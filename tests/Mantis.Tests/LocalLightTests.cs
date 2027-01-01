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

    private static readonly LocalLight Panel = LocalLight.Area(new(1, 2, 3), new(4), 9, new(0, 0, 2), 4, 2);

    private static Scene Lit(params LocalLight[] lights) => new()
    {
        Lighting = new Lighting(Matrix4x4.Identity, default, default, default, default),
        LocalLights = lights
    };

    [Fact]
    public void LocalLightsRequireLightingAndAnyNumberMayAskForAShadow()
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
        Assert.Equal(Enumerable.Range(0, 24), buffer.Tiles[..24]);
        scene.LocalLights = [.. Enumerable.Repeat(Point, LocalLight.Limit)];
        Assert.Same(sun, RenderGraph.ForScene(scene));
        // Unshadowed sources only need a light record.
        scene.LocalLights = [.. Enumerable.Repeat(Point, 4), .. Enumerable.Repeat(Point with { Shadows = false }, LocalLight.Limit - 4)];
        Assert.Same(sun, RenderGraph.ForScene(scene));
        scene.LocalLights = [.. scene.LocalLights, Point with { Shadows = false }];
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
            Point with { Scatter = -.1f },
            Point with { Scatter = float.NaN },
            Spot with { Specular = -.1f },
            Spot with { Specular = float.PositiveInfinity },
            Spot with { Direction = Vector3.Zero },
            Spot with { Direction = new(1, 1, float.NegativeInfinity) },
            Spot with { InnerAngle = -.1f },
            Spot with { InnerAngle = float.NaN },
            Spot with { InnerAngle = Spot.OuterAngle },
            Spot with { OuterAngle = .1f },
            Spot with { OuterAngle = MathF.PI / 2 },
            Spot with { InnerAngle = 0, OuterAngle = 1e-7f }, // Both cosines round to 1.
            Point with { Layers = 0x10000 },
            Point with { ShadowLayers = -1 },
            Point with { Falloff = -.1f },
            Point with { Falloff = float.NaN },
            Point with { Falloff = 4.1f },
            Panel with { Direction = Vector3.Zero },
            Panel with { Size = new(0, 1) },
            Panel with { Size = new(1, float.NaN) },
            Panel with { Up = Panel.Direction },
            Panel with { Up = Vector3.Zero }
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
    public void LayersFalloffAndAreasTakeThreeMoreTexelsAheadOfTheClusterRanges()
    {
        var plain = new LocalLightBuffer();
        plain.Update(Lit(Point with { Shadows = false }, Spot with { Shadows = false }));
        Assert.Equal(8f, Header(plain, 1).W);
        var buffer = new LocalLightBuffer();
        buffer.Update(Lit(Point with { Shadows = false }, Spot with { Shadows = false, Falloff = 1 }, Panel, Point with { Shadows = false, Layers = 6 }));
        Assert.Equal(16f + 12, Header(buffer, 1).W);
        var fields = MemoryMarshal.Cast<float, Vector4>(buffer.Texels.AsSpan());
        // Plain lights keep their kind, so programs only look for more where there is more.
        Assert.Equal(new[] { 0f, 2, 2, -1 }, new[] { fields[1].W, fields[5].W, fields[9].W, fields[13].W });
        Assert.Equal(new Vector4(LocalLight.AllLayers, .5f, 0, 0), fields[16 + 3]);
        Assert.Equal(new Vector4(LocalLight.AllLayers, 0, 8, 0), fields[16 + 6]);
        Assert.Equal(new Vector4(2, 0, 0, 0), Vector4.Abs(fields[16 + 7]));
        Assert.Equal(new Vector4(0, 1, 0, 0), Vector4.Abs(fields[16 + 8]));
        Assert.Equal(new Vector4(6, 0, 0, 0), fields[16 + 9]);
        // The fog belongs to layer 1, which this light leaves out.
        Assert.Equal(new[] { 1f, 0 }, new[] { fields[11].Z, fields[15].Z });
    }

    [Fact]
    public void AnAreaLightFindsAnUpDirectionForItself()
    {
        Assert.Equal(Vector3.UnitY, Panel.Up);
        Assert.Equal(Vector3.UnitZ, LocalLight.Area(default, new(1), 5, -Vector3.UnitY, 1, 1).Up);
        Assert.Equal(Vector3.UnitX, LocalLight.Area(default, new(1), 5, -Vector3.UnitY, 1, 1, Vector3.UnitX).Up);
    }

    [Fact]
    public void BatchesTakeSixteenLayers()
    {
        var scene = Lit(Point);
        scene.Batches.Add(new Batch(Geometry.Cube, [new(Matrix4x4.Identity, Vector4.One)]) { Layers = LocalLight.AllLayers });
        RenderGraph.ForScene(scene);
        scene.Batches[0] = scene.Batches[0] with { Layers = 0x10000 };
        Assert.Throws<ArgumentException>(() => RenderGraph.ForScene(scene));
    }

    [Fact]
    public void RecordsUseFourTexelsPerLightAndShadowSlotsFollowShadowRequests()
    {
        var scene = Lit(Point, Spot with { Shadows = false }, Spot, Point with { Intensity = Vector3.Zero });
        var buffer = new LocalLightBuffer();
        buffer.Update(scene);
        Assert.Equal(12 + 24 * 16, buffer.Data.Length);
        Assert.Equal(new Vector4(4, -1, 0, 0), Header(buffer, 0));
        // The matrices of 24 atlas tiles follow the records of four lights.
        const int ranges = 16 + 4 * 24;
        Assert.Equal(new Vector4(LocalLightBuffer.TilesX, LocalLightBuffer.TilesY, LocalLightBuffer.Slices, ranges),
            Header(buffer, 1));
        Assert.Equal(ranges + LocalLightBuffer.Clusters / 2, Header(buffer, 2).Z);
        var fields = MemoryMarshal.Cast<float, Vector4>(buffer.Texels.AsSpan());
        Assert.Equal(new Vector4(3, -2, 5, 14), fields[0]);
        Assert.Equal(new Vector4(9, 8, 7, 0), fields[1]);
        Assert.Equal(Vector4.Zero, fields[2]);
        Assert.Equal(new Vector4(0, 1, 1, 1), fields[3]);
        Assert.Equal(0f, fields[7].Y);
        Assert.Equal(new Vector4(-4, 5, 6, 18), fields[8]);
        Assert.Equal(new Vector4(1, 2, 3, 1), fields[9]);
        Assert.Equal(new Vector4(0, -1, 0, MathF.Cos(.6f)), fields[10]);
        // The second shadow request takes slot 1. A dimmed source takes none.
        Assert.Equal(new Vector4(MathF.Cos(.2f), 2, 1, 1), fields[11]);
        Assert.Equal(0f, fields[15].Y);
        Assert.Equal(new[] { 0, 1, 2, 3, 4, 5, 6 }, buffer.Tiles[..buffer.ShadowFaces]);
        var matrices = MemoryMarshal.Cast<float, Matrix4x4>(buffer.Data.AsSpan(12));
        Assert.Equal(buffer.Matrix(6), matrices[6]);
        Assert.Equal(buffer.Matrix(6), MemoryMarshal.Cast<Vector4, Matrix4x4>(fields[16..])[6]);
        AssertCentered(matrices[6], Spot.Position - 3 * Vector3.UnitY);

        scene.LocalLights = [];
        buffer.Update(scene);
        Assert.Equal(0f, buffer.Data[0]);
        Assert.Equal(0, buffer.ShadowFaces);
        Assert.Equal(0, buffer.TextureRows);
        scene.LocalLights = [Spot];
        buffer.Update(scene);
        Assert.Equal(1f, buffer.Data[0]);
        // It has not moved, so it keeps the tile that already holds its depth.
        Assert.Equal(new[] { 6 }, buffer.Tiles[..buffer.ShadowFaces]);
        AssertCentered(buffer.Matrix(6), Spot.Position - 3 * Vector3.UnitY);
    }

    [Fact]
    public void ScatterAndSpecularDefaultToOneAndFollowTheirLight()
    {
        Assert.Equal((1f, 1f), (Point.Scatter, Point.Specular));
        Assert.Equal((1f, 1f), (Spot.Scatter, Spot.Specular));
        var plain = new LocalLight { Range = 1 };
        Assert.Equal((1f, 1f), (plain.Scatter, plain.Specular));
        var scene = Lit(Point with { Scatter = .05f }, Spot with { Specular = 0 });
        RenderGraph.ForScene(scene);
        var buffer = new LocalLightBuffer();
        buffer.Update(scene);
        var fields = MemoryMarshal.Cast<float, Vector4>(buffer.Texels.AsSpan());
        Assert.Equal(new Vector4(0, 1, .05f, 1), fields[3]);
        Assert.Equal(new Vector4(MathF.Cos(.2f), 2, 1, 0), fields[7]);
    }

    private static Vector4 Header(LocalLightBuffer buffer, int index) =>
        MemoryMarshal.Cast<float, Vector4>(buffer.Data.AsSpan(0, 12))[index];

    // A row of lamps along a corridor, seen by a perspective camera.
    private static Scene Corridor(int count, out Matrix4x4 viewProjection, out Vector3 eye)
    {
        eye = new Vector3(0, 1.6f, 4);
        viewProjection = Matrix4x4.CreateLookAt(eye, new Vector3(0, 1, -20), Vector3.UnitY) *
            Matrix4x4.CreatePerspectiveFieldOfView(1.1f, 16 / 9f, .1f, 200);
        var lights = new LocalLight[count];
        for (int i = 0; i < count; i++)
        {
            var position = new Vector3(i % 2 == 0 ? -2.5f : 2.5f, 2.8f, 2 - 1.5f * (i / 2));
            lights[i] = i % 3 == 2
                ? LocalLight.Spot(position, new(4, 3, 2), 3.5f, -Vector3.UnitY, .3f, .7f)
                : LocalLight.Point(position, new(4, 3, 2), 3);
        }
        return new Scene
        {
            Lighting = new Lighting(Matrix4x4.Identity, new Vector4(eye, 0), default, default, default),
            ViewProjection = viewProjection,
            LocalLights = lights
        };
    }

    // Mirror of the cluster lookup in lit.frag.
    private static List<int> LightsAt(LocalLightBuffer buffer, Vector3 world, Matrix4x4 viewProjection, Vector3 eye)
    {
        var found = new List<int>();
        var texels = MemoryMarshal.Cast<float, Vector4>(buffer.Texels.AsSpan());
        var grid = Header(buffer, 1);
        var slices = Header(buffer, 2);
        var clip = Vector4.Transform(new Vector4(world, 1), viewProjection);
        var ndc = new Vector2(clip.X, clip.Y) / clip.W;
        int x = (int)Math.Clamp(MathF.Floor((.5f * ndc.X + .5f) * grid.X), 0, grid.X - 1);
        int y = (int)Math.Clamp(MathF.Floor((.5f * ndc.Y + .5f) * grid.Y), 0, grid.Y - 1);
        float range = Vector3.Distance(world, eye);
        int slice = range <= slices.X ? 0 : (int)MathF.Floor(MathF.Log(range / slices.X) * slices.Y);
        if (slice >= (int)grid.Z) return found;
        int cluster = (slice * (int)grid.Y + y) * (int)grid.X + x;
        var ranges = texels[(int)grid.W + cluster / 2];
        var (first, count) = cluster % 2 == 0 ? (ranges.X, ranges.Y) : (ranges.Z, ranges.W);
        for (int k = 0; k < count; k++)
        {
            int item = (int)first + k;
            var packed = texels[(int)slices.Z + item / 4];
            found.Add((int)packed[item % 4]);
        }
        return found;
    }

    [Fact]
    public void ClustersListEveryLightThatReachesAVisiblePointAndSkipDistantOnes()
    {
        var scene = Corridor(64, out var viewProjection, out var eye);
        RenderGraph.ForScene(scene);
        var buffer = new LocalLightBuffer();
        buffer.Update(scene);
        Assert.Equal(64f, buffer.Data[0]);
        Assert.InRange(buffer.VisibleLights, 40, 64);
        Matrix4x4.Invert(viewProjection, out var inverse);
        int pixels = 0, listed = 0, truth = 0;
        // Cast one ray per pixel of a 160x90 view into a corridor 8 m wide and 4 m high.
        for (int py = 0; py < 90; py++)
        for (int px = 0; px < 160; px++)
        {
            var ndc = new Vector2((px + .5f) / 80 - 1, (py + .5f) / 45 - 1);
            var far = Vector4.Transform(new Vector4(ndc, 1, 1), inverse);
            var ray = Vector3.Normalize(new Vector3(far.X, far.Y, far.Z) / far.W - eye);
            float hit = float.MaxValue;
            if (ray.X != 0) hit = MathF.Min(hit, ((ray.X > 0 ? 4 : -4) - eye.X) / ray.X);
            if (ray.Y != 0) hit = MathF.Min(hit, ((ray.Y > 0 ? 4 : 0) - eye.Y) / ray.Y);
            if (hit > 150) continue;
            var world = eye + ray * hit;
            var found = LightsAt(buffer, world, viewProjection, eye).ToHashSet();
            pixels++;
            listed += found.Count;
            for (int i = 0; i < scene.LocalLights.Length; i++)
                if (Vector3.Distance(world, scene.LocalLights[i].Position) < scene.LocalLights[i].Range)
                {
                    truth++;
                    Assert.Contains(i, found);
                }
        }
        Assert.True(pixels > 10000);
        // Each pixel visits a handful of sources, not all 64.
        Assert.InRange(listed / (double)pixels, truth / (double)pixels, 3 * truth / (double)pixels);
    }

    [Fact]
    public void ClustersNeverMissALightAtRandomVisiblePoints()
    {
        var scene = Corridor(64, out var viewProjection, out var eye);
        var buffer = new LocalLightBuffer();
        buffer.Update(scene);
        var random = new Random(7);
        int visible = 0;
        for (int sample = 0; sample < 20000; sample++)
        {
            var world = new Vector3(random.NextSingle() * 8 - 4, random.NextSingle() * 4, 4 - random.NextSingle() * 52);
            var clip = Vector4.Transform(new Vector4(world, 1), viewProjection);
            if (clip.W <= 0 || MathF.Abs(clip.X) > clip.W || MathF.Abs(clip.Y) > clip.W || clip.Z < 0 || clip.Z > clip.W)
                continue;
            visible++;
            var found = LightsAt(buffer, world, viewProjection, eye);
            for (int i = 0; i < scene.LocalLights.Length; i++)
                if (Vector3.Distance(world, scene.LocalLights[i].Position) < scene.LocalLights[i].Range)
                    Assert.Contains(i, found);
        }
        Assert.True(visible > 5000, $"Only {visible} samples were visible.");
    }

    [Fact]
    public void ClustersSkipDimmedAndOffscreenLightsAndKeepAscendingOrder()
    {
        var scene = Corridor(6, out var viewProjection, out var eye);
        scene.LocalLights[1] = scene.LocalLights[1] with { Intensity = Vector3.Zero };
        // Behind the camera and out of range of everything it sees.
        scene.LocalLights[5] = scene.LocalLights[5] with { Position = new(0, 1.6f, 30) };
        var buffer = new LocalLightBuffer();
        buffer.Update(scene);
        Assert.Equal(4, buffer.VisibleLights);
        var all = new List<int>();
        var texels = MemoryMarshal.Cast<float, Vector4>(buffer.Texels.AsSpan());
        int start = (int)Header(buffer, 1).W, indexStart = (int)Header(buffer, 2).Z;
        for (int c = 0; c < LocalLightBuffer.Clusters; c++)
        {
            var ranges = texels[start + c / 2];
            var (first, count) = c % 2 == 0 ? (ranges.X, ranges.Y) : (ranges.Z, ranges.W);
            var items = new int[(int)count];
            for (int k = 0; k < items.Length; k++)
                items[k] = (int)texels[indexStart + ((int)first + k) / 4][((int)first + k) % 4];
            Assert.Equal(items.Order(), items);
            all.AddRange(items);
        }
        Assert.Equal(buffer.Assignments, all.Count);
        Assert.Equal(new[] { 0, 2, 3, 4 }, all.Distinct().Order());
        // A light that encloses the eye covers every tile of its slices.
        scene.LocalLights[0] = scene.LocalLights[0] with { Position = eye, Range = 2 };
        buffer.Update(scene);
        var center = eye + new Vector3(0, 0, -1);
        Assert.Contains(0, LightsAt(buffer, center, viewProjection, eye));
    }

    [Fact]
    public void ClustersReportTheLongestListAndNoOverflowWhenEverythingFits()
    {
        var scene = Corridor(64, out _, out _);
        var buffer = new LocalLightBuffer();
        buffer.Update(scene);
        Assert.Equal(64, buffer.Lights);
        Assert.Equal(0, buffer.Overflow);
        Assert.Equal(Lists(buffer).Max(list => list.Length), buffer.PeakClusterLights);
        Assert.True(buffer.BuildMs >= 0);
    }

    [Fact]
    public void FogMasksKeepEveryIntersectingLampInSceneOrderAndResetOnCuts()
    {
        const int tiles = LocalLightBuffer.TilesX * LocalLightBuffer.TilesY;
        var scene = Corridor(121, out var camera, out var eye);
        scene.Atmosphere = new() { Distance = 200 };
        // Force a dense grid, with high bits set in each channel and across the next RGBA texel.
        for (int i = 0; i < 121; i += 3)
            scene.LocalLights[i] = LocalLight.Point(eye, Vector3.One, 2);
        scene.LocalLights[0] = Point with { Layers = 2 };
        scene.LocalLights[1] = Point with { Scatter = 0 };
        scene.LocalLights[2] = Point with { Intensity = Vector3.Zero };
        scene.LocalLights[3] = Point with { Position = eye - Vector3.UnitZ * 230 };
        var buffer = new LocalLightBuffer();
        buffer.Update(scene);
        Assert.Equal((int)buffer.Data[10] + (buffer.Assignments + 3) / 4, buffer.FogSelection);
        Assert.InRange(buffer.FogCandidates, 1, tiles * scene.LocalLights.Length);
        bool Listed(int tile, int i)
        {
            int word = 4 * (buffer.FogSelection + i / 96 * tiles + tile) + i / 24 % 4;
            return ((int)buffer.Texels[word] & (1 << (i % 24))) != 0;
        }
        for (int i = 0; i < 4; i++) Assert.DoesNotContain(Enumerable.Range(0, tiles), tile => Listed(tile, i));
        Matrix4x4.Invert(camera, out var inverse);
        for (int y = 0; y < 90; y++)
        for (int x = 0; x < 160; x++)
        {
            var far = Vector4.Transform(new Vector4((x + .5f) / 80 - 1, (y + .5f) / 45 - 1, 1, 1), inverse);
            var ray = Vector3.Normalize(new Vector3(far.X, far.Y, far.Z) / far.W - eye);
            for (int i = 4; i < scene.LocalLights.Length; i++)
            {
                var lamp = scene.LocalLights[i];
                var delta = lamp.Position - eye;
                float t = Math.Clamp(Vector3.Dot(delta, ray), 0, 200);
                if ((delta - t * ray).LengthSquared() < lamp.Range * lamp.Range)
                    Assert.True(Listed(y / 10 * 16 + x / 10, i));
            }
        }
        scene.LocalLights[120] = Point with { Scatter = 0 };
        buffer.Update(scene, Matrix4x4.CreateLookAt(eye, eye + Vector3.UnitX, Vector3.UnitY) *
            Matrix4x4.CreatePerspectiveFieldOfView(1, 1, .1f, 200), eye);
        Assert.True(buffer.FogSelection > 1);
        Assert.DoesNotContain(Enumerable.Range(0, tiles), tile => Listed(tile, 120));
        scene.LocalLights = [Point];
        buffer.Update(scene);
        Assert.Equal(1, buffer.FogSelection);
        Assert.Equal(0, buffer.FogCandidates);
    }

    [Fact]
    public void FogLeavesSparseClustersAndNearlyFullTilesAlone()
    {
        var scene = Corridor(96, out _, out var eye);
        scene.Atmosphere = new();
        var buffer = new LocalLightBuffer();
        for (int i = 0; i < scene.LocalLights.Length; i++)
            scene.LocalLights[i] = scene.LocalLights[i] with { Range = .15f };
        buffer.Update(scene);
        Assert.Equal(0, buffer.FogSelection);
        Array.Fill(scene.LocalLights, LocalLight.Point(eye, Vector3.One, 10));
        buffer.Update(scene);
        Assert.Equal(1, buffer.FogSelection);
        int rows = buffer.TextureRows;
        scene.Atmosphere = null;
        buffer.Update(scene);
        Assert.Equal(rows, buffer.TextureRows);
    }

    [Fact]
    public void WideLightsTruncateEveryListToOneLengthAndKeepTheLowestIndices()
    {
        // 1,024 lamps whose ranges cover the whole view: about 3.5 million light-cluster pairs.
        var eye = new Vector3(0, 18, 20);
        var lights = new LocalLight[LocalLight.Limit];
        for (int i = 0; i < lights.Length; i++)
            lights[i] = LocalLight.Point(new(i % 32 - 15.5f, 3, i / 32 - 22f), new(.03f, .024f, .018f), 60);
        var scene = new Scene
        {
            Lighting = new Lighting(Matrix4x4.Identity, new Vector4(eye, 0), default, default, default),
            ViewProjection = Matrix4x4.CreateLookAt(eye, new(0, 0, -6), Vector3.UnitY) *
                Matrix4x4.CreatePerspectiveFieldOfView(1, 16 / 9f, .1f, 200),
            LocalLights = lights
        };
        var buffer = new LocalLightBuffer();
        buffer.Update(scene);
        Assert.InRange(buffer.TextureRows, 1, LocalLightBuffer.MaxTextureRows);
        Assert.Equal(LocalLight.Limit, buffer.PeakClusterLights);
        Assert.True(buffer.Overflow > 1_000_000, $"Only {buffer.Overflow} pairs overflowed.");
        scene.Atmosphere = new();
        buffer.Update(scene);
        Assert.Equal(0, buffer.FogSelection);
        var lists = Lists(buffer);
        int longest = lists.Max(list => list.Length);
        Assert.InRange(longest, 1, LocalLight.Limit - 1);
        long total = 0;
        foreach (var list in lists)
        {
            total += list.Length;
            Assert.Equal(list.Order(), list);
        }
        Assert.Equal(buffer.Assignments, total);
        // The kept pairs fill almost all of the rows the texture may use.
        int indexStart = (int)Header(buffer, 2).Z;
        Assert.True(4L * (LocalLightBuffer.MaxTextureRows * LocalLightBuffer.TextureWidth - indexStart) - total
            < lists.Count(list => list.Length == longest));

        // Lamps around the eye whose ranges reach past everything are listed in every cluster,
        // so each truncated list must be the lowest indices.
        for (int i = 0; i < lights.Length; i++)
            lights[i] = lights[i] with { Position = eye + new Vector3(i % 4, i / 256, i / 4 % 64) * .01f, Range = 300 };
        buffer.Update(scene);
        lists = Lists(buffer);
        Assert.True(buffer.Overflow > 0);
        Assert.All(lists, list => Assert.Equal(Enumerable.Range(0, list.Length), list));
        Assert.Equal(lists[0].Length, lists.Max(list => list.Length));

        // Narrow ranges fit again on the next update.
        for (int i = 0; i < lights.Length; i++)
            lights[i] = LocalLight.Point(new(i % 32 - 15.5f, 3, i / 32 - 22f), new(.03f, .024f, .018f), 1.5f);
        buffer.Update(scene);
        Assert.Equal(0, buffer.Overflow);
    }

    [Fact]
    public void ClusterBitsFollowLiveLightsAcrossWordBoundariesAndShrinkage()
    {
        var scene = Corridor(1, out _, out var eye);
        var buffer = new LocalLightBuffer();
        foreach (int count in new[] { 63, 64, 65, 128, 129, 1024, 1, 0, 65 })
        {
            scene.LocalLights = new LocalLight[count];
            for (int parity = 0; parity < 2; parity++)
            {
                var active = Enumerable.Range(0, count).Where(i => (i & 63) == (parity == 0 ? 63 : 0)).ToArray();
                for (int i = 0; i < count; i++)
                    scene.LocalLights[i] = LocalLight.Point(eye, active.Contains(i) ? Vector3.One : Vector3.Zero, 300);
                buffer.Update(scene);
                Assert.Equal(active.Length * LocalLightBuffer.Clusters, buffer.Assignments);
                Assert.Equal(active.Length, buffer.PeakClusterLights);
                if (count > 0)
                    foreach (var list in Lists(buffer)) Assert.True(active.AsSpan().SequenceEqual(list));
            }
        }
    }

    [Fact]
    public void ReusedClusterConesFollowTheEyeAndProjectionAcrossFallbacks()
    {
        var scene = Corridor(129, out var perspective, out var eye);
        var buffer = new LocalLightBuffer();
        var flat = Matrix4x4.CreateOrthographic(20, 15, .1f, 200);
        foreach (var (matrix, camera) in new[] { (perspective, eye), (perspective, eye + Vector3.UnitX),
            (perspective, eye), (flat, eye), (perspective, eye), (perspective, eye) })
        {
            scene.ViewProjection = matrix;
            scene.Lighting = new Lighting(Matrix4x4.Identity, new(camera, 0), default, default, default);
            scene.LocalLights[63] = scene.LocalLights[63] with { Position = scene.LocalLights[63].Position + Vector3.UnitZ };
            buffer.Update(scene);
            var reference = new LocalLightBuffer();
            reference.Update(scene);
            Assert.Equal(reference.Assignments, buffer.Assignments);
            int length = 4 * (int)Header(reference, 2).Z + reference.Assignments;
            Assert.True(reference.Texels.AsSpan(0, length).SequenceEqual(buffer.Texels.AsSpan(0, length)));
        }
    }

    private static List<int[]> Lists(LocalLightBuffer buffer)
    {
        var texels = MemoryMarshal.Cast<float, Vector4>(buffer.Texels.AsSpan());
        int start = (int)Header(buffer, 1).W, indexStart = (int)Header(buffer, 2).Z;
        var lists = new List<int[]>();
        for (int c = 0; c < LocalLightBuffer.Clusters; c++)
        {
            var ranges = texels[start + c / 2];
            var (first, count) = c % 2 == 0 ? (ranges.X, ranges.Y) : (ranges.Z, ranges.W);
            var items = new int[(int)count];
            for (int k = 0; k < items.Length; k++)
                items[k] = (int)texels[indexStart + ((int)first + k) / 4][((int)first + k) % 4];
            lists.Add(items);
        }
        return lists;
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
        scene.ViewProjection = Matrix4x4.CreateLookAt(new(0, 0, 20), Vector3.Zero, Vector3.UnitY) *
            Matrix4x4.CreatePerspectiveFieldOfView(1, 1, .1f, 100);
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
        int actual = 0;
        long bytes = AllocationTests.Fewest(() => actual = Draw());
        return (actual, bytes);
    }
}
