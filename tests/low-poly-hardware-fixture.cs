// Compiled alongside either game by low-poly-hardware.cs. Only the render is timed.
using System.Diagnostics;
using System.Numerics;
using System.Text.Json;
using Mantis.Native;
using Mantis.Rendering;
using MantisProject;

string output = args[0];
int frames = int.Parse(args[1]), trials = int.Parse(args[2]);
ArgumentOutOfRangeException.ThrowIfNegativeOrZero(frames);
ArgumentOutOfRangeException.ThrowIfNegativeOrZero(trials);
var game = new ProjectGame();
bool grid = game.Title == "Facets";
var reports = new List<object>();
bool focus = Environment.GetEnvironmentVariable("MANTIS_LOW_POLY_1080") == "1";
foreach (int width in new[] { 640, 1280, 1920 })
{
    if (focus && width != 1920) continue;
    int height = width * 9 / 16;
    if (grid) Run("review", width == 1920 ? ["individual", "grouped", "one-edit", "all-edits"] : ["individual", "grouped"]);
    else
    {
        Run("review", width == 1920 ? ["smooth", "faceted", "no-shadow"] : ["smooth", "faceted"]);
        Run("cinematic", focus ? ["smooth", "faceted", "half-ao"] : width == 1920
            ? ["smooth", "faceted", "half-ao", "no-ao", "no-msaa", "clusters", "occluders", "redraw", "reuse"]
            : ["smooth", "faceted"]);
    }

    void Run(string quality, string[] modes)
    {
        using var host = new NativeHost(width, height, true, "Low poly", quality) { ProfileFrames = true };
        if (Environment.GetEnvironmentVariable("MANTIS_EXPECT_GPU") is { } expected &&
            !host.Driver.Contains(expected, StringComparison.OrdinalIgnoreCase))
            throw new Exception(host.Driver);
        Console.WriteLine(host.Driver);
        var scenes = new Dictionary<string, Scene>();
        foreach (string mode in modes)
        {
            game = new ProjectGame();
            game.Reset();
            for (int i = 0; i < (mode is "individual" or "smooth" ? 30 : 60); i++) game.Step();
            Scene scene = game.Draw(true, (float)width / height, 0, 1);
            if (!grid && quality == "review")
            {
                scene.AmbientOcclusion = null;
                scene.Environment = null;
                scene.Grading = null;
                scene.HdrExposure = null;
                if (mode == "no-shadow")
                    for (int i = 0; i < scene.Batches.Count; i++)
                        scene.Batches[i] = scene.Batches[i] with { Passes = RenderPass.Color };
            }
            if (mode == "no-ao") scene.AmbientOcclusion = null;
            if (mode == "half-ao") scene.AmbientOcclusion = scene.AmbientOcclusion!.Value with { HalfResolution = true };
            if (mode is "redraw" or "reuse")
                scene.SunShadows = new() { Cascades = 1, Resolution = 2048, Distance = 42, ContactLength = 0,
                    CacheStatic = mode == "reuse", ReuseTiles = true, LayeredDepth = false };
            if (mode is "clusters" or "occluders")
            {
                int size = mode == "clusters" ? 16 : 1;
                var clusters = new StaticGeometry(scene.Batches, size);
                var blockers = new MeshOccluders();
                // The cabin's central box is opaque. All occlusion tests keep shadow casters.
                blockers.AddBox(new Vector3(-3.49f, .75f, -1.89f), new Vector3(-.41f, 2.38f, .69f));
                var eye = scene.Lighting!.Value.EyeTime;
                scene.Batches.Clear();
                int hidden = clusters.AppendVisible(scene, new(eye.X, eye.Y, eye.Z), mode == "occluders" ? blockers : null);
                Console.WriteLine($"{mode}: {hidden} occluded, {clusters.ClusterCount} clusters");
            }
            if ((width == 640 || focus) && quality == "review" && mode is "grouped" or "smooth" or "faceted")
                Export(scene, grid ? "grid" : mode);
            scenes.Add(mode, scene);
        }
        for (int trial = 1; trial <= trials; trial++)
        foreach (var mode in trial % 2 == 1 ? modes : modes.Reverse())
        {
            Scene scene = scenes[mode];
            DynamicInstances[] live = [];
            if (mode is "one-edit" or "all-edits")
            {
                live = scene.Batches.Select(b => new DynamicInstances(b.Instances)).ToArray();
                for (int j = 0; j < live.Length; j++) scene.Batches[j] = live[j].Bind(scene.Batches[j].Mesh);
            }
            void Draw(int index)
            {
                var tint = index % 2 == 0 ? Vector4.One : new Vector4(.9f, 1, 1, 1);
                foreach (var group in live)
                {
                    for (int j = 0; j < (mode == "one-edit" ? 1 : group.Count); j++)
                        group[j] = group[j] with { Color = tint };
                    if (mode == "one-edit") break;
                }
                host.Draw(scene);
            }
            string name = $"{(grid ? "Grid" : "FirHollow")}-{mode}-{quality}-{width}x{height}";
            host.AntialiasLitScenes = quality == "cinematic" && mode != "no-msaa";
            int warm = 0;
            var watch = Stopwatch.StartNew();
            do
            {
                Draw(warm);
                warm++;
            } while (warm < 72 || (host.GpuTimingStatus == "calibrating" && watch.Elapsed.TotalSeconds < 4));
            var stages = host.TimedStages.Distinct().ToArray();
            var gpu = stages.Select(_ => new double?[frames]).ToArray();
            var frame = new double[frames];
            var cpu = new double[frames];
            var wait = new double[frames];
            var upload = new double[frames];
            var transfer = new int[frames];
            var gaps = new double?[frames];
            int collections = GC.CollectionCount(0);
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < frames; i++)
            {
                long start = Stopwatch.GetTimestamp();
                Draw(warm + i);
                frame[i] = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
                cpu[i] = host.LastTimings.SubmissionMs;
                wait[i] = host.LastTimings.WaitMs;
                upload[i] = host.LastTimings.UploadMs;
                transfer[i] = host.UploadedBytes;
                gaps[i] = host.GpuBetweenPassesMs;
                for (int k = 0; k < stages.Length; k++) gpu[k][i] = host.GpuStageMs(stages[k]);
            }
            long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
            int gc0 = GC.CollectionCount(0) - collections;
            if (grid)
            {
                int expectedCalls = mode == "individual" ? 512 : 2;
                if (host.DrawCalls != expectedCalls || host.Triangles != 7168)
                    throw new InvalidOperationException($"Unexpected draw counts for {name}.");
            }
            using var process = Process.GetCurrentProcess();
            var passes = stages.Select((s, i) => new { stage = s.ToString(), counts = host.PassStats(s),
                gpuMs = Stats(gpu[i].OfType<double>()), loss = host.GpuStageLoss(s), raw = gpu[i] }).ToArray();
            var result = new
            {
                name, trial, warm, frames, width, height, host.Driver, host.DriverVersion, host.GpuTimingStatus,
                host.GpuTickNanoseconds, host.LitSamples, host.DrawCalls, host.Triangles, host.CulledInstances,
                host.GeometryBytes, host.TargetBytes, host.ReusedSunDepth, process.WorkingSet64, process.PeakWorkingSet64,
                bytesPerFrame = (double)allocated / frames, gc0, uploadedBytes = transfer.Average(),
                frameMs = Stats(frame), cpuMs = Stats(cpu), waitMs = Stats(wait), uploadMs = Stats(upload),
                gapsMs = Stats(gaps.OfType<double>()), passes, raw = new { frame, cpu, wait, upload, transfer, gaps },
                last = JsonSerializer.Deserialize<JsonElement>(host.ProfileJson())
            };
            reports.Add(result);
            Console.WriteLine($"{name} #{trial}: {result.frameMs!.median:F3} ms, p95 {result.frameMs.p95:F3}, CPU {result.cpuMs!.median:F3}");
            if (trial == 1)
            {
                // Give live comparisons identical final tints regardless of calibration length.
                if (live.Length != 0) Draw(1);
                host.Draw(scene, Path.Combine(output, name + ".png"));
            }
        }
        File.WriteAllText(Path.Combine(output, grid ? "grid-timings.json" : "forest-timings.json"), JsonSerializer.Serialize(reports));
    }
}

