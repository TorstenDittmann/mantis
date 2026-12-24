using System.Globalization;
using System.Numerics;
using Mantis.Graphics;
using Mantis.Rendering;
#if WEB
using System.Runtime.InteropServices.JavaScript;
using Mantis.Web;
[assembly: System.Runtime.Versioning.SupportedOSPlatform("browser")]
#else
using Mantis.Native;
#endif

namespace Mantis.Probe;

// Walk along a lane of boulders and back. Each boulder has its own fine mesh in storage and a coarse one that stands in,
// and the walls beside the lane have textures with sharper levels in storage.
// "plain" holds everything in memory. "wait" loads what each frame needs before it draws. "stream" and "tight" load in
// the background, the second with too little memory for the whole lane. "cut" jumps about while the disk is stuck.
// "failed" cannot read one mesh.
public static partial class Program
{
    private const int Rows = 30, Steps = 120;
    private const float Fine = 14;
    // A browser test draws in software, so it gets smaller meshes and budgets.
    private static readonly int Cells = OperatingSystem.IsBrowser() ? 28 : 56;
    // Where the camera rests until everything has arrived: the start, the far end, and the start again.
    private static readonly int[] Rests = [0, Steps / 2, Steps];

    private sealed class Lane
    {
        public readonly Scene Scene = new();
        public readonly ResidentScene Rocks = new();
        public readonly DetailStream Details = new() { Ahead = 6 };
        private readonly List<Batch> _walls = [];
        // While set, the disk answers nothing, so that a load ends only when it is told to.
        public volatile bool Stuck;
        public bool Shadows = true;
        public int Loads, Stopped;

        public Lane(string mode)
        {
            bool stored = mode != "plain";
            Details.Wait = mode == "wait";
            if (mode is "tight" or "cut") (Details.GpuBytes, Details.CpuBytes) = OperatingSystem.IsBrowser() ? (4 << 20, 5 << 20) : (14 << 20, 16 << 20);
            for (int row = 0; row < Rows; row++)
            for (int side = -1; side <= 1; side += 2)
            {
                int seed = row * 2 + (side + 1) / 2;
                var place = Matrix4x4.CreateTranslation(side * (1.8f + seed % 3 * .4f), .5f, -3 * row);
                var material = new PbrMaterial(new(.55f + seed % 4 * .1f, .5f, .45f, 1), 0, .8f);
                var (cv, ci) = Boulder(4, seed);
                var coarse = new Mesh(cv, ci) { Material = material };
                Mesh fine;
                if (stored)
                {
                    var geometry = new StoredGeometry(6 * (Cells + 1) * (Cells + 1), 36 * Cells * Cells, new(new(-1), new(1)), token =>
                    {
                        Read(token);
                        if (mode == "failed" && seed == 3) throw new IOException("The disk is gone.");
                        return Boulder(Cells, seed);
                    }, $"boulder {seed}");
                    fine = new Mesh(geometry) { Material = material, Standby = coarse };
                }
                else
                {
                    var (v, i) = Boulder(Cells, seed);
                    fine = new Mesh(v, i) { Material = material };
                }
                // Half of them move freely, the other half are resident pages with distance ranges.
                Instance[] at = [new(place, Vector4.One)];
                var box = new BatchBounds(new Vector3(-1) + place.Translation, new Vector3(1) + place.Translation);
                Rocks.Add(new(fine, at), 0, Fine, box);
                Rocks.Add(new(coarse, at), Fine, float.PositiveInfinity, box);
            }
            var ground = new Mesh(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Material = new(new(.4f, .42f, .36f, 1), 0, .9f) };
            _walls.Add(new(ground, [new(Matrix4x4.CreateScale(40, .2f, 140) * Matrix4x4.CreateTranslation(0, -.1f, -45), Vector4.One)]));
            for (int i = 0; i < 6; i++)
            {
                var full = Picture(512, i);
                Atlas image;
                if (stored)
                {
                    int drop = 4;
                    var chain = full.Fallback;
                    var tail = chain.Data[chain.Offset(drop)..];
                    var preview = new PreparedTexture(512 >> drop, 512 >> drop, TextureRole.Color, 1, [new(TextureFormat.Rgba8, 512 >> drop, 512 >> drop, tail)]);
                    image = new(preview, new(512, 512, 1, (_, first, count, token) =>
                    {
                        Read(token);
                        return chain.Data[chain.Offset(first)..chain.Offset(first + count)];
                    }, $"picture {i}"));
                }
                else image = new(full);
                var quad = new Mesh(Geometry.Cube.Vertices, Geometry.Cube.Indices)
                {
                    Material = new(Vector4.One, 0, .9f), Uv1 = [.. Geometry.Cube.Vertices.Select(v => new Vector2(v.Position.Z + .5f, .5f - v.Position.Y))],
                    Maps = new SurfaceMaps(new(image, TexCoord: 1, MinFilter: 9987))
                };
                _walls.Add(new(quad, [new(Matrix4x4.CreateScale(.2f, 4, 4) * Matrix4x4.CreateTranslation(i % 2 * 8 - 4, 2, -8 - 14 * i), Vector4.One)]));
            }
        }

