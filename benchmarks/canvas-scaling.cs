// dotnet run -c Release benchmarks/canvas-scaling.cs -- [capture-directory]
#:project ../src/Mantis.Native/Mantis.Native.csproj
#:property PublishAot=false
using System.Diagnostics;
using System.Globalization;
using System.Numerics;
using Mantis.Native;
using Mantis.Rendering;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
const int width = 960, height = 540;
using var host = new NativeHost(width, height, true, "Canvas scaling", "review") { ProfileFrames = true };
Console.WriteLine(host.Driver);
Console.WriteLine("scene,layers,lamps,hud_ms,draw_ms,p95_ms,sprites");
foreach (string name in new[] { "unlit", "ambient", "mixed", "no-shadow", "sharp", "soft", "both", "dither", "tiles" })
{
    int layers = name is "unlit" or "ambient" or "mixed" ? 10 : 1;
    int lamps = layers > 1 ? 0 : 24;
    var canvas = new Canvas2D(new(width, height)) { Background = Vector4.One, Ambient = name == "unlit" ? Vector3.One : new(.15f,.2f,.3f) };
    var scene = new Scene { Canvas = canvas };
    // An offscreen overlay puts the entire canvas inside the timestamped HUD stage.
    scene.Batches.Add(new(Geometry.Cube, [new(Matrix4x4.CreateTranslation(5,5,5), Vector4.One)]) { Passes = RenderPass.Overlay });
    void Build(int frame)
    {
        canvas.Begin(width, height, new(width / 2, height / 2));
        for (int i = 0; i < 9; i++)
        {
            Vector2 a = new(i * 103 + 45, i * 187 % 400 + 40);
            canvas.CastShadow(a, a + new Vector2(33, -5), a + new Vector2(28, 81), a + new Vector2(-5, 77));
        }
        for (int i = 0; i < lamps; i++)
        {
            float size = name is "soft" || name == "both" && i % 2 != 0 ? 6 : 0;
            canvas.Add(new Light2D(new(80 + 160 * (i % 6) + frame * .5f, 70 + 130 * (i / 6)), 315, new(.29f,.22f,.18f))
            {
                Shadows = name != "no-shadow", Size = size, Reach = i % 3, Steps = name == "dither" ? 7 : 0,
                Direction = i % 4 == 0 ? new(1,.25f) : default
            });
        }
        if (name == "tiles")
        {
            for (int y = 0; y < height; y += 12)
                for (int x = 0; x < width; x += 12)
                    canvas.Fill(new(x,y),new(12,12),new(.65f,.78f,.9f,1), (x / 12 + y / 12) % 3 * .5f);
        }
        else for (int i = 0; i < layers; i++)
            canvas.Fill(default, new(width, height), new(.85f,.9f,.95f, i == 0 ? 1 : .3f),
                name == "mixed" ? i % 3 * .5f : 1);
        canvas.Screen();
        canvas.Fill(new(20,15),new(47,11),new(.25f,.85f,1,.4f), additive: true);
    }
    Build(0);
    if (canvas.Lamps != lamps) throw new Exception(name);
    if (args.Length > 0)
    {
        Directory.CreateDirectory(args[0]);
        for (int frame = 0; frame < 4; frame++)
        {
            Build(frame);
            host.Draw(scene, Path.Combine(args[0], $"{name}-{frame}.png"));
        }
        continue;
    }
    var watch = Stopwatch.StartNew();
    do host.Draw(scene); while (host.GpuTimingStatus == "calibrating" && watch.Elapsed.TotalSeconds < 8);
    if (host.GpuTimingStatus != "timestamps") throw new Exception(host.GpuTimingStatus);
    double[] gpu = new double[101], wall = new double[101];
    for (int i = -35; i < gpu.Length; i++)
    {
        long start = Stopwatch.GetTimestamp();
        host.Draw(scene);
        if (i < 0) continue;
        wall[i] = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
        gpu[i] = host.GpuStageMs(FrameStage.Hud) ?? throw new Exception("No HUD timestamp");
    }
    Array.Sort(gpu);
    Array.Sort(wall);
    Console.WriteLine($"{name},{layers},{lamps},{gpu[50]:F6},{wall[50]:F6},{wall[95]:F6},{canvas.Count}");
}
