using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>
/// Pabodie's drill at the southern base: a light tower of wood that folds, a petrol engine, a belt, a table that turns the rods, and two handles for whoever leans on it.
/// It stands on runners. When the bore is deep enough it is drawn aside, and a charge opens the ice. <see cref="Boring"/> works it.
/// </summary>
internal sealed class Derrick : Place
{
    /// <summary>How long one rod is, and how high the handles stand before they go down with it.</summary>
    public const float Rod = 1.08f, Top = 1.72f; private const float Floor = .11f, Crown = 7.1f;
    private Level _level = null!; private int[] _stands = []; private int _lid = -1, _pit = -1;
    /// <summary>The middle of the bore, on the snow.</summary>
    public Vector3 Hole { get; private set; }
    // What Boring and the chapter set.
    /// <summary>How fast the engine turns: 0 stands, 1 is its pace, and more when the load falls away.</summary>
    public float Rev { get; set; }
    // For so many ticks the sound of the start or of the end speaks for the engine.
    private int _hushed;
    /// <summary>The engine catches: shot after shot, until it runs.</summary>
    public void Starts(World world) { world.Say("chug-starts", Engine + Shift(Aside), Vector3.UnitY, 1, "drill"); _hushed = 210; }
    /// <summary>The engine gives up, or somebody shuts it off.</summary>
    public void Dies(World world) { world.Say("chug-dies", Engine + Shift(Aside), Vector3.UnitY, 1, "drill"); _hushed = int.MaxValue; }
    /// <summary>Radians the table has turned, and the flywheel.</summary>
    public float Turned { get; set; } public float Wheel { get; set; }
    /// <summary>Height of the handles over the snow, and how much they shake.</summary>
    public float Yoke { get; set; } = Top; public float Shakes { get; set; }
    /// <summary>Rods that are in, and how far the next one is: 0 none, 1 in Pabodie's hands, 2 set on, 3 tight.</summary>
    public int Rods { get; set; } = 1; public float Next { get; set; } = 3;
    /// <summary>How far the tower has been drawn aside, from 0 to 1.</summary>
    public float Aside { get; set; }
    public int Blown { get; private set; } = -1; public bool Open => Blown != -1;
    /// <summary>The wire of the charge, from the hole to where it lies now.</summary>
    public List<Vector3> Wire { get; } = []; public Vector3? End { get; set; }
    /// <summary>How far the plunger is down, from 0 to 1.</summary>
    public float Plunge { get; set; } public static readonly Vector2 Plunger = new(8, 3.5f); /// <summary>The handle of the plunger. The box stands on a crate behind the wall, so that one looks over both at the bore.</summary>
    public Vector3 Pusher => Upland.Way(Plunger.X, Plunger.Y) + new Vector3(0, Stool + .55f, 0); private const float Stool = .44f;
    private float _wasYoke, _wasTurned, _wasWheel, _wasAside;

    /// <summary>A place beside the bore, in metres to the east, up, and to the south.</summary>
    public Vector3 At(float x, float y, float z) => Hole + new Vector3(x, y, z);
    /// <summary>Where somebody stands who leans on the handles.</summary>
    public Vector3 Stand => At(0, Floor, .70f);
    public Vector3 Engine => At(-2.75f, 0, -.35f);
    /// <summary>The middle of the flywheel that has the crank.</summary>
    public Vector3 Hub => Engine + new Vector3(-.18f, .38f, .34f);
    /// <summary>The trough in which the cores lie, and the box for them.</summary>
    public Vector3 Bench => At(4.4f, 0, 3.4f);

    public override void Lay(World world, Level level)
    {
        _level = level; Hole = new(Upland.Bore.X, Upland.High, Upland.Bore.Y); (Rev, Turned, Wheel, Yoke, Shakes, Rods, Next, Aside, Blown, End, Plunge) = (0, 0, MathF.PI, Top, 0, 1, 3, 0, -1, null, 0); _hushed = 0; Tube = false; Bearer = null; (_wasYoke, _wasTurned, _wasWheel, _wasAside) = (Top, 0, Wheel, 0); Wire.Clear(); _dust.Clear(); _puffs.Clear();
        _lid = Ground(Flat); _pit = Ground(Torn); _level.Rigid.SetEnabled(_pit, false); Foot(default); if (world.Facts.Contains("print.blast")) { Aside = _wasAside = 1; Blown = -9999; Plunge = 1; _level.Rigid.SetEnabled(_lid, false); _level.Rigid.SetEnabled(_pit, true); }
        if (Aside == 1) { foreach (int id in _stands) level.Rigid.SetEnabled(id, false); Foot(Away); }
        level.Box(Bench - new Vector3(.85f, 0, .28f), Bench + new Vector3(.85f, .74f, .28f), Stuff.Wood); var p = Upland.Way(Plunger.X, Plunger.Y); level.Box(p + new Vector3(-2.2f, -.1f, -1.35f), p + new Vector3(2.2f, 1.02f, -.85f), Stuff.Snow); level.Box(p + new Vector3(-.32f, -.1f, -.26f), p + new Vector3(.32f, Stool + .28f, .26f), Stuff.Wood);
    }
    private static float Smooth(float a, float b, float x) => South.Smooth(a, b, x);
    private static readonly Vector3 Away = new(-13, 0, -6);
    private void Foot(Vector3 by) { var o = Hole + by; _stands = [_level.Box(o + new Vector3(-1.35f, -.2f, -1.35f), o + new Vector3(1.35f, Floor, 1.35f), Stuff.Wood), _level.Box(o + new Vector3(-3.4f, -.1f, -.72f), o + new Vector3(-2.1f, .95f, .02f), Stuff.Wood), .. from x in (float[])[-1.55f, 1.55f] from z in (float[])[-1.55f, 1.55f] select _level.Box(o + new Vector3(x - .09f, -.1f, z - .09f), o + new Vector3(x + .09f, 2.2f, z + .09f), Stuff.Wood)]; }
    /// <summary>The men draw the tower aside. From now on nothing of it can be touched until it stands again.</summary>
    public void Leave() { foreach (int id in _stands) _level.Rigid.SetEnabled(id, false); }
    public void Arrive() { Aside = 1; Foot(Away); }

    // ---- The ground, whole and torn

