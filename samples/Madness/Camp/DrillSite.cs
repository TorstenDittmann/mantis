using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>Where Lake lets them bore: a back of sandstone that the wind keeps bare, three poles with a winch, a petrol engine, and whatever came on the sledge. A charge opens it.</summary>
internal sealed class DrillSite : Place
{
    public static readonly Vector3 Hole = Cave.Hole; public static DrillSite Of(World world) { foreach (var place in world.Level.Places) if (place is DrillSite site) return site; throw new InvalidOperationException("no drill here"); }
    /// <summary>The top of the rock where the bit stands.</summary>
    public Vector3 Top { get; private set; } private const float High = .26f;
    public bool Open { get; private set; } public bool Roped { get; set; }
    private int _burst = -1; private Level _level = null!;

    public override void Lay(World world, Level level)
    {
        _level = level; Open = Roped = world.Facts.Contains("cave.open"); Top = level.On(Hole.X, Hole.Z) + new Vector3(0, High, 0); Stand(.25f, 2.35f, -.25f);
        if (Open) Fence();
        foreach (var (x, z, wide, high, deep) in (ReadOnlySpan<(float, float, float, float, float)>)[(-3.6f, 3.1f, .55f, .9f, .42f), (-5.3f, .9f, .5f, .6f, .4f), (-5.0f, 2.0f, .45f, .5f, .45f), (2.0f, -5.0f, 1.6f, .35f, .35f), (4.9f, -4.6f, .45f, .5f, .4f)]) { var at = level.On(Hole.X + x, Hole.Z + z); level.Box(at - new Vector3(wide, .1f, deep), at + new Vector3(wide, high, deep), Stuff.Wood); }
    }

    /// <summary>The charge goes off: what was a floor is a hole.</summary>
    public void Burst(World world) { Open = true; Fence(); _burst = world.Tick; world.Say("blast", Top, Vector3.UnitY, 3, "charge"); world.Say("rubble", Top, Vector3.UnitY, 2, "roof", "stone"); world.Say("collapse", Top, Vector3.UnitY, .8f, "roof"); }

    /// <summary>The piece of the edge that still lies over the hole, on the side from which he comes, and the tick at which it goes.</summary>
    public int Goes { get; set; } = -1; public static readonly Vector3 Side = new(.73f, 0, .68f);

    // Nobody walks over a hole. They hold him back at its edge.
    private void Fence() => Stand(.8f, .96f, .8f);
    // The wind keeps this rock bare, and no drift may lie in the hole: snow only gathers around what is static.
    private void Stand(float half, float wide, float up) => _level.Made(_level.Rigid.Add(RigidMotion.Kinematic, [RigidShape.Cylinder(half, wide)], Top + new Vector3(0, up, 0), null, friction: .8f), Stuff.Rock);

    // ---- The picture

