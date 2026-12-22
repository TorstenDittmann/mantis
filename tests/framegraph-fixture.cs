using System.Numerics;
using Mantis.Rendering;
#if WEB
using System.Runtime.InteropServices.JavaScript;
using Mantis.Web;
[assembly: System.Runtime.Versioning.SupportedOSPlatform("browser")]
#else
using System.Text.Json;
using Mantis.Native;
#endif

namespace Mantis.Probe;

internal static partial class Program
{
    private static (int Flags, Scene? Scene) _previous;

    // Six vertical strips. Submit in reverse stage order so drawing the list
    // verbatim cannot give the expected result.
    private static Scene Strips(int flags)
    {
        const int lighting = 1, alpha = 2, post = 4, hud = 8;
        if (_previous.Flags == flags && _previous.Scene != null) return _previous.Scene;
        var scene = new Scene { ClearColor = new(.8f, .4f, .2f, .25f) };
        if ((flags & lighting) != 0)
            scene.Lighting = new Lighting(Matrix4x4.Identity, new(0, 0, 2, 0), new(0, 1, 0, 1), default, default);
        if ((flags & post) != 0)
        {
            scene.PostTint = new(.25f, .5f, .75f);
            scene.ViewProjection = Matrix4x4.CreateTranslation(.03125f, -.0625f, 0);
        }
        if ((flags & hud) != 0)
            Quad(4, 5, .9f, new(1, .8f, .2f, 1), RenderPass.Overlay); // Needs fresh depth, no tint.
        if ((flags & alpha) != 0)
        {
            Quad(1, 2, .8f, new(1, 0, 0, .5f), RenderPass.Transparent); // Behind opaque blue.
            Quad(2, 4, .2f, new(1, 0, 0, .5f), RenderPass.Transparent);
            // Deliberately draw farther green last. It must blend over red in strip 4,
            // which fails if transparent draws write depth or the host reorders them.
            Quad(3, 4, .4f, new(0, 1, 0, .5f), RenderPass.Transparent);
        }
        Quad(0, 5, .6f, new(0, 0, 1, 1), RenderPass.Both);
        Quad(0, 5, .1f, new(1, 0, 1, 1), RenderPass.Both, top: 0); // Detect vertical flips.
        _previous = (flags, scene);
        return scene;

        void Quad(int left, int right, float z, Vector4 color, RenderPass pass, float top = 1)
        {
            Vertex Corner(int x, float y) => new(new(x / 3f - 1, y, z), default, color, default);
            var mesh = new Mesh([Corner(left, -1), Corner(right, -1), Corner(right, top), Corner(left, top)],
                [0, 1, 2, 0, 2, 3]) { Surface = Surface.Emissive };
            // The clipped instance still counts as submitted geometry in color and shadow.
            Instance[] instances = [new(Matrix4x4.Identity, Vector4.One), new(Matrix4x4.CreateTranslation(4, 0, 0), Vector4.One)];
            scene.Batches.Add(new(mesh, instances) { Passes = pass });
        }
    }

#if WEB
    private static readonly WebRenderer Renderer = new();
    public static void Main() { }

    [JSExport]
    public static void Render(int flags) => Renderer.Render(Strips(flags));
#else
    public static void Main(string[] args)
    {
        var frames = args.Skip(1).Select(s => s.Split(',').Select(int.Parse).ToArray()).ToArray();
        var host = new NativeHost(frames[0][0], frames[0][1], false, "Frame graph", args[0]) { ProfileFrames = true };
        using (host)
        {
            for (int i = 0; i < frames.Length; i++)
            {
                int width = frames[i][0], height = frames[i][1];
                foreach (var _ in host.Poll()) { }
                if (width != host.Width || height != host.Height)
                {
                    var window = Mantis.Platform.Window.Current;
                    if (window == null || !window.Resize(width, height))
                        throw new InvalidOperationException($"Resize to {width} x {height} failed.");
                    foreach (var _ in host.Poll()) { }
                }
                host.Draw(Strips(frames[i][2]), $"{i}.png");
                var timings = host.LastTimings;
                var plan = host.LastPlan;
                bool Valid(FrameStage stage, double? ms) => plan.Has(stage) ? ms is >= 0 : ms is null;
                if (!Valid(FrameStage.Opaque, timings.ColorMs) || !Valid(FrameStage.Shadow, timings.ShadowMs)
                    || !Valid(FrameStage.Transparent, timings.TransparentMs)
                    || !Valid(FrameStage.PostProcess, timings.PostProcessMs) || !Valid(FrameStage.Hud, timings.OverlayMs))
                    throw new InvalidOperationException($"Frame {i} has incorrect stage timings: {timings}");
                var passes = Enum.GetValues<FrameStage>().Where(stage => stage != FrameStage.Compute).ToDictionary(stage => stage.ToString().ToLowerInvariant(), stage =>
                {
                    var stats = host.PassStats(stage);
                    return new[] { stats.DrawCalls, stats.Triangles };
                });
                Console.WriteLine(JsonSerializer.Serialize(new
                {
                    stages = plan.Stages.ToArray().Select(stage => stage.ToString()), passes,
                    draws = host.DrawCalls, triangles = host.Triangles, uploaded = host.UploadedBytes,
                    geometry = host.GeometryBytes, atlas = host.AtlasBytes, targetBytes = host.TargetBytes,
                    samples = host.LitSamples, targets = host.TargetCount, releases = host.TargetReleases
                }));
            }
        }
        if (host.TargetCount != 0 || host.TargetBytes != 0 || host.AtlasBytes != 0)
            throw new InvalidOperationException("Textures survived disposal.");
    }
#endif
}