    private static float Flat(float x, float z) => .02f * SeededNoise.Fractal(new Vector2(x, z) * 1.1f, 3, 901) + .05f * MathF.Max(0, 1 - MathF.Abs(MathF.Sqrt(x * x + z * z) - .24f) * 9);
    private static float Torn(float x, float z)
    {
        float r = MathF.Sqrt(x * x + z * z), a = MathF.Atan2(z, x), wide = 2.0f + .45f * SeededNoise.Fractal(new Vector2(MathF.Cos(a), MathF.Sin(a)) * 1.6f, 2, 902), u = r / wide, broken = SeededNoise.Fractal(new Vector2(x, z) * 1.5f, 4, 903);
        float deep = -2.7f * (1 - Smooth(.35f, 1.0f, u)) - .5f * (1 - Smooth(0, .5f, u)), rim = .52f * Smooth(.80f, 1.12f, u) * Smooth(2.5f, 1.2f, u); return Flat(x, z) * Smooth(1, 2, u) + deep + rim * (1 + .8f * broken) + .22f * broken * Smooth(2.6f, 1.2f, u);
    }
    private int Ground(Func<float, float, float> high)
    {
        const int N = 44, R = 26; var points = new Vector3[N * R + 1]; points[0] = Hole + new Vector3(0, high(0, 0), 0); for (int j = 0; j < R; j++) for (int i = 0; i < N; i++) { points[1 + j * N + i] = Round(i / (float)N, (j + 1f) / R, high); }
        var c = new List<int>(); for (int i = 0; i < N; i++) { int k = (i + 1) % N; c.AddRange([0, 1 + k, 1 + i]); for (int j = 0; j + 1 < R; j++) { int a = 1 + j * N + i, b = 1 + j * N + k; c.AddRange([a, b, b + N, a, b + N, a + N]); } } return _level.Solid([RigidShape.Triangles(new TriangleMesh(points, [.. c]))], default, null, Stuff.Snow);
    }
    private Vector3 Round(float turn, float out_, Func<float, float, float> high) { var (s, c) = SinCos(turn * Math.Tau); float r = Upland.Pit * MathF.Pow(out_, 1.25f), x = (float)c * r, z = (float)s * r; return Hole + new Vector3(x, high(x, z) * Smooth(Upland.Pit, Upland.Pit - 1, r) + .03f - .12f * Smooth(Upland.Pit - .5f, Upland.Pit, r), z); }
    private Mesh Skin(Func<float, float, float> high, bool torn)
    {
        const int N = 180, R = 90; var points = new Vertex[(N + 1) * (R + 1)]; var at = new Vector3[points.Length]; for (int j = 0; j <= R; j++) for (int i = 0; i <= N; i++) at[j * (N + 1) + i] = Round(i % N / (float)N, MathF.Max(j, .02f) / R, high); var corners = new List<uint>();
        for (int j = 0; j <= R; j++) for (int i = 0; i <= N; i++) { int l = j * (N + 1); var du = at[l + (i + 1) % N] - at[l + (i + N - 1) % N]; var dv = at[Math.Min(R, j + 1) * (N + 1) + i] - at[Math.Max(0, j - 1) * (N + 1) + i]; var n = Vector3.Normalize(Vector3.Cross(dv, du)); if (n.Y < 0) n = -n; var p = at[l + i] - Hole; float r = MathF.Sqrt(p.X * p.X + p.Z * p.Z), ice = torn ? Smooth(.1f, -.7f, p.Y) : 0; points[l + i] = new(at[l + i], n, new(1 - .8f * ice, torn ? .35f : .75f, .75f * ice, 1), new(p.X, p.Z)); }
        for (uint j = 0; j < R; j++) for (uint i = 0; i < N; i++) { uint a = j * (N + 1) + i, b = a + 1, d = a + N + 1, e = d + 1; corners.AddRange([a, e, d, a, b, e]); } return new(points, [.. corners]) { Shading = MantisProject.Snow.Ground };
    }

    // ---- What it is made of

