using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>A tiled training yard. Foot prints mark recent contacts, so a sliding foot leaves a smear.</summary>
internal sealed class Yard
{
    private static readonly Vector3 Sun = Vector3.Normalize(new Vector3(-.45f, .85f, .4f));
    private const float Half = 24;
    private readonly SkinPose _pose;
    private readonly Scene _scene = new() { ClearColor = new(.52f, .63f, .74f, 1) };
    private readonly Mesh _print = Quad(.06f, .06f);
    private readonly Instance[] _prints = new Instance[180];
    private readonly int _fixed;
    // The trial's three runners, their prints and the board that names them.
    private readonly SkinPose[] _runners = [Trial.Rig.CreatePose(), Trial.Rig.CreatePose(), Trial.Rig.CreatePose()];
    private readonly Hud _hud = new(640, 360);
    private readonly Typeface _face = new(new FontFamily(Assets.Load(typeof(ProjectGame).Assembly).Font("ui")));
    private readonly TextStyle _title, _name, _number;

    public static readonly (string Name, Vector4 Color)[] Lanes =
    [
        ("Blended", new(1, .62f, .5f, 1)), ("Hand-made clips", new(1, .92f, .55f, 1)), ("Motion matching", new(.62f, 1, .78f, 1))
    ];

    public Yard(SkinnedModel rig)
    {
        _pose = rig.CreatePose();
        _scene.Batches.Add(new(Ground(), [new(Matrix4x4.Identity, Vector4.One)]) { Passes = RenderPass.Color });
        _fixed = _scene.Batches.Count;
        _title = new(_face, 13) { Color = new(.08f, .09f, .1f, 1), Weight = 600, Align = TextAlign.Center };
        _name = new(_face, 11) { Color = new(.08f, .09f, .1f, 1), Weight = 600 };
        _number = new(_face, 11) { Color = new(.08f, .09f, .1f, 1), Align = TextAlign.Right };
    }

    /// <summary>The three runners side by side, seen across their lanes, with how far their planted feet have slid.</summary>
    public Scene DrawTrial(Trial trial, float blend, float aspect, float seconds, ReadOnlySpan<(int Lane, Vector3 At)> prints)
    {
        _scene.Batches.RemoveRange(_fixed, _scene.Batches.Count - _fixed);
        var focus = Vector3.Zero;
        var placements = new Matrix4x4[3];
        for (int i = 0; i < 3; i++)
        {
            var r = trial.Runners[i];
            var at = Vector2.Lerp(r.LastPosition, r.Position, blend);
            placements[i] = Trial.Place(at, float.Lerp(r.LastYaw, r.Yaw, blend)) * Matrix4x4.CreateTranslation(Trial.Lane(i));
            // The camera follows the steering, which never jerks.
            focus += (new Vector3(at.X, 0, at.Y) + Trial.Lane(i)) / 3;
        }
        focus.Y = .85f;
        float azimuth = .35f + .16f * Sin(.21f * seconds), distance = aspect < 1.3f ? 9.5f : 6.2f;
        var eye = focus + new Vector3(distance * Sin(azimuth), 1.5f, distance * Cos(azimuth));
        var camera = new CameraPose(eye, focus - new Vector3(0, .1f, 0), .72f);
        _scene.ViewProjection = camera.ViewProjection(aspect, .05f, 80);
        _scene.Lighting = new(Lighting.DirectionalShadow(focus with { Y = .6f }, Sun, 6), new(eye, seconds), new(Sun, 1), default, default);
        for (int i = 0; i < 3; i++)
        {
            _runners[i].Blend(trial.Runners[i].Before, trial.Runners[i].Bones, blend);
            _runners[i].AddTo(_scene, placements[i], Lanes[i].Color);
        }
        for (int i = 0; i < prints.Length; i++)
            _prints[i] = new(Matrix4x4.CreateTranslation(prints[i].At with { Y = .003f } + Trial.Lane(prints[i].Lane)), new(.12f, .09f, .07f, 1));
        if (prints.Length > 0) _scene.Batches.Add(new(_print, _prints[..prints.Length]) { Passes = RenderPass.Color });

        _hud.Begin(aspect);
        _hud.Text(0, 14, trial.Order, _title, _hud.Width);
        const float Width = 176;
        for (int i = 0; i < 3; i++)
        {
            float x = _hud.Width / 2 + (i - 1.5f) * (Width + 8) + 4, y = _hud.Height - 34;
            _hud.Panel(new(x, y, Width, 22), new(Lanes[i].Color with { W = .86f }, Radius: 5));
            _hud.Text(x + 8, y + 4, Lanes[i].Name, _name);
            var r = trial.Runners[i];
            _hud.Text(x, y + 4, FormattableString.Invariant($"slid {r.Left.Distance + r.Right.Distance:0.0} m"), _number, Width - 8);
        }
        _hud.AppendTo(_scene);
        return _scene;
    }

