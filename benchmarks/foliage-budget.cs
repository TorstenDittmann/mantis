// CPU time to prepare resident plant draws on preloaded terrain, excluding GPU work.
// Run the same file against both builds with dotnet run -c Release benchmarks/foliage-budget.cs
#:project ../src/Mantis.Rendering/Mantis.Rendering.csproj
#:property PublishAot=false
using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using Mantis.Core;
using Mantis.Rendering;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
Console.WriteLine($"{RuntimeInformation.FrameworkDescription}, {RuntimeInformation.OSDescription}, {RuntimeInformation.ProcessArchitecture}");
Console.WriteLine($"{"Tiles × layers",-16} {"Spacing",7} {"Budget",10} {"First ms",10} {"Steady µs",11} {"Plants",8} {"Draws",6} {"Instance bytes",14} {"Draw digest",16}");
Measure(8, 2, 4, 32);
Measure(16, 8, 8, 32);
Measure(16, 8, 8, 1);
Measure(16, 8, 8, null);
Measure(32, 4, 16, 32);

static void Measure(int side, int kinds, int spacing, int? mib)
{
    var ground = new Terrain(static (_, _) => 0, capacity: side * side);
    for (int z = -side / 2; z < side / 2; z++)
        for (int x = -side / 2; x < side / 2; x++) ground.Load(new(x, z));
    var layers = Enumerable.Range(0, kinds).Select(i =>
        new FoliageLayer(new TerrainScatter((ulong)i, spacing), new FoliageLevel(0, Geometry.Cube))
        { Reach = side * ground.TileSize }).ToArray();
    using var foliage = new TerrainFoliage(ground, layers) { MaxInstanceBytes = mib is int m ? (long)m << 20 : long.MaxValue };
    var scene = new Scene { Lighting = new Lighting() };
    var first = new double[5];
    var steady = new double[5];
    string? digest = null;
    for (int trial = -1; trial < first.Length; trial++)
    {
        // Discard the warmup. Start every trial with no plants, then hold the same view.
        foliage.Clear();
        scene.Batches.Clear();
        long start = Stopwatch.GetTimestamp();
        foliage.Append(scene);
        double loaded = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
        CheckDraws();
        const int frames = 32;
        start = Stopwatch.GetTimestamp();
        for (int i = 0; i < frames; i++)
        {
            scene.Batches.Clear();
            foliage.Append(scene);
        }
        double held = Stopwatch.GetElapsedTime(start).TotalMicroseconds / frames;
        CheckDraws();
        if (trial < 0) continue;
        first[trial] = loaded;
        steady[trial] = held;
    }
    Array.Sort(first);
    Array.Sort(steady);
    string size = $"{ground.Count} × {kinds}", budget = mib is null ? "unlimited" : $"{mib} MiB";
    Console.WriteLine($"{size,-16} {spacing,7} {budget,10} {first[2],10:F3} {steady[2],11:F3} {foliage.Plants,8} {scene.Batches.Count,6} {foliage.InstanceBytes,14} {digest,16}");

    void CheckDraws()
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        foreach (var batch in scene.Batches)
        {
            hash.AppendData(BitConverter.GetBytes(batch.Instances.Length));
            hash.AppendData(MemoryMarshal.AsBytes(batch.Instances.AsSpan()));
        }
        string result = Convert.ToHexString(hash.GetHashAndReset())[..16];
        digest ??= result;
        if (result != digest || foliage.Waiting != 0 || foliage.InstanceBytes > foliage.MaxInstanceBytes)
            throw new InvalidOperationException("The view changed, was incomplete or exceeded the budget.");
    }
}
