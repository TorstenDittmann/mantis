// dotnet run -c Release benchmarks/low-poly.cs
// Measure application-side grouping, including refreshing culling bounds (no driver).
#:project ../src/Mantis.Rendering/Mantis.Rendering.csproj
#:property PublishAot=false
using System.Diagnostics;
using System.Numerics;
using System.Text.Json;
using Mantis.Rendering;

var mesh = Solid.Icosphere(1).Mesh;
foreach (int count in new[] { 512, 16384 })
foreach (string pattern in new[] { "same", "one", "all", "alternating" })
{
    var items = new Instance[count];
    var batcher = new InstanceBatcher();
    var scene = new Scene();
    for (int i = 0; i < count; i++) items[i] = new(Matrix4x4.CreateTranslation(i % 128, 0, i / 128), Vector4.One);
    int frames = 4194304 / count;
    for (int i = 0; i < 128; i++) Draw();
    var time = new double[frames];
    long before = GC.GetAllocatedBytesForCurrentThread();
    for (int i = 0; i < frames; i++)
    {
        if (pattern is "all" or "one")
            for (int j = 0; j < (pattern == "all" ? count : 1); j++)
                items[j] = items[j] with { Color = i % 2 == 0 ? Vector4.One : Vector4.UnitW };
        long start = Stopwatch.GetTimestamp();
        Draw();
        time[i] = Stopwatch.GetElapsedTime(start).TotalMicroseconds;
    }
    long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
    Array.Sort(time);
    Console.WriteLine(JsonSerializer.Serialize(new { count, pattern, frames, medianUs = time[frames / 2],
        p95Us = time[(int)(frames * .95)], allocated, batches = scene.Batches.Count }));

    void Draw()
    {
        batcher.Clear();
        scene.Batches.Clear();
        for (int j = 0; j < count; j++)
        {
            var shape = pattern == "alternating" && j % 2 == 0 ? Geometry.Cube : mesh;
            batcher.Add(shape, items[j].Model, items[j].Color);
        }
        batcher.AppendTo(scene);
        foreach (var batch in scene.Batches) InstanceBlocks.Of(batch);
    }
}
