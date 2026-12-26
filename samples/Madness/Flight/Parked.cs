using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// The plane that brought them, on its skis at the edge of the city, with canvas over its engines against the cold and the tracks of its landing behind it. It is
/// not there while somebody flies it.
/// </summary>
internal sealed class Parked(Vector2 at) : Place
{
    private Hood[]? _hoods; private readonly int[] _off = [-1, -1, -1]; private readonly double[] _turns = [.1, .23, .36], _before = [.1, .23, .36]; private readonly float[] _kicks = new float[3]; private int _tick;

    /// <summary>Put the covers back on. Say it in the Set of the chapter.</summary>
    public void Cover() { Array.Fill(_off, -1); Array.Clear(_kicks); (_turns[0], _turns[1], _turns[2]) = (.1, .23, .36); _turns.CopyTo(_before, 0); _hoods = null; }
    /// <summary>All covers were pulled off before this moment.</summary>
    public void Open() => Array.Fill(_off, _tick);
    /// <summary>Whether nothing covers an engine any more: 0 at the nose, 1 left, 2 right.</summary>
    public bool Bare(int engine) => _off[engine] >= 0;
    /// <summary>Where one takes hold of a cover, below the engine.</summary>
    public Vector3 Hem(World world, int engine) => Vector3.Transform(Planes.Propellers[engine] + new Vector3(0, -.86f, .45f), Pose(world));
    /// <summary>Pull a cover off.</summary>
    public void Pull(World world, int engine) { if (_off[engine] >= 0) return; _off[engine] = _tick; var hem = Hem(world, engine); world.Say("flap", hem, default, 1, "cover", "cloth"); }
    /// <summary>Somebody in the cockpit tries a cold engine. It turns a few times and stops.</summary>
    public void Try(World world, int engine) { _kicks[engine] = 1; world.Say("engine-cough", Vector3.Transform(Planes.Propellers[engine], Pose(world)), default, .8f, "plane"); }
    private Matrix4x4 Pose(World world) => Planes.Standing(world.Level.On(at.X, at.Y), 0);

    public override void Lay(World world, Level level)
    {
        _tick = 0; Cover();
        // It came in from the south, with one long shallow bend, and the skid at the tail has cut a line between the skis.
        Vector2 On(float z, float x) => new(at.X + x + .0011f * z * z, at.Y + z); const float Step = 3; foreach (var (x, wide, deep) in ((float, float, float)[])[(-2.1f, .36f, .6f), (2.1f, .36f, .6f), (0, .10f, .5f)])
            for (float z = x == 0 ? 7.6f : -.6f; z < 66; z += Step) level.Pressed.Add(new(On(z, x), On(z + Step, x), wide, deep * Min(1, (72 - z) / 20), Press.Kind.Runner));
    }
    public override void Tick(World world)
    {
        _tick++; _turns.CopyTo(_before, 0); for (int i = 0; i < 3; i++) { if (_kicks[i] > 0) { _kicks[i] = Max(0, _kicks[i] - 1 / 75f); _turns[i] += .07f * _kicks[i] * (1 + .6f * Sin(_tick * .9f)); } if (_off[i] >= 0) _hoods?[i].Fall(_tick - _off[i]); }
    }
    public override IEnumerable<float> Load(World world) { foreach (float part in Planes.Ready(PlaneLook.Light)) yield return part * .8f; var hoods = new Hood[3]; for (int i = 0; i < 3; i++) { hoods[i] = new(Pose(world), i); yield return .85f + .05f * i; } _hoods = hoods; }
    public override void Draw(Scene scene, World world, in Sight sight)
    {
        if (world.Role is Fly || Vector2.Distance(new(sight.Eye.X, sight.Eye.Z), at) >= 400) return; var pose = Pose(world); float blend = sight.Blend; Planes.Draw(scene, pose, PlaneLook.Light, [.. _turns.Select((to, i) => _before[i] + (to - _before[i]) * blend)], eye: sight.Eye);
        _hoods ??= [new(pose, 0), new(pose, 1), new(pose, 2)]; foreach (var hood in _hoods) hood.Draw(scene, sight.Blend);
    }

    [ModuleInitializer]
    internal static void Shows() => Show.Add("hoods", (scene, tick) => { var pose = Planes.Standing(default, 0); Planes.Draw(scene, pose, PlaneLook.Light); for (int i = 0; i < 3; i++) { var hood = new Hood(pose, i); for (int t = 0; t < tick - 20; t++) hood.Fall(t); hood.Draw(scene, 1); } }, 6);
}

/// <summary>
/// The canvas over one engine: a sack that is open below, laced around the cowl with two ropes, with the blades of the propeller through its front. Whoever pulls at
/// its hem has it sliding over the engine and down into the snow. The cloth is only for the picture.
/// </summary>
internal sealed class Hood
{
    private const int Around = 44, Along = 15, Pulls = 80; private readonly Vector3[] _rest, _goal; private readonly bool[] _held; private readonly ClothMesh _mesh; private readonly Cloth _pulled, _loose; private readonly ClothCollider[] _under; private readonly Vector3 _out; private readonly Mesh _ropes; private readonly float _ground; private int _fell = -1;
    private static readonly Vector2[] Side = [new(.03f, -.43f), new(.22f, -.44f), new(.44f, -.38f), new(.60f, -.26f), new(.665f, -.06f), new(.67f, .20f), new(.66f, .50f), new(.64f, .80f), new(.60f, 1.08f)];