        private void Read(CancellationToken token)
        {
            Interlocked.Increment(ref Loads);
#if !WEB
            // A slow disk, so that a quick turn finds loads on their way.
            if (Details.Wait) return;
            bool stopped;
            do stopped = token.WaitHandle.WaitOne(12);
            while (!stopped && Stuck);
            if (stopped) Interlocked.Increment(ref Stopped);
#endif
            token.ThrowIfCancellationRequested();
        }

        public Scene At(int step)
        {
            float along = MathF.Min(step, Steps - step) / (Steps / 2f);
            // The way back looks at the same places the other way round.
            var eye = new Vector3(0, 1.7f, 4 - 84 * along);
            Scene.ViewProjection = Matrix4x4.CreateLookAt(eye, eye + new Vector3(0, -.12f, -1), Vector3.UnitY)
                * Matrix4x4.CreatePerspectiveFieldOfView(1, 1.5f, .1f, 120);
            Scene.Lighting = new(Matrix4x4.Identity, new(eye, 0), new(Vector3.Normalize(new(-.5f, .7f, .4f)), 1.4f), default, default);
            Scene.SunShadows = !Shadows ? null : new() { Cascades = 2, Distance = 40, Resolution = OperatingSystem.IsBrowser() ? 512 : 1024 };
            Scene.Details = Details;
            Scene.Batches.Clear();
            Scene.Batches.AddRange(_walls);
            Rocks.AppendTo(Scene);
            return Scene;
        }
    }

    private static (Vertex[], uint[]) Boulder(int cells, int seed)
    {
        var vertices = new Vertex[6 * (cells + 1) * (cells + 1)];
        var indices = new uint[36 * cells * cells];
        int n = 0, m = 0;
        for (int side = 0; side < 6; side++)
        {
            var normal = new[] { Vector3.UnitX, -Vector3.UnitX, Vector3.UnitY, -Vector3.UnitY, Vector3.UnitZ, -Vector3.UnitZ }[side];
            var u = MathF.Abs(normal.Y) > .5f ? Vector3.UnitX : Vector3.Cross(Vector3.UnitY, normal);
            var v = Vector3.Cross(normal, u);
            uint first = (uint)n;
            for (int y = 0; y <= cells; y++)
            for (int x = 0; x <= cells; x++)
            {
                float s = x / (float)cells, t = y / (float)cells;
                var ball = Vector3.Normalize(normal * .5f + u * (s - .5f) + v * (t - .5f));
                float bump = .75f + .12f * MathF.Sin(ball.X * 9 + seed) * MathF.Sin(ball.Y * 8) + .08f * MathF.Sin(ball.Z * 17 + seed * 2);
                float shade = .5f + .5f * bump;
                vertices[n++] = new(ball * bump, ball, new(shade, shade, shade, 1), new Vector2(s, t));
            }
            for (int y = 0; y < cells; y++)
            for (int x = 0; x < cells; x++)
            {
                uint a = first + (uint)(y * (cells + 1) + x), b = a + 1, c = a + (uint)cells + 1, d = c + 1;
                foreach (uint index in (ReadOnlySpan<uint>)[a, b, d, a, d, c]) indices[m++] = index;
            }
        }
        return (vertices, indices);
    }

