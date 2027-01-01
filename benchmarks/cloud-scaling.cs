// dotnet run -c Release benchmarks/cloud-scaling.cs -- [capture-directory]
#:project ../src/Mantis.Native/Mantis.Native.csproj
#:property PublishAot=false
using System.Diagnostics;
using System.Globalization;
using System.Numerics;
using Mantis.Native;
using Mantis.Rendering;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
foreach (var (width, height) in new[] { (640, 360), (959, 539) })
{
    using var host = new NativeHost(width, height, true, "Atmosphere", "review") { ProfileFrames = true };
    if (width == 640)
    {
        Console.WriteLine(host.Driver);
        Console.WriteLine("scene,size,stage,gpu_ms,draw_ms,p95_ms");
    }
    foreach (string mode in new[] { "fog", "fair", "storm", "inside", "covered", "snow" })
    {
        bool cloud = mode is not ("fog" or "snow");
        var eye = new Vector3(0, mode == "inside" ? 870 : 35, 0);
        var sun = Vector3.Normalize(new Vector3(.4f,.6f,-.7f));
        var scene = new Scene
        {
            CameraShot = 1, ClearColor = new(.16f,.28f,.44f,1),
            ViewProjection = Matrix4x4.CreateLookAt(eye, eye + new Vector3(0, .45f, -1), Vector3.UnitY)
                * Matrix4x4.CreatePerspectiveFieldOfView(1.1f, (float)width / height, 1, 30000),
            Atmosphere = new Atmosphere
            {
                Density = .00003f, Distance = 15000, Falloff = .002f,
                Clouds = cloud ? new CloudLayer { Towers = mode == "storm" ? .95f : .44f, Coverage = mode == "storm" ? .88f : .48f } : null
            },
            Weather = mode == "snow" ? new Weather { Snow = .7f, FlakeVariety = .8f, Wind = new(2,1) } : null
        };
        scene.Batches.Add(new(Geometry.Cube, [new Instance(Matrix4x4.CreateScale(180,180,2)
            * Matrix4x4.CreateTranslation(0, mode == "covered" ? 48 : -58, -70), Vector4.One)]) { Passes = RenderPass.Color });
        var stage = FrameStage.Atmosphere;
        int size = width;
        void Frame(int i) => scene.Lighting = new(Lighting.DirectionalShadow(Vector3.Zero,sun,100), new(eye, i / 30f),
            new(sun,1), default, default);
        Frame(0);
        host.Draw(scene);
        if (host.AtmosphereSteps != 12 || host.CloudShadowsDrawn != cloud) throw new Exception(mode);
        if (args.Length > 0)
        {
            Directory.CreateDirectory(args[0]);
            for (int i = 1; i <= 6; i++)
            {
                Frame(i);
                host.Draw(scene, Path.Combine(args[0], $"{mode}-{size}-{i}.png"));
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
            gpu[i] = host.GpuStageMs(stage) ?? throw new Exception("Missing timestamp");
        }
        Array.Sort(gpu);
        Array.Sort(wall);
        Console.WriteLine($"{mode},{size},{stage},{gpu[50]:F6},{wall[50]:F6},{wall[95]:F6}");
    }
}
