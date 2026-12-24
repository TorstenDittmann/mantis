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

// Come in on a photo scan from far away to a close-up and go back.
// "source" draws the glTF file that the scan was prepared from, with its own pictures. "wait" and "stream" draw the
// prepared scan, loading before each frame or in the background. "tight" has too little memory for all of it.
// "scene" and "kept" draw the prepared glTF scene, with textures that load in steps and with whole ones.
public static partial class Program
{
    private const int Steps = 60;
    private static readonly int[] Rests = [0, Steps / 2, Steps];
    private static readonly Assets Files = Assets.Load(typeof(Program).Assembly);

    private sealed class View
    {
        public readonly Scene Scene = new();
        public readonly DetailStream Details = new() { Ahead = 1 };
        private readonly ResidentScene _parts = new();
        private readonly List<Batch> _batches = [];
        private readonly Vector3 _target, _normal;
        private readonly float _radius;

        public View(string mode)
        {
            var scan = Files.Scan("scan");
            _radius = Vector3.Distance(scan.Bounds.Min, scan.Bounds.Max) / 2;
            var center = (scan.Bounds.Min + scan.Bounds.Max) / 2;
            // The camera looks at the first stone that a ray from the front meets.
            var from = Vector3.Normalize(new(.3f, .35f, 1));
            if (!scan.Collider!.Raycast(center + from * _radius * 2, -from, _radius * 3, out var hit)) throw new InvalidDataException("No surface in front.");
            (_target, _normal) = (hit.Position, from);
            Details.Wait = mode is "wait" or "scene";
            if (mode == "tight") (Details.GpuBytes, Details.CpuBytes) = (Tight, Tight);
            if (mode == "source")
            {
                using var file = Assets.Open(typeof(Program).Assembly, "source.glb")!;
                _batches.AddRange(Assets.ReadScene(file).Instantiate());
            }
            else if (mode is "scene" or "kept") _batches.AddRange(Files.Scene(mode).Instantiate());
            else scan.AddTo(_parts, [new(Matrix4x4.Identity, Vector4.One)], RenderPass.Color);
            // One shadow map would draw the finest level in memory, whatever the camera needs. Compare without it.
            for (int i = 0; i < _batches.Count; i++) _batches[i] = _batches[i] with { Passes = RenderPass.Color };
        }

        public Scene At(int step, float aspect)
        {
            float near = MathF.Min(step, Steps - step) / (Steps / 2f);
            float away = MathF.Exp(float.Lerp(MathF.Log(_radius * 9), MathF.Log(_radius * .22f), near));
            var eye = _target + _normal * away;
            Scene.ViewProjection = Matrix4x4.CreateLookAt(eye, _target, Vector3.UnitY)
                * Matrix4x4.CreatePerspectiveFieldOfView(.7f, aspect, _radius * .01f, _radius * 40);
            Scene.Lighting = new(Matrix4x4.Identity, new(eye, 0), new(Vector3.Normalize(new(-.5f, .7f, .6f)), 1.2f), default, default);
            Scene.Details = Details;
            Scene.Batches.Clear();
            Scene.Batches.AddRange(_batches);
            _parts.AppendTo(Scene);
            return Scene;
        }
    }

    private const long Tight = 12 << 20;

    private static View _view = null!;
    private static int _step, _settle, _quiet;
    private static bool _everything;

