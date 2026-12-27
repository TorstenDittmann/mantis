// dotnet run -c Release benchmarks/static-scaling.cs -- [check]
#:project ../src/Mantis.Rendering/Mantis.Rendering.csproj
#:property PublishAot=false
using System.Diagnostics;
using System.Globalization;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using Mantis.Rendering;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
bool check = args.Contains("check");
Console.WriteLine(check ? "case,count,hash" : "case,count,median_ms,p90_ms,allocated_bytes,result");
foreach (int n in new[] { 256, 4096, 65536 })
{
    var r = new Random(404);
    var items = Enumerable.Range(0, n).Select(i =>
        new Instance(Matrix4x4.CreateScale(.03f) * Matrix4x4.CreateRotationY(i) *
            Matrix4x4.CreateTranslation(r.NextSingle() * 20 - 10, r.NextSingle() * 10 - 5, r.NextSingle()), new(i))).ToArray();
    Batch[] opaque = [new(Geometry.Cube, items) { Passes = RenderPass.Color }];
    Batch[] blend = [opaque[0] with { Passes = RenderPass.Transparent }];
    Batch[] separate = items.Chunk(16).Select(chunk => new Batch(Geometry.Cube, chunk)).ToArray();
    if (check)
    {
        foreach (var (batches, name) in new[] { (opaque,"opaque"), (blend,"blend"), (separate,"separate") })
        foreach (int limit in new[] { 3, 64, 257, n })
        {
            var geometry = new StaticGeometry(batches, limit);
            using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            var scene = new Scene();
            foreach (float scale in new[] { .05f, .25f, 1, 5 })
            for (int frame = -2; frame <= 2; frame++)
            {
                scene.Batches.Clear();
                scene.ViewProjection = Matrix4x4.CreateTranslation(frame, 0, 0) * Matrix4x4.CreateScale(scale, scale, 1);
                scene.Lighting = frame < 0 ? new Lighting(Matrix4x4.Identity, default, default, default, default) : null;
                geometry.AppendVisible(scene);
                hash.AppendData(BitConverter.GetBytes(scene.Batches.Count));
                foreach (var b in scene.Batches)
                {
                    hash.AppendData(BitConverter.GetBytes((int)b.Passes));
                    hash.AppendData(BitConverter.GetBytes(b.Instances.Length));
                    hash.AppendData(MemoryMarshal.AsBytes(b.Instances.AsSpan()));
                }
            }
            Console.WriteLine($"{name}-{limit},{n},{Convert.ToHexString(hash.GetHashAndReset())}");
        }
        continue;
    }
    int repeat = Math.Max(1, 16384 / n);
    Time("opaque", n, repeat, () => new StaticGeometry(opaque, 64).ClusterCount);
    Time("blend", n, repeat, () => new StaticGeometry(blend, 64).ClusterCount);
    Time("separate", n, repeat, () => new StaticGeometry(separate, 64).ClusterCount);
    if (n < 65536) continue;
    var world = new StaticGeometry(opaque, 64);
    var view = new Scene();
    foreach (var (name, scale) in new[] { ("all", .05f), ("part", .5f), ("narrow", 5f) })
    {
        view.ViewProjection = Matrix4x4.CreateScale(scale, scale, 1);
        Time(name, n, 128, () => { view.Batches.Clear(); world.AppendVisible(view); return view.Batches.Count; });
    }
}
foreach (int side in check ? new[] { 2, 6, 18, 64, 126, 512, 1024 } : new[] { 64, 512, 1024 })
foreach (int reach in check ? new[] { 0, 1, 2, 5, 16, 61, 5000 } : new[] { 0, 16 })
{
    GroundMist Build() => GroundMist.Over((x,z) => x * .3f - z * .23f + (int)(x * z) % 71, new(-60,-20), 1, side, reach, .5f);
    if (check)
        Console.WriteLine($"mist-{reach},{side},{Convert.ToHexString(SHA256.HashData(MemoryMarshal.AsBytes(Build().Points)))}");
    else
        Time($"mist-{reach}", side, Math.Max(1, 131072 / (side * side)), () => BitConverter.SingleToInt32Bits(Build().Points[side].X));
}

static void Time(string name, int n, int repeat, Func<int> run)
{
    double[] ms = new double[15];
    long[] bytes = new long[ms.Length];
    int result = run();
    for (int i = -5; i < ms.Length; i++)
    {
        long allocated = GC.GetAllocatedBytesForCurrentThread();
        long start = Stopwatch.GetTimestamp();
        for (int j = 0; j < repeat; j++)
            if (result != run()) throw new Exception(name);
        double duration = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
        if (i < 0) continue;
        ms[i] = duration / repeat;
        bytes[i] = (GC.GetAllocatedBytesForCurrentThread() - allocated) / repeat;
    }
    Array.Sort(ms);
    Array.Sort(bytes);
    Console.WriteLine($"{name},{n},{ms[7]:F7},{ms[13]:F7},{bytes[7]},{result}");
}
