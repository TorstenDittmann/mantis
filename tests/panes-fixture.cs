using System.Numerics;
using System.Text.Json;
using System.Text.Json.Serialization;
using Mantis.Rendering;
#if WEB
using System.Runtime.InteropServices.JavaScript;
using Mantis.Web;
[assembly: System.Runtime.Versioning.SupportedOSPlatform("browser")]
#else
using Mantis.Native;
#endif

namespace Mantis.Probe;

// A run draws some frames of one world. Split shows every player of a frame in a pane, from one instance of the world.
// Otherwise the frame is one player's view alone. Players lists who plays from frame to frame.
internal sealed record Run(string Name, bool Split, int Player, Step[] Steps);
internal sealed record Step(int Frame, int Width, int Height, int[] Players);
internal sealed record PaneReport(int Width, int Height, long Uploaded, string Occlusion, string Reflections, string Temporal, string Format);
internal sealed record Report(int Frame, int DrawCalls, long Uploaded, int Compiled, string[] Names, PaneReport[] Panes);

[JsonSerializable(typeof(Run))]
[JsonSerializable(typeof(Report))]
internal partial class ProbeJson : JsonSerializerContext { }

// A wet yard in the evening with everything a frame can have: cascaded sun shadows with haze and fog, ambient
// occlusion, screen reflections, HDR with bloom, temporal anti-aliasing, a shadowed lamp, glass, an image with mips, a mesh
// that nothing can upload again, a moving box and a flag whose vertices change. Players look from different sides.
internal sealed class World
{
    private readonly Batch[] _batches;
    // One moving box in a shared buffer large enough for sparse temporal uploads.
    private readonly DynamicInstances _box = new(Enumerable.Repeat(At(0, -100, 0, 1, 1, 1), 256).ToArray());
    private readonly Mesh _flag;
    private readonly Vertex[] _rest;
    private readonly EnvironmentLighting _sky;
    private readonly (Scene Scene, Hud Hud, Canvas2D Canvas)[] _players;
    // Use exact byte levels for the uncovered quarter. Halfway values can round either way.
    private readonly Scene _frame = new() { ClearColor = new(230 / 255f, 26 / 255f, 204 / 255f, 1) };
    private readonly Hud _border = new(320, 180);

    private static Mesh Box(PbrMaterial material, SurfaceMaps? maps = null) => new([.. Geometry.Cube.Vertices], [.. Geometry.Cube.Indices])
    {
        Material = material, Maps = maps, Uv1 = maps == null ? null : [.. Geometry.Cube.Vertices.Select(v => v.UV)]
    };

    private static Instance At(float x, float y, float z, float w, float h, float d) =>
        new(Matrix4x4.CreateScale(w, h, d) * Matrix4x4.CreateTranslation(x, y, z), Vector4.One);