    private static Mesh? _shut, _torn, _stone, _lip; private static Mesh? _shaft; private readonly Standing _things = new(); private bool _made; private readonly List<ParticleEmitter> _clouds = []; private Instance[] _strewn = [];
    private static readonly Vector4 Sand = Vector4.One;
    private static Mesh Rock(string name, Func<Sculpture> shape, int cells) { var mesh = Casts.Of("drill-" + name, () => Solid.Sculpted(shape(), cells, parts: 1).Mesh); return new Mesh([.. mesh.Vertices.Select(v => v with { Color = Damp(v.Position) })], mesh.Indices) { Shading = Matter.Round("sandstone", new Wear(Dirt: .30f, Edges: .45f, Frost: .04f) { Uneven = .8f, Tint = new(1.0f, .80f, .60f, 1) }) }.Drawn(); }
    // Where they have bored since the morning the rock is dark: meltwater and oil, in a pool with tongues.
    private static Vector4 Damp(Vector3 p) { float far = MathF.Sqrt(p.X * p.X + p.Z * p.Z), a = MathF.Atan2(p.Z, p.X), edge = .52f + .16f * MathF.Sin(a * 3 + .7f) + .09f * MathF.Sin(a * 7 + 2) + .30f * MathF.Pow(MathF.Max(0, MathF.Cos(a - 2.4f)), 9), wet = Math.Clamp((edge - far) / .16f, 0, 1); return new(new Vector3(1 - .66f * wet), 1); }
    internal static void Shapes()
    {
        if (_shut != null) return;
        // One plate, as large as a room, with a clean edge as high as a hand, and what is left of the beds below it.
        var beds = new List<Sculpture> { Sculpture.Box(new(4.9f, .24f, 4.1f), .02f).Turn(Turn(Vector3.UnitY, .35f)).Move(new(0, .05f, 0)), Sculpture.Box(new(5.5f, .16f, 4.0f), .02f).Turn(Turn(Vector3.UnitY, .52f)).Move(new(.25f, -.09f, -.3f)), Sculpture.Box(new(4.6f, .14f, 5.0f), .02f).Turn(Turn(Vector3.UnitY, .15f)).Move(new(-.3f, -.15f, .35f)) };
        // Frost has split its corners off, along straight breaks.
        var ledge = Sculpture.Union(.01f, [.. beds]); foreach (var (turn, far) in (ReadOnlySpan<(float, float)>)[(.95f, 2.75f), (2.5f, 2.55f), (4.2f, 2.7f), (5.6f, 2.6f)]) { var (sn, cs) = SinCos(turn); ledge = ledge.Carve(Sculpture.Box(new(1.6f, 2, 6), .02f).Turn(Turn(Vector3.UnitY, -turn)).Move(new((float)cs * (far + .8f), .99f - .08f, (float)sn * (far + .8f))), .02f); }
        // Two cracks run across it, through the hole.
        foreach (float turn in (ReadOnlySpan<float>)[.75f, 2.35f]) ledge = ledge.Carve(Sculpture.Box(new(7, .30f, .014f)).Rough(.05f, .5f, 2, 9).Turn(Turn(Vector3.UnitY, turn)).Move(new(0, .22f, 0)), .01f);
        _shut = Rock("shut", () => ledge.Rough(.035f, .55f, 5, 5).Carve(Sculpture.Cylinder(.035f, 1.2f), .01f), 230);
        var shards = new List<Sculpture>(); for (int i = 0; i < 34; i++) { float H(int k) => Maker.Hash(i, k + 90); var (s, c) = SinCos(i * 2.39996); float far = 1.22f + 1.0f * H(1) * H(1), size = .22f + .42f * H(2); shards.Add(Sculpture.Box(new(size * 1.5f, size * .42f, size), .02f).Turn(Mul(Turn(Vector3.UnitY, H(3) * 6), Turn(Vector3.UnitX, (H(4) - .5f) * 1.1f))).Move(new(s * far, .12f + .16f * H(5) * (2.2f - far), c * far))); }
        var hole = Sculpture.Of(p => { float a = MathF.Atan2(p.Z, p.X); return (MathF.Sqrt(p.X * p.X + p.Z * p.Z) - 1.02f - .09f * MathF.Sin(a * 3 + 1) - .06f * MathF.Sin(a * 7)) * .8f; }, new(-1.4f, -2, -1.4f), new(1.4f, 2, 1.4f)); _torn = Rock("torn", () => ledge.Join(Sculpture.Union(.02f, [.. shards]), .03f).Rough(.040f, .40f, 5, 6).Carve(hole, .03f), 250);
        _lip = Rock("lip", () => Sculpture.Box(new(1.35f, .20f, 1.15f), .02f).Rough(.05f, .3f, 4, 8), 60);
        _stone = Rock("stone", () => Sculpture.Box(new(1, .55f, .8f), .06f).Rough(.22f, .5f, 4, 3), 34); { /* Four hundred of them lie about, none larger than a loaf. */ var few = MeshReducer.Simplify(new(_stone.Vertices, _stone.Indices), 900); _stone = new(few.Vertices, few.Indices) { Shading = _stone.Shading }; }
        const int N = 40; var points = new List<Vertex>(); var corners = new List<uint>(); for (int r = 0; r <= 1; r++) for (int k = 0; k < N; k++) { var (s, c) = SinCos(k * Math.Tau / N); float far = r * 1.22f; points.Add(new(new(c * far, 0, s * far), Vector3.UnitY, Vector4.One, new(c * far, s * far))); }
        for (uint k = 0; k < N; k++) { uint n = (k + 1) % N; corners.AddRange([k, n + N, k + N]); } _shaft = new([.. points], [.. corners]) { Shading = Stock.Of("c03").Surface("camp_shaft").CreateMaterial(new PbrMaterial(Vector4.One, 0, .95f), new MaterialState { Blend = MaterialBlend.Opaque, Cull = MaterialCull.None }) };
    }

