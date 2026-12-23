using System.Numerics;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public sealed class LiveLightTests
{
    private static readonly BatchBounds Room = new(new(-3, 0, -3), new(3, 3, 3));
    private static readonly Lighting Day = new(Matrix4x4.Identity, default, new(0, 1, 0, 1), default, default);

    private static HashSet<uint> Probes(LiveLightPlan plan) => [.. plan.Entries.ToArray().Select(e => e.Probe & 0xffff)];

    [Fact]
    public void ProbesFillTheBoxInTheLayoutOfABake()
    {
        var light = new LiveLight(Room);
        Assert.Equal((7, 4, 7), light.Grid.Count);
        Assert.Equal(196, light.Probes);
        foreach (float spacing in new[] { 3f, 1, .5f, .25f })
        {
            light = new(Room, spacing);
            var (width, height) = light.Size;
            Assert.Equal(0, width * 8 % 256);
            Assert.True(width / LightBaker.ProbeWidth * (height / LightBaker.ProbeHeight) >= light.Probes);
            Assert.True(width <= 64 || width <= 4 * height);
        }
    }

    [Fact]
    public void RejectsWhatItCannotLight()
    {
        Assert.Throws<ArgumentException>(() => new LiveLight(new(Vector3.One, Vector3.Zero)));
        Assert.Throws<ArgumentException>(() => new LiveLight(new(Vector3.Zero, new(float.NaN))));
        Assert.Throws<ArgumentOutOfRangeException>(() => new LiveLight(Room, 0));
        Assert.Contains("probes", Assert.Throws<ArgumentException>(() => new LiveLight(Room, .05f)).Message);
        Assert.Throws<ArgumentOutOfRangeException>(() => new LiveLight(Room) { Reach = -1 });
        Assert.Throws<ArgumentException>(() => new LiveLight(Room).Add(new Batch(Geometry.Cube, []), new Vector3(-1)));

        Assert.Throws<ArgumentException>(() => RenderGraph.ForScene(new Scene { LiveLight = new(Room) }));
        var scene = new Scene { LiveLight = new(Room), Lighting = Day };
        RenderGraph.ForScene(scene);
        scene.BakedLight = LightBaker.Bake(new LightBake("room") { ProbeVolume = Room, ProbeSpacing = 3, Samples = 16 }).Light;
        Assert.Throws<ArgumentException>(() => RenderGraph.ForScene(scene));
    }

    [Fact]
    public void TracesTheSceneUnlessItHasItsOwnGeometry()
    {
        Batch near = new(Geometry.Cube, [new(Matrix4x4.Identity, Vector4.One)]), far = new(new Mesh(Geometry.Cube.Vertices, Geometry.Cube.Indices), [new(Matrix4x4.CreateTranslation(1, 0, 0), Vector4.One)]);
        var scene = new Scene { Lighting = Day };
        scene.Batches.Add(near);
        // One level of detail stands for the others.
        var levels = new ResidentScene();
        levels.Add(near, 0, 10, new BatchBounds(-Vector3.One, Vector3.One));
        levels.Add(far, 10, float.MaxValue, new BatchBounds(-Vector3.One, Vector3.One));
        levels.AppendTo(scene);
        var light = new LiveLight(Room);
        var found = light.Entries(scene, []);
        Assert.Equal(2, found.Length);
        Assert.Equal(near.Instances, found[1].Batch.Instances);
        light.Add(far, Vector3.One);
        Assert.Equal(far, Assert.Single(light.Entries(scene, []).ToArray()).Batch);
        light.Clear();
        Assert.Equal(2, light.Entries(scene, []).Length);
    }

    [Fact]
    public void SharesTheImageOfTheEnvironment()
    {
        var map = EnvironmentMap.Bake(4, 2, [.. Enumerable.Repeat(Vector3.One, 8)], size: 8, samples: 1);
        var scene = new Scene { Lighting = Day, Environment = new(map), LiveLight = new(Room) };
        var buffer = new ReflectionBuffer();
        var atlas = buffer.Atlas(scene)!;
        var (x, y) = atlas.Baked;
        var (width, height) = scene.LiveLight.Size;
        Assert.True(x + width <= atlas.Width && y + height <= atlas.Height && (x >= map.Width || y >= map.Height));
        Assert.Equal(map.Pixels[0], atlas.Pixels[0]);
        // Another light of the same size needs no new image.
        scene.LiveLight = new(new(Vector3.Zero, new(6, 3, 6)));
        Assert.Same(atlas, buffer.Atlas(scene));
        scene.LiveLight = new(Room, .5f);
        Assert.NotSame(atlas, buffer.Atlas(scene));
        scene.Environment = null;
        atlas = buffer.Atlas(scene)!;
        Assert.Equal(scene.LiveLight.Size, (atlas.Width, atlas.Height));
        Assert.Same(atlas, buffer.Atlas(scene));
        scene.LiveLight = null;
        Assert.Null(buffer.Atlas(scene));
    }

    [Fact]
    public void AStartSettlesASmallBoxAndThenRests()
    {
        var plan = new LiveLightPlan();
        plan.Next(200, 0, true);
        Assert.True(plan.Starts);
        Assert.Equal(new(0, 200, LiveLightPlan.Enough), Assert.Single(plan.Steps));
        Assert.Equal(200, Probes(plan).Count);
        Assert.Equal(0, plan.Unsettled);
        plan.Next(200, 1 / 60f, false);
        Assert.Empty(plan.Steps);
        Assert.False(plan.Starts);
    }

    [Fact]
    public void AChangeUpdatesEveryProbeAgainAndLargeBoxesTakeTurns()
    {
        var plan = new LiveLightPlan();
        plan.Next(2000, 0, true);
        plan.Next(2000, 1 / 60f, true);
        Assert.Equal(2000, plan.Unsettled);
        var seen = Probes(plan);
        Assert.Equal(LiveLightPlan.Budget, seen.Count);
        for (int tick = 2; tick < 5; tick++)
        {
            plan.Next(2000, tick / 60f, false);
            Assert.Equal(LiveLightPlan.Budget, plan.Entries.Length);
            seen.UnionWith(Probes(plan));
        }
        Assert.Equal(2000, seen.Count);
        int ticks = 5;
        for (; plan.Unsettled > 0; ticks++) plan.Next(2000, ticks / 60f, false);
        Assert.InRange(ticks, 200, 240);
    }

    [Fact]
    public void FollowsTicksRatherThanFrames()
    {
        // The same second of game time at 30, 60 and 144 frames.
        var work = new List<long>();
        foreach (int rate in new[] { 30, 60, 144 })
        {
            var plan = new LiveLightPlan();
            plan.Next(5000, 100, true);
            long total = 0;
            for (int frame = 1; frame <= rate; frame++)
            {
                plan.Next(5000, 100 + (float)(frame * 60 / rate) / 60, frame == 1);
                total += plan.Entries.Length;
            }
            work.Add(total);
        }
        Assert.All(work, total => Assert.Equal(60 * LiveLightPlan.Budget, total));
    }

    [Fact]
    public void ASceneWithoutAClockSettlesOverItsFrames()
    {
        var plan = new LiveLightPlan();
        plan.Next(5000, 0, true);
        int frames = 0;
        while (plan.Unsettled > 0 && frames < 1000)
        {
            plan.Next(5000, 0, false);
            frames++;
        }
        Assert.InRange(frames, 300, 500);
    }

    [Fact]
    public void ASeekForgetsTheLightBefore()
    {
        LiveLightPlan first = new(), second = new();
        first.Next(3000, 20, true);
        second.Next(3000, 3, true);
        for (int i = 1; i < 30; i++) second.Next(3000, 3 + i / 60f, i == 4);
        foreach (var seconds in new[] { 20f, 1 })
        {
            second.Next(3000, seconds, false);
            Assert.True(second.Starts);
        }
        second.Reset();
        second.Next(3000, 1, false);
        Assert.True(second.Starts);
        second.Next(3000, 20, false);
        Assert.Equal(first.Entries.ToArray(), second.Entries.ToArray());
        Assert.Equal(first.Steps, second.Steps);
    }
}