    public World(int players)
    {
        var radiance = new Vector3[32 * 16];
        for (int y = 0; y < 16; y++)
            for (int x = 0; x < 32; x++)
                radiance[y * 32 + x] = y < 8 ? new Vector3(.25f, .3f, .5f) * (1 + x / 32f) : new(.08f, .07f, .06f);
        _sky = new(EnvironmentMap.Bake(32, 16, radiance, size: 8, samples: 16));
        var pixels = new byte[256 * 256 * 4];
        for (int i = 0; i < 256 * 256; i++)
        {
            byte tone = (byte)(((i % 256 / 32 + i / 256 / 32) & 1) == 0 ? 220 : 90);
            (pixels[4 * i], pixels[4 * i + 1], pixels[4 * i + 2], pixels[4 * i + 3]) = (tone, (byte)(tone * 3 / 4), (byte)(tone / 2), 255);
        }
        var checker = new SurfaceMaps(BaseColor: new(new Atlas(256, 256, pixels), MinFilter: 9987, MagFilter: 9729));

        var kept = Box(new(new(.5f, .55f, .3f, 1), 0, .7f));
        kept.DropCpuCopy();
        _rest = [.. Enumerable.Range(0, 2 * 9).Select(i => new Vertex(new(i / 2 * .25f, i % 2 * 1.2f, 0), Vector3.UnitZ, Vector4.One, default))];
        var indices = Enumerable.Range(0, 8).SelectMany(i => new uint[] { 0, 2, 3, 0, 3, 1 }.Select(k => k + (uint)(2 * i))).ToArray();
        _flag = new([.. _rest], [.. indices, .. indices.Reverse()]) { Material = new(new(.8f, .1f, .1f, 1), 0, .8f) };
        _batches =
        [
            new(Box(new(new(.1f, .11f, .12f, 1), 0, .15f)), [At(0, -.5f, 0, 60, 1, 60)]),
            new(Box(new(new(1, 1, 1, 1), 0, .6f), checker), [.. Enumerable.Range(0, 24).Select(i =>
                At(5 * MathF.Cos(i * .9f) * (1 + i / 12f), .5f, 5 * MathF.Sin(i * .9f) * (1 + i / 12f), 1, 1 + i % 3, 1))]),
            new(kept, [At(-2, 1, -1, .6f, 2, .6f), At(2, 1, 1, .6f, 2, .6f)]),
            new(_flag, [At(.5f, 1.5f, 0, 1, 1, 1)]),
            _box.Bind(Box(new(new(.1f, .1f, .1f, 1), 0, .5f, new Vector3(.2f, 2.5f, 3)))),
            new(Box(new(new(.2f, .3f, .35f, .35f), 0, .05f)), [At(0, 1, 3, 3, 2, .05f)]) { Passes = RenderPass.Transparent }
        ];
        _players = [.. Enumerable.Range(0, players).Select(_ => (new Scene(), new Hud(320, 180), new Canvas2D(new PixelView(80, 45)) { Ambient = new(.4f, .4f, .5f) }))];
    }

    private void Move(int frame)
    {
        _box[0] = new(Matrix4x4.CreateScale(.7f) * Matrix4x4.CreateRotationY(.1f * frame) * Matrix4x4.CreateTranslation(-3 + .15f * frame, .8f, 1.5f), Vector4.One);
        for (int i = 0; i < _rest.Length; i++)
            _flag.Vertices[i] = _rest[i] with { Position = _rest[i].Position with { Z = .2f * MathF.Sin(i / 2 * .8f + .4f * frame) * (i / 2) / 8 } };
        _flag.MarkVerticesChanged();
    }

    private Scene View(int player, int frame, int width, int height)
    {
        float aspect = (float)width / height;
        var (scene, hud, canvas) = _players[player];
        float turn = player * 1.7f + .02f * frame;
        var eye = new Vector3(8 * MathF.Sin(turn), 2.2f + .4f * player, 8 * MathF.Cos(turn));
        var sun = Vector3.Normalize(new Vector3(.5f, .45f, .3f));
        scene.ViewProjection = Matrix4x4.CreateLookAt(eye, new(0, .8f, 0), Vector3.UnitY)
            * Matrix4x4.CreatePerspectiveFieldOfView(1, aspect, .1f, 100);
        scene.Lighting = new Lighting(Matrix4x4.Identity, new(eye, frame / 60f), new(sun, 1.3f), default, new(.5f, .55f, .7f, .015f));
        scene.SunShadows = new() { Cascades = 3, Distance = 40, ContactLength = .3f };
        scene.Environment = _sky;
        scene.LocalLights = [LocalLight.Point(new(-1, 2.5f, 1), new(6, 3, 1), 9) with { Shadows = true }];
        scene.Atmosphere = new()
        {
            Density = .02f, Distance = 40,
            Clouds = new CloudLayer { Coverage = .6f, Base = 12, Thickness = 8, Density = .2f, FeatureSize = 14, Wind = new(3, 1) }
        };
        scene.HdrExposure = 0;
        scene.Bloom = new(.3f);
        scene.Temporal = new();
        scene.AmbientOcclusion = new();
        scene.Reflections = new();
        scene.MotionBlur = new();
        scene.Batches.Clear();
        scene.Batches.AddRange(_batches);
        // A lit 2D picture in a corner, between the world and the HUD.
        canvas.Begin(width, height, new(.5f * frame, 0));
        canvas.Add(new Light2D(new(28, 12), 14, new(1, .8f, .5f)));
        canvas.Fill(new(18, 4), new(18, 14), new(.2f, .4f + .15f * player, .6f, 1));
        canvas.Fill(new(24 + frame, 10), new(4, 4), new(1, .7f, .1f, 1));
        scene.Canvas = canvas;
        hud.Begin(aspect);
        hud.Panel(new(8, 8, 90, 30), new(new(.05f, .05f, .08f, .8f), new(1, .8f, .2f, 1), 2, 8));
        hud.Text(16, 16, $"PLAYER {player + 1}", Vector4.One);
        hud.AppendTo(scene);
        return scene;
    }