    private static readonly Vector3 Pine = Maker.Tone(0xa08460), Iron = Maker.Tone(0x3c3a3a), Steel = Maker.Tone(0x9a9ea2), Red = Maker.Tone(0x7a2a20), Green = Maker.Tone(0x3e4a3a);
    private static Matrix4x4 At(Vector3 p, float turn = 0, float pitch = 0, float roll = 0) => Matrix4x4.CreateFromYawPitchRoll(turn, pitch, roll) * Matrix4x4.CreateTranslation(p);
    private Maker Rig()
    {
        // Three poles, lashed where they meet, with a block, and a winch between two of them.
        var m = new Maker(); var head = new Vector3(0, 4.7f, 0); Vector3 Foot(int k) { var (s, c) = SinCos(k * Math.Tau / 3 + .35); return new(s * 2.35f, Ground((float)s * 2.35f, (float)c * 2.35f) - .12f, c * 2.35f); }
        for (int k = 0; k < 3; k++) { var foot = Foot(k); var way = Vector3.Normalize(head - foot); m.Add(Finish.Timber, Solid.Tube(Curve.Through([foot, Vector3.Lerp(foot, head, .5f) + new Vector3(.02f, 0, .015f * k), head + way * .42f]), .062f - .004f * k, sides: 14), Matrix4x4.Identity, Pine * (.75f + .12f * k)); m.Add(Finish.Iron, Solid.Cylinder(.070f, .16f, 16), Matrix4x4.CreateFromQuaternion(Between(Vector3.UnitY, way)) * Matrix4x4.CreateTranslation(foot + way * .2f), Iron); }
        for (int k = 0; k < 9; k++) m.Add(Finish.Rope, Solid.Torus(.125f + .012f * Maker.Hash(k, 2), .011f, 26, 6), At(head + new Vector3(0, -.10f + k * .024f, 0), k, .12f * MathF.Sin(k * 2), .1f * MathF.Cos(k)), Maker.Tone(0xa89468));
        m.Add(Finish.Iron, Solid.Torus(.05f, .011f, 20, 8), At(new(0, 4.44f, 0), 0, MathF.PI / 2), Iron).Add(Finish.Iron, Solid.Cylinder(.085f, .035f, 28), At(new(0, 4.28f, 0), 0, 0, MathF.PI / 2), Iron * 1.4f).Add(Finish.Timber, Solid.RoundedBox(new(.022f, .25f, .13f), .01f, 3), At(new(.032f, 4.30f, 0)), Pine * .5f).Add(Finish.Timber, Solid.RoundedBox(new(.022f, .25f, .13f), .01f, 3), At(new(-.032f, 4.30f, 0)), Pine * .5f);
        var (a, b) = (Vector3.Lerp(Foot(1), head, .19f), Vector3.Lerp(Foot(2), head, .19f)); var axis = Vector3.Normalize(b - a); var middle = (a + b) / 2; var lies = Matrix4x4.CreateFromQuaternion(Between(Vector3.UnitY, axis)); m.Add(Finish.Iron, Solid.Cylinder(.02f, (b - a).Length() + .3f, 14), lies * Matrix4x4.CreateTranslation(middle), Iron); m.Add(Finish.Timber, Solid.Cylinder(.085f, .7f, 24), lies * Matrix4x4.CreateTranslation(middle), Pine * .6f);
        for (int k = 0; k < 22; k++) m.Add(Finish.Rope, Solid.Torus(.098f, .010f, 24, 6), lies * Matrix4x4.CreateTranslation(middle + axis * (-.24f + k * .0205f)), Maker.Tone(0xb09a70) * (.85f + .2f * Maker.Hash(k, 4))); foreach (float s in (ReadOnlySpan<float>)[-1, 1]) m.Add(Finish.Iron, Solid.Cylinder(.15f, .014f, 30), lies * Matrix4x4.CreateTranslation(middle + axis * (s * .30f)), Iron);
        var crank = b + axis * .15f; m.Beam(Finish.Iron, crank, crank + new Vector3(0, -.28f, 0), .03f, .014f, Iron).Add(Finish.Timber, Solid.Cylinder(.017f, .16f, 14), lies * Matrix4x4.CreateTranslation(crank + new Vector3(0, -.28f, 0) + axis * .08f), Pine * .8f); m.Rope(middle + new Vector3(0, .09f, 0), new(.03f, 4.32f, 0), -.02f, .010f); return m;
    }
    /// <summary>Pabodie's engine. Without its wheels, whoever draws it turns them with <see cref="Flywheel"/> himself.</summary>
    internal static Maker Engine(bool wheels = true, bool hose = true)
    {
        // One cylinder, two flywheels, a hopper of water that steams, and the pump for the drill.
        var m = new Maker(); foreach (float s in (ReadOnlySpan<float>)[-1, 1]) m.Beam(Finish.Timber, new(-.62f, .06f, s * .24f), new(.62f, .06f, s * .24f), .11f, .12f, Pine * .55f); m.Add(Finish.Enamel, Solid.RoundedBox(new(.52f, .34f, .30f), .05f, 4), At(new(-.05f, .30f, 0)), Green).Add(Finish.Enamel, Solid.RoundedBox(new(.27f, .30f, .27f), .03f, 4), At(new(.22f, .52f, 0)), Green * 1.1f).Add(Finish.Dark, Solid.RoundedBox(new(.20f, .01f, .20f), .004f, 2), At(new(.22f, .672f, 0)), new(.02f));
        if (wheels) foreach (float s in (ReadOnlySpan<float>)[-1, 1]) m.Join(Flywheel(), Matrix4x4.CreateTranslation(-.18f, .38f, s * .24f));
        m.Add(Finish.Iron, Solid.Tube(Curve.Through([new(.36f, .50f, 0), new(.50f, .52f, 0), new(.54f, .66f, 0), new(.54f, 1.02f, .02f)]), .026f, sides: 14), Matrix4x4.Identity, Iron * .8f).Add(Finish.Iron, Solid.Cylinder(.05f, .22f, 20), At(new(.54f, .86f, .012f)), Iron).Add(Finish.Enamel, Solid.Cylinder(.095f, .34f, 28), At(new(-.05f, .60f, 0), 0, MathF.PI / 2), Red * .8f).Add(Finish.Brass, Solid.Cylinder(.022f, .03f, 16), At(new(-.05f, .70f, 0)), Maker.Tone(0xb0883c)).Add(Finish.Brass, Solid.Cylinder(.018f, .07f, 14), At(new(.05f, .50f, .155f)), Maker.Tone(0xb0883c));
        if (hose) m.Add(Finish.Leather, Solid.Tube(Curve.Through([new(-.35f, .25f, .1f), new(-.75f, .04f, .3f), new(-.9f, .035f, -.6f), new(-.2f, .035f, -1.3f), new(1.1f, .035f, -1.6f), new(2.2f, .10f, -2.0f)]), .019f, sides: 12), Matrix4x4.Identity, Maker.Tone(0x2a2624)); return m;
    }
    internal static Maker Flywheel()
    {
        var m = new Maker().Add(Finish.Enamel, Solid.Torus(.265f, .030f, 44, 12), At(default, 0, MathF.PI / 2), Red).Add(Finish.Iron, Solid.Cylinder(.045f, .08f, 20), At(default, 0, MathF.PI / 2), Iron); for (int k = 0; k < 6; k++) { var (sn, c) = SinCos(k * Math.Tau / 6 + .2); m.Beam(Finish.Enamel, default, new Vector3(sn * .25f, c * .25f, 0), .035f, .018f, Red * .9f); } return m;
    }
    private static (Finish, Mesh)[]? _tool, _rod;
    /// <summary>The drill in his hands: a cast cylinder with ribs, a bar with leather on it, and a hose that brings the air.</summary>
    public static void Tool(Scene scene, Vector3 top, Vector3 tip, Vector3 side, float heat)
    {
        if (_tool == null)
        {
            var m = new Maker(); var turned = new List<Vector2> { new(.001f, -.44f), new(.024f, -.44f), new(.026f, -.41f), new(.036f, -.40f), new(.038f, -.345f), new(.030f, -.335f), new(.030f, -.325f), new(.046f, -.315f) }; for (int k = 0; k < 9; k++) { float y = -.305f + k * .020f; turned.AddRange([new(.046f, y), new(.058f, y + .003f), new(.058f, y + .009f), new(.046f, y + .012f)]); }
            turned.AddRange([new(.046f, -.115f), new(.060f, -.105f), new(.060f, -.055f), new(.050f, -.040f), new(.030f, -.030f), new(.001f, -.028f)]); m.Add(Finish.Steel, Solid.Turned([.. turned], 40), Matrix4x4.Identity, Steel * .55f); for (int k = 0; k < 6; k++) { var (s, c) = SinCos(k * Math.Tau / 6); m.Add(Finish.Iron, Solid.Cylinder(.0065f, .02f, 6), At(new(s * .052f, -.042f, c * .052f)), Iron * 1.5f); }
            m.Add(Finish.Iron, Solid.Tube(Curve.Line(new(-.215f, 0, 0), new(.215f, 0, 0)), .0135f, sides: 16), Matrix4x4.Identity, Iron).Add(Finish.Iron, Solid.RoundedBox(new(.075f, .05f, .05f), .012f, 3), At(new(0, -.012f, 0)), Iron * 1.2f); foreach (float s in (ReadOnlySpan<float>)[-1, 1]) for (int k = 0; k < 11; k++) m.Add(Finish.Leather, Solid.Torus(.0145f, .0050f, 18, 8), At(new(s * (.085f + k * .0105f), 0, 0), 0, 0, MathF.PI / 2 + .12f), Maker.Tone(0x3c2a1e));
            m.Add(Finish.Brass, Solid.Cylinder(.014f, .05f, 12), At(new(.07f, -.075f, 0), 0, 0, MathF.PI / 2), Maker.Tone(0xb0883c)).Add(Finish.Leather, Solid.Tube(Curve.Through([new(.09f, -.075f, 0), new(.19f, -.085f, -.02f), new(.30f, -.22f, -.05f), new(.36f, -.55f, -.12f), new(.40f, -.95f, -.35f)]), .0155f, sides: 14), Matrix4x4.Identity, Maker.Tone(0x2a2624)); _tool = m.Done(false, inside: true);
            _rod = new Maker().Add(Finish.Steel, Solid.Cylinder(.0125f, 1, 6), At(new(0, -.5f, 0)), Steel * .7f).Done(false, inside: true);
        }
        var up = Vector3.Normalize(top - tip); var back = Vector3.Normalize(Vector3.Cross(side, up)); var across = Vector3.Cross(up, back); var at = new Matrix4x4(across.X, across.Y, across.Z, 0, up.X, up.Y, up.Z, 0, back.X, back.Y, back.Z, 0, top.X, top.Y, top.Z, 1); float left = MathF.Max(.05f, Vector3.Distance(top, tip) - .43f);
        foreach (var (finish, mesh) in _tool) scene.Batches.Add(new(mesh, [new(at, Vector4.One)]) { Id = $"drill-tool-{finish}" }); foreach (var (finish, mesh) in _rod!) scene.Batches.Add(new(mesh, [new(Matrix4x4.CreateScale(1, left, 1) * Matrix4x4.CreateTranslation(0, -.43f, 0) * at, Vector4.One)]) { Id = $"drill-rod-{finish}" });
    }
    private float Ground(float x, float z) => _level.On(Hole.X + x, Hole.Z + z).Y - _level.On(Hole.X, Hole.Z).Y;
    private static Quaternion Between(Vector3 a, Vector3 b) { var axis = Vector3.Cross(a, b); float n = axis.Length(); return n < 1e-5f ? Quaternion.Identity : Quaternion.CreateFromAxisAngle(axis / n, MathF.Atan2(n, Vector3.Dot(a, b))); }

