using System.Globalization;
using System.Numerics;
using Mantis.Game;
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

// Come in on a photo scan from far away to a close-up and go back, as clusters and with its ordinary levels.
// "source" draws every triangle and "levels" the ordinary levels. "wait" and "stream" draw clusters that load before each
// frame or in the background, and "tight" has too little memory for them. "off" has clusters on a host that does not draw
// them. "lit-" adds a floor, a second copy, sun cascades and a spotlight with a shadow. "taa-" adds temporal antialiasing.
public static partial class Program
{
    private const int Steps = 60;
    private static readonly int[] Rests = [0, 15, Steps / 2, Steps];
    private static readonly Assets Files = Assets.Load(typeof(Program).Assembly);

    private sealed class View
    {
        public readonly Scene Scene = new();
        public readonly ClusterStream Stream = new() { Ahead = .25f };
        public readonly bool Clusters, Waits;
        public readonly DetailStream Details = new() { Wait = true, GpuBytes = 1L << 30, CpuBytes = 1L << 30 };
        private readonly ResidentScene _parts = new(), _warm = new();
        private readonly ClusterScene _clusters = new();
        private readonly Batch[] _floor = [];
        private readonly LocalLight[] _lights = [];
        private readonly bool _lit, _temporal;
        private readonly Vector3 _target, _normal;
        private readonly float _radius;

        public View(string mode)
        {
            _temporal = mode.StartsWith("taa-", StringComparison.Ordinal);
            _lit = _temporal || mode.StartsWith("lit-", StringComparison.Ordinal);
            mode = mode[(mode.IndexOf('-') + 1)..];
            var scan = Files.Scan("scan");
            _radius = Vector3.Distance(scan.Bounds.Min, scan.Bounds.Max) / 2;
            var center = (scan.Bounds.Min + scan.Bounds.Max) / 2;
            // The camera looks at the first stone that a ray from the front meets.
            var from = Vector3.Normalize(new(.3f, .35f, 1));
            if (!scan.Collider!.Raycast(center + from * _radius * 2, -from, _radius * 3, out var hit)) throw new InvalidDataException("No surface in front.");
            (_target, _normal) = (hit.Position, from);
            Stream.Wait = mode == "wait";
            Waits = mode is not ("stream" or "tight");
            if (mode == "tight") Stream.GpuBytes = Tight;
            Scene.LodPixelError = mode == "source" ? 0 : 1;
            Instance[] places = [new(Matrix4x4.Identity, Vector4.One)];
            if (_lit)
            {
                places = [.. places, new(Matrix4x4.CreateScale(.8f) * Matrix4x4.CreateRotationY(2) * Matrix4x4.CreateTranslation(_radius * 1.3f, 0, -_radius * .9f), Vector4.One)];
                var floor = new Mesh(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Material = new() { Roughness = .9f } };
                _floor = [new(floor, [new(Matrix4x4.CreateScale(_radius * 12, _radius * .1f, _radius * 12)
                    * Matrix4x4.CreateTranslation(center.X, scan.Bounds.Min.Y - _radius * .04f, center.Z), new(.5f, .5f, .5f, 1))]) { StaticTransforms = true }];
                var lamp = center + new Vector3(-1.4f, 1.6f, 1.2f) * _radius;
                _lights = [LocalLight.Spot(lamp, new(_radius * _radius * 14, _radius * _radius * 8, 0), _radius * 8, Vector3.Normalize(center - lamp), .5f, .7f, shadows: true)];
            }
            Clusters = mode is "wait" or "stream" or "tight" or "off";
            var passes = _lit ? RenderPass.Both : RenderPass.Color;
            if (Clusters) scan.AddTo(_clusters, places, passes);
            else scan.AddTo(_parts, places, passes);
            scan.AddTo(_warm, places, RenderPass.Color);
        }

        // Sharper textures stay once they are there, and can move a few pixels when the camera is back. This loads them
        // before the first picture, close up and without clusters, so that only the surface can change afterwards.
        public Scene Warm(float aspect)
        {
            At(Steps / 2, aspect);
            Scene.Batches.Clear();
            _warm.AppendTo(Scene);
            return Scene;
        }

        public Scene At(int step, float aspect)
        {
            float near = MathF.Min(step, Steps - step) / (Steps / 2f);
            float away = MathF.Exp(float.Lerp(MathF.Log(_radius * 9), MathF.Log(_radius * .22f), near));
            var eye = _target + _normal * away;
            Scene.ViewProjection = Matrix4x4.CreateLookAt(eye, _target, Vector3.UnitY)
                * Matrix4x4.CreatePerspectiveFieldOfView(.7f, aspect, _radius * .01f, _radius * 40);
            Scene.Lighting = new(Matrix4x4.Identity, new(eye, 0), new(Vector3.Normalize(new(-.5f, .7f, .6f)), 1.2f), default, default);
            // Nothing in the picture has this color, so it shows through every crack.
            Scene.ClearColor = new(1, 0, 1, 1);
            Scene.Details = Details;
            Scene.Clusters = Stream;
            Scene.LocalLights = _lights;
            if (_lit)
                Scene.SunShadows = new() { Cascades = 3, Distance = _radius * 14, Resolution = 1024, Softness = _radius * .02f,
                    CasterReach = _radius * 6, LodTexelError = Scene.LodPixelError, ContactLength = 0 };
            if (_temporal) Scene.Temporal = new TemporalAntialiasing();
            Scene.Batches.Clear();
            Scene.Batches.AddRange(_floor);
            _parts.AppendTo(Scene);
            _clusters.AppendTo(Scene);
            return Scene;
        }
    }

    private const long Tight = 1 << 20;

