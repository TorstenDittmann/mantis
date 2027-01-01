using System.Numerics;
using Mantis.Rendering;
using Xunit;
using Need = Mantis.Rendering.LiveReflectionPlan.Need;
using Turn = Mantis.Rendering.LiveReflectionPlan.Turn;

namespace Mantis.Tests;

public sealed class LiveReflectionTests
{
    private static EnvironmentMap Uniform(Vector3 color, int size = 8) => EnvironmentMap.Bake(2, 1, [color, color], size, 4);

    private static Scene Lit()
    {
        var scene = new Scene { Lighting = new Lighting(), Environment = new EnvironmentLighting(Uniform(Vector3.One)) };
        scene.Add(new Mesh(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Material = new PbrMaterial(Vector4.One, 0, .5f) },
            Matrix4x4.Identity, Vector4.One);
        return scene;
    }

    [Fact]
    public void ProbesAreValidated()
    {
        Assert.Throws<ArgumentException>(() => new LiveReflection(new(float.NaN, 0, 0), Vector3.One));
        Assert.Throws<ArgumentException>(() => new LiveReflection(Vector3.Zero, new(1, 0, 1)));
        Assert.Throws<ArgumentOutOfRangeException>(() => new LiveReflection(Vector3.Zero, Vector3.One, -1));
        Assert.Throws<ArgumentOutOfRangeException>(() => new LiveReflection(Vector3.Zero, Vector3.One, 1, 100));
        var probe = new LiveReflection(Vector3.Zero, Vector3.One);
        Assert.Throws<ArgumentOutOfRangeException>(() => probe.Intensity = -1);
        Assert.Throws<ArgumentOutOfRangeException>(() => probe.Layers = 1 << 16);
        Assert.Equal(1, probe.LodError);
        foreach (float error in (float[])[.5f, 65, float.NaN]) Assert.Throws<ArgumentOutOfRangeException>(() => probe.LodError = error);
        Assert.Equal((0, 1), (probe.Smallest, probe.Every));
        foreach (float pixels in (float[])[-1, float.NaN]) Assert.Throws<ArgumentOutOfRangeException>(() => probe.Smallest = pixels);
        foreach (int every in (int[])[0, 5]) Assert.Throws<ArgumentOutOfRangeException>(() => probe.Every = every);

        var scene = Lit();
        scene.LiveReflections.Add(probe);
        RenderGraph.ForScene(scene);
        scene.LiveReflections.Add(probe);
        Assert.Contains("once", Assert.Throws<ArgumentException>(() => RenderGraph.ForScene(scene)).Message);
        scene.LiveReflections.Clear();
        for (int i = 0; i <= LiveReflection.Limit; i++) scene.LiveReflections.Add(new(Vector3.Zero, Vector3.One));
        Assert.Contains("at most", Assert.Throws<ArgumentException>(() => RenderGraph.ForScene(scene)).Message);
        scene.LiveReflections.RemoveAt(0);
        RenderGraph.ForScene(scene);
        scene.LiveReflectionBudget = 0;
        Assert.Throws<ArgumentOutOfRangeException>(() => RenderGraph.ForScene(scene));
        scene.LiveReflectionBudget = 1;
        scene.Environment = null;
        Assert.Contains("Environment", Assert.Throws<ArgumentException>(() => RenderGraph.ForScene(scene)).Message);
    }