    private void Make()
    {
        _made = true; var foot = _level.On(Hole.X, Hole.Z); var here = Matrix4x4.CreateTranslation(foot); var all = new Maker(); Matrix4x4 Set(float x, float z, float turn, float up = 0, float pitch = 0) => At(new(x, Ground(x, z) + up, z), turn, pitch);
        all.Join(Rig(), Matrix4x4.Identity).Join(Engine(), Set(-3.6f, 3.1f, .4f)).Join(Wares.Of("crate", new(.42f, .22f, .30f), 11), Set(-5.3f, .9f, .3f)).Join(Wares.Of("crate", new(.36f, .18f, .28f), 12), Set(-5.25f, .85f, .7f, .44f)).Join(Wares.Of("chest", new(.40f, .22f, .27f), 13), Set(-5.0f, 2.0f, -.4f)).Join(Wares.Of("case", new(.45f, .07f, .16f), 14), Set(4.9f, -4.6f, 1.1f, .36f)).Join(Wares.Of("crate", new(.42f, .18f, .32f), 15), Set(4.9f, -4.6f, .9f));
        for (int i = 0; i < 4; i++) all.Join(Wares.Tin(i), Set(-4.5f + (i % 2) * .30f, 4.0f + i / 2 * .27f, .1f * i)); all.Join(Wares.Spade(), Set(2.9f, 3.0f, 1.9f));
        // Drill pipe on two sleepers, and one length that nobody has put back.
        foreach (float x in (ReadOnlySpan<float>)[1.1f, 2.9f]) all.Beam(Finish.Timber, new(x, Ground(x, -5) + .05f, -5.45f), new(x, Ground(x, -5) + .05f, -4.55f), .14f, .12f, Pine * .5f); for (int i = 0; i < 9; i++) { int row = i < 5 ? 0 : 1; float z = -5.25f + (row == 0 ? i : i - 4.5f) * .102f, y = Ground(2, -5) + .16f + row * .088f; all.Add(Finish.Steel, Solid.Tube(Curve.Line(new(.35f + .12f * Maker.Hash(i, 3), y, z), new(3.65f + .12f * Maker.Hash(i, 4), y, z)), .048f, sides: 18), Matrix4x4.Identity, Steel * (.55f + .25f * Maker.Hash(i, 5))); }
        all.Add(Finish.Steel, Solid.Tube(Curve.Line(new(3.1f, Ground(3.1f, -2.6f) + .06f, -2.6f), new(4.6f, Ground(4.6f, .3f) + .06f, .3f)), .048f, sides: 18), Matrix4x4.Identity, Steel * .6f);
        // Snow has blown against everything that has stood here for a day.
        all.Bank(new(-6.0f, Ground(-6, .4f), .3f), new(-5.4f, Ground(-5.4f, 2.7f), 2.7f), .26f, .55f, 31).Bank(new(.4f, Ground(.4f, -5.5f), -5.6f), new(3.6f, Ground(3.6f, -5.6f), -5.6f), .24f, .5f, 32).Bank(new(-4.4f, Ground(-4.4f, 3.4f), 3.5f), new(-2.9f, Ground(-2.9f, 3.6f), 3.7f), .15f, .4f, 33);
        var moved = new Maker().Join(all, here); _things.Add("drill", moved, false);
    }
    private void Strew(int n0, int count, float least, float most) { var list = new List<Instance>(); for (int i = 0; i < count; i++) { float H(int k) => Maker.Hash(i + n0, k); var (s, c) = SinCos(H(1) * Math.Tau); float far = least + (most - least) * H(2) * H(2), size = .05f + .24f * H(3) * H(3) * H(3); var at = _level.On(Hole.X + s * far, Hole.Z + c * far); list.Add(new(Matrix4x4.CreateScale(size) * Matrix4x4.CreateFromYawPitchRoll(H(4) * 6, H(5) - .5f, H(6) - .5f) * Matrix4x4.CreateTranslation(at + new Vector3(0, size * .12f, 0)), Sand * new Vector4(new Vector3(.6f + .5f * H(7)), 1))); } _strewn = [.. list]; }