    private static View _view = null!;
    private static int _step, _settle, _quiet;

    private static string? Walk(GpuHost host, Action<bool> draw)
    {
        draw(false);
        _settle++;
        var stats = _view.Stream.Stats;
        bool rest = Rests.Contains(_step);
        _quiet = stats.Loading != 0 ? 0 : _quiet + 1;
        if (!rest || !_view.Waits && _quiet < 3 && _settle < 5000)
        {
            if (rest) return null;
            (_step, _settle, _quiet) = (_step + 5, 0, 0);
            return null;
        }
        draw(true);
        string report = $$"""
            {"step":{{_step}},"frames":{{_settle}},"active":{{(stats.Active ? "true" : "false")}},"budget":{{_view.Stream.GpuBytes}},"used":{{stats.UsedBytes}},"pool":{{stats.PoolBytes}},"lists":{{stats.ListBytes}},"details":{{_view.Details.Stats.GpuBytes}},"clusters":{{stats.Clusters}},"triangles":{{(stats.Active ? stats.Triangles : host.Triangles)}},"shadow":{{stats.ShadowTriangles}},"needed":{{stats.Needed}},"missing":{{stats.Missing}},"reads":{{stats.Reads}},"evicted":{{stats.Evicted}}}
            """.Trim();
        (_step, _settle, _quiet) = (_step + 5, 0, 0);
        return report;
    }

    // Without indirect draws the host counts the triangles of ordinary levels.
    private static void Setup(GpuHost host, string mode, bool indirect)
    {
        (host.ReuseDepthVertices, host.GpuDriven, host.CompactGeometry) = (true, indirect, true);
        if (mode == "off") host.Clusters = false;
    }

#if WEB
    private static readonly WebRenderer Renderer = new();
    public static void Main() { }

    [JSExport]
    public static string Next(string mode)
    {
        if (_view == null)
        {
            Setup(Renderer.Host, mode, indirect: false);
            _view = new(mode);
            Renderer.Render(_view.Warm(1.5f));
        }
        return Walk(Renderer.Host, _ => Renderer.Render(_view.At(_step, 1.5f))) ?? "";
    }
#else
    public static void Main(string[] args)
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        if (args[0] == "measure")
        {
            Measure(args[1], int.Parse(args[2]), int.Parse(args[3]));
            return;
        }
        using var host = new NativeHost(480, 320, true, "Clusters", "review");
        Setup(host, args[0], indirect: false);
        _view = new(args[0]);
        host.Draw(_view.Warm(1.5f));
        for (int shot = 0; shot < Rests.Length;)
        {
            string file = $"{args[0]}-{shot}.png";
            if (Walk(host, save => host.Draw(_view.At(_step, 1.5f), save ? file : null)) is not { } report) continue;
            Console.WriteLine(report);
            shot++;
        }
    }

    // A cold start, the way in and the way back at up to 60 frames per second.
    private static void Measure(string mode, int width, int height)
    {
        using var host = new NativeHost(width, height, true, "Clusters", "review") { ProfileFrames = true };
        Setup(host, mode, indirect: !mode.EndsWith("source", StringComparison.Ordinal));
        _view = new(mode);
        // Both load in the background here, as in a game.
        _view.Details.Wait = false;
        host.Prepare(_view.At(0, (float)width / height));
        host.BuildPrepared(wait: true);
        var text = new System.Text.StringBuilder($"{mode}:\n");
        Leg("cold start", [.. Enumerable.Repeat(0, 20)]);
        Leg("far", [.. Enumerable.Repeat(0, 20)]);
        Leg("in", [.. Enumerable.Range(0, 31)]);
        Leg("close", [.. Enumerable.Repeat(Steps / 2, 20)]);
        Leg("back", [.. Enumerable.Range(0, 31).Select(i => Steps / 2 + i)]);
        var stats = _view.Stream.Stats;
        if (stats.Active) text.Append($"  {stats.UsedBytes / 1e6:0.0} MB loaded in a buffer of {stats.PoolBytes / 1e6:0.0} MB, {stats.ListBytes / 1e6:0.0} MB of lists, {stats.Reads} reads, {stats.Evicted} evictions\n");
        text.Append($"  {_view.Details.Stats.GpuBytes / 1e6:0.0} MB of textures and ordinary levels\n");
        Console.Write(text);

        void Leg(string name, int[] steps)
        {
            var times = new List<double>();
            var waits = new List<double>();
            int missing = 0;
            long sent = 0, most = 0;
            double select = 0;
            foreach (int step in steps)
            {
                long start = System.Diagnostics.Stopwatch.GetTimestamp();
                host.Draw(_view.At(step, (float)width / height));
                double took = System.Diagnostics.Stopwatch.GetElapsedTime(start).TotalMilliseconds;
                times.Add(took);
                waits.Add(host.LastTimings.WaitMs);
                var stats = _view.Stream.Stats;
                sent += host.UploadedBytes;
                most = Math.Max(most, stats.Active ? stats.Triangles : host.Triangles);
                select = Math.Max(select, stats.Select.TotalMilliseconds);
                if (stats.Missing != 0) missing++;
                if (took < 16) Thread.Sleep(16 - (int)took);
            }
            times.Sort();
            waits.Sort();
            text.Append($"  {name,-10} median {times[times.Count / 2],6:0.0} ms, 95% {times[(int)(times.Count * .95)],6:0.0} ms, worst {times[^1],6:0.0} ms, wait for the GPU {waits[waits.Count / 2],6:0.0} ms, up to {most,9:N0} triangles, {missing,2}/{steps.Length} frames still loading, choice up to {select:0.00} ms\n");
        }
    }
#endif
}