    /// <summary>The frame, with the camera of everyone who plays in it.</summary>
    public Scene Frame(Run run, Step step)
    {
        Move(step.Frame);
        float aspect = (float)step.Width / step.Height;
        if (!run.Split) return View(run.Player, step.Frame, step.Width, step.Height);
        if (step.Players.Length == 1) return View(step.Players[0], step.Frame, step.Width, step.Height);
        var areas = PaneArea.Split(step.Players.Length);
        _frame.Panes.Clear();
        _frame.Batches.Clear();
        for (int i = 0; i < areas.Length; i++)
        {
            var (_, _, width, height) = areas[i].Pixels(step.Width, step.Height);
            _frame.Panes.Add(new(View(step.Players[i], step.Frame, width, height), areas[i]));
        }
        _border.Begin(aspect);
        _border.Fill(new(_border.Width / 2 - 1, _border.Height / 2 - 1, 2, 2), new(0, 1, 0, 1));
        _border.AppendTo(_frame);
        return _frame;
    }
}

internal static partial class Program
{
    private static Run _run = null!;
    private static World _world = null!;

#if WEB
    [JSExport]
#endif
    public static void Setup(string json)
    {
        _run = JsonSerializer.Deserialize(json, ProbeJson.Default.Run)!;
        _world = new(1 + Math.Max(_run.Player, _run.Steps.Max(s => s.Players.DefaultIfEmpty().Max())));
    }

    private static string Describe(Step step, Mantis.Graphics.GpuHost host) => JsonSerializer.Serialize(new Report(step.Frame, host.DrawCalls,
        host.UploadedBytes, host.BuiltPipelines.Count, [.. host.BuiltPipelines.Select(b => b.Name)], [.. Enumerable.Range(0, host.Panes).Select(host.Pane).Select(p =>
            new PaneReport(p.Width, p.Height, p.UploadedBytes, p.OcclusionStatus, p.ReflectionStatus, p.TemporalStatus, p.WorldFormat))]),
        ProbeJson.Default.Report);

#if WEB
    private static readonly WebRenderer Renderer = new();
    public static void Main() { }

    [JSExport]
    public static string Draw(int index)
    {
        var step = _run.Steps[index];
        Renderer.Render(_world.Frame(_run, step));
        return Describe(step, Renderer.Host);
    }
#else
    public static void Main(string[] args)
    {
        // One run for each line. A run has a world and a host of its own.
        while (Console.In.ReadLine() is { Length: > 0 } line)
        {
            Setup(line);
            var host = new NativeHost(_run.Steps[0].Width, _run.Steps[0].Height, true, "Panes", args[0]);
            using (host)
                foreach (var step in _run.Steps)
                {
                    host.Resize(step.Width, step.Height);
                    host.Draw(_world.Frame(_run, step), $"{_run.Name}-{step.Frame}.png");
                    Console.WriteLine(Describe(step, host));
                }
            if (host.TargetCount != 0) throw new InvalidOperationException("Render targets survived disposal.");
        }
    }
#endif
}
