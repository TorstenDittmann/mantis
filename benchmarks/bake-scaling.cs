// dotnet run -c Release benchmarks/bake-scaling.cs -- [check]
#:project ../src/Mantis.Rendering/Mantis.Rendering.csproj
#:property PublishAot=false
using System.Diagnostics;
using System.Globalization;
using System.Numerics;
using System.Security.Cryptography;
using Mantis.Rendering;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
bool check = args.Contains("check");
var cube = new Mesh(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Material = new PbrMaterial(new(.6f,.3f,.8f,1), 0, .7f) };
Batch Box(Vector3 size, Vector3 at) => new(cube, [new(Matrix4x4.CreateScale(size) * Matrix4x4.CreateTranslation(at), Vector4.One)]);
Console.WriteLine(check ? "scene,threads,light,cache,blocks,traced,invalid" : "scene,threads,median_ms,p90_ms,allocated_bytes,probes,texels,invalid,traced");
foreach (var (name, side, samples, density) in new (string,int,int,int)[] {
    ("empty",8,32,0), ("probes",9,64,0), ("inside",11,16,0), ("all-inside",5,17,0),
    ("charts",0,16,7), ("cached-charts",0,16,12), ("mixed",6,33,4), ("cached-grid",14,16,0),
    ("record-grid",9,64,0), ("record-charts",0,16,7) })
{
    var bake = new LightBake("timing")
    {
        Sun = Vector3.Normalize(new(-1,.6f,.3f)), Samples = samples, Bounces = 2, TexelsPerMeter = Math.Max(1,density),
        ProbeSpacing = 1, ProbeVolume = side == 0 ? null : new(Vector3.Zero, new Vector3(side-1))
    };
    if (name is "inside" or "all-inside") bake.Add(Box(new(name == "inside" ? 8.6f : 10), new((side-1)*.5f)), false);
    else if (name != "empty")
    {
        bake.Add(Box(new(7,.5f,6), new(3,.2f,3)), density != 0);
        bake.Add(Box(new(.7f,4,5), new(4,2,3)), density != 0);
    }
    foreach (int threads in check || name == "mixed" ? new[] { 1, 4 } : new[] { 1 })
    {
        var cache = new LightBakeCache();
        var (light, report) = LightBaker.Bake(bake, cache, threads);
        if (check)
        {
            Console.WriteLine($"{name},{threads},{Hash(light.Save)},{Hash(cache.Save)},{report.Blocks},{report.BlocksBaked},{report.InvalidProbes}");
            var (again, hit) = LightBaker.Bake(bake, cache, threads);
            var (once, _) = LightBaker.Bake(bake, threads: threads);
            if (hit.BlocksBaked != 0 || Hash(again.Save) != Hash(light.Save) || Hash(once.Save) != Hash(light.Save)) throw new Exception(name);
            continue;
        }
        var reuse = name.StartsWith("cached", StringComparison.Ordinal) ? cache : null;
        bool record = name.StartsWith("record", StringComparison.Ordinal);
        var ms = new double[11];
        var bytes = new long[ms.Length];
        for (int i = -2; i < ms.Length; i++)
        {
            long allocated = GC.GetTotalAllocatedBytes(true);
            long start = Stopwatch.GetTimestamp();
            (light, report) = LightBaker.Bake(bake, record ? new LightBakeCache() : reuse, threads);
            double elapsed = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            if (i < 0) continue;
            ms[i] = elapsed;
            bytes[i] = GC.GetTotalAllocatedBytes(true) - allocated;
            if (report.BlocksBaked != (reuse == null ? report.Blocks : 0)) throw new Exception(name);
        }
        Array.Sort(ms);
        Array.Sort(bytes);
        Console.WriteLine($"{name},{threads},{ms[5]:F5},{ms[9]:F5},{bytes[5]},{report.Probes},{report.LightmapTexels},{report.InvalidProbes},{report.BlocksBaked}");
    }
}

static string Hash(Action<Stream> save)
{
    using var stream = new MemoryStream();
    save(stream);
    return Convert.ToHexString(SHA256.HashData(stream.ToArray()));
}