    private static readonly Vector3 Pine = Maker.Tone(0xb08a5c), Iron = Maker.Tone(0x3a3b3e), Steel = Maker.Tone(0xa4a8ac), Red = Maker.Tone(0x7a2a20), Leather = Maker.Tone(0x4a3424);
    private static Matrix4x4 Put(Vector3 p, float turn = 0, float pitch = 0, float roll = 0) => Matrix4x4.CreateFromYawPitchRoll(turn, pitch, roll) * Matrix4x4.CreateTranslation(p);
    private static Maker Tower()
    {
        var m = new Maker(); Vector3 Leg(int k, float y) { float x = k is 0 or 3 ? -1 : 1, z = k < 2 ? -1 : 1, wide = 1.55f + (.20f - 1.55f) * y / Crown; return new(x * wide, y, z * wide); } float Tone(int n) => .74f + .30f * Maker.Hash(n, 7);
        // Two runners and three ties carry it all.
        foreach (float x in (ReadOnlySpan<float>)[-1.55f, 1.55f]) { m.Beam(Finish.Timber, new(x, .02f, -2.3f), new(x, .02f, 2.1f), .15f, .14f, Pine * .62f).Beam(Finish.Iron, new(x, -.055f, -2.2f), new(x, -.055f, 2.0f), .09f, .012f, Iron); m.Beam(Finish.Timber, new(x, .02f, -2.28f), new(x, .30f, -2.75f), .13f, .10f, Pine * .62f); } foreach (float z in (ReadOnlySpan<float>)[-1.5f, 1.5f]) m.Beam(Finish.Timber, new(-1.7f, .0f, z), new(1.7f, .0f, z), .12f, .12f, Pine * .7f);
        for (int k = 0; k < 4; k++) { m.Beam(Finish.Timber, Leg(k, -.02f), Leg(k, 3.55f), .115f, .115f, Pine * Tone(k)); m.Beam(Finish.Timber, Leg(k, 3.45f), Leg(k, Crown), .095f, .095f, Pine * Tone(k + 9)); var joint = Leg(k, 3.5f); m.Beam(Finish.Iron, Leg(k, 3.28f), Leg(k, 3.72f), .135f, .135f, Iron); for (int b = 0; b < 2; b++) m.Add(Finish.Steel, Solid.Cylinder(.013f, .19f, 8), Put(joint + new Vector3(0, b * .2f - .1f, 0), 0, 0, MathF.PI / 2), Steel * .7f); m.Beam(Finish.Iron, Leg(k, .02f), Leg(k, .24f), .135f, .135f, Iron); }
        // Girts and crossed laths. The side of the driller stays open up to a man's reach.
        for (int k = 0; k < 4; k++) { int n = (k + 1) % 4; bool front = k == 2; foreach (float y in (ReadOnlySpan<float>)[2.45f, 4.5f, 6.1f]) m.Beam(Finish.Timber, Leg(k, y), Leg(n, y), .085f, .035f, Pine * Tone(k * 5 + (int)y)); foreach (var (a, b) in (ReadOnlySpan<(float, float)>)[(.15f, 2.45f), (2.45f, 4.5f), (4.5f, 6.1f)]) { if (front && a < 1) continue; if (k == 3 && a < 1) { m.Beam(Finish.Timber, Leg(k, b), Leg(n, a + 1.1f), .06f, .022f, Pine * Tone(k + 40)); continue; } m.Beam(Finish.Timber, Leg(k, a), Leg(n, b), .06f, .022f, Pine * Tone(k * 3 + (int)a + 20)); m.Beam(Finish.Timber, Leg(n, a), Leg(k, b), .06f, .022f, Pine * Tone(k * 3 + (int)a + 30)); } }
        return m;
    }
    private static Maker Deck()
    {
        var m = new Maker(); float Tone(int n) => .74f + .30f * Maker.Hash(n, 7);
        // The floor: planks with a gap around the rods, ice between them.
        for (int i = 0; i < 13; i++) { float z = -1.26f + i * .205f; if (MathF.Abs(z) < .16f) { m.Beam(Finish.Timber, new(-1.3f, .075f, z), new(-.17f, .075f, z), .192f, .036f, Pine * .72f * Tone(i + 60)); m.Beam(Finish.Timber, new(.17f, .075f, z), new(1.3f, .075f, z), .192f, .036f, Pine * .72f * Tone(i + 70)); } else m.Beam(Finish.Timber, new(-1.3f + .03f * Maker.Hash(i, 2), .075f, z), new(1.3f - .03f * Maker.Hash(i, 3), .075f, z), .192f, .036f, Pine * .72f * Tone(i + 60)); }
        // The crown with its wheels, and the lines that hold the handles and go to a cleat.
        m.Beam(Finish.Timber, new(-.34f, Crown + .03f, 0), new(.34f, Crown + .03f, 0), .16f, .14f, Pine * .6f).Beam(Finish.Timber, new(0, Crown - .08f, -.3f), new(0, Crown - .08f, .3f), .12f, .10f, Pine * .6f); foreach (float x in (ReadOnlySpan<float>)[-.10f, .10f]) m.Add(Finish.Iron, Solid.Cylinder(.12f, .035f, 30), Put(new(x, Crown - .26f, 0), 0, 0, MathF.PI / 2), Iron * 1.3f); m.Beam(Finish.Iron, new(-.18f, Crown - .26f, 0), new(.18f, Crown - .26f, 0), .03f, .03f, Iron); foreach (float x in (ReadOnlySpan<float>)[-.15f, .15f]) m.Beam(Finish.Iron, new(x, Crown - .02f, 0), new(x, Crown - .34f, 0), .05f, .014f, Iron);
        m.Rope(new(.10f, Crown - .15f, .05f), new(1.42f, 1.15f, -1.42f), .05f, .011f); for (int k = 0; k < 6; k++) m.Add(Finish.Rope, Solid.Torus(.12f + .01f * k, .011f, 26, 6), Put(new(1.43f, 1.02f - .012f * k, -1.36f + .01f * k), k, MathF.PI / 2 + .1f * MathF.Sin(k), .06f * k), Maker.Tone(0xb8a888) * (.85f + .03f * k));
        // Spare rods lean in the corner, with their threads up. A can, a spanner, a bucket.
        for (int i = 0; i < 4; i++) { var a = new Vector3(1.12f - .11f * i, .10f, -1.12f); var b = new Vector3(1.05f - .10f * i, 2.35f, -1.30f); m.Add(Finish.Steel, Solid.Tube(Curve.Line(a, b), .033f, sides: 6), Matrix4x4.Identity, Steel * (.6f + .1f * Maker.Hash(i, 5))); foreach (float t in (ReadOnlySpan<float>)[.03f, .5f]) m.Add(Finish.Iron, Solid.Tube(Curve.Line(Vector3.Lerp(a, b, t), Vector3.Lerp(a, b, t + .05f)), .044f, sides: 16), Matrix4x4.Identity, Iron * 1.2f); }
        m.Join(Wares.Tin(3), Put(new(-1.05f, .09f, -.95f), .4f)).Join(Wares.Tin(5), Put(new(-.76f, .09f, -1.08f), .1f)); m.Add(Finish.Iron, Solid.Turned([new(.001f, 0), new(.11f, 0), new(.15f, .26f), new(.158f, .265f), new(.145f, .26f), new(.105f, .012f), new(.001f, .012f)], 28), Put(new(1.0f, .095f, .75f)), Iron * 1.3f);
        // The gear box beside the table and the shaft that comes from the belt.
        var paint = Maker.Tone(0x33473c); m.Add(Finish.Enamel, Solid.Turned([new(.001f, -.15f), new(.10f, -.15f), new(.118f, -.13f), new(.118f, -.02f), new(.145f, -.015f), new(.145f, .015f), new(.112f, .02f), new(.098f, .10f), new(.062f, .135f), new(.055f, .19f), new(.001f, .19f)], 40), Put(new(-.42f, .27f, 0), 0, 0, MathF.PI / 2), paint);
        for (int k = 0; k < 8; k++) { var (s, c) = SinCos((k + .5) * Math.Tau / 8); m.Add(Finish.Steel, Solid.Cylinder(.011f, .052f, 6), Put(new(-.42f, .27f + (float)s * .131f, (float)c * .131f), 0, 0, MathF.PI / 2), Steel * .6f); if (k % 2 == 0) m.Beam(Finish.Enamel, new(-.45f, .27f + (float)s * .10f, (float)c * .10f), new(-.55f, .27f + (float)s * .066f, (float)c * .066f), .012f, .03f, paint); }
        m.Add(Finish.Iron, Solid.RoundedBox(new(.26f, .07f, .20f), .012f, 3), Put(new(-.41f, .125f, 0)), Iron * 1.4f).Add(Finish.Brass, Solid.Cylinder(.024f, .03f, 6), Put(new(-.36f, .395f, 0)), Maker.Tone(0xb0883c)).Add(Finish.Brass, Solid.RoundedBox(new(.07f, .002f, .035f), .0008f, 2), Put(new(-.455f, .384f, .0f), 0, 0, .12f), Maker.Tone(0xb0883c)); m.Add(Finish.Iron, Solid.Cylinder(.024f, 1.15f, 16), Put(new(-1.0f, .27f, 0), 0, 0, MathF.PI / 2), Steel * .5f).Beam(Finish.Timber, new(-1.28f, .10f, 0), new(-1.28f, .30f, 0), .10f, .12f, Pine * .6f); m.Add(Finish.Iron, Solid.Torus(.225f, .035f, 40, 10), Put(new(0, .12f, 0)), Iron); for (int k = 0; k < 6; k++) { var (s, c) = SinCos(k * Math.Tau / 6); m.Add(Finish.Steel, Solid.Cylinder(.014f, .03f, 6), Put(new((float)s * .225f, .155f, (float)c * .225f)), Steel * .7f); }
        m.Bank(new(-1.9f, 0, -1.9f), new(1.9f, 0, -1.95f), .20f, .5f, 41).Bank(new(1.75f, 0, -1.8f), new(1.8f, 0, .6f), .13f, .35f, 42);
        return m;
    }
    private static Maker Motor()
    {
        // The engine on its own bed, bolted to the runners.
        var m = new Maker();         foreach (float z in (ReadOnlySpan<float>)[-.65f, .0f]) m.Beam(Finish.Timber, new(-3.5f, .0f, z), new(-1.5f, .0f, z), .12f, .10f, Pine * .55f); m.Join(DrillSite.Engine(false, false), Put(new(-2.75f, 0, -.35f))); return m;
    }
    private static Maker Handles()
    {
        // A cast swivel with a hook above it, and a bar through it with leather around both ends.
        var m = new Maker(); m.Add(Finish.Iron, Solid.Turned([new(.001f, -.16f), new(.05f, -.16f), new(.055f, -.10f), new(.078f, -.085f), new(.082f, .03f), new(.06f, .06f), new(.045f, .12f), new(.001f, .13f)], 32), Matrix4x4.Identity, Iron * 1.25f).Add(Finish.Brass, Solid.Cylinder(.014f, .05f, 12), Put(new(.05f, .06f, .03f)), Maker.Tone(0xb0883c)).Add(Finish.Iron, Solid.Torus(.045f, .012f, 22, 8), Put(new(0, .165f, 0), 0, MathF.PI / 2), Iron);
        m.Add(Finish.Steel, Solid.Tube(Curve.Through([new(-.50f, .045f, .05f), new(-.36f, .02f, .02f), new(-.08f, 0, 0), new(.08f, 0, 0), new(.36f, .02f, .02f), new(.50f, .045f, .05f)]), .0165f, sides: 16), Matrix4x4.Identity, Steel * .55f); foreach (float s in (ReadOnlySpan<float>)[-1, 1]) for (int k = 0; k < 17; k++) m.Add(Finish.Leather, Solid.Torus(.018f, .0058f, 18, 8), Put(new(s * (.30f + k * .0115f), .012f + k * .0019f, .012f + k * .0022f), 0, 0, MathF.PI / 2 + .10f), Leather); return m;
    }
    private static Maker Rods_() { var m = new Maker(); m.Add(Finish.Steel, Solid.Cylinder(.030f, 1, 6), Put(new(0, -.5f, 0)), Steel * .75f); return m; }
    private static Maker Joint() => new Maker().Add(Finish.Iron, Solid.Turned([new(.001f, -.055f), new(.036f, -.055f), new(.046f, -.045f), new(.046f, .045f), new(.036f, .055f), new(.001f, .055f)], 24), Matrix4x4.Identity, Iron * 1.5f).Add(Finish.Steel, Solid.RoundedBox(new(.10f, .035f, .03f), .004f, 2), Matrix4x4.Identity, Steel * .5f);
    private static Maker Table() { var m = new Maker(); m.Add(Finish.Iron, Solid.Turned([new(.034f, -.03f), new(.18f, -.03f), new(.19f, .0f), new(.17f, .035f), new(.075f, .045f), new(.07f, .09f), new(.034f, .09f)], 40), Matrix4x4.Identity, Iron * 1.35f); for (int k = 0; k < 4; k++) { var (s, c) = SinCos(k * Math.Tau / 4); m.Add(Finish.Steel, Solid.RoundedBox(new(.035f, .03f, .05f), .006f, 2), Put(new((float)s * .12f, .05f, (float)c * .12f), k * MathF.PI / 2), Steel * .6f); } return m; }
    private static Maker CrankShape() => new Maker().Beam(Finish.Iron, default, new(0, .30f, 0), .045f, .018f, Iron * 1.4f).Add(Finish.Timber, Solid.Cylinder(.019f, .17f, 16), Put(new(0, .30f, .09f), 0, MathF.PI / 2), Pine * .9f).Add(Finish.Iron, Solid.Cylinder(.04f, .05f, 20), Put(default, 0, MathF.PI / 2), Iron);
    private static Maker BenchShape()
    {
        var m = new Maker(); foreach (float x in (ReadOnlySpan<float>)[-.62f, .62f]) m.Join(Wares.Of("crate", new(.20f, .29f, .24f), 60 + (int)(x * 5)), Put(new(x, .0f, 0), .06f * x)); m.Beam(Finish.Planks, new(-.88f, .615f, -.13f), new(.88f, .615f, -.13f), .25f, .032f, Pine * .8f).Beam(Finish.Planks, new(-.88f, .615f, .13f), new(.88f, .615f, .13f), .25f, .032f, Pine * .95f);
        // The box for the cores: three grooves, laid out with sacking, and a lid that leans behind.
        foreach (float z in (ReadOnlySpan<float>)[-.225f, -.075f, .075f, .225f]) m.Beam(Finish.Timber, new(.10f, .675f, z), new(.76f, .675f, z), .018f, .09f, Pine * 1.05f, MathF.PI / 2 * 0); foreach (float x in (ReadOnlySpan<float>)[.10f, .76f]) m.Beam(Finish.Timber, new(x, .675f, -.23f), new(x, .675f, .23f), .018f, .10f, Pine * 1.05f); m.Beam(Finish.Planks, new(.10f, .638f, 0), new(.76f, .638f, 0), .45f, .012f, Pine * .55f);
        // The trough on the left.
        foreach (float z in (ReadOnlySpan<float>)[-.20f, .20f]) m.Beam(Finish.Timber, new(-.80f, .655f, z), new(-.08f, .655f, z), .03f, .05f, Pine * .7f); return m;
    }
    private static Maker Box()
    {
        var w = Walls(); w.Join(Wares.Of("crate", new(.32f, Stool / 2, .26f), 77), Put(new(0, 0, 0), .06f)); w.Join(Plunged(), Put(new(0, Stool, 0), .06f)); return w;
    }
    private static Maker Plunged()
    {
        var m = new Maker().Add(Finish.Timber, Solid.RoundedBox(new(.28f, .26f, .24f), .012f, 3), Put(new(0, .13f, 0)), Maker.Tone(0x5c3a22)).Add(Finish.Brass, Solid.RoundedBox(new(.10f, .045f, .004f), .002f, 2), Put(new(0, .15f, .122f)), Maker.Tone(0xb0883c)); foreach (float x in (ReadOnlySpan<float>)[-1, 1]) m.Add(Finish.Brass, Solid.Cylinder(.012f, .035f, 12), Put(new(x * .10f, .275f, .07f)), Maker.Tone(0xb0883c)); m.Add(Finish.Iron, Solid.Cylinder(.026f, .02f, 18), Put(new(0, .265f, 0)), Iron);
        return m;
    }
    private static Maker Walls()
    {
        var m = new Maker();
        for (int k = 0; k < 13; k++) for (int r = 0; r < 2; r++) { float H(int n) => Maker.Hash(k * 2 + r, n + 200); if (r == 1 && H(1) > .75f) continue; m.Add(Finish.Snow, Solid.RoundedBox(new(.38f + .10f * H(2), .40f, .40f), .05f, 3), Put(new(-2.15f + k * .36f + r * .17f, .18f + r * .39f, -1.1f + .05f * (H(3) - .5f)), .12f * (H(4) - .5f), .05f * (H(5) - .5f), .05f * (H(6) - .5f)), new(.80f)); } return m;
    }
    private static Maker Knob() => new Maker().Add(Finish.Steel, Solid.Cylinder(.009f, .34f, 12), Put(new(0, .17f, 0)), Steel).Add(Finish.Timber, Solid.Tube(Curve.Line(new(-.13f, .34f, 0), new(.13f, .34f, 0)), .017f, sides: 14), Matrix4x4.Identity, Maker.Tone(0x3a2618));

