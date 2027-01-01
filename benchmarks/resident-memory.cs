// What a large resident world costs on the graphics card: bytes per instance, and the time of each pass that draws it.
// Run the same file in two checkouts to compare them.
// dotnet run -c Release benchmarks/resident-memory.cs -- [pages, 32 by default] [capture-directory]
#:project ../src/Mantis.Native/Mantis.Native.csproj
#:property PublishAot=false
using System.Diagnostics;
using System.Globalization;
using System.Numerics;
using Mantis.Native;
using Mantis.Rendering;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
int pages = args.Length > 0 ? int.Parse(args[0]) : 32;
const int PerPage = 32768;
using var host = new NativeHost(1600, 900, true, "Resident memory", "review") { ProfileFrames = true };
host.ShadowScratchLimit = 256L << 20;
Console.WriteLine($"{host.Driver}, {pages * PerPage} instances");
Console.WriteLine("scene,shadows,gpu_bytes_per_instance,compute_ms,shadow_ms,depth_ms,opaque_ms,frame_ms,p95_ms,visible");
// A cube has few triangles for each instance. A ball has many vertices, and each of them reads its instance.
var cube = new Mesh(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Material = new PbrMaterial(Vector4.One, 0, .8f) };
var ball = Ball(20, 12);
foreach (var (name, mesh, scale) in new[] { ("cubes", cube, .5f), ("balls", ball, .3f) })
foreach (bool shadows in new[] { false, true })
{
    var world = new ResidentScene();
    int columns = Math.Max(1, (int)Math.Sqrt(pages));
    for (int p = 0; p < pages; p++)
    {
        // A page every way around the camera, each with its own thin patch of ground.
        var corner = new Vector3((p % columns - columns / 2f) * 40, 0, (p / columns - pages / columns / 2f) * 40);
        var instances = new Instance[PerPage];
        for (int i = 0; i < PerPage; i++)
            instances[i] = new(Matrix4x4.CreateScale(scale * (.5f + i % 7 * .1f)) * Matrix4x4.CreateRotationY(i % 31 * .2f) *
                Matrix4x4.CreateTranslation(corner + new Vector3(i % 181 * .22f, i % 5 * .6f, i / 181 * .22f)),
                new(.3f + i % 13 * .05f, .7f, .4f + p % 5 * .1f, 1));
        world.Add(new Batch(mesh, instances) { Passes = RenderPass.Both, Id = $"page{p}" });
    }
    host.GpuDrivenShadows = shadows;
    Scene View(int frame)
    {
        var eye = new Vector3(0, 9, 0);
        float turn = frame * .004f;
        var scene = new Scene
        {
            ViewProjection = Matrix4x4.CreateLookAt(eye, eye + new Vector3(MathF.Sin(turn), -.25f, MathF.Cos(turn)), Vector3.UnitY)
                * Matrix4x4.CreatePerspectiveFieldOfView(1, 16 / 9f, .1f, 160),
            Lighting = new(Matrix4x4.Identity, new(eye, 0), new(Vector3.Normalize(new(-.6f, .8f, .25f)), 1.5f), default, default)
        };
        if (shadows) scene.SunShadows = new() { Cascades = 3, Distance = 80, Resolution = 1024 };
        world.AppendTo(scene);
        return scene;
    }
    // Look around once, so that every page has been in view.
    for (int i = 0; i < 16; i++) host.Draw(View(i * 100));
    var watch = Stopwatch.StartNew();
    do host.Draw(View(0)); while (host.GpuTimingStatus == "calibrating" && watch.Elapsed.TotalSeconds < 8);
    if (host.GpuTimingStatus != "timestamps") throw new Exception(host.GpuTimingStatus);
    const int Frames = 61;
    FrameStage[] stages = [FrameStage.Compute, FrameStage.Shadow, FrameStage.Depth, FrameStage.Opaque];
    var gpu = stages.Select(_ => new double[Frames]).ToArray();
    var wall = new double[Frames];
    for (int frame = -10; frame < Frames; frame++)
    {
        var scene = View(frame);
        long start = Stopwatch.GetTimestamp();
        host.Draw(scene);
        if (frame < 0) continue;
        wall[frame] = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
        for (int s = 0; s < stages.Length; s++) gpu[s][frame] = host.GpuStageMs(stages[s]) ?? 0;
    }
    long bytes = host.GeometryBytes + host.ResidentScratchBytes;
    foreach (var times in gpu) Array.Sort(times);
    Array.Sort(wall);
    host.CaptureResidentCounts = true;
    host.Draw(View(7));
    host.CaptureResidentCounts = false;
    Console.WriteLine($"{name},{shadows},{bytes / (double)(pages * PerPage):F1},{string.Join(',', gpu.Select(static t => t[Frames / 2].ToString("F3")))},{wall[Frames / 2]:F3},{wall[Frames * 95 / 100]:F3},{host.ResidentVisible}");
    if (args.Length > 1)
    {
        Directory.CreateDirectory(args[1]);
        for (int sample = 0; sample < 3; sample++) host.Draw(View(sample * 300), Path.Combine(args[1], $"{name}-{shadows}-{sample}.png"));
    }
}

static Mesh Ball(int around, int up)
{
    var vertices = new List<Vertex>();
    var indices = new List<uint>();
    for (int y = 0; y <= up; y++)
        for (int x = 0; x <= around; x++)
        {
            var (s, c) = MathF.SinCos(x * MathF.Tau / around);
            var (h, v) = MathF.SinCos(y * MathF.PI / up);
            var normal = new Vector3(h * c, v, h * s);
            vertices.Add(new(normal * .5f, normal, Vector4.One, new((float)x / around, (float)y / up)));
            if (y == up || x == around) continue;
            uint at = (uint)(y * (around + 1) + x), below = at + (uint)around + 1;
            indices.AddRange([at, at + 1, below, at + 1, below + 1, below]);
        }
    return new Mesh([.. vertices], [.. indices]) { Material = new PbrMaterial(Vector4.One, 0, .8f) };
}
