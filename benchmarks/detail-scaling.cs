// DOTNET_TieredCompilation=0 dotnet run -c Release benchmarks/detail-scaling.cs
#:project ../src/Mantis.Native/Mantis.Native.csproj
#:property PublishAot=false
using System.Diagnostics;
using System.Globalization;
using System.Numerics;
using System.Reflection;
using Mantis.Graphics;
using Mantis.Native;
using Mantis.Rendering;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
using var host = new NativeHost(320, 180, true, "Detail scaling", "standard");
Console.WriteLine(host.Driver);
Console.WriteLine("case,count,median_us,p95_us,thread_bytes,result");
// Bind before timing. Use the real detail planner, without reads or uploads in the measured calls.
var update = typeof(GpuHost).GetMethod("UpdateDetails", BindingFlags.Instance | BindingFlags.NonPublic)!
    .CreateDelegate<Action<Scene, DetailStream, bool>>(host);
var drop = typeof(GpuHost).GetMethod("DropDetails", BindingFlags.Instance | BindingFlags.NonPublic)!
    .CreateDelegate<Action>(host);
foreach (int count in new[] { 0, 16, 256, 2048 })
{
    drop();
    int repeats = 8192 / Math.Max(count, 32);
    var stream = new DetailStream { GpuBytes = 0 };
    var scene = new Scene { Details = stream, ViewProjection = Matrix4x4.Identity };
    var random = new Random(19);
    var batches = new List<Batch>();
    for (int i = 0; i < count; i++)
    {
        var point = new Vector3(random.Next(64) / 64f, 0, .5f);
        var model = Matrix4x4.CreateTranslation(point);
        var stored = new StoredGeometry(3, 3, new(new(-.1f), new(.1f)), _ => throw new Exception("Unexpected load"));
        scene.Batches.Add(new(new Mesh(stored), [new(model, Vector4.One)]) { Bounds = new(point, point) });
        batches.Add(new(Geometry.Cube, [new(model, Vector4.One)]) { Bounds = new(point, point), Passes = RenderPass.Transparent });
    }
    foreach (bool wait in new[] { false, true })
    {
        stream.Wait = wait;
        Measure(wait ? "wait" : "stream", count, repeats, () =>
        {
            update(scene, stream, wait);
            return stream.Stats.Fallbacks;
        });
        if (stream.Stats.Fallbacks != count || stream.Stats.Reads != 0) throw new Exception("Wrong fallback count");
    }
    if (count == 0) continue;
    bool flip = false;
    Measure("reorder", count, repeats, () => TransparentOrder.Sort(batches, (flip = !flip) ? Vector3.UnitX : -Vector3.UnitX) ? 1 : 0);
    TransparentOrder.Sort(batches, Vector3.Zero);
    Measure("ordered", count, repeats, () => TransparentOrder.Sort(batches, Vector3.Zero) ? 1 : 0);
}

// Use the same stored image in the color and data slots. Both must count against the budget.
var preview = new PreparedTexture(1, 1, TextureRole.Color, 1, [new(TextureFormat.Rgba8, 1, 1, new byte[4])]);
foreach (int count in new[] { 16, 256, 2048 })
{
    drop();
    var stream = new DetailStream { GpuBytes = 0 };
    var scene = new Scene { Details = stream, ViewProjection = Matrix4x4.Identity };
    var random = new Random(19);
    for (int i = 0; i < count; i++)
    {
        var point = new Vector3(random.Next(64) / 64f, 0, .5f);
        var map = new TextureMap(new Atlas(preview, new StoredLevels(256, 256, 1, (_, _, _, _) => throw new Exception("Unexpected load"))));
        var mesh = new Mesh(Geometry.Cube.Vertices, Geometry.Cube.Indices)
        {
            Material = new(Vector4.One, 0, .8f), Maps = new(BaseColor: map, Occlusion: map),
            Uv1 = new Vector2[Geometry.Cube.VertexCount]
        };
        scene.Batches.Add(new(mesh, [new(Matrix4x4.CreateTranslation(point), Vector4.One)]) { Bounds = new(point, point) });
    }
    Measure("images", count, 4096 / Math.Max(count, 32), () =>
    {
        update(scene, stream, false);
        return stream.Stats.Fallbacks;
    });
    if (stream.Stats.Fallbacks != count * 2 || stream.Stats.Reads != 0) throw new Exception("Image keys were merged or loaded");
}

static void Measure(string name, int count, int repeats, Func<int> run)
{
    var samples = new double[51];
    long result = 0;
    for (int i = 0; i < repeats * 8; i++) run();
    long bytes = GC.GetAllocatedBytesForCurrentThread();
    for (int i = 0; i < samples.Length; i++)
    {
        long start = Stopwatch.GetTimestamp();
        for (int j = 0; j < repeats; j++) result += run();
        samples[i] = Stopwatch.GetElapsedTime(start).TotalMicroseconds / repeats;
    }
    bytes = GC.GetAllocatedBytesForCurrentThread() - bytes;
    Array.Sort(samples);
    Console.WriteLine($"{name},{count},{samples[25]:F5},{samples[48]:F5},{(double)bytes / (samples.Length * repeats):F1},{result}");
}