    // Three cores: firn, old ice with the air of ten thousand winters, and stone.
    private static readonly Mesh?[] _core = new Mesh?[3];
    /// <summary>How long a core is, and how thick.</summary>
    public const float CoreLong = .56f, CoreThick = .052f;
    private static Mesh Core(int which)
    {
        if (_core[which] is { } made) return made; int L = which == 2 ? 200 : 90, N = which == 2 ? 120 : 28; var points = new List<Vertex>(); var corners = new List<uint>();
        Vector3 Colour(float x, float a, Vector3 p) { float n = FloeShape.Murk(p * 26, 3, 911 + (uint)which), y = FloeShape.Murk(new Vector2(x * 34 + .4f * MathF.Sin(a), which), 3, 914); return which switch { 0 => Vector3.Lerp(new(.62f, .66f, .70f), new(.86f, .88f, .90f), n) * (1 - .22f * Smooth(.55f, .7f, y)), 1 => Vector3.Lerp(new(.10f, .27f, .36f), new(.52f, .66f, .72f), Smooth(.45f, .75f, n) * .7f + .6f * Smooth(.56f, .68f, y)), _ => x > .42f ? Vector3.Lerp(new(.022f, .022f, .026f), new(.06f, .06f, .065f), n) : Vector3.Lerp(new(.20f, .19f, .18f), new(.37f, .35f, .33f), Smooth(.3f, .7f, FloeShape.Murk(p * 70, 3, 913))) * (1 - .93f * Marked(x, a)) }; }
        for (int i = 0; i <= L; i++) for (int k = 0; k <= N; k++) { float x = i / (float)L * CoreLong; var (s, c) = SinCos(k % N * Math.Tau / N); float end = MathF.Min(i, L - i) == 0 ? .985f : 1, chip = .0022f * SeededNoise.Gradient(new Vector2(x * 60, k % N * (22.4f / N)), 917) - (MathF.Min(i, L - i) < 6 ? .010f * MathF.Max(0, SeededNoise.Gradient(new Vector2(k % N * (14f / N), i < 9 ? 1 : 7), 918)) : 0), r = CoreThick * end + chip - (which == 2 ? .0032f * Marked(x, k % N * Math.Tau / N) : 0); var p = new Vector3(x - CoreLong / 2, (float)c * r, (float)s * r); points.Add(new(p, Vector3.Normalize(new(0, (float)c, (float)s)), new(Colour(x, (float)(k * Math.Tau / N), p), 1), new(x, k / (float)N * .3f))); }
        for (int i = 0; i < L; i++) for (int k = 0; k < N; k++) { uint a = (uint)(i * (N + 1) + k), b = a + 1, d = a + (uint)N + 1, e = d + 1; corners.AddRange([a, b, e, a, e, d]); }
        foreach (int i in (int[])[0, L]) { uint m = (uint)points.Count; float x = i / (float)L * CoreLong; float way = i == 0 ? -1 : 1; points.Add(new(new(x - CoreLong / 2 + way * .004f, 0, 0), new(way, 0, 0), new(Colour(x, 0, new(x, 0, 0)), 1), default)); for (int k = 0; k <= N; k++) points.Add(points[i * (N + 1) + k] with { Normal = new(way, 0, 0) }); for (uint k = 0; k < N; k++) corners.AddRange(way > 0 ? [m, m + 1 + k, m + 2 + k] : [m, m + 2 + k, m + 1 + k]); }
        return _core[which] = new([.. points], [.. corners]) { Shading = Looks.Climb };
    }
    /// <summary>Where on the stone core the marks lie, as an angle around it: lines in a wedge that no bit has made.</summary>
    public const double Marks = 2.6;
    // How deep a point lies in one of them, from 0 to 1.
    private static float Marked(float x, double a)
    {
        double off = a - Marks; off -= Math.Round(off / Math.Tau) * Math.Tau; float t = (x - .17f) / .20f, wide = .95f * t + .05f; if (t is < 0 or > 1) return 0; float across = (float)off / wide; if (MathF.Abs(across) > 1) return 0;
        float line = MathF.Abs(across * 3.5f - MathF.Round(across * 3.5f)) * 2, rib = MathF.Abs(MathF.Sin(t * 17)) ; return Smooth(.62f, .25f, line) * (.55f + .45f * rib) * Smooth(1, .93f, t) * Smooth(0, .06f, t);
    }
    /// <summary>The tube with the stone core hangs below the bar.</summary>
    public bool Tube { get; set; }
    /// <summary>Who carries the stone core away.</summary>
    public Person? Bearer { get; set; }
    private static Mesh? _tube; private static Mesh Barrel => _tube ??= Solid.Cylinder(.066f, 1, 20).With(new PbrMaterial(new(.30f, .32f, .34f, 1), .9f, .42f));
    /// <summary>Draw a core. Its length runs along X.</summary>
    public static void DrawCore(Scene scene, int which, Matrix4x4 at, bool near = false) => scene.Batches.Add(new(Core(which), [new(at, new(0, 0, 0, 1))]) { Id = "core", FirstPerson = near });
    /// <summary>Where the cores lie: null while nobody has drawn them, else 0 to 2 in the trough, 10 to 12 in the box, -1 in his hands.</summary>
    public int[]? Cores { get; set; }
    /// <summary>A place of a core on the bench.</summary>
    public Vector3 Lies(int place) => Bench + (place >= 10 ? new Vector3(.43f, .70f, (place - 11) * .15f) : new Vector3(-.44f, .69f, (place - 1) * .125f));