    private static string? Walk(float aspect, Action<bool> draw)
    {
        draw(false);
        _settle++;
        var stats = _view.Details.Stats;
        bool rest = Rests.Contains(_step);
        // Loads that were told to stop hold their memory a little longer, and the next ones wait for it.
        _quiet = stats.Loading != 0 ? 0 : _quiet + 1;
        // Sharper levels stay once they are there. A fast GPU would walk past some that "wait" loads on its way.
        if (!rest && _everything && _quiet < 3 && _settle < 5000) return null;
        if (!rest || !_view.Details.Wait && _quiet < (stats.Fallbacks != 0 ? 40 : 3) && _settle < 5000)
        {
            if (rest) return null;
            (_step, _settle, _quiet) = (_step + 5, 0, 0);
            return null;
        }
        draw(true);
        string report = $$"""
            {"step":{{_step}},"budget":{{_view.Details.GpuBytes}},"gpu":{{stats.GpuBytes}},"peakGpu":{{stats.PeakGpuBytes}},"peakCpu":{{stats.PeakCpuBytes}},"uploaded":{{stats.UploadedBytes}},"missing":{{stats.Fallbacks}},"longestMs":{{stats.LongestFallback.TotalMilliseconds:0.0}},"reads":{{stats.Reads}},"evicted":{{stats.Evicted}}}
            """.Trim();
        (_step, _settle, _quiet) = (_step + 5, 0, 0);
        return report;
    }

    private static void Setup(GpuHost host) => (host.ReuseDepthVertices, host.GpuDriven, host.CompactGeometry) = (true, true, true);

#if WEB
    private static readonly WebRenderer Renderer = new();
    public static void Main() { }

    [JSExport]
    public static string Next(string mode)
    {
        if (_view == null)
        {
            Setup(Renderer.Host);
            _view = new(mode);
            _everything = mode == "stream";
        }
        return Walk(1.5f, _ => Renderer.Render(_view.At(_step, 1.5f))) ?? "";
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
        using var host = new NativeHost(480, 320, true, "Scan", "review");
        Setup(host);
        _view = new(args[0]);
        _everything = args[0] == "stream";
        for (int shot = 0; shot < Rests.Length;)
        {
            string file = $"{args[0]}-{shot}.png";
            if (Walk(1.5f, save => host.Draw(_view.At(_step, 1.5f), save ? file : null)) is not { } report) continue;
            Console.WriteLine(report);
            shot++;
        }
    }

    // A cold start, the way in and the way back at up to 60 frames per second.
    private static void Measure(string mode, int width, int height)
    {
        using var host = new NativeHost(width > 0 ? width : 320, height > 0 ? height : 214, true, "Scan", "review") { ProfileFrames = true };
        Setup(host);
        _view = new(mode);
        host.Prepare(_view.At(0, 1.5f));
        host.BuildPrepared(wait: true);
        var text = new System.Text.StringBuilder($"{mode,-6}");
        Leg("cold start", [.. Enumerable.Repeat(0, 30)]);
        Leg("in", [.. Enumerable.Range(0, 46).Select(i => Math.Min(Steps / 2, i))]);
        Leg("back", [.. Enumerable.Range(0, 31).Select(i => Steps / 2 + i)]);
        Leg("in again", [.. Enumerable.Range(0, 31).Select(i => Steps - i)]);
        var stats = _view.Details.Stats;
        text.Append($" Peak {stats.PeakGpuBytes / 1e6:0.0} MB on the GPU and {stats.PeakCpuBytes / 1e6:0.0} MB beside it, {stats.Reads} reads, "
            + $"{stats.Returned} returns, {stats.Evicted} evictions, longest standby {stats.LongestFallback.TotalMilliseconds:0} ms.");
        Console.WriteLine(text);

        void Leg(string name, int[] steps)
        {
            double worst = 0, total = 0;
            int missing = 0;
            long sent = 0;
            foreach (int step in steps)
            {
                long start = System.Diagnostics.Stopwatch.GetTimestamp();
                host.Draw(_view.At(step, 1.5f));
                double took = System.Diagnostics.Stopwatch.GetElapsedTime(start).TotalMilliseconds;
                worst = Math.Max(worst, took);
                total += took;
                sent += host.UploadedBytes;
                if (_view.Details.Stats.Fallbacks != 0) missing++;
                if (took < 16) Thread.Sleep(16 - (int)took);
            }
            text.Append($" {name}: {missing}/{steps.Length} frames with a standby, {sent / 1e6:0.0} MB sent, average frame {total / steps.Length:0.0} ms, worst {worst:0.0} ms.");
        }
    }
#endif
}