    private static readonly ParticleEffect Dust = new() { Capacity = 160, Bursts = [new(0, 60), new(.18f, 40)], Lifetime = new(2.5f, 8), Shape = ParticleShape.Sphere, ShapeSize = new(.7f), Direction = Vector3.UnitY, Spread = .8f, Speed = new(2, 11), Gravity = new(1.4f, -.5f, .5f), Drag = 1.5f, Size = new(.8f, 2.2f), SizeCurve = new(.4f, 1.2f, 2.2f, 3.2f), Opacity = new(.7f, .5f, .2f, 0), StartColor = new(.36f, .29f, .20f), EndColor = new(.52f, .47f, .40f), Look = ParticleLook.Puff, SoftDistance = .5f };
    private static readonly ParticleEffect Stones = new() { Capacity = 260, Bursts = [new(0, 220)], Lifetime = new(1.2f, 2.8f), Shape = ParticleShape.Sphere, ShapeSize = new(.4f), Direction = Vector3.UnitY, Spread = .9f, Speed = new(4, 17), Gravity = new(0, -9.8f, 0), Size = new(.015f, .10f), Opacity = new(1, 1, 1, 0), StartColor = new(.20f, .14f, .08f), EndColor = new(.20f, .14f, .08f), Look = ParticleLook.Lit };
    /// <summary>The hole that opens in the middle of the chapter, and the stone that goes down into it.</summary>
    public override void Every(Scene scene) { Shapes(); foreach (var mesh in (Mesh[])[_shaft!, _torn!, _lip!]) scene.Batches.Add(new(mesh, [new(Matrix4x4.Identity, Sand)]) { Passes = RenderPass.Color }); }
    public override void Draw(Scene scene, World world, in Sight sight)
    {
        var foot = _level.On(Hole.X, Hole.Z); if (Vector3.Distance(sight.Eye, foot) > 900) return; Shapes(); if (!_made) { Make(); Strew(0, 26, 2.4f, 6); } var at = Matrix4x4.CreateTranslation(foot + new Vector3(0, .10f, 0)); _things.AppendTo(scene); scene.Batches.Add(new(Open ? _torn! : _shut!, [new(at, Sand)]) { Id = "drill-rock" });
        if (_strewn.Length == 26 && Open) Strew(400, 230, 1.5f, 11); scene.Batches.Add(new(_stone!, _strewn) { Id = "drill-stones" }); if (Open) { scene.Batches.Add(new(_shaft!, [new(at * Matrix4x4.CreateTranslation(0, .13f, 0), new(1, 1, 1, Roped ? 1 : 0))]) { Id = "drill-shaft", Passes = RenderPass.Color }); if (Roped) Toys.Rope(scene, foot + new Vector3(0, 4.2f, 0), foot + new Vector3(0, .23f, 0)); }
        if (Open && !Roped)
        {
            // It hangs for a moment, tips and is gone. One hears it land much later than one would like.
            float t = Goes < 0 ? 0 : MathF.Max(0, (world.Tick - 1 + sight.Blend - Goes) / 60f), tip = MathF.Min(1.5f, t * t * 5), down = MathF.Max(0, t - .28f); if (t < 1.6f) scene.Batches.Add(new(_lip!, [new(Matrix4x4.CreateTranslation(-Side * .5f) * Matrix4x4.CreateFromAxisAngle(new(-Side.Z, 0, Side.X), -tip) * Matrix4x4.CreateTranslation(foot + new Vector3(0, .17f - 4.9f * down * down, 0) + Side * 1.02f), Sand)]) { Id = "drill-lip" });
            if (t > 0 && _clouds.Count < 3) { _clouds.Add(new(Stones with { Bursts = [new(0, 40)], Speed = new(.2f, 1.6f), Direction = -Vector3.UnitY }, 9, Top + Side * .6f, sight.Seconds)); _clouds.Add(new(Dust with { Bursts = [new(0, 10)], Speed = new(.2f, 1.2f), Size = new(.3f, .8f) }, 10, Top - Side * .2f, sight.Seconds)); }
        }
        if (_burst >= 0 && _clouds.Count == 0 && world.Tick - _burst < 30) { _clouds.Add(new(Dust, 7, Top, sight.Seconds)); _clouds.Add(new(Stones, 8, Top, sight.Seconds)); } foreach (var cloud in _clouds) { cloud.Advance(sight.Seconds); cloud.Draw(scene); }
    }
}