    // ---- The picture

    private readonly Standing _still = new(); private (Finish, Mesh)[] _tower = [], _yoke = [], _rod = [], _joint = [], _table = [], _wheel = [], _crank = [], _knob = [], _bench = []; private Mesh? _flat, _torn; private static Mesh[] _chunk = [];
    public override IEnumerable<float> Load(World world)
    {
        if (_tower.Length > 0) yield break; foreach (float part in Looks.Prepare()) yield return part * .1f; var made = new List<(Finish, Mesh)>(); foreach (var part in (Func<Maker>[])[Tower, Deck, Motor]) { var maker = part(); yield return .1f + .03f * made.Count; made.AddRange(maker.Done(false, inside: part == Deck)); yield return .12f + .03f * made.Count; } _tower = [.. made]; _yoke = Handles().Done(false); _rod = Rods_().Done(false); _joint = Joint().Done(false); _table = Table().Done(false); yield return .4f; _wheel = DrillSite.Flywheel().Done(false); _crank = CrankShape().Done(false); _knob = Knob().Done(false); yield return .5f;
        _bench = BenchShape().Done(false); yield return .55f; var p = Upland.Way(Plunger.X, Plunger.Y); _still.Add("plunger", new Maker().Join(Box(), Matrix4x4.CreateTranslation(p)), false); yield return .6f; _flat = Skin(Flat, false); yield return .7f; _torn = Skin(Torn, true); yield return .8f; for (int i = 0; i < 3; i++) { Core(i); yield return .85f; }
        _chunk = [.. Enumerable.Range(0, 5).Select(k => { var shape = new Shape(); FloeShape.Chunk(shape, new(.5f, .30f, .38f), (uint)k * 31 + 7, 0, k == 4 ? new(.09f, .09f, .10f, 1) : k > 1 ? new(.40f, .55f, .63f, 1) : new(.78f, .82f, .86f, 1), .07f); return shape.Build(Looks.Climb).Drawn(); })]; yield return 1;
    }
    public override void Tick(World world)
    {
        (_wasYoke, _wasTurned, _wasWheel, _wasAside) = (Yoke, Turned, Wheel, Aside); Turned += Rev * .16f; Wheel += Rev * .21f; Shakes *= .93f; if (_puffs.Count > 30) _puffs.RemoveRange(0, 10);
        if (_hushed is > 0 and < int.MaxValue) _hushed--; if (Rev > .06f && _hushed == 0 && world.Tick % 6 == 0) world.Say("chug", Engine + Shift(Aside) + new Vector3(0, .6f, 0), Vector3.UnitY, Rev * .5f, "drill");
        if (Rev > .3f && world.Tick % 9 == 0) Puff(world, Smoke, Engine + Shift(Aside) + new Vector3(.54f, 1.05f, .02f));
        if (Wire.Count > 0 && End is { } end && Length(end - Wire[^1]) > .45f && Wire.Count < 120) Wire.Add(_level.Floor(end + new Vector3(0, .5f, 0)) + new Vector3(0, .015f, 0));
    }
    private static Vector3 Shift(float aside) { float t = aside * aside * (3 - 2 * aside); return Scale(Away, t); }
    public void Puff(World world, ParticleEffect effect, Vector3 at) => _puffs.Add((effect, at, world.Tick));
    /// <summary>What the bit throws out: white, blue or black.</summary>
    public void Chips(World world, int layer, float strength) => Puff(world, Grit with { StartColor = Dirt[layer], EndColor = Dirt[layer], Bursts = [new(0, 3 + (int)(12 * strength))] }, At(0, .20f, 0));
    /// <summary>Snow that a jolt shakes off the tower.</summary>
    public void Rattle(World world) { for (int k = 0; k < 4; k++) Puff(world, Sift, At(k % 2 * 2 - 1, 3.6f + k * .7f, k / 2 * 2 - 1)); }

