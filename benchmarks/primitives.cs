// Run with DOTNET_TieredCompilation=0 dotnet run -c Release benchmarks/primitives.cs
// Report median elapsed time and thread allocations per operation after warming each workload.
#:project ../src/Mantis.Game/Mantis.Game.csproj
#:property PublishAot=false
using System.Diagnostics;
using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;

// A clear lane beside a row of obstacles. Alternate the direction of travel.
var world = new RigidWorld();
var box = RigidShape.Box(new(.3f));
for (int z = 0; z < 64; z++)
    for (int x = 0; x < 64; x++)
        world.Add(RigidMotion.Static, [box], new(x, 0, z));
var probe = RigidShape.Sphere(.1f);
Vector3 End(int i) => new((i & 1) == 0 ? -1 : 64, 0, (i >> 1) % 64);
Measure("ray, nearest", 4096, i => world.CastRay(End(i), End(i ^ 1), out var hit) ? hit.Body : -1);
Measure("ray, blocked", 4096, i => world.TestRay(End(i), End(i ^ 1)) ? 1 : 0);
Measure("ray, clear", 4096, i => world.TestRay(End(i) + new Vector3(0, 0, .5f), End(i ^ 1) + new Vector3(0, 0, .5f)) ? 1 : 0);
Measure("sphere, nearest", 512, i => world.CastShape(probe, End(i), End(i ^ 1), out var hit) ? hit.Body : -1);
Measure("sphere, blocked", 512, i => world.TestShape(probe, End(i), End(i ^ 1)) ? 1 : 0);
Measure("sphere, overlap", 4096, i => world.Overlaps(RigidShape.Sphere(5), new(32, 0, i % 64)) ? 1 : 0);

var hull = ConvexHull.Cylinder(1, .5f);
Measure("cylinder mesh", 1024, _ => Geometry.Hull(hull).VertexCount);

const int count = 4096;
var timeline = new Timeline(count, Enumerable.Range(0, count).Select(i => new TimelineCue(i, "step")));
var player = new TimelinePlayer();
Measure("timeline tick", count * 4, i =>
{
    if (i % count == 0) player.Play(timeline);
    player.Advance();
    return player.Cues.Length;
});
var track = new TimelineTrack<int>([.. Enumerable.Range(0, count).Select(i => new TimelineClip<int>(i, i, 2))]);
Measure("track sample", count * 4, i =>
{
    int sum = 0;
    foreach (var clip in track.At(i % count + .5)) sum += clip.Item;
    return sum;
});

var mixer = new SoundMixer(48_000);
var layout = new AudioMixer();
var block = new float[SoundMixer.BlockFrames * 2];
mixer.Configure(layout);
Measure("idle, 6 buses", 4096, _ => mixer.Mix(block) ? 1 : 0);
var clip = new SoundClip([.25f, -.25f, .125f, -.125f], 48_000, 1);
mixer.Start(0, clip, true, new VoiceMix(1, 1) { Bus = layout.Bus(AudioGroup.Effects).Index }, 0);
Measure("one voice, 6 buses", 2048, _ => mixer.Mix(block) ? (int)(block[0] * 4) : 0);
while (layout.Buses.Count < SoundMixer.MaxBuses) layout.AddBus($"bus-{layout.Buses.Count}");
mixer.Configure(layout);
Measure("one voice, 32 buses", 2048, _ => mixer.Mix(block) ? (int)(block[0] * 4) : 0);

static void Measure(string name, int count, Func<int, int> run)
{
    var times = new double[7];
    long bytes = 0;
    int check = 0;
    for (int round = -1; round < times.Length; round++)
    {
        int sum = 0;
        long before = GC.GetAllocatedBytesForCurrentThread();
        long start = Stopwatch.GetTimestamp();
        for (int i = 0; i < count; i++) sum += run(i);
        var elapsed = Stopwatch.GetElapsedTime(start);
        bytes = GC.GetAllocatedBytesForCurrentThread() - before;
        if (round < 0) check = sum;
        else
        {
            if (check != sum) throw new InvalidOperationException($"Inconsistent result for {name}");
            times[round] = elapsed.TotalNanoseconds / count;
        }
    }
    Array.Sort(times);
    Console.WriteLine($"{name,-22} {times[times.Length / 2],10:F1} ns {bytes / (double)count,8:F1} B {check,10}");
}