/// <summary>The rock under his boots gives way: a sound first, then nothing below him, and four men on the rope that he has around his chest.</summary>
internal sealed class Brink(DrillSite site) : Role
{
    private const int Holds = 55, Falls = 72, Hangs = 150, Ends = 215; private int _age; private Vector3 _eye; private double _yaw, _pitch, _to;
    private static float Ease(float t) { t = Math.Clamp(t, 0, 1); return t * t * (3 - 2 * t); }
    public override void Begin(World world) { var hero = world.Hero; _eye = hero.Eye; (_yaw, _pitch) = (hero.Yaw, hero.Pitch); var to = site.Top - _eye; double turn = MathF.Atan2(to.X, -to.Z) - _yaw; _to = _yaw + turn - Math.Round(turn / Math.Tau) * Math.Tau; world.Say("strain", site.Top, Vector3.UnitY, 1, "roof"); }
    public override void Tick(World world, in PlayerCommand command)
    {
        var hero = world.Hero; _age++; float look = Ease(_age / 45f), fall = Ease((_age - Holds) / (float)(Falls - Holds)), back = Ease((_age - Hangs) / (float)(Ends - Hangs)), low = fall * (1 - back);
        if (_age == Holds) { site.Goes = world.Tick; world.Say("quake", site.Top, Vector3.UnitY, 1, "roof", "stone"); world.Say("rubble", site.Top, Vector3.UnitY, 1, "roof", "stone"); hero.Shake = .5f; }
        if (_age == Falls) { world.Say("grip", hero.Eye, who: "hero", what: "rope"); world.Say("breath", hero.Eye, default, 1, "hero", "gasp"); hero.Shake = .3f; } if (_age == Falls + 48) { world.Say("impact", site.Top - new Vector3(0, 8, 0), Vector3.UnitY, 1.4f, "roof", "rock"); world.Play("wrong", .5f); }
        // He swings a little while he hangs.
        float swing = low * MathF.Sin((_age - Falls) * .055f) * .06f; hero.Yaw = _yaw + (_to - _yaw) * look + swing; hero.Pitch = _pitch + (-.55 - .62 * fall * (1 - back) - _pitch) * look; hero.Eye = _eye - DrillSite.Side * (.72f * low) + new Vector3(0, -1.02f * low, 0); hero.Roll = swing * 1.6f;
        if (_age > Holds + 6 && _age < Ends - 12) foreach (bool left in (bool[])[true, false]) hero.Limbs.GripWorld(world, left, site.Top + DrillSite.Side * .98f + new Vector3(DrillSite.Side.Z, 0, -DrillSite.Side.X) * (left ? .24f : -.24f), new(DrillSite.Side.Z, 0, -DrillSite.Side.X), Vector3.UnitY, quick: 4);
        if (_age >= Ends) { hero.Eye = _eye; hero.Roll = 0; world.Be(new Walk()); }
    }
    public override void Draw(Scene scene, World world, in Sight sight) => world.Hero.Limbs.Draw(scene, world, sight);
}