    /// <summary>The charge goes off.</summary>
    public void Blast(World world)
    {
        if (Open) return; Blown = world.Tick; End = null; Wire.Clear(); _level.Rigid.SetEnabled(_lid, false); _level.Rigid.SetEnabled(_pit, true); world.Say("blast", At(0, 1, 0), Vector3.UnitY, 3, "charge"); world.Say("collapse", Hole, Vector3.UnitY, 1.2f, "ice"); Puff(world, Column, At(0, -.5f, 0)); Puff(world, Column with { Speed = new(4, 15), Spread = .55f, Lifetime = new(4, 11) }, At(0, .5f, 0)); Puff(world, Shards, Hole); for (int k = 0; k < 8; k++) { var (s, c) = SinCos(k * Math.Tau / 8); Puff(world, Roll with { Direction = new((float)c, .10f, (float)s) }, At((float)c * 2.4f, .3f, (float)s * 2.4f)); }
    }
    /// <summary>Where block number i of the blast is after some seconds, and how it lies. It stays where it lands.</summary>
    private Matrix4x4 Block(int i, float t)
    {
        float H(int k) => SeededNoise.At(i, k, 0, 921); var (s, c) = SinCos(H(1) * Math.Tau); float size = .10f + .95f * MathF.Pow(H(2), 4), up = 6.5f + 11 * H(3) - 3 * size, out_ = 1.2f + 5.5f * H(4) * H(4) + 1.2f * H(5); var from = new Vector3((float)c * .8f, -.6f, (float)s * .8f); var speed = new Vector3((float)c * out_, up, (float)s * out_);
        float lands = (up + MathF.Sqrt(up * up - 2 * 9.81f * .5f)) / 9.81f; var rest = Hole + from + speed * lands; if (MathF.Abs(rest.X - Plunger.X) < 3 && MathF.Abs(rest.Z - Plunger.Y) < 3) rest.X += 6; float ground = MathF.Sqrt((rest.X - Hole.X) * (rest.X - Hole.X) + (rest.Z - Hole.Z) * (rest.Z - Hole.Z)) is var far && far < Upland.Pit ? Upland.High + Torn(rest.X - Hole.X, rest.Z - Hole.Z) : Upland.Snow(rest.X, rest.Z);
        float turn = MathF.Min(t, lands); var p = t < lands ? Hole + from + speed * t - new Vector3(0, 4.905f * t * t, 0) : rest with { Y = ground + size * .10f }; float land = MathF.Max(0, 1 - (t - lands) * 6); return Matrix4x4.CreateScale(size * 1.5f) * Matrix4x4.CreateFromYawPitchRoll(H(6) * 6 + turn * (H(7) * 8 - 4), turn * (H(8) * 9 - 4.5f) * 1 + (t >= lands ? .0f : 0), H(9) * 6 + turn * (H(10) * 6 - 3)) * Matrix4x4.CreateTranslation(p);
    }
    private const int Blocks = 110; private Instance[][]? _lie; private int _lieOf = -2;

