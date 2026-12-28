// dotnet run -c Release benchmarks/sky-scaling.cs -- [check]
#:project ../src/Mantis.Rendering/Mantis.Rendering.csproj
#:property PublishAot=false
using System.Diagnostics;
using System.Globalization;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using Mantis.Rendering;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
if (args.Contains("check"))
{
    Console.WriteLine("case,size,sha256");
    foreach (int size in new[] { 4, 7, 16, 32, 64 })
    {
        var sky = new DaySky(new() { EnvironmentSize = size, North = .321f });
        int i = 0;
        foreach (double t in new[] { 0, 3.5, 5.7, 12, 12.00001, 17, 19.35, 20, 24.2, 502, 0 })
        {
            var f = sky.At(t, new(i % 3 * .33f, i % 4 * .25f) { Storm = i % 5 * .25f });
            using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            hash.AppendData(MemoryMarshal.AsBytes(f.Environment.Map.Pixels.AsSpan()));
            Vector3[] light = [f.SunDirection, f.MoonDirection, f.SkyLight, f.GroundLight, f.SunLight, f.ClearLight,
                f.Radiance(Vector3.UnitY), f.Radiance(Vector3.UnitZ), f.Radiance(f.SunDirection),
                new(f.Exposure, f.Environment.Intensity, f.Environment.Rotation)];
            hash.AppendData(MemoryMarshal.AsBytes(light.AsSpan()));
            Console.WriteLine($"frame-{i++},{size},{Convert.ToHexString(hash.GetHashAndReset())}");
        }
    }
    return;
}
Console.WriteLine("case,size,median_ms,p90_ms,allocated_bytes");
var map = EnvironmentMap.Bake(2, 1, [Vector3.One, Vector3.Zero], 8, 4);
foreach (int count in new[] { 0, 1, 4 })
{
    var scene = new Scene { Environment = new EnvironmentLighting(map), Lighting = new Lighting() };
    for (int i = 0; i < count; i++)
        scene.LiveReflections.Add(new LiveReflection(new(i), new(5), size: 64));
    var buffer = new ReflectionBuffer();
    var known = buffer.Atlas(scene);
    Time("atlas", count, 32768, i =>
    {
        if (!ReferenceEquals(known, buffer.Atlas(scene))) throw new Exception("Unexpected atlas change");
    });
}
foreach (int size in new[] { 8, 16, 32 })
{
    var settings = new DaySkySettings { EnvironmentSize = size };
    // Each map size starts cold once per process. Later skies share the sample pattern.
    long allocated = GC.GetAllocatedBytesForCurrentThread();
    long start = Stopwatch.GetTimestamp();
    var sky = new DaySky(settings);
    double elapsed = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
    long bytes = GC.GetAllocatedBytesForCurrentThread() - allocated;
    Console.WriteLine($"init,{size},{elapsed:F7},{elapsed:F7},{bytes}");
    Time("first", size, 1, i => _ = new DaySky(settings).At(12));
    for (int i = 0; i < 1024; i++) sky.At(12);
    Time("still", size, 512, i => _ = sky.At(12));
    Time("clouds", size, 16, i => _ = sky.At(12, new((i & 1) * .5f)));
    for (int i = 0; i < 1024; i++) sky.At(0);
    Time("night", size, 16, i => _ = sky.At(0, new((i & 1) * .5f)));
}

static void Time(string name, int size, int repeat, Action<int> run)
{
    double[] ms = new double[11];
    long[] bytes = new long[ms.Length];
    for (int i = -3; i < ms.Length; i++)
    {
        long allocated = GC.GetAllocatedBytesForCurrentThread();
        long start = Stopwatch.GetTimestamp();
        for (int j = 0; j < repeat; j++) run(j);
        double duration = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
        if (i < 0) continue;
        ms[i] = duration / repeat;
        bytes[i] = (GC.GetAllocatedBytesForCurrentThread() - allocated) / repeat;
    }
    Array.Sort(ms);
    Array.Sort(bytes);
    Console.WriteLine($"{name},{size},{ms[5]:F7},{ms[9]:F7},{bytes[5]}");
}
