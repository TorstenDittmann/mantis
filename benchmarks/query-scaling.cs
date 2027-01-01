// DOTNET_TieredCompilation=0 dotnet run -c Release benchmarks/query-scaling.cs
#:project ../src/Mantis.Core/Mantis.Core.csproj
#:property PublishAot=false
using System.Diagnostics;
using System.Globalization;
using System.Numerics;
using Mantis.Core;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
Console.WriteLine("operation,bodies,median_us,p95_us,thread_bytes,result");
foreach (int count in new[] { 16, 256, 2048 })
{
    var world = new World2D(Vector2.Zero);
    Shape2D[] pair = [Shape2D.Circle(.75f, new(-.5f, 0)), Shape2D.Circle(.75f, new(.5f, 0))];
    for (int i = 0; i < count; i++) world.Add(RigidMotion.Kinematic, pair, new(i * 4 + 2, 0));
    var all = Shape2D.Box(2 * count, 4);
    var small = Shape2D.Circle(1);
    List<int> found = [];
    int batch = Math.Max(4, 4096 / count);
    Bench("list", count, batch, () => world.Overlap(all, new(count * 2, 0), found));
    if (!found.SequenceEqual(Enumerable.Range(0, count))) throw new Exception("Body order");
    Bench("any", count, Math.Max(batch, 64), () => world.Overlaps(all, new(count * 2, 0)) ? 1 : 0);
    Bench("miss", count, batch, () => world.Overlaps(small, new(-5, 0)) ? 1 : 0);
    Bench("last", count, batch, () => world.Overlaps(small, new(count * 4 - 2, 0)) ? 1 : 0);
    Bench("cast", count, batch, () => world.CastShape(small, new(-5, 0), new(count * 4, 0), out var hit) ? hit.Body : -1);
    Bench("idle", count, batch, () => { world.Step(); return world.Count; });
    var dynamicWorld = new World2D(Vector2.Zero) { SleepSeconds = 3600 };
    for (int i = 0; i < count; i++) dynamicWorld.Add(RigidMotion.Dynamic, small, new(4 * i, 0));
    Bench("awake", count, batch, () => { dynamicWorld.Step(); return dynamicWorld.Count; });
}

static void Bench(string operation, int count, int batch, Func<int> run)
{
    int expected = run();
    double[] samples = new double[51];
    for (int i = 0; i < 8 * batch; i++) run();
    long bytes = GC.GetAllocatedBytesForCurrentThread();
    for (int sample = 0; sample < samples.Length; sample++)
    {
        long start = Stopwatch.GetTimestamp();
        for (int i = 0; i < batch; i++)
            if (run() != expected) throw new Exception(operation);
        samples[sample] = Stopwatch.GetElapsedTime(start).TotalMicroseconds / batch;
    }
    bytes = (GC.GetAllocatedBytesForCurrentThread() - bytes) / (batch * samples.Length);
    Array.Sort(samples);
    Console.WriteLine($"{operation},{count},{samples[25]:F4},{samples[48]:F4},{bytes},{expected}");
}