static Times? Stats(IEnumerable<double> samples)
{
    double[] x = samples.Order().ToArray();
    int n = x.Length;
    return n == 0 ? null : new(n, x.Average(), (x[(n - 1) / 2] + x[n / 2]) * .5, x[(int)Math.Ceiling(n * .95) - 1]);
}

void Export(Scene scene, string name)
{
    static float[] V(Vector3 v) => [v.X, v.Y, v.Z];
    static float[] C(Vector4 v) => [v.X, v.Y, v.Z];
    static float[] M(Matrix4x4 m) => [m.M11,m.M12,m.M13,m.M14,m.M21,m.M22,m.M23,m.M24,
        m.M31,m.M32,m.M33,m.M34,m.M41,m.M42,m.M43,m.M44];
    var data = new
    {
        eye = grid ? new float[] { 0, 0, 50 } : C(scene.Lighting!.Value.EyeTime),
        target = new[] { 0, grid ? 0f : 1.4f, 0 }, orthoHeight = grid ? 360 : 11,
        near = grid ? 1 : .01f, far = 100, clear = C(scene.ClearColor), span = 32,
        sun = C(scene.Lighting.GetValueOrDefault().SunExposure), sunLight = V(scene.SunLight),
        groups = scene.Batches.Select(batch =>
        {
            var mesh = batch.Mesh;
            var p = mesh.Material ?? new PbrMaterial(Vector4.One, 0, 1);
            return new
            {
                positions = mesh.Vertices.SelectMany(v => V(v.Position)), normals = mesh.Vertices.SelectMany(v => V(v.Normal)),
                colors = mesh.Vertices.SelectMany(v => C(v.Color)), indices = mesh.Indices,
                baseColor = C(p.BaseColor), roughness = p.Roughness, emissive = V(p.Emissive), metallic = p.Metallic,
                instances = batch.Instances.Select(x => new { model = M(x.Model), color = C(x.Color) })
            };
        })
    };
    File.WriteAllText(Path.Combine(output, name + ".json"), JsonSerializer.Serialize(data));
}

record Times(int count, double mean, double median, double p95);