    private static PreparedTexture Picture(int size, int seed)
    {
        var data = new List<byte>();
        for (int level = size; level > 0; level /= 2)
            for (int y = 0; y < level; y++)
            for (int x = 0; x < level; x++)
            {
                // Finer than the preview can show.
                float s = (x + .5f) / level, t = (y + .5f) / level, fade = Math.Clamp(level / 128f - .25f, 0, 1);
                float line = .5f + .5f * fade * MathF.Sin(s * 200 + seed) * MathF.Sin(t * 200);
                data.AddRange([(byte)(line * 230), (byte)(line * 200 + 20), (byte)(60 + 150 * s), 255]);
            }
        return new(size, size, TextureRole.Color, 1, [new(TextureFormat.Rgba8, size, size, [.. data])]);
    }

    private static void Setup(GpuHost host) => (host.ReuseDepthVertices, host.GpuDriven, host.CompactGeometry) = (true, true, true);

    private static void Start(string mode)
    {
        _lane = new(mode);
        _stride = mode switch { "plain" or "cut" or "failed" => Steps / 2, "wait" => 10, _ => OperatingSystem.IsBrowser() ? 6 : 1 };
        _cuts = mode == "cut" ? 12 : 0;
        _everything = mode == "stream";
    }

    private static Lane _lane = null!;
    private static int _step, _settle, _stride = 1, _cuts;
    private static bool _everything;
    private static string? _error;

    // Draw the next frame of the walk. Returns a report when the camera rests and nothing is on its way.
    private static string? Walk(GpuHost host, Func<bool, bool> draw)
    {
        if (_cuts > 0)
        {
            // Show another place for two frames each while the disk is stuck.
            _step = _cuts-- / 2 % 3 * 25;
            _lane.Stuck = _cuts != 0;
            draw(false);
            _step = 0;
            return null;
        }
        bool rest = Rests.Contains(_step);
        try { draw(false); }
        catch (InvalidOperationException error) when (_error == null) { _error = error.Message; }
        _settle++;
        var stats = _lane.Details.Stats;
        // A fast GPU walks past a boulder before the disk answers, and the way back would then read it for the first time.
        if (!rest && _everything && stats.Loading != 0 && _settle < 5000) return null;
        if (!rest || !_lane.Details.Wait && (stats.Loading != 0 || _settle < 3) && _settle < 5000)
        {
            if (rest) return null;
            // Modes that depend on the view alone need not walk every step.
            _step += _stride;
            _settle = 0;
            return null;
        }
        draw(true);
        string report = $$"""
            {"step":{{_step}},"settled":{{_settle}},"gpuBudget":{{_lane.Details.GpuBytes}},"cpuBudget":{{_lane.Details.CpuBytes}},"gpu":{{stats.GpuBytes}},"peakGpu":{{stats.PeakGpuBytes}},"cpu":{{stats.CpuBytes}},"peakCpu":{{stats.PeakCpuBytes}},"uploaded":{{stats.UploadedBytes}},"missing":{{stats.Fallbacks}},"ended":{{stats.EndedFallbacks}},"longestMs":{{stats.LongestFallback.TotalMilliseconds:0.0}},"reads":{{stats.Reads}},"loads":{{_lane.Loads}},"stopped":{{_lane.Stopped}},"cancelled":{{stats.Cancelled}},"evicted":{{stats.Evicted}},"returned":{{stats.Returned}},"failed":{{stats.Failed}},"geometry":{{host.GeometryBytes}},"error":{{System.Text.Json.Nodes.JsonValue.Create(_error ?? _lane.Details.Error?.Message ?? "").ToJsonString()}}}
            """.Trim();
        _step += _stride;
        _settle = 0;
        return report;
    }

#if WEB
    private static readonly WebRenderer Renderer = new();
    public static void Main() { }

