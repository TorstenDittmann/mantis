using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

public sealed class ProjectGame : Game
{
    private const int Period = 840;
    public override string Title => "Etch";
    public override bool Cinematic => true;
    public override bool SupportsViewSwitch => false;
    public override bool IsComplete => Tick >= Period;
    public override Replay<GameInput> Replay { get; } = new([new(Period, GameInput.None)]);
    protected override void OnReset() { }
    protected override void OnTick(GameInput input) { }

    public override JsonObject State
    {
        get
        {
            var p = Pose.At(Tick % Period / 60f);
            return new() { ["phase"] = Tick % Period, ["open"] = p.Open, ["lift"] = p.Lift, ["color"] = p.Color };
        }
    }

    private Workshop? _book;
    public override Scene Draw(bool is3D, float aspect, float yaw, float blend) =>
        (_book ??= new()).Draw(Pose.At((float)(TickAt(blend) % Period) / 60), aspect);
}

internal readonly record struct Pose(float Time, float Open, float Lift, float Color)
{
    public static Pose At(float time)
    {
        float Fade(float start, float end)
        {
            float x = Math.Clamp((Min(time, 14 - time) - start) / (end - start), 0, 1);
            return x * x * (3 - 2 * x);
        }
        return new(time, Fade(.45f, 2.77f), Fade(4.08f, 6.16f), Fade(3.56f, 5.8f));
    }
}

internal sealed partial class Workshop
{
    private static readonly Vector3 Sun = Vector3.Normalize(new(-.54f, .51f, 1));
    private readonly Matrix4x4 _shadow = Lighting.DirectionalShadow(Vector3.Zero, Sun, 16);
    private readonly Scene _scene = new()
    {
        HdrExposure = 0, Lens = new(Vignette: .39f), SunLight = new(1, .96f, .91f)
    };
    private readonly DynamicInstances _cover = new(1);
    private readonly WingPair _fore, _hind;
    private readonly Assembly _wheels, _rods, _jewels;
    private readonly List<(Instance[] Parts, DynamicInstances Placed, bool Enamel)> _draws = [];

    private static Stream Open(string path) => Assets.Open(typeof(ProjectGame).Assembly, path)!;

    public Workshop()
    {
        var art = Assets.Load(typeof(ProjectGame).Assembly);
        _scene.Globals = art.CreateGlobals();
        Book(art.Surface("binding").CreateMaterial(new(Vector4.One, 0, 1)));
        using var manifest = new MemoryStream("""
            {"scenes":{"automaton":"automaton.glb","wheel":"wheel.glb","rod":"rod.glb","ocellus":"ocellus.glb"}}
            """u8.ToArray());
        var parts = Assets.Load(manifest, Open);
        // Keep the linkage in Ornithopter's local coordinates. Only the final instance
        // placement compresses it against the paper, so the solver never sees a scaled rod.
        var mechanism = new Scene();
        parts.Scene("automaton").AppendTo(mechanism);
        _wheels = new(mechanism, parts.Scene("wheel"), 2);
        _rods = new(mechanism, parts.Scene("rod"), 4);
        _jewels = new(mechanism, parts.Scene("ocellus"), 4);
        _fore = new(mechanism, true);
        _hind = new(mechanism, false);
        var hatch = TonalArtMap.Build(3);
        var shader = art.Surface("specimen");
        foreach (var batch in mechanism.Batches)
        {
            var mesh = batch.Mesh;
            bool enamel = mesh.Material == Glaze || mesh.Material == Satin;
            var material = shader.CreateMaterial(mesh.Material!.Value)
                .With("fineInk", new TextureMap(hatch.Light)).With("crossInk", new TextureMap(hatch.Dark));
            var vertices = mesh.Vertices.Select(v => v with { UV = new(v.Position.X, v.Position.Y) }).ToArray();
            var copies = new DynamicInstances(batch.Instances.Length);
            _scene.Batches.Add(copies.Bind(new Mesh(vertices, mesh.Indices) { Shading = material }));
            _draws.Add((batch.Instances, copies, enamel));
        }
    }

    public Scene Draw(Pose pose, float aspect)
    {
        var (t, open, lift, color) = pose;
        float a = Tau * t / 14;
        var swivel = CreateRotationY(-PI * open);
        _cover[0] = new(CreateScale(9.6f, 6.6f, .155f) * CreateTranslation(4.8f, 0, .078f) * swivel
            * CreateTranslation(-4.8f, 0, .074f), new(2, 0, 0, 1));

        float wind = Math.Clamp((t - 3.56f) / 6.88f, 0, 1);
        float crank = PI / 2 + 6 * Tau * wind * wind * (3 - 2 * wind);
        var center = new Vector3(.73f * Sin(a * 3), .48f * Sin(a * 4), 1.96f + .19f * Sin(7 * a)) * lift;
        center.Y -= .19f * (1 - lift);
        center.Z += .023f;
        float scale = .95f - .062f * lift;
        var place = CreateScale(scale, scale, .023f + (scale - .023f) * lift)
            * CreateRotationX((.18f + .16f * Sin(4 * a)) * lift)
            * CreateRotationY(.29f * Sin(5 * a) * lift)
            * CreateRotationZ(.41f * Cos(3 * a) * lift)
            * CreateTranslation(center);

        // The camera follows the lift with a small delay in framing and eases back to the cover.
        Vector3 target = center * .78f + new Vector3(-.19f * open, .19f + .19f * lift, 0);
        var eye = target + new Vector3(1.1f + 3.9f * Sin(2 * a) * lift, -5.1f + 2.8f * open - 3.5f * lift,
            16.8f - .85f * open - 3.28f * lift + .34f * Cos(a));
        float roll = -.117f + .17f * open + .12f * lift * Sin(a * 2);
        float fov = Max(.485f, 2 * Atan(.40f / aspect));
        _scene.ViewProjection = CreateLookAt(eye, target, new(Sin(roll), Cos(roll), 0))
            * CreatePerspectiveFieldOfView(fov, aspect, .3f, 70);
        _scene.Lighting = new(_shadow, new(eye, t), new(Sun, 1), default, default);
        _scene.Globals!["flight"] = new(color, lift, center.X, center.Y);
        _scene.FlowXdog = new(Sigma: .95f, Sharpen: 12, FlowSigma: 1.7f, Threshold: .34f,
            Strength: open * (1 - color) * .48f, PreserveColor: true);

        Invert(place, out var inverse);
        var localEye = Vector3.Transform(eye, inverse);
        Move(Drive.From(crank, .8f, false), _fore, localEye, 0);
        Move(Drive.From(-crank + PI / 24, .32f, true), _hind, localEye, 1);
        foreach (var (parts, placed, enamel) in _draws)
        for (int i = 0; i < parts.Length; i++)
        {
            var part = parts[i];
            placed[i] = new(part.Model * place, part.Color with { W = enamel ? 1 : 0 });
        }
        return _scene;
    }
}
