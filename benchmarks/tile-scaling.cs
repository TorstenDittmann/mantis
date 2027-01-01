// DOTNET_TieredCompilation=0 dotnet run -c Release benchmarks/tile-scaling.cs
#:project ../src/Mantis.Core/Mantis.Core.csproj
#:property PublishAot=false
using System.Diagnostics;
using System.Globalization;
using Mantis.Core;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
Console.WriteLine("operation,size,median_us,p95_us,thread_bytes,result");
Bench("edges", 16, 32, () => AutoTile.FromEdges(0).Pick(TileSides.All));
Bench("blob", 47, 16, () => AutoTile.FromBlob(0).Pick(TileSides.All));
AutoTile.Rule[] rules = [.. Enumerable.Range(0, 64).Select(i => new AutoTile.Rule(TileSides.All, i, i + 1))];
var weighted = new AutoTile(rules);
Bench("weighted", rules.Length, 4, () =>
{
    int result = 0;
    for (int x = 0; x < 2048; x++) result += weighted.Pick((TileSides)(x & 255), x, x / 7, 19);
    return result;
});
foreach (int side in new[] { 32, 128 })
{
    var random = new Random(237);
    TileShape?[] shapes = [null, null, TileShape.Solid, TileShape.Solid, TileShape.RampUp, TileShape.RampDown, TileShape.Ledge];
    var cells = Enumerable.Range(0, side * side).Select(_ => shapes[random.Next(shapes.Length)]).ToArray();
    Bench("block", side, 1, () => new TileCollider(0, 0, side, side, 16, 16, (_, _) => TileShape.Solid).Edges.Length);
    Bench("mixed", side, 1, () => new TileCollider(0, 0, side, side, 16, 16, (x, y) => cells[y * side + x]).Edges.Length);
}

static void Bench(string operation, int size, int batch, Func<int> run)
{
    int expected = run();
    double[] samples = new double[31];
    for (int i = 0; i < 4 * batch; i++) run();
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
    Console.WriteLine($"{operation},{size},{samples[15]:F4},{samples[29]:F4},{bytes},{expected}");
}