    [Fact]
    public void AFloorShowsTheWorldAboveItUpsideDown()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => LiveReflection.Floor(Vector3.Zero, Vector3.One, size: 128));
        var floor = LiveReflection.Floor(new(0, 1, 0), new(5, .05f, 5));
        Assert.Equal((true, 1024, 8), (floor.IsFloor, floor.Size, floor.Levels));
        Vector3 eye = new(.5f, 3, 6);
        var camera = Matrix4x4.CreateLookAt(eye, new(0, 1.2f, -2), Vector3.UnitY) * Matrix4x4.CreatePerspectiveFieldOfView(1, 1.6f, .1f, 100);
        var mirror = Assert.NotNull(floor.MirrorOf(camera, eye));
        Assert.Equal(new(.5f, -1, 6), mirror.Eye);
        Assert.True(floor.Mirrors);
        foreach (var point in new Vector3[] { new(0, 1.1f, 0), new(-1, 2, -3), new(2, 4, -20), new(0, 30, -90) })
        {
            var direct = Vector4.Transform(new Vector4(point with { Y = 2 - point.Y }, 1), camera);
            var shown = Vector4.Transform(new Vector4(point, 1), mirror.Clipped);
            Assert.Equal(direct.X / direct.W, shown.X / shown.W, 4);
            Assert.Equal(-direct.Y / direct.W, shown.Y / shown.W, 4);
            Assert.InRange(shown.Z / shown.W, 0, 1);
        }
        Assert.True(Vector4.Transform(new Vector4(0, .9f, 0, 1), mirror.Clipped).Z < 0);
        // From below, and without perspective, there is no mirror.
        Assert.Null(floor.MirrorOf(camera, eye with { Y = .5f }));
        Assert.False(floor.Mirrors);
        Assert.Null(floor.MirrorOf(Matrix4x4.CreateOrthographic(4, 4, .1f, 10), eye));
    }

    [Fact]
    public void OnlyScenesWithAProbeDrawItsFaces()
    {
        var scene = Lit();
        Assert.False(RenderGraph.ForScene(scene).Has(FrameStage.Views));
        scene.LiveReflections.Add(new(Vector3.Zero, Vector3.One));
        var stages = RenderGraph.ForScene(scene).Stages.ToArray();
        Assert.True(Array.IndexOf(stages, FrameStage.Views) is > 0 and var views && views < Array.IndexOf(stages, FrameStage.Opaque));
        scene.LiveReflections.Clear();
        Assert.False(RenderGraph.ForScene(scene).Has(FrameStage.Views));
    }

    [Fact]
    public void GeometryThatCullsItselfStaysForAReflectionInView()
    {
        var scene = Lit();
        scene.Batches.Clear();
        scene.ViewProjection = Matrix4x4.CreateLookAt(new(0, 2, 0), new(0, 1, -10), Vector3.UnitY)
            * Matrix4x4.CreatePerspectiveFieldOfView(1, 1, .1f, 100);
        var cube = new Mesh(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Material = new PbrMaterial(Vector4.One, 0, .5f) };
        var behind = new StaticGeometry([new Batch(cube, [new(Matrix4x4.CreateTranslation(0, 1, 8), Vector4.One)]) { Passes = RenderPass.Color }]);
        behind.AppendVisible(scene);
        Assert.Empty(scene.Batches);
        scene.LiveReflections.Add(new(new(0, 1, -5), new(3, 3, 3)));
        behind.AppendVisible(scene);
        Assert.Equal(RenderPass.Color, Assert.Single(scene.Batches).Passes);

        // A box that nobody sees needs nothing.
        scene.Batches.Clear();
        scene.LiveReflections[0] = new(new(0, 1, 20), new(3, 3, 3));
        behind.AppendVisible(scene);
        Assert.Empty(scene.Batches);
        // Neither does something smaller than a pixel.
        scene.LiveReflections[0] = new(new(0, 1, -5), new(3, 3, 3), size: 32);
        var speck = new StaticGeometry([new Batch(cube, [new(Matrix4x4.CreateScale(.1f) * Matrix4x4.CreateTranslation(0, 1, 40), Vector4.One)])
            { Passes = RenderPass.Color }]);
        speck.AppendVisible(scene);
        Assert.Empty(scene.Batches);
    }

    [Fact]
    public void FacesLookAlongTheAxesFromTheCenter()
    {
        var probe = new LiveReflection(new(1, 2, 3), new(4, 4, 4));
        Vector3[] axes = [Vector3.UnitX, -Vector3.UnitX, Vector3.UnitY, -Vector3.UnitY, Vector3.UnitZ, -Vector3.UnitZ];
        for (int face = 0; face < 6; face++)
        {
            var clip = Vector4.Transform(probe.Center + 5 * axes[face], probe.ViewProjection(face));
            Assert.Equal(5, clip.W, 4);
            Assert.Equal(0, clip.X / clip.W, 4);
            Assert.Equal(0, clip.Y / clip.W, 4);
            Assert.True(Vector4.Transform(probe.Center - 5 * axes[face], probe.ViewProjection(face)).W < 0);
        }
    }

    [Fact]
    public void TheAtlasKeepsRoomForEachProbeWithoutOverlap()
    {
        var buffer = new ReflectionBuffer();
        var scene = Lit();
        var plain = buffer.Atlas(scene)!;
        Assert.Empty(plain.Live);
        scene.LiveReflections.Add(new(Vector3.Zero, Vector3.One, size: 64));
        scene.LiveReflections.Add(new(Vector3.One, Vector3.One, size: 256));
        var atlas = buffer.Atlas(scene)!;
        Assert.Same(atlas, buffer.Atlas(scene));
        Assert.Equal(2, atlas.Live.Length);
        var blocks = atlas.Live.Zip(scene.LiveReflections, (at, probe) => (at.X, at.Y, probe.Block.Width, probe.Block.Height))
            .Append((0, 0, plain.Width, plain.Height)).ToArray();
        for (int i = 0; i < blocks.Length; i++)
        {
            var (x, y, width, height) = blocks[i];
            Assert.True(x + width <= atlas.Width && y + height <= atlas.Height);
            for (int j = 0; j < i; j++)
            {
                var (x2, y2, width2, height2) = blocks[j];
                Assert.True(x + width <= x2 || x2 + width2 <= x || y + height <= y2 || y2 + height2 <= y, $"{i} {j}");
            }
        }
        // The environment stays where it was.
        for (int row = 0; row < plain.Height; row++)
            Assert.True(atlas.Pixels.AsSpan(row * atlas.Width * 4, plain.Width * 4).SequenceEqual(plain.Pixels.AsSpan(row * plain.Width * 4, plain.Width * 4)));

        var data = new float[LiveReflection.Floats];
        LiveReflection.Write(data, scene.LiveReflections, atlas, Matrix4x4.Identity);
        Assert.Equal(2, data[0]);
        Assert.Equal([atlas.Live[1].X, atlas.Live[1].Y, 256f], data[24..27]);
        scene.LiveReflections.Clear();
        Assert.Same(plain, buffer.Atlas(scene));
    }

    [Fact]
    public void RejectedLayoutsNeverReuseThePreviousImage()
    {
        var buffer = new ReflectionBuffer();
        var scene = Lit();
        var plain = buffer.Atlas(scene);
        var small = LiveReflection.Floor(default, Vector3.One, size: 256);
        scene.LiveReflections.Add(small);
        var valid = buffer.Atlas(scene);
        scene.LiveReflections[0] = LiveReflection.Floor(default, Vector3.One, size: 2048);
        scene.LiveReflections.Add(LiveReflection.Floor(Vector3.One, Vector3.One, size: 2048));
        for (int i = 0; i < 3; i++)
            Assert.Contains("8192", Assert.Throws<ArgumentException>(() => buffer.Atlas(scene)).Message);
        scene.LiveReflections.Clear();
        scene.LiveReflections.Add(small);
        Assert.Same(valid, buffer.Atlas(scene));

        scene.LiveReflections.Clear();
        scene.BakedLight = new BakedLight("wide", "", new Half[8193 * 4], 8193, 1, 0, 0, 0, default, [], []);
        for (int i = 0; i < 3; i++)
            Assert.Contains("8192", Assert.Throws<ArgumentException>(() => buffer.Atlas(scene)).Message);
        scene.BakedLight = null;
        Assert.Same(plain, buffer.Atlas(scene));
    }

    [Fact]
    public void ReorderKeepsPendingSceneryWithItsProbe()
    {
        var plan = new LiveReflectionPlan();
        var needs = new Need[12];
        var a = new LiveReflection(Vector3.Zero, Vector3.One);
        var b = new LiveReflection(Vector3.One, Vector3.One);
        needs[5] = Need.Scenery;
        plan.Next(needs, 1);
        Assert.Equal(1, plan.Age);
        plan.Reorder([a, b], [b, a]);
        Array.Clear(needs);
        plan.Next(needs, 2);
        Assert.Contains(new Turn(11, true), plan.Turns);
        Assert.Equal(0, plan.Age);
        needs[9] = Need.Movement;
        plan.Next(needs, 1);
        plan.Reorder([b, a], [b]);
        plan.Next(new Need[6], 6);
        Assert.Single(plan.Turns);
    }

    [Fact]
    public void ANewProbeDrawsEverythingAndQuietScenesOnlyRenewScenery()
    {
        var plan = new LiveReflectionPlan();
        var needs = new Need[6];
        Array.Fill(needs, Need.Everything);
        // More faces than the budget, because a new probe and a seek have nothing to show otherwise.
        plan.Next(needs, 1);
        Assert.Equal(6, plan.Turns.Count);
        Assert.All(plan.Turns, t => Assert.True(t.Scenery));

        Array.Clear(needs);
        var renewed = new List<int>();
        for (int frame = 0; frame < 6; frame++)
        {
            plan.Next(needs, 6);
            renewed.Add(Assert.Single(plan.Turns).Face);
            Assert.Equal(0, plan.Age);
        }
        Assert.Equal([0, 1, 2, 3, 4, 5], renewed.Order());
    }

    [Theory]
    [InlineData(6, 6)]
    [InlineData(6, 3)]
    [InlineData(6, 2)]
    [InlineData(12, 4)]
    [InlineData(24, 6)]
    public void AReflectionIsNeverOlderThanTheTurnsOfTheOtherFaces(int faces, int budget)
    {
        var plan = new LiveReflectionPlan();
        var needs = new Need[faces];
        Array.Fill(needs, Need.Everything);
        plan.Next(needs, budget);
        Array.Fill(needs, Need.Movement);
        // docs/reflections.md gives this bound.
        int bound = (faces + budget - 2) / (budget - 1) - 1 + (budget < faces ? 1 : 0), oldest = 0;
        for (int frame = 0; frame < 200; frame++)
        {
            plan.Next(needs, budget);
            Assert.True(plan.Turns.Count <= budget);
            Assert.Equal(plan.Turns.Count, plan.Turns.Select(t => t.Face).Distinct().Count());
            oldest = Math.Max(oldest, plan.Age);
        }
        Assert.InRange(oldest, budget >= faces ? 0 : 1, bound);
    }

    [Fact]
    public void ABudgetOfOneStillReachesEveryFace()
    {
        var plan = new LiveReflectionPlan();
        var needs = new Need[6];
        Array.Fill(needs, Need.Movement);
        var seen = new HashSet<int>();
        for (int frame = 0; frame < 6; frame++)
        {
            plan.Next(needs, 1);
            seen.Add(Assert.Single(plan.Turns).Face);
        }
        Assert.Equal(6, seen.Count);
    }

    [Fact]
    public void AMissedMovementIsStillOwedAndHiddenProbesWait()
    {
        var plan = new LiveReflectionPlan();
        var needs = new Need[12];
        Array.Fill(needs, Need.Everything);
        plan.Next(needs, 6);
        // Something moves once in five faces, with room for one face besides the scenery turn.
        Array.Clear(needs);
        Array.Fill(needs, Need.Movement, 1, 5);
        plan.Next(needs, 2);
        Array.Clear(needs);
        int frames = 1;
        while (plan.Age > 0)
        {
            plan.Next(needs, 2);
            frames++;
        }
        Assert.InRange(frames, 3, 5);

        Array.Fill(needs, Need.Movement | Need.Hidden, 0, 6);
        for (int frame = 0; frame < 12; frame++)
        {
            plan.Next(needs, 6);
            Assert.All(plan.Turns, t => Assert.True(t.Face >= 6));
        }
        Assert.Equal(0, plan.Age);
        // Back in view, they catch up first.
        Array.Clear(needs);
        plan.Next(needs, 7);
        Assert.Equal(6, plan.Turns.Count(t => t.Face < 6));
        Assert.Equal(new Turn(plan.Turns[0].Face, true), plan.Turns[0]);
    }

    [Fact]
    public void AnEarlierPictureTakesTheJitterOfThisFrame()
    {
        Matrix4x4 lens = Matrix4x4.CreatePerspectiveFieldOfView(1, 1.6f, .1f, 100);
        var now = Matrix4x4.CreateLookAt(new(1, 2, 3), new(0, 1, -4), Vector3.UnitY) * lens;
        var wide = Matrix4x4.CreateScale(1 / LiveReflection.Margin, 1 / LiveReflection.Margin, 1);
        // The jitter is a shift of the picture, wherever the point lies.
        var shifted = now * new Matrix4x4(1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, .003f, -.002f, 0, 1);
        var earlier = Matrix4x4.CreateLookAt(new(1.1f, 2, 3.1f), new(0, 1, -4), Vector3.UnitY) * lens * wide;
        var got = LiveReflection.Jittered(earlier, now, shifted);
        foreach (var point in (Vector3[])[new(0, 0, -5), new(2, 1, -30)])
        {
            Vector4 plain = Vector4.Transform(point, earlier), moved = Vector4.Transform(point, got);
            Assert.Equal(.003f / LiveReflection.Margin, moved.X / moved.W - plain.X / plain.W, 5);
            Assert.Equal(-.002f / LiveReflection.Margin, moved.Y / moved.W - plain.Y / plain.W, 5);
        }
        Assert.Equal(earlier, LiveReflection.Jittered(earlier, now, now));
    }
}