    [JSExport]
    public static string Next(string mode)
    {
        if (_lane == null)
        {
            Setup(Renderer.Host);
            Start(mode);
        }
        return Walk(Renderer.Host, _ =>
        {
            Renderer.Render(_lane.At(_step));
            return true;
        }) ?? "";
    }
#else
    public static void Main(string[] args)
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        if (args[0] == "measure")
        {
            Measure(args[1], args.Length > 3 ? int.Parse(args[2]) : 0, args.Length > 3 ? int.Parse(args[3]) : 0);
            return;
        }
        using var host = new NativeHost(384, 256, true, "Detail streaming", "review");
        Setup(host);
        Start(args[0]);
        for (int shot = 0; shot < Rests.Length;)
        {
            string file = $"{args[0]}-{shot}.png";
            if (Walk(host, save => { host.Draw(_lane.At(_step), save ? file : null); return true; }) is not { } report) continue;
            Console.WriteLine(report);
            shot++;
        }
    }

    // A cold start, the walk to the far end and the way back at twice the speed, at up to 60 frames per second.
    // Pipelines are built first, and there are no shadows, so the frames cost what the detail costs.
    private static void Measure(string mode, int width, int height)
    {
        using var host = new NativeHost(width > 0 ? width : 160, height > 0 ? height : 96, true, "Detail streaming", "review") { ProfileFrames = true };
        Setup(host);
        _lane = new(mode) { Shadows = false };
        host.Prepare(_lane.At(0));
        host.BuildPrepared(wait: true);
        var text = new System.Text.StringBuilder($"{mode,-6}");
        Leg("cold start", [.. Enumerable.Repeat(0, 30)]);
        Leg("out", [.. Enumerable.Range(0, Steps / 2 + 1)]);
        Leg("back", [.. Enumerable.Range(0, Steps / 4 + 1).Select(i => Steps / 2 + 2 * i)]);
        var stats = _lane.Details.Stats;
        text.Append($" Peak {stats.PeakGpuBytes / 1e6:0.0} MB on the GPU and {stats.PeakCpuBytes / 1e6:0.0} MB beside it, {stats.Reads} reads, "
            + $"{stats.Returned} returns, {stats.Evicted} evictions, longest standby {stats.LongestFallback.TotalMilliseconds:0} ms.");
        Console.WriteLine(text);

        void Leg(string name, int[] steps)
        {
            double worst = 0, upload = 0;
            var whole = new List<double>();
            int missing = 0;
            long sent = 0;
            foreach (int step in steps)
            {
                long start = System.Diagnostics.Stopwatch.GetTimestamp();
                host.Draw(_lane.At(step));
                double took = System.Diagnostics.Stopwatch.GetElapsedTime(start).TotalMilliseconds;
                whole.Add(took);
                worst = Math.Max(worst, host.LastTimings.SubmissionMs);
                upload = Math.Max(upload, host.LastTimings.UploadMs);
                sent += host.UploadedBytes;
                if (_lane.Details.Stats.Fallbacks != 0) missing++;
                if (took < 16) Thread.Sleep(16 - (int)took);
            }
            text.Append($" {name}: {missing}/{steps.Length} frames with a standby, {sent / 1e6:0.0} MB sent, worst upload {upload:0.0} ms, worst submission {worst:0.0} ms, whole frames {whole.Order().ElementAt(whole.Count / 2):0.0} ms median and {whole.Max():0.0} ms worst.");
        }
    }
#endif
}
