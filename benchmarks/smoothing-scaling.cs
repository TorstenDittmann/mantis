// dotnet run -c Release benchmarks/smoothing-scaling.cs -- [capture-directory]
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
    using var host = new NativeHost(width, height, true, "Edge smoothing", "review") { ProfileFrames = true };
    if (width == 960)
    {
        Console.WriteLine(host.Driver);
        Console.WriteLine("scene,width,height,post_ms,draw_ms,p95_ms");
    }
    foreach (var mode in new[] { "control", "flat", "sparse", "bars", "fine", "field", "bars-hdr", "field-hdr" })
    {
        bool hdr = mode.EndsWith("-hdr", StringComparison.Ordinal);
        host.HdrOutput = hdr ? new(Peak: 4) : null;
        host.SmoothEdges = mode != "control";
        var scene = new Scene
        {
            HdrExposure = 0, ClearColor = new(.025f, .015f, .03f, 1),
            Lighting = new Lighting(Matrix4x4.Identity, new(0, 0, 2, 0), new(0, 0, -1, 1), default, default)
        };
        int count = mode switch { "flat" => 0, "sparse" => 12, "fine" => 320, _ => 96 };
        bool field = mode.StartsWith("field", StringComparison.Ordinal);
        var vertices = new List<Vertex>();
        var indices = new List<uint>();
        var random = new Random(4953);
        for (int i = 0; i < (field ? 2400 : count); i++)
        {
            float angle = field ? random.NextSingle() * MathF.PI : .103f;
            var (sin, cos) = MathF.SinCos(angle);
            Vector2 middle = field ? new(random.NextSingle(), random.NextSingle()) : new(.5f, (i + .5f) / count);
            Vector2 along = new Vector2(cos, sin) * (field ? .017f : .55f);
            Vector2 side = new Vector2(-sin, cos) * (field ? .009f : .22f / count);
            uint first = (uint)vertices.Count;
            foreach (var p in (Vector2[])[middle - along - side, middle - along + side, middle + along + side, middle + along - side])
                vertices.Add(new(new(2 * p.X - 1, 1 - 2 * p.Y, .4f), Vector3.UnitZ, Vector4.One, default));
            indices.AddRange([first, first + 1, first + 2, first, first + 2, first + 3]);
        }
        if (vertices.Count > 0)
        {
            var mesh = new Mesh([.. vertices], [.. indices])
            {
                Material = new PbrMaterial(new(0, 0, 0, 1), 0, 1, new Vector3(4, 1, .35f))
            };
            scene.Batches.Add(new Batch(mesh, [new(Matrix4x4.Identity, Vector4.One)]) { Passes = RenderPass.Color });
        }
        void Frame(int index) => scene.ViewProjection = Matrix4x4.CreateTranslation(.21f * index / width, -.31f * index / height, 0);
        Frame(0);
        host.Draw(scene);
        if (host.ActiveEffects.Contains("smooth-edges") != host.SmoothEdges || (host.HdrOutputStatus == "active") != hdr)
            throw new Exception(mode);
        if (args.Length != 0)
        {
            Directory.CreateDirectory(args[0]);
            for (int f = 1; f <= 3; f++)
            {
                Frame(23 * f);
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