    private static readonly Vector3[] Dirt = [new(.86f, .89f, .93f), new(.52f, .68f, .76f), new(.08f, .08f, .09f)];
    private static readonly ParticleEffect Grit = new() { Capacity = 20, Bursts = [new(0, 8)], Lifetime = new(.3f, .75f), Shape = ParticleShape.Sphere, ShapeSize = new(.07f), Direction = Vector3.UnitY, Spread = .75f, Speed = new(.8f, 2.6f), Gravity = new(0, -9.8f, 0), Size = new(.006f, .022f), Opacity = new(1, 1, 1, 0), Look = ParticleLook.Lit };
    private static readonly ParticleEffect Smoke = new() { Capacity = 6, Bursts = [new(0, 3)], Lifetime = new(1.2f, 2.8f), Shape = ParticleShape.Sphere, ShapeSize = new(.02f), Direction = Vector3.UnitY, Spread = .15f, Speed = new(.9f, 1.8f), Gravity = new(.8f, .1f, .2f), Drag = .8f, Size = new(.10f, .18f), SizeCurve = new(.4f, 1.4f, 2.6f, 4), Opacity = new(.30f, .16f, .06f, 0), StartColor = new(.36f, .38f, .42f), EndColor = new(.6f, .62f, .66f), Look = ParticleLook.Puff, SoftDistance = .3f };
    private static readonly ParticleEffect Sift = new() { Capacity = 80, Bursts = [new(0, 40), new(.2f, 40)], Lifetime = new(1, 2.4f), Shape = ParticleShape.Sphere, ShapeSize = new(.5f), Direction = -Vector3.UnitY, Spread = .5f, Speed = new(.1f, .9f), Gravity = new(0, -3.2f, 0), Drag = .7f, Size = new(.008f, .03f), Opacity = new(.9f, .9f, .7f, 0), StartColor = new(.9f, .93f, .97f), EndColor = new(.9f, .93f, .97f), Look = ParticleLook.Lit };
    private static readonly ParticleEffect Column = new() { Capacity = 420, Bursts = [new(0, 200), new(.08f, 120), new(.2f, 90)], Lifetime = new(3.5f, 9), Shape = ParticleShape.Sphere, ShapeSize = new(.9f), Direction = Vector3.UnitY, Spread = .25f, Speed = new(3, 25), Gravity = new(1.2f, -2.2f, .3f), Drag = .85f, Size = new(.8f, 2.8f), SizeCurve = new(.4f, 1.3f, 2.5f, 3.8f), Opacity = new(.8f, .5f, .2f, 0), StartColor = new(.58f, .63f, .71f), EndColor = new(.84f, .87f, .92f), Look = ParticleLook.Lit, SoftDistance = .8f };
    private static readonly ParticleEffect Roll = new() { Capacity = 40, Bursts = [new(.05f, 26)], Lifetime = new(1.6f, 4), Shape = ParticleShape.Sphere, ShapeSize = new(.5f), Spread = .35f, Speed = new(5, 13), Gravity = new(.4f, -.2f, 0), Drag = 1.7f, Size = new(.8f, 1.7f), SizeCurve = new(.5f, 1.2f, 2, 2.8f), Opacity = new(.6f, .4f, .15f, 0), StartColor = new(.82f, .85f, .90f), EndColor = new(.86f, .88f, .93f), Look = ParticleLook.Lit, SoftDistance = .8f };
    private static readonly ParticleEffect Shards = new() { Capacity = 420, Bursts = [new(0, 400)], Lifetime = new(1.6f, 3.6f), Shape = ParticleShape.Sphere, ShapeSize = new(.7f), Direction = Vector3.UnitY, Spread = .7f, Speed = new(5, 24), Gravity = new(0, -9.8f, 0), Size = new(.02f, .10f), Opacity = new(1, 1, 1, 0), StartColor = new(.70f, .80f, .88f), EndColor = new(.70f, .80f, .88f), Look = ParticleLook.Lit };
    private readonly List<(ParticleEffect, Vector3, int)> _puffs = []; private readonly List<ParticleEmitter> _dust = [];

