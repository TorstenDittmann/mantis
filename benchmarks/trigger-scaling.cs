// DOTNET_TieredCompilation=0 dotnet run -c Release benchmarks/trigger-scaling.cs
#:project ../src/Mantis.Core/Mantis.Core.csproj
#:property PublishAot=false
using System.Diagnostics;
using System.Globalization;
using System.Numerics;
using System.Security.Cryptography;
using Mantis.Core;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
Console.WriteLine("triggers,bodies,parts,overlap,median_step_us,p95_step_us,thread_bytes,events,save");
foreach (var (areas, count, parts, overlap) in new[] { (1, 16, 1, true), (16, 512, 2, false), (8, 128, 1, true), (16, 512, 2, true), (32, 512, 2, true) })
{
    var world = new World2D(Vector2.Zero);
    for (int i = 0; i < areas; i++)
        world.AddTrigger([Shape2D.Box(2 * count, 10)], new(2 * count, overlap ? i * .1f : i + 20));
    var shapes = new[] { Shape2D.Circle(.75f, new(-.5f, 0)), Shape2D.Circle(.75f, new(.5f, 0)) };
    for (int i = 0; i < count; i++) world.Add(RigidMotion.Kinematic, shapes.AsSpan(0, parts), new(i * 4 + 2, 0));
    world.Step();
    int events = world.TriggerEvents.Length;
    if (events != (overlap ? areas * count : 0)) throw new Exception("Unexpected overlap count");
    for (int i = 0; i < 12; i++) world.Step();
    double[] times = new double[101];
    long before = GC.GetAllocatedBytesForCurrentThread();
    for (int i = 0; i < times.Length; i++)
    {
        long start = Stopwatch.GetTimestamp();
        world.Step();
        times[i] = Stopwatch.GetElapsedTime(start).TotalMicroseconds;
        if (!world.TriggerEvents.IsEmpty) throw new Exception("Duplicate event");
    }
    long bytes = GC.GetAllocatedBytesForCurrentThread() - before;
    Array.Sort(times);
    Console.WriteLine($"{areas},{count},{parts},{overlap},{times[50]:F2},{times[95]:F2},{bytes / times.Length},{events},{Convert.ToHexString(SHA256.HashData(world.Save()))}");
}
