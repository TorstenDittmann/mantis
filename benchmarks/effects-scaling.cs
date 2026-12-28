// dotnet run -c Release benchmarks/effects-scaling.cs -- [capture-directory]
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
    using var host = new NativeHost(width, height, true, "Post effects", "review") { ProfileFrames = true };
    if (width == 960)
    {
        Console.WriteLine(host.Driver);
        Console.WriteLine("scene,width,height,post_ms,draw_ms,p95_ms");
    }
    var scene = new Scene { HdrExposure = 0, ClearColor = new(.05f, .03f, .01f, 1) };
    for (int band = 0; band < 6; band++)
    {
        float d = band * 1.7f + 2;
        var mesh = new Mesh(Geometry.Cube.Vertices, Geometry.Cube.Indices)
        {
            Material = new PbrMaterial(new(0,0,0,1), 0, 1, new Vector3(.15f, .03f, .3f) * (1 << band))
        };
        var objects = new Instance[64];
        for (int i = 0; i < objects.Length; i++)
        {
            float x = (i % 8 - 3.5f) * .22f + .02f * band, y = (i / 8 - 3.5f) * .133f - .018f * band;
            objects[i] = new(Matrix4x4.CreateScale(d * .067f) * Matrix4x4.CreateTranslation(x * d, y * d, -d), Vector4.One);
        }
        scene.Batches.Add(new Batch(mesh, objects) { Passes = RenderPass.Color });
    }
    var projection = Matrix4x4.CreatePerspectiveFieldOfView(1, (float)width / height, .1f, 200);
    foreach (string mode in new[] { "base", "meter", "still", "pan", "focus", "combined" })
    {
        scene.CameraShot++;
        scene.AutoExposure = mode is "meter" or "combined" ? new AutoExposure() : null;
        scene.DepthOfField = mode is "focus" or "combined" ? new DepthOfField(4, .25f) : null;
        scene.MotionBlur = mode is "still" or "pan" or "combined" ? new MotionBlur(.7f) : null;
        bool pan = mode is "pan" or "combined";
        void Frame(int index)
        {
            var eye = new Vector3(pan && (index & 1) != 0 ? .235f : 0, 0, 0);
            scene.ViewProjection = Matrix4x4.CreateTranslation(-eye) * projection;
            scene.Lighting = new Lighting(Matrix4x4.Identity, new(eye, index / 60f), new(0,0,-1,1), default, default);
        }
        Frame(0);
        host.Draw(scene);
        if (host.ActiveEffects.Contains("autoExposure") != scene.AutoExposure.HasValue ||
            host.ActiveEffects.Contains("motionBlur") != scene.MotionBlur.HasValue ||
            host.ActiveEffects.Contains("depthOfField") != scene.DepthOfField.HasValue)
            throw new Exception(mode);
        if (args.Length != 0)
        {
            Directory.CreateDirectory(args[0]);
            for (int f = 1; f <= 3; f++)
            {
                Frame(f);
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
            gpu[i] = host.GpuStageMs(FrameStage.PostProcess) ?? throw new Exception("No post timestamp");
        }
        Array.Sort(gpu);
        Array.Sort(wall);
        Console.WriteLine($"{mode},{width},{height},{gpu[50]:F6},{wall[50]:F6},{wall[95]:F6}");
    }
}
