using System.Numerics;
using Mantis.Graphics;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public sealed class LiveLightTests
{
    private static readonly BatchBounds Room = new(new(-3, 0, -3), new(3, 3, 3));
    private static readonly Lighting Day = new(Matrix4x4.Identity, default, new(0, 1, 0, 1), default, default);

    private static HashSet<uint> Probes(LiveLightPlan plan) => [.. plan.Entries.ToArray().Select(e => e.Probe & 0xffff)];

    [Fact]
    public void GrowingLiveStorageAlwaysFitsTheLastProbe()
    {
        const int stride = 121 * sizeof(float);
        foreach (int probes in new[] { 125, 126, 127, 128, 729, 2197, 9261, LiveLight.ProbeLimit })
        {
            int bytes = probes * stride;
            Assert.Equal(bytes, GpuHost.LiveCapacity(8 * stride, bytes));
            Assert.InRange(GpuHost.LiveCapacity(bytes - stride, bytes), bytes, bytes * 3 / 2);
        }
        // The frame ends with a pair of words per probe after the header and lamps.
        const int header = 112 + LocalLight.Limit * 64;
        int list = header + 9261 * 8;
        Assert.Equal(list, GpuHost.LiveCapacity(header + 512 * 8, list));
    }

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
            Assert.True(int.IsPow2(width / LightBaker.ProbeWidth));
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

    // A row of probes one meter apart.
    private static LightBaker.ProbeGrid Row(int count) => new(Vector3.Zero, Vector3.One, (count, 1, 1), 1);
    private static readonly LightBaker.ProbeGrid Hall = new(Vector3.Zero, Vector3.One, (20, 5, 20), 1);

    [Fact]
    public void AStartSettlesASmallBoxAndThenRests()
    {
        var plan = new LiveLightPlan();
        plan.Next(Row(200), 0, LightChange.Sudden);
        Assert.True(plan.Starts);
        var step = Assert.Single(plan.Steps);
        Assert.Equal((0, 200), (step.First, step.Count));
        Assert.Equal(200, Probes(plan).Count);
        Assert.Equal(0, plan.Unsettled);
        // The weights of its rounds fall only after light had time to spread.
        Assert.Equal(0, LiveLightPlan.AgeIn(0));
        Assert.All(Enumerable.Range(0, step.Rounds), round => Assert.InRange(LiveLightPlan.AgeIn(round + 1) - LiveLightPlan.AgeIn(round), 0, 1));
        Assert.Equal(LiveLightPlan.Enough, LiveLightPlan.AgeIn(step.Rounds));
        plan.Next(Row(200), 1 / 60f, LightChange.None);
        Assert.Empty(plan.Steps);
        Assert.False(plan.Starts);
    }

    [Fact]
    public void ASuddenChangeTracesSmallBoxesTwiceATick()
    {
        var plan = new LiveLightPlan();
        plan.Next(Row(200), 0, LightChange.None);
        plan.Next(Row(200), 1 / 60f, LightChange.Sudden);
        Assert.Equal([200, 200], plan.Steps.Select(s => s.Count));
        // No step may hold a probe twice, since its rounds run at once.
        foreach (var step in plan.Steps) Assert.Equal(200, plan.Entries.Slice(step.First, step.Count).ToArray().Select(e => e.Probe & 0xffff).Distinct().Count());
        // Movement does not slow it down.
        plan.Next(Row(200), 2 / 60f, LightChange.Gradual);
        Assert.True(plan.Entries.ToArray().All(e => e.Probe >> 16 == 2));
        int tick = 3;
        for (; plan.Unsettled > 0; tick++) plan.Next(Row(200), tick / 60f, LightChange.None);
        Assert.InRange(tick, 40, 70);
    }

    [Fact]
    public void AChangeUpdatesEveryProbeAgainAndLargeBoxesTakeTurns()
    {
        var plan = new LiveLightPlan();
        plan.Next(Hall, 0, LightChange.None);
        plan.Next(Hall, 1 / 60f, LightChange.Sudden);
        Assert.Equal(2000, plan.Unsettled);
        var seen = Probes(plan);
        Assert.Equal(LiveLightPlan.Budget, seen.Count);
        for (int tick = 2; tick < 5; tick++)
        {
            plan.Next(Hall, tick / 60f, LightChange.None);
            Assert.Equal(LiveLightPlan.Budget, plan.Entries.Length);
            seen.UnionWith(Probes(plan));
        }
        Assert.Equal(2000, seen.Count);
    }

    [Fact]
    public void ProbesAroundAChangeTraceEveryTick()
    {
        var plan = new LiveLightPlan();
        plan.Next(Hall, 0, LightChange.None);
        var wall = new BatchBounds(new(9.2f, 0, 9.2f), new(9.8f, 3, 11));
        var seen = new HashSet<uint>();
        for (int tick = 1; tick <= 8; tick++)
        {
            plan.Next(Hall, tick / 60f, tick == 1 ? LightChange.Sudden : LightChange.None, wall);
            Assert.InRange(plan.Entries.Length, 1, LiveLightPlan.Budget);
            var near = plan.Entries.Slice(plan.Steps[0].First, plan.Steps[0].Count).ToArray().Select(e => Hall.Position((int)(e.Probe & 0xffff))).ToArray();
            Assert.InRange(near.Length, 100, LiveLightPlan.Budget / 2);
            Assert.All(near, p => Assert.True(Vector3.Distance(p, Vector3.Clamp(p, wall.Min, wall.Max)) < 6));
            Assert.Contains(new Vector3(9, 1, 10), near);
            seen.UnionWith(Probes(plan));
        }
        // The others still take their turns.
        Assert.Equal(2000, seen.Count);
        // A change outside the box or larger than it works too.
        float seconds = .2f;
        foreach (var box in new BatchBounds[] { new(new(-90), new(-80)), new(new(-90), new(90)) })
        {
            // Two ticks of work at most, however long the frame took.
            plan.Next(Hall, seconds += .1f, LightChange.Sudden, box);
            Assert.InRange(plan.Entries.Length, 1, 2 * LiveLightPlan.Budget);
        }
    }

    [Fact]
    public void FollowsTicksRatherThanFrames()
    {
        // The same second of game time at 30, 60 and 144 frames.
        foreach (int rate in new[] { 30, 60, 144 })
        {
            var plan = new LiveLightPlan();
            plan.Next(Row(5000), 100, LightChange.None);
            long total = 0;
            for (int frame = 1; frame <= rate; frame++)
            {
                plan.Next(Row(5000), 100 + (float)(frame * 60 / rate) / 60, frame == 1 ? LightChange.Sudden : LightChange.None);
                total += plan.Entries.Length;
            }
            Assert.Equal(60 * LiveLightPlan.Budget, total);
        }
    }

    [Fact]
    public void ASceneWithoutAClockSettlesOverItsFrames()
    {
        var plan = new LiveLightPlan();
        int frames = 0;
        do plan.Next(Row(5000), 0, LightChange.None);
        while (plan.Unsettled > 0 && ++frames < 1000);
        Assert.InRange(frames, 300, 500);
    }

    [Fact]
    public void ASeekForgetsTheLightBefore()
    {
        LiveLightPlan first = new(), second = new();
        first.Next(Row(3000), 20, LightChange.None);
        second.Next(Row(3000), 3, LightChange.None);
        for (int i = 1; i < 30; i++) second.Next(Row(3000), 3 + i / 60f, i == 4 ? LightChange.Sudden : LightChange.None);
        foreach (var seconds in new[] { 20f, 1 })
        {
            second.Next(Row(3000), seconds, LightChange.None);
            Assert.True(second.Starts);
        }
        second.Reset();
        second.Next(Row(3000), 1, LightChange.None);
        Assert.True(second.Starts);
        second.Next(Row(3000), 20, LightChange.None);
        Assert.Equal(first.Entries.ToArray(), second.Entries.ToArray());
        Assert.Equal(first.Steps, second.Steps);
    }

    [Fact]
    public void MeasuresWhatItTracesWithoutAGpu()
    {
        var scene = new Scene();
        Instance At(float x) => new(Matrix4x4.CreateTranslation(x, 0, 0), Vector4.One);
        scene.Batches.Add(new(Geometry.Cube, [At(0), At(3), At(500)]));
        var light = new LiveLight(Room);
        Assert.Equal((2, 12), light.Measure(scene));
        light.Add(new Batch(Geometry.Cube, [At(1)]));
        Assert.Equal((1, 12), light.Measure(scene));
        light.Clear();
        scene.Batches.Add(new(Geometry.Cube, [.. Enumerable.Repeat(At(0), LightScene.ObjectLimit)]));
        Assert.ThrowsAny<Exception>(() => light.Measure(scene));
    }
}