    public override void Draw(Scene scene, World world, in Sight sight)
    {
        if (_flat == null || Vector3.Distance(sight.Eye, Hole) > 700) return; float b = sight.Blend, now = world.Tick - 1 + b; Instance[] here = [new(Matrix4x4.Identity, Vector4.One)]; scene.Batches.Add(new(Open ? _torn! : _flat, here) { Id = "drill_ground" }); if (Vector3.Distance(sight.Eye, Hole) > 260) return; _still.AppendTo(scene);
        void Parts((Finish Finish, Mesh Mesh)[] parts, Matrix4x4 at, string id) { foreach (var (finish, mesh) in parts) scene.Batches.Add(new(mesh, [new(at, Vector4.One)]) { Id = $"drill_{id}-{finish}" }); }
        var shift = Shift(float.Lerp(_wasAside, Aside, b)); float creep = shift.LengthSquared() > .01f && Aside < 1 ? .010f * MathF.Sin(now * .31f) : 0, hum = .0035f * MathF.Min(1, Rev); var rig = Matrix4x4.CreateRotationZ(creep + hum * .3f * MathF.Sin(now * 2.7f)) * Matrix4x4.CreateTranslation(Hole + shift); Parts(_tower, rig, "tower");
        // Wheels, belt, table and rods.
        float wheel = float.Lerp(_wasWheel, Wheel, b), turned = float.Lerp(_wasTurned, Turned, b), yoke = float.Lerp(_wasYoke, Yoke, b); var hub = new Vector3(-2.93f, .38f + hum * MathF.Sin(now * 2.1f), -.35f); foreach (float s in (ReadOnlySpan<float>)[-1, 1]) Parts(_wheel, Matrix4x4.CreateRotationZ(-wheel) * Matrix4x4.CreateTranslation(hub + new Vector3(0, 0, s * .24f)) * rig, "wheel"); Parts(_crank, Matrix4x4.CreateRotationZ(-wheel) * Matrix4x4.CreateTranslation(hub + new Vector3(0, 0, .30f)) * rig, "crank");
        Parts(_table, Matrix4x4.CreateRotationY(turned) * Matrix4x4.CreateTranslation(0, .20f, 0) * rig, "table"); float shake = Shakes * .016f + .0016f * MathF.Min(1, Rev); var bar = new Vector3(shake * MathF.Sin(now * 1.9f), yoke, shake * MathF.Cos(now * 2.6f)); Parts(_yoke, Matrix4x4.CreateRotationY(Shakes * .05f * MathF.Sin(now * 1.3f)) * Matrix4x4.CreateTranslation(bar) * rig, "yoke");
        if (Next >= 3 || Aside == 0 && Next < 3) { float top = Next >= 3 ? yoke - .13f : yoke - .13f; if (Aside < .02f) { float from = Next >= 3 ? top : Top - Rod - .13f; Long(new(bar.X, from, bar.Z), from + 1.5f); if (Next < 3) { var held = Next < 1 ? default(Vector3?) : Next < 2 ? Vector3.Lerp(new(-.62f, Top - .16f, .18f), new(0, Top - .13f + .05f, 0), Next - 1) : new(0, Top - .13f + .05f * (3 - Next), 0); if (held is { } h) Parts(_rod, Matrix4x4.CreateScale(1, Rod - .02f, 1) * Matrix4x4.CreateRotationY((Next - 2) * 6) * Matrix4x4.CreateTranslation(h) * rig, "rod"); } } }
        void Long(Vector3 at, float long_) { Parts(_rod, Matrix4x4.CreateScale(1, long_, 1) * Matrix4x4.CreateRotationY(turned) * Matrix4x4.CreateTranslation(at) * rig, "rod"); for (float y = at.Y - (Next >= 3 ? 0 : -Rod) - Rod; y > .1f; y -= Rod) Parts(_joint, Matrix4x4.CreateRotationY(turned) * Matrix4x4.CreateTranslation(at.X, y, at.Z) * rig, "joint"); if (Next >= 3) Parts(_joint, Matrix4x4.CreateRotationY(turned) * Matrix4x4.CreateTranslation(at) * rig, "joint"); }
        Cord.Draw(scene, [Vector3.Transform(new(-.10f, Crown - .15f, 0), rig), Vector3.Transform(bar + new Vector3(0, .17f, 0), rig)], .010f, yoke); Belt(scene, rig, wheel);
        if (Tube) { scene.Batches.Add(new(Barrel, [new(Matrix4x4.CreateScale(1, .62f, 1) * Matrix4x4.CreateTranslation(bar + new Vector3(0, -.40f, 0)) * rig, Vector4.One)]) { Id = "drill_tube" }); DrawCore(scene, 2, Matrix4x4.CreateRotationZ(MathF.PI / 2) * Matrix4x4.CreateTranslation(bar + new Vector3(0, -.68f, 0)) * rig); }
        if (Bearer is { } man && man.Hand(sight.Blend, false) is { } l && man.Hand(sight.Blend) is { } r) { var way = Vector3.Normalize(r.Translation - l.Translation); var side = Vector3.Normalize(Vector3.Cross(way, Vector3.UnitY)); var up = Vector3.Cross(side, way); var mid = (l.Translation + r.Translation) / 2 + up * .035f + Direction(man.Yaw, 0) * .08f; DrawCore(scene, 2, new(way.X, way.Y, way.Z, 0, up.X, up.Y, up.Z, 0, side.X, side.Y, side.Z, 0, mid.X, mid.Y, mid.Z, 1)); }
        Parts(_bench, Matrix4x4.CreateTranslation(Bench), "bench"); if (Cores is { } cores) for (int i = 0; i < 3; i++) if (cores[i] >= 0) DrawCore(scene, i, Matrix4x4.CreateRotationX(i * 2.1f) * Matrix4x4.CreateTranslation(Lies(cores[i])));
        var box = Upland.Way(Plunger.X, Plunger.Y); Parts(_knob, Matrix4x4.CreateTranslation(box + new Vector3(0, Stool + .26f - .22f * Plunge, 0)), "knob"); if (Wire.Count > 0) { var line = new List<Vector3>(Wire); if (End is { } end) line.Add(end); if (line.Count > 1) Cord.Draw(scene, line, .0045f); }
        // The black mouth of the bore, once nothing stands in it.
        if (!Open && Aside > .02f) scene.Batches.Add(new(Mouth, [new(Matrix4x4.CreateTranslation(At(0, .085f, 0)), new(0, 0, 0, 1))]) { Id = "drill_mouth", Passes = RenderPass.Color });
        if (Open)
        {
            float t = (now - Blown) / 60; if (t < 7 || _lie == null || _lieOf != Blown) { var all = new List<Instance>[5]; for (int k = 0; k < 5; k++) all[k] = []; for (int i = 0; i < Blocks; i++) all[i % 11 == 0 ? 4 : i % 4].Add(new(Block(i, MathF.Min(t, 7)), new(0, 0, 0, 1))); _lie = [.. all.Select(a => a.ToArray())]; _lieOf = Blown; } for (int k = 0; k < 5; k++) scene.Batches.Add(new(_chunk[k], _lie[k]) { Id = "drill_block" });
        }
        for (int i = _puffs.Count - 1; i >= 0; i--) { var (effect, at, tick) = _puffs[i]; float age = now - tick; if (age < 0) continue; if (age < 200) _dust.Add(new(effect, (uint)(tick * 7 + at.X * 13 + at.Z * 5), at, sight.Seconds - age / 60)); _puffs.RemoveAt(i); } foreach (var dust in _dust) { dust.Advance(sight.Seconds); dust.Draw(scene); } float seconds = sight.Seconds; _dust.RemoveAll(d => d.Finished(seconds));
    }
    // A strap from the flywheel to the shaft of the table, that whips a little.
    private static Mesh? _band; private static Mesh Strap => _band ??= new Maker().Beam(Finish.Leather, new(-.5f, 0, 0), new(.5f, 0, 0), .055f, .006f, Leather * .8f).Done(false, false)[0].Mesh; private static Mesh? _strap;
    private void Belt(Scene scene, Matrix4x4 rig, float wheel)
    {
        _strap ??= new(Strap.Vertices, Strap.Indices) { Shading = CampLook.Of(Finish.Leather, false) }; var a = new Vector3(-2.93f, .38f, -.05f); var b = new Vector3(-1.52f, .27f, -.05f); const float ra = .30f, rb = .11f; var list = new List<Instance>(); void Piece(Vector3 p, Vector3 q) { var way = q - p; float l = way.Length(); list.Add(new(Matrix4x4.CreateScale(l * 1.03f, 1, 1) * Matrix4x4.CreateRotationZ(MathF.Atan2(way.Y, way.X)) * Matrix4x4.CreateTranslation((p + q) / 2) * rig, Vector4.One)); }
        float whip = Rev > .05f ? .012f * MathF.Sin(wheel * 1.7f) : -.01f; foreach (int s in (ReadOnlySpan<int>)[1, -1]) { var p = a + new Vector3(.04f, ra * s, 0); var q = b + new Vector3(0, rb * s, 0); var was = p; for (int i = 1; i <= 6; i++) { float t = i / 6f; var at = Vector3.Lerp(p, q, t) + new Vector3(0, (whip * s - .012f) * MathF.Sin(MathF.PI * t), 0); Piece(was, at); was = at; } }
        for (int i = 0; i < 9; i++) { var (s0, c0) = MathF.SinCos(MathF.PI * i / 9); var (s1, c1) = MathF.SinCos(MathF.PI * (i + 1) / 9); Piece(a + new Vector3(-s0 * ra, c0 * ra, 0), a + new Vector3(-s1 * ra, c1 * ra, 0)); Piece(b + new Vector3(s0 * rb, c0 * rb, 0), b + new Vector3(s1 * rb, c1 * rb, 0)); } scene.Batches.Add(new(_strap, [.. list]) { Id = "drill_belt" });
    }
    private static Mesh? _mouth; private static Mesh Mouth => _mouth ??= MakeMouth();
    private static Mesh MakeMouth() { const int N = 28; var points = new List<Vertex> { new(default, Vector3.UnitY, new(.001f, .003f, .006f, 1), default) }; var corners = new List<uint>(); foreach (var (r, y, colour) in (ReadOnlySpan<(float, float, Vector3)>)[(.062f, .0f, new(.002f, .008f, .014f)), (.070f, .008f, new(.20f, .36f, .44f)), (.10f, .004f, new(.62f, .70f, .75f)), (.19f, -.05f, new(.80f, .84f, .88f))]) for (int k = 0; k < N; k++) { var (s, c) = SinCos(k * Math.Tau / N); points.Add(new(new((float)c * r, y, (float)s * r), Vector3.UnitY, new(colour, 1), new((float)c * r, (float)s * r))); } for (uint k = 0; k < N; k++) { uint n = (k + 1) % N; corners.AddRange([0, 1 + n, 1 + k]); for (uint j = 0; j < 3; j++) { uint a = 1 + j * N + k, b = 1 + j * N + n; corners.AddRange([a, b, b + N, a, b + N, a + N]); } } return new([.. points], [.. corners]) { Shading = Looks.Climb }; }
}
