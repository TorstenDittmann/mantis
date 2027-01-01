// dotnet run -c Release benchmarks/occlusion-scaling.cs -- [capture-directory]
#:project ../src/Mantis.Native/Mantis.Native.csproj
#:property PublishAot=false
using System.Diagnostics;
using System.Globalization;
using System.Numerics;
using Mantis.Native;
using Mantis.Rendering;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
foreach (var (width, height) in new[] { (960, 540), (1919, 1079) })
{
    using var host = new NativeHost(width, height, true, "Ambient occlusion", "review") { ProfileFrames = true };
    if (width == 960)
    {
        Console.WriteLine(host.Driver);
        Console.WriteLine("scene,width,height,gpu_ms,draw_ms,p95_ms");
    }
    var sky = EnvironmentMap.Bake(32, 16, Enumerable.Repeat(new Vector3(.55f, .62f, .7f), 512).ToArray(), 8, 32);
    var scene = new Scene { Environment = new EnvironmentLighting(sky), ClearColor = new(.05f, .03f, .01f, 1) };
    var mesh = new Mesh(Geometry.Cube.Vertices, Geometry.Cube.Indices)
    {
        Material = new PbrMaterial(new(.8f, .74f, .6f, 1), 0, .85f)
    };
    var objects = new List<Instance>();
    void Box(Vector3 center, Vector3 size) =>
        objects.Add(new(Matrix4x4.CreateScale(size) * Matrix4x4.CreateTranslation(center), Vector4.One));
    Box(new(0, -.1f, 0), new(60, .2f, 60));
    for (int z = 0; z < 10; z++)
        for (int x = -10; x <= 10; x++)
        {
            float h = .3f + (x * x + z * 7) % 13 * .16f;
            Box(new(1.4f * x, h * .5f, 3 - 1.5f * z), new(.92f, h, .92f));
        }
    scene.Batches.Add(new Batch(mesh, [.. objects]) { Passes = RenderPass.Color });
    foreach (int samples in new[] { 1, 8, 12, 16 })
    foreach (bool half in new[] { false, true })
    {
        string mode = (half ? "half" : "full") + samples;
        scene.CameraShot++;
        scene.AmbientOcclusion = new AmbientOcclusion(.85f, 1.6f, samples) { HalfResolution = half };
        void Frame(int index)
        {
            var eye = new Vector3(.012f * index, 4, 8);
            var projection = index < 0 ? Matrix4x4.CreateOrthographic(18, 18f * height / width, .1f, 100)
                : Matrix4x4.CreatePerspectiveFieldOfView(1, (float)width / height, .1f, 100);
            scene.ViewProjection = Matrix4x4.CreateLookAt(eye, new(0, 0, -2), Vector3.UnitY) * projection;
            scene.Lighting = new Lighting(Matrix4x4.Identity, new(eye, 0), new(0, 0, 0, 1), default, default);
        }
        Frame(0);
        host.Draw(scene);
        if (host.OcclusionSamples != samples || host.OcclusionHalfResolution != half) throw new Exception(mode);
        if (args.Length != 0)
        {
            Directory.CreateDirectory(args[0]);
            for (int f = 1; f <= 3; f++)
            {
                Frame(f == 3 ? -1 : f * 41);
                host.Draw(scene, Path.Combine(args[0], $"{width}-{mode}-{f}.png"));
            }
            continue;
        }
        var watch = Stopwatch.StartNew();
        while (host.GpuTimingStatus == "calibrating" && watch.Elapsed.TotalSeconds < 8) host.Draw(scene);
        if (host.GpuTimingStatus != "timestamps") throw new Exception(host.GpuTimingStatus);
        double[] gpu = new double[101], wall = new double[101];
        for (int i = -35; i < gpu.Length; i++)
        {
            Frame(i + 36);
            long start = Stopwatch.GetTimestamp();
            host.Draw(scene);
            if (i < 0) continue;
            wall[i] = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            gpu[i] = host.GpuStageMs(FrameStage.Occlusion) ?? throw new Exception("No occlusion timestamp");
        }
        Array.Sort(gpu);
        Array.Sort(wall);
        Console.WriteLine($"{mode},{width},{height},{gpu[50]:F6},{wall[50]:F6},{wall[95]:F6}");
    }
}
