// dotnet run -c Release benchmarks/reflection-scaling.cs -- [capture-directory]
#:project ../src/Mantis.Native/Mantis.Native.csproj
#:property PublishAot=false
using System.Diagnostics;
using System.Globalization;
using System.Numerics;
using Mantis.Native;
using Mantis.Rendering;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
var sky = EnvironmentMap.Bake(2, 1, [new(.2f,.6f,.3f), new(.5f,.25f,.75f)], 8, 16);
foreach (var (width, height) in new[] { (960, 540), (1919, 1079) })
{
    using var host = new NativeHost(width, height, true, "Reflections", "review") { ProfileFrames = true };
    if (width == 960)
    {
        Console.WriteLine(host.Driver);
        Console.WriteLine("scene,size,stage,gpu_ms,draw_ms,p95_ms");
    }
    var scene = new Scene { HdrExposure = 0, ClearColor = new(.15f,.23f,.32f,1), Environment = new EnvironmentLighting(sky) };
    Mesh Box(PbrMaterial p) => new(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Material = p };
    static Instance Place(Vector3 pos, Vector3 extent) =>
        new(Matrix4x4.CreateScale(extent) * Matrix4x4.CreateTranslation(pos), Vector4.One);
    for (int i = 0; i < 6; i++)
    {
        float roughness = .03f + i * .12f;
        scene.Batches.Add(new Batch(Box(new(new(.65f,.67f,.71f,1),.8f,roughness)),
            [Place(new((i - 2.5f) * 2,-.1f,0),new(2,.2f,15))]) { Passes = RenderPass.Color, StaticTransforms = true });
    }
    var mesh = Box(new(new(0,0,0,1),0,1,new(1.6f,.2f,.05f)));
    var post = Box(new(new(0,0,0,1),0,1,new(.06f,.5f,2)));
    for (int i = 0; i < 32; i++)
    {
        var item = Place(new((i % 8 - 3.5f) * 1.25f,.7f,-(i / 8) * 1.2f), new(.18f,1.4f,.35f));
        scene.Batches.Add(new Batch(i % 2 == 0 ? mesh : post, [item]) { Passes = RenderPass.Color, StaticTransforms = true });
    }
    var projection = Matrix4x4.CreatePerspectiveFieldOfView(.9f, (float)width / height, .1f, 80);
    foreach (string mode in new[] { "cube", "floor", "large", "taa", "moving", "pan" })
    {
        bool temporal = mode is "taa" or "moving" or "pan";
        var stage = temporal ? FrameStage.PostProcess : FrameStage.Compute;
        int size = mode switch { "cube" => 128, "floor" => 512, "large" => 1024, _ => width };
        scene.CameraShot++;
        scene.Temporal = temporal ? new TemporalAntialiasing() : null;
        scene.LiveReflections.Clear();
        if (!temporal)
        {
            if (width != 960) continue;
            scene.LiveReflections.Add(mode == "cube" ? new(new(0,1,-2),new(9,5,9),size:size)
                : LiveReflection.Floor(default,new(8,.01f,8),size:size));
        }
        void Frame(int i)
        {
            var eye = new Vector3(mode == "pan" ? (i & 1) * .23f : 0, 2.3f, 5);
            scene.ViewProjection = Matrix4x4.CreateLookAt(eye, new(eye.X,.3f,-1), Vector3.UnitY) * projection;
            scene.Lighting = new Lighting(Matrix4x4.Identity, new(eye,i / 60f), new(0,1,0,1), default, default);
            if (scene.Batches.Count > 38) scene.Batches.RemoveAt(38);
            scene.Add(mesh, Place(new(mode != "taa" ? (i % 8 - 4) * .1f : 0,.7f,1),new(.45f,1.4f,.55f)).Model, Vector4.One);
        }
        Frame(0);
        host.Draw(scene);
        if (temporal ? !host.ActiveEffects.Contains("temporal") : host.LiveReflectionFaces.Drawn == 0)
            throw new Exception(mode);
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