    public Hood(Matrix4x4 plane, int engine)
    {
        var at = Matrix4x4.CreateTranslation(Planes.Propellers[engine] + new Vector3(0, 0, .12f)) * plane; int side = engine == 2 ? 1 : -1; float deep = engine == 0 ? .62f : 1; _ground = plane.M42 - 2.35f; _out = Vector3.TransformNormal(new(side, 0, 0), plane);
        // The side view that is turned around the engine, with folds that run together where the ropes pull it in, and a lower half that hangs.
        Vector3 Form(float u, float v)
        {
            float k = v * (Side.Length - 1); int i = Math.Min((int)k, Side.Length - 2); var p = Vector2.Lerp(Side[i], Side[i + 1], k - i); float a = u * PI * .985f, tied = MathF.Max(Exp(-Pow((v - .60f) / .05f, 2)), Exp(-Pow((v - .93f) / .05f, 2))), low = .5f - .5f * Cos(a), full = Math.Clamp(p.X / .5f, 0, 1);
            float fold = -.024f * Sin(a * 13 + engine * 2 + 2.2f * Sin(v * 9)) + .015f * Sin(a * 23 + v * 13 + engine) + -.035f * Aloft.Noise(a * 2.1f, v * 5, engine + 3), r = p.X + full * (fold * (1 + low) * (1 - .6f * tied) - .035f * tied + .10f * low * low * (1 - tied));
            return new(Sin(a) * r, Cos(a) * r - full * .16f * low * low * (1 - tied), p.Y < 0 ? p.Y : p.Y * deep);
        }
        var points = new Vertex[(Around + 1) * (Along + 1)]; var order = new List<uint>(); _held = new bool[points.Length];
        for (int j = 0; j <= Along; j++) for (int i = 0; i <= Around; i++)
        {
            float u = i / (float)Around * 2 - 1, v = j / (float)Along; int n = j * (Around + 1) + i; points[n] = new(Vector3.Transform(Form(u, v), at), Vector3.TransformNormal(Vector3.Normalize(new Vector3(Sin(u * PI), Cos(u * PI), v < .3f ? -1 : 0)), plane), new(.92f, .30f, i == 0 || i == Around || j == Along ? .6f : 0, .02f / 8), new(u * 2.1f, v * 2.0f));
            _held[n] = (side > 0 ? i >= Around - 1 : i <= 1) && v is > .4f and < .75f; if (i < Around && j < Along) { uint a = (uint)n, b = a + 1, c = a + Around + 1, d = c + 1; order.AddRange([a, b, c, b, d, c]); }
        }
        _mesh = new(new Mesh(points, [.. order]) { Shading = Wardrobe.Canvas(new(.155f, .150f, .105f)) }, .008f); var design = _mesh.Design; _rest = [.. design.Points]; _goal = [.. _rest]; var hold = new HashSet<Vector3>(); for (int n = 0; n < points.Length; n++) if (_held[n]) hold.Add(points[n].Position); _held = [.. _rest.Select(hold.Contains)];
        var look = new ClothSettings { Weight = .6f, Stiffness = .12f, Friction = .12f, Damping = .3f, Drag = .5f, Room = .02f, Steps = 6, JumpDistance = 50 }; _pulled = new(design, p => hold.Contains(p) ? 0 : float.PositiveInfinity, look); _loose = new(design, _ => float.PositiveInfinity, look with { Friction = .6f }); _pulled.Reset(_rest);
        Vector3 On(float z) => Vector3.Transform(new Vector3(0, 0, z), at); _under = [ClothCollider.Plane(new(0, _ground + .02f, 0), Vector3.UnitY), ClothCollider.Capsule(On(.42f), On(.42f + .5f * deep), .56f)];
        var smith = new Smith(); foreach (float v in (float[])[.60f, .93f]) { smith.Pipe(Metal.Web, [.. Enumerable.Range(0, 32).Select(k => { var p = Form(k / 16f - 1, v); return Vector3.Transform(p + Vector3.Normalize(p with { Z = 0 }) * .014f, at); })], .012f, 8, .3f, 0, true); var knot = Form(1, v); smith.Pipe(Metal.Web, [Vector3.Transform(knot, at), Vector3.Transform(knot + new Vector3(.03f, -.12f, .02f), at), Vector3.Transform(knot + new Vector3(.05f, -.34f, .01f), at)], .010f, 6, .3f); }
        _ropes = smith.Done(Planes.Skin(new(.2f, 0, 0, 0), default)).Drawn();
    }

    /// <param name="age">Ticks since somebody began to pull.</param>
    public void Fall(int age)
    {
        if (age <= _fell || age > 420) return; _fell = age;
        if (age <= Pulls)
        {
            float t = age / (float)Pulls, s = t * t * (3 - 2 * t); for (int i = 0; i < _goal.Length; i++) if (_held[i]) _goal[i] = Vector3.Lerp(_rest[i], (_rest[i] + _out * 3.1f) with { Y = _ground + .55f }, s); _pulled.Step(_goal, null, _under);
            if (age == Pulls) { for (int i = 0; i < _goal.Length; i++) _goal[i] = _pulled.At(i); _loose.Reset(_goal); }
        }
        else _loose.Step(_goal, null, _under);
    }
    private Batch? _lies; private Batch Shape(float blend) => _mesh.Draw(_fell >= Pulls ? _loose : _pulled, blend) with { Instances = [new(Matrix4x4.Identity, new(0, 0, 0, .25f))], Id = "hood" };
    public void Draw(Scene scene, float blend)
    {
        bool moves = _fell is > 0 and < 420; if (moves) _lies = null; scene.Batches.Add(_lies ?? Shape(moves ? blend : 1)); if (!moves) _lies ??= scene.Batches[^1];
        // The ropes drop where they were tied.
        float t = MathF.Max(0, _fell - 6) / 60f, falls = 4.9f * t * t, most = 1.5f; if (falls < most) scene.Batches.Add(new(_ropes, [new(Matrix4x4.CreateTranslation(0, -falls, 0), Vector4.One)]) { Id = "hood" });
    }
}