    public Scene Draw(Bone[] before, Bone[] now, float blend, Matrix4x4 placement, Vector3 position, float seconds, float aspect,
        ReadOnlySpan<Vector3> prints)
    {
        _scene.Batches.RemoveRange(_fixed, _scene.Batches.Count - _fixed);
        var focus = new Vector3(position.X, .95f + .5f * position.Y, position.Z);
        // A slow orbit shows the turns from the front, the side and behind.
        float azimuth = .6f + .11f * seconds + .35f * Sin(.23f * seconds);
        var eye = focus + new Vector3(4.4f * Sin(azimuth), 1.15f + .25f * Cos(.17f * seconds), 4.4f * Cos(azimuth));
        var camera = new CameraPose(eye, focus, .78f);
        _scene.ViewProjection = camera.ViewProjection(aspect, .05f, 80);
        _scene.Lighting = new(Lighting.DirectionalShadow(focus with { Y = .6f }, Sun, 4), new(eye, seconds), new(Sun, 1),
            default, default);
        _pose.Blend(before, now, blend);
        _pose.AddTo(_scene, placement, Vector4.One);
        for (int i = 0; i < prints.Length; i++)
            _prints[i] = new(Matrix4x4.CreateTranslation(prints[i] with { Y = .003f }), new(.12f, .09f, .07f, 1));
        if (prints.Length > 0) _scene.Batches.Add(new(_print, _prints[..prints.Length]) { Passes = RenderPass.Color });
        return _scene;
    }

    private static Mesh Quad(float x, float z) => new(
        [
            new(new(-x, 0, -z), Vector3.UnitY, Vector4.One, default), new(new(x, 0, -z), Vector3.UnitY, Vector4.One, default),
            new(new(x, 0, z), Vector3.UnitY, Vector4.One, default), new(new(-x, 0, z), Vector3.UnitY, Vector4.One, default)
        ], [0, 2, 1, 0, 3, 2]) { Material = new(Vector4.One, 0, .9f) };

    // One-metre tiles with a darker line every five metres, centred on the drill.
    private static Mesh Ground()
    {
        var vertices = new List<Vertex>();
        var indices = new List<uint>();
        for (int i = -(int)Half; i < Half; i++)
        for (int j = -(int)Half; j < Half; j++)
        {
            bool dark = ((i + j) & 1) == 0;
            bool line = i % 5 == 0 || j % 5 == 0;
            var color = dark ? new Vector4(.47f, .45f, .41f, 1) : new Vector4(.55f, .53f, .48f, 1);
            if (line) color *= new Vector4(.82f, .84f, .88f, 1);
            uint k = (uint)vertices.Count;
            foreach (var (a, b) in new[] { (0, 0), (1, 0), (1, 1), (0, 1) })
                vertices.Add(new(new(i + a, 0, j + b), Vector3.UnitY, color, default));
            indices.AddRange([k, k + 2, k + 1, k, k + 3, k + 2]);
        }
        return new([.. vertices], [.. indices]) { Material = new(Vector4.One, 0, .85f) };
    }
}
