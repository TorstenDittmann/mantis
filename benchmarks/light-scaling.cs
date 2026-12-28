// dotnet run -c Release benchmarks/light-scaling.cs -- [check]
#:project ../src/Mantis.Rendering/Mantis.Rendering.csproj
#:property PublishAot=false
using System.Diagnostics;
using System.Globalization;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using Mantis.Rendering;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
var buffer = new LocalLightBuffer();
var random = new Random(731);
var scene = new Scene();
if (args is ["check"])
{
    // Reuse a single buffer through camera, budget, type and light-count changes.
    for (int frame = 0; frame < 256; frame++)
    {
        int count = (frame % 16) switch { 0 => 0, 1 => 1, 2 => 1024, _ => random.Next(1, 513) };
        scene.LocalLights = Lights(count, frame % 3 == 0, frame % 16 == 2 && frame % 32 == 2);
        scene.LocalShadowBudget = random.Next(97);
        bool flat = frame % 5 == 0;
        for (int step = 0; step < 3; step++)
        {
            if (step == 1 && count > 0) scene.LocalLights[0] = scene.LocalLights[0] with { Intensity = Vector3.Zero };
            View(step == 2 ? frame + 1 : frame, flat);
            buffer.Update(scene);
            using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            hash.AppendData(MemoryMarshal.AsBytes(buffer.Data.AsSpan()));
            hash.AppendData(MemoryMarshal.AsBytes(buffer.Texels.AsSpan(0, buffer.TextureRows * LocalLightBuffer.TextureWidth * 4)));
            hash.AppendData(MemoryMarshal.AsBytes(buffer.Tiles.AsSpan(0, buffer.ShadowFaces)));
            Console.WriteLine($"{frame},{step},{count},{buffer.VisibleLights},{buffer.Assignments},{buffer.Overflow},{buffer.ShadowsDropped},{buffer.ShadowFaces},{Convert.ToHexString(hash.GetHashAndReset())}");
        }
    }
    return;
}

Console.WriteLine("scene,lights,median_us,p95_us,thread_bytes,assignments,overflow,faces");
foreach (var (name, count, repeat) in new (string, int, int)[] {
    ("none",0,256), ("fixed",1,128), ("moving",1,96), ("fixed",16,64), ("moving",16,64),
    ("fixed",128,16), ("moving",128,16), ("ortho",128,16), ("shadow",128,12),
    ("moving",1024,3), ("shadow",1024,2), ("overflow",1024,1) })
{
    scene.LocalLights = Lights(count, name == "shadow", name == "overflow");
    scene.LocalShadowBudget = 96;
    var views = new Scene[16];
    for (int j = 0; j < views.Length; j++)
    {
        View(name == "fixed" ? 0 : j, name == "ortho");
        views[j] = new() { Lighting = scene.Lighting, LocalLights = scene.LocalLights,
            ViewProjection = scene.ViewProjection, LocalShadowBudget = scene.LocalShadowBudget };
    }
    int index = 0;
    void Run() { for (int i = 0; i < repeat; i++) buffer.Update(views[index++ & 15]); }
    var warm = Stopwatch.StartNew();
    do Run(); while (warm.ElapsedMilliseconds < 100);
    index = 0;
    double[] samples = new double[31];
    long allocated = GC.GetAllocatedBytesForCurrentThread();
    for (int i = 0; i < samples.Length; i++)
    {
        long start = Stopwatch.GetTimestamp();
        Run();
        samples[i] = Stopwatch.GetElapsedTime(start).TotalMicroseconds / repeat;
    }
    allocated = GC.GetAllocatedBytesForCurrentThread() - allocated;
    Array.Sort(samples);
    Console.WriteLine($"{name},{count},{samples[15]:F4},{samples[29]:F4},{(double)allocated/(31*repeat):F2},{buffer.Assignments},{buffer.Overflow},{buffer.ShadowFaces}");
}

void View(int frame, bool flat)
{
    var eye = new Vector3(2 * MathF.Sin(.1f * frame), 2, 4);
    scene.ViewProjection = Matrix4x4.CreateLookAt(eye, new(0, 1, -12), Vector3.UnitY) *
        (flat ? Matrix4x4.CreateOrthographic(24,16,.1f,150) : Matrix4x4.CreatePerspectiveFieldOfView(1.05f, 1.6f,.1f,150));
    scene.Lighting = new(Matrix4x4.Identity, new(eye, 0), new(Vector3.UnitY, 1), default, default);
}

LocalLight[] Lights(int count, bool shadows, bool overflow)
{
    var result = new LocalLight[count];
    for (int i = 0; i < count; i++)
    {
        var p = new Vector3(random.NextSingle()*24-12, random.NextSingle()*5, random.NextSingle()*34-29);
        float range = overflow ? 300 : .5f + random.NextSingle()*5;
        Vector3 power = new(.25f + random.NextSingle()*5);
        result[i] = (i % 5) switch {
            0 => LocalLight.Spot(p, power, range, -Vector3.UnitY, .25f, .62f, shadows),
            1 => LocalLight.Area(p, power, range, -Vector3.UnitY, 2, 1, shadows:shadows),
            _ => LocalLight.Point(p, power, range, shadows)
        };
    }
    return result;
}
