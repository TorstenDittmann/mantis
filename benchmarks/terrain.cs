// CPU cost of terrain queries, streaming and road edits. Run the same file against both builds.
// Usage: dotnet run -c Release benchmarks/terrain.cs
#:project ../src/Mantis.Core/Mantis.Core.csproj
#:property PublishAot=false
using System.Diagnostics;
using System.Numerics;
using System.Runtime.InteropServices;
using Mantis.Core;

Console.WriteLine($"{RuntimeInformation.FrameworkDescription}, {RuntimeInformation.OSDescription}, {RuntimeInformation.ProcessArchitecture}");
Console.WriteLine($"{"Operation",-32} {"µs/call",12} {"bytes/call",14} {"result",12}");
foreach (int radius in new[] { 48, 240, 1100 })
{
    var ground = new Terrain((x, z) => (x + z) / 256, capacity: 4096);
    ground.Stream(default, radius);
    int tiles = ground.Count;
    Measure($"Raycast, {tiles} tiles", 512, () =>
    {
        int sum = 0;
        for (int i = 0; i < 512; i++)
        {
            var origin = new Vector3(i % 32 - 16, 3, i / 32 - 8);
            if (ground.Raycast(origin, new(.2f, -1, .1f), 5, out var hit))
                sum = unchecked(sum * 31 + BitConverter.SingleToInt32Bits(hit.Distance));
        }
        return sum;
    });

    // Walk out and back at 3.75 units/second. Include the cost of loading the tiles that enter the disc.
    Measure($"Stream, radius {radius}", 256, () =>
    {
        int total = 0;
        for (int i = 1; i <= 256; i++)
        {
            ground.Stream(new(Math.Min(i, 256 - i) / 16f, 0), radius);
            total += ground.Count;
        }
        return total;
    });
}

foreach (int span in new[] { 128, 1024 })
{
    int depth = span * 3 / 4;
    Vector3 from = new(-span / 2, 3, -depth / 2), to = new(span / 2, 5, depth / 2);
    TerrainPath Road() => new([from, to], width: 2, shoulder: 1);
    Measure($"Build path, {span} × {depth}", 1, () => Road().Find(0, 0, out var p) ? (int)p.Height : -1);
    var road = Road();
    Measure($"Carve, {span} × {depth}", 1, () => new Terrain((_, _) => 0).Carve(road));
    Measure($"Grade, {span} × {depth}", 1, () => new Terrain((_, _) => 0).Grade(from, to, 1, 2));
}

// Each trial repeats a complete batch for at least 100 ms. Discard the warmup and report the median.
static void Measure(string name, int calls, Func<int> batch)
{
    var times = new double[5];
    var bytes = new double[5];
    int expected = batch();
    for (int trial = -1; trial < times.Length; trial++)
    {
        long before = GC.GetAllocatedBytesForCurrentThread();
        long start = Stopwatch.GetTimestamp();
        int count = 0;
        TimeSpan elapsed;
        do
        {
            if (batch() != expected) throw new InvalidOperationException($"{name} changed its result.");
            count += calls;
            elapsed = Stopwatch.GetElapsedTime(start);
        } while (elapsed.TotalMilliseconds < 100);
        if (trial < 0) continue;
        times[trial] = elapsed.TotalMicroseconds / count;
        bytes[trial] = (GC.GetAllocatedBytesForCurrentThread() - before) / (double)count;
    }
    Array.Sort(times);
    Array.Sort(bytes);
    Console.WriteLine($"{name,-32} {times[2],12:F3} {bytes[2],14:F0} {expected,12}");
}
