using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>
/// The great crack of chapter 2: two walls of old ice that fall sixty metres into the dark, a bridge of snow over it that looks like firm ground, and
/// thirteen metres down what is left of an older bridge, jammed between the walls. The bridge breaks, the old one breaks later, and the crack opens.
/// </summary>
internal sealed class Chasm : Place
{
    /// <summary>How deep the old bridge lies, where the rope hangs, and the middle and the width of the ice that can be climbed. All of it is at the south wall.</summary>
    public const float Shelf = 13.5f, RopeX = 39.4f, WallX = 35.6f, WallWide = 3.6f, Deep = 58;
    /// <summary>From where to where on X the bridge of snow reaches, and the tongue of the old one, over which nothing but thin snow lies.</summary>
    public const float West = 26.2f, East = 33.8f, Tongue = 41.2f, End = 45.4f;
    private Level _level = null!; private int _over = -1; private int[] _shelf = [], _tongue = [], _fallen = []; private readonly List<Piece> _bridge = [], _old = [], _thin = [], _rubble = [], _eaves = [], _ledge = []; private int _shed = -1; private Mesh? _dark;
    private readonly List<Mesh> _south = [], _north = []; private readonly List<Mesh> _caps = [], _farCaps = []; private readonly List<(ParticleEffect Effect, Vector3 At, int Tick)> _puffs = []; private readonly List<ParticleEmitter> _dust = [];

    /// <summary>The tick in which the bridge gave way, or -1.</summary>
    public int Broke { get; private set; } = -1;
    /// <summary>How far the north wall has gone, in metres, and how far it wants to go.</summary>
    public float Gap { get; private set; }
    public float Want { get; set; }
    private float _was; private readonly int[] _thinFell = [-1, -1, -1]; private int _gave = -1;
    /// <summary>The lower end of the rope that hangs from the south edge, or null while somebody is on it or before it is there.</summary>
    public Vector3? Line { get; set; } private Vector3? _wasLine, _line;
    /// <summary>Nobody is on the rope, so it swings. And where it runs over the edge, on X.</summary>
    public bool Swings { get; set; } public float Over { get; set; } = RopeX;
    /// <summary>Where that rope runs over the edge.</summary>
    public static Vector3 Knot => Lip(RopeX) + new Vector3(0, 0, -.12f);
    /// <summary>Where somebody stands who comes down on it.</summary>
    public static Vector3 Foot => new(RopeX, Upland.High - Shelf + .03f, Knot.Z - .62f);

    private static float Smooth(float a, float b, float x) => South.Smooth(a, b, x);
    /// <summary>The edge of the south wall.</summary>
    public static Vector3 Lip(float x) { float z = Upland.Middle(x) + Upland.Half(x); return new(x, Upland.Snow(x, z), z); }
    /// <summary>A place on the old bridge.</summary>
    public static Vector3 OnShelf(float x, float off) => new(x, Upland.High - Shelf, Upland.Middle(x) + off);

    // ---- The walls

    private static float Climbed(float x) => 1 - Smooth(WallWide / 2 + .1f, WallWide / 2 + 1.3f, MathF.Abs(x - WallX));
    /// <summary>A place on a wall, so many metres below the rim, and how the ice looks there: snow, age, dark and shade.</summary>
    public static (Vector3 At, Vector4 Tone) Skin(bool south, float x, float d)
    {
        float s = south ? 1 : -1, c = south ? Climbed(x) : 0, half = Upland.Half(x), middle = Upland.Middle(x); var here = WallShape.At(x + (south ? 1400 : 2300), MathF.Max(0, Deep - d));
        float wide = 1 + .17f * Smooth(.8f, 4.5f, d) - .28f * Smooth(7, 24, d) - .42f * Smooth(20, Deep, d), stands = Math.Clamp((here.Out - 7.2f) * .18f, -1.2f, 1) * Smooth(.3f, 2.6f, d) * MathF.Min(1, half / 2.4f), z = half * wide - stands;
        // Behind the wall that is climbed the ice keeps out of the way.
        if (south) stands = MathF.Min(stands, float.Lerp(2, .1f, Smooth(1.8f, .8f, MathF.Abs(x - RopeX)))); z = half * wide - stands; z = float.Lerp(z, half * (1 - .012f * d) + .32f * Smooth(.3f, 1.2f, d), c); float rough = SeededNoise.Fractal(new Vector2(x / 2.3f, d / 1.1f + (south ? 40 : 0)), 3, 841);
        float firn = 1 - Smooth(.7f, 2.6f, d + rough * 1.6f), blue = Math.Clamp(.10f + .66f * Smooth(1.2f, 11, d) + (here.Blue - .42f) * .55f, 0, 1), dark = Smooth(13, 40, d), shade = Math.Clamp((.25f + .75f * here.Shade) * float.Lerp(1, .30f, Smooth(.4f, 9, d)), .05f, 1);
        return (new(x, Upland.Snow(x, middle + s * half) - d, middle + s * z), new(MathF.Max(firn, here.Ledge * .75f * Smooth(16, 3, d)), blue, dark, shade));
    }
    /// <summary>The ice that can be climbed out of here. Where it is white it breaks.</summary>
    public static float Rot(float u, float v)
    {
        // A way of good ice winds upward, a little wider than an arm, and forks once.
        float way = .85f * SeededNoise.Gradient(v / 3.1f, 846) + .15f * SeededNoise.Gradient(v / .9f, 847), other = -.9f + 1.1f * SeededNoise.Gradient(v / 2.3f + 7, 848), off = MathF.Min(MathF.Abs(u - way) / .62f, MathF.Abs(u - other) / .42f), patch = FloeShape.Murk(new Vector2(u, v) * 1.5f, 3, 849);
        float rot = Math.Clamp(.10f + .75f * Smooth(.75f, 1.35f, off * .75f + (patch - .42f) * 2.1f) - .1f * Smooth(1.2f, .4f, v), 0, 1);
        // Under the overhang nothing holds. Past its end the ice is good, and leads back.
        float high = Smooth(Hangs - 1.1f, Hangs - .5f, v) * Smooth(Hangs + 1.9f, Hangs + 1.3f, v); rot = float.Lerp(rot, .14f, high * Smooth(-.42f, -.62f, u)); return MathF.Max(rot, .95f * Smooth(-.50f, -.36f, u) * Smooth(Hangs - .30f, Hangs - .14f, v) * Smooth(Hangs + 1.15f, Hangs + .95f, v));
    }
    /// <summary>Metres above the old bridge at which a ledge of hard snow hangs over the way up. It leaves only the left side of the wall open.</summary>
    private const float Hangs = 7.4f;
    /// <summary>What still hangs from the northern edge comes down, past the back of whoever climbs.</summary>
    public void Shed(World world) { if (_shed >= 0) return; _shed = world.Tick; var at = new Vector3(WallX, Upland.High - 1, Upland.Middle(WallX) - 2.4f); world.Say("collapse", at, -Vector3.UnitY, 1.7f, "cornice"); for (int i = -1; i <= 1; i++) Puff(world, Powder, at + new Vector3(i * 1.6f, -1.5f, .5f)); }
    public IceWall Climb(Level level)
    {
        var top = Lip(WallX); float half = Upland.Half(WallX), middle = Upland.Middle(WallX); var wall = level.Toys.Wall("chasm", new(WallX, top.Y - Shelf + .02f, middle + half * (1 - .012f * Shelf)), new(WallX, top.Y - .04f, middle + half), new(0, 0, -1), WallWide, new(WallX, Upland.Snow(WallX, top.Z + 1.3f), top.Z + 1.3f), Rot, dark: 8); wall.Plate = 4.4f; return wall;
    }

    /// <summary>What the wind has left of the snow at the edge: 0 for blue ice that holds an axe, 1 for snow that does not.</summary>
    public static float Loose(float x, float z) { float rim = Upland.Middle(x) + Upland.Half(x), patch = FloeShape.Murk(new Vector2(x * 1.15f, z * .8f), 3, 843); return Smooth(.44f, .56f, patch + .35f * Smooth(.30f, .08f, z - rim) + .4f * Smooth(1.5f, 2.6f, MathF.Abs(z - rim))); }

    // ---- Solids

    public override void Lay(World world, Level level)
    {
        _level = level; Broke = -1; (Gap, _was, Want, Line, Swings, Over) = (0, 0, 0, null, false, RopeX); _wasLine = _line = null; _puffs.Clear(); _dust.Clear(); Array.Fill(_thinFell, -1); _gave = -1; _shed = -1;
        // The rim and what can be touched of the walls.
        for (int side = 0; side < 2; side++) { bool south = side == 0; var (points, corners) = Cap(south, Range(-116, 182, 1.5f), true); level.Solid([RigidShape.Triangles(new TriangleMesh(points, corners))], default, null, Stuff.Snow); (points, corners) = Face(south, Range(14, 54, .5f), Range(.35f, 24, .55f)); level.Solid([RigidShape.Triangles(new TriangleMesh(points, corners))], default, null, Stuff.Ice); }
        { var p = new List<Vector3>(); var c = new List<int>(); const int n = 14; for (int j = 0; j <= n; j++) for (int i = 0; i <= n; i++) { float x = West + (East - West) * i / n, z = Upland.Middle(x) + (j / (float)n * 2 - 1) * (Upland.Half(x) + .7f); p.Add(new(x, Crown(new(x, z)), z)); } for (int j = 0; j < n; j++) for (int i = 0; i < n; i++) { int a = j * (n + 1) + i, b = a + 1, d = a + n + 1, e = d + 1; c.AddRange([a, d, e, a, e, b]); } _over = level.Solid([RigidShape.Triangles(new TriangleMesh([.. p], [.. c]))], default, null, Stuff.Snow); }
        float top = Upland.High - Shelf; int Block(float x0, float x1, float z0, float z1) { var low = new Vector3(x0, top - 1, Upland.Bridge.Y + z0); return level.Box(low, new(x1, top, Upland.Bridge.Y + z1), Stuff.Snow); }
        _shelf = [Block(33.4f, Tongue, -4.4f, 4.2f)]; float part = (End - Tongue) / 3; _tongue = [.. Enumerable.Range(0, 3).Select(i => Block(Tongue + part * i, Tongue + part * (i + 1), -.95f, .95f))];
        _fallen = [.. Rubble().Where(r => r.Tall > .3f).Select(r => level.Solid([RigidShape.Convex(ConvexHull.FromPoints([.. r.Cell.SelectMany(c => (Vector3[])[new(c.X * .93f, 0, c.Y * .93f), new(c.X * .72f, -r.Tall, c.Y * .72f)])]))], r.Pose.Translation, Quaternion.CreateFromRotationMatrix(r.Pose), Stuff.Snow))];
        level.Zones.Add(new("chasm", new(-120, 0, Upland.Bridge.Y - 14), new(184, Upland.High - 2.2f, Upland.Bridge.Y + 14), "cave") { Shelter = .9f, Warmer = 6 });
    }
    private static float[] Range(float from, float to, float step) { var list = new float[(int)MathF.Ceiling((to - from) / step) + 1]; for (int i = 0; i < list.Length; i++) list[i] = MathF.Min(to, from + i * step); return list; }
    private static (Vector3[] Points, int[] Corners) Face(bool south, float[] xs, float[] ds) { var points = new Vector3[xs.Length * ds.Length]; for (int i = 0; i < xs.Length; i++) for (int j = 0; j < ds.Length; j++) points[i * ds.Length + j] = Skin(south, xs[i], ds[j]).At; return (points, Weave(xs.Length, ds.Length, !south)); }
    private static int[] Weave(int wide, int tall, bool turn) { var c = new List<int>(); for (int i = 0; i + 1 < wide; i++) for (int j = 0; j + 1 < tall; j++) { int a = i * tall + j, b = a + tall; if (turn) c.AddRange([a, b + 1, b, a, a + 1, b + 1]); else c.AddRange([a, b, b + 1, a, b + 1, a + 1]); } return [.. c]; }
    // From the face over the round edge and back over the gap in the land.
    private static readonly float[] Coarse = [0, .5f, 1.4f, 2.6f, 4.2f, 5.9f];
    private static (Vector3[] Points, int[] Corners) Cap(bool south, float[] xs, bool rough, float[]? back = null)
    {
        back ??= Coarse; int bend = rough ? 2 : 3, tall = bend + back.Length; var points = new Vector3[xs.Length * tall]; float s = south ? 1 : -1; Parallel.For(0, xs.Length, i =>
        {
            float x = xs[i], rim = Skin(south, x, .35f).At.Z, high = Upland.Snow(x, Upland.Middle(x) + s * Upland.Half(x)); for (int j = 0; j < tall; j++)
            {
                if (j < bend) { var (sn, c) = SinCos(rough ? j / (float)bend * Math.PI / 2 : 1.1 + j / (float)bend * (Math.PI / 2 - 1.1)); points[i * tall + j] = new(x, high - .35f + .35f * sn, rim + s * .35f * (1 - c)); continue; }
                float o = back[j - bend], z = rim + s * (.35f + o), lift = o < 4 ? .03f : .03f - .16f * Smooth(4.6f, 5.9f, o); points[i * tall + j] = new(x, float.Lerp(high, Upland.Snow(x, z), Smooth(0, 1.4f, o)) + lift, z);
            }
        });
        return (points, Weave(xs.Length, tall, south));
    }

    // Half of the width of the thin tongue: wide where it leaves the old bridge, and less than a man is long at its end.
    private static float Narrow(float x) => .95f + .9f * Smooth(1.1f, 0, x - Tongue);
    // Blocks of the upper bridge that came to rest on the old one, along the walls and out of everybody's way.
    private static readonly (float X, float Off, float Wide, float Tall, float Turn, float Tip)[] Fell_ = [(34.5f, -2.7f, .85f, .75f, .4f, .42f), (36.3f, -3.0f, .55f, .42f, 1.9f, -.5f), (38.4f, -2.8f, .95f, .62f, 2.7f, .55f), (40.2f, -2.3f, .60f, .50f, .9f, -.38f), (39.3f, -3.1f, .45f, .40f, 4.1f, .9f), (34.1f, -.6f, .50f, .36f, 5.2f, .3f), (37.3f, -2.1f, .26f, .20f, 3.3f, .7f), (35.4f, -1.9f, .22f, .17f, .2f, -.6f), (40.6f, -1.2f, .24f, .19f, 1.2f, .4f), (38.0f, 1.9f, .20f, .15f, 2.2f, .5f), (34.6f, .7f, .28f, .21f, 4.6f, -.4f), (39.0f, -1.8f, .15f, .12f, .7f, .2f), (36.9f, -2.5f, .17f, .13f, 2.9f, -.8f), (40.9f, .5f, .16f, .12f, 3.8f, .6f), (33.9f, -1.7f, .19f, .15f, 1.5f, .1f)];
    private static IEnumerable<(Vector2[] Cell, float Tall, Matrix4x4 Pose, uint Seed)> Rubble()
    {
        for (int i = 0; i < Fell_.Length; i++)
        {
            var (x, off, wide, tall, turn, tip) = Fell_[i]; int n = i; var cell = new Vector2[7]; for (int k = 0; k < 7; k++) { var (sn, c) = SinCos((k + .55 * SeededNoise.At(i, k, 0, 868)) * Math.Tau / 7); cell[k] = new Vector2(c, sn * (.62f + .3f * SeededNoise.At(i, 9, 0, 868))) * wide * (.75f + .35f * SeededNoise.At(i, k, 1, 868)); }
            yield return (cell, tall, Matrix4x4.CreateFromQuaternion(Quaternion.CreateFromYawPitchRoll((float)Math.Round(turn, 4), tip, tip * .4f)) * Matrix4x4.CreateTranslation(x, Upland.High - Shelf + tall * .72f, Upland.Middle(x) + off), 1100 + (uint)n * 7);
        }
    }

    // ---- What breaks

    private sealed class Piece { public Vector3 At; public Mesh Top = null!, Side = null!; public float Wait; public Vector3 Spin, Drift; public bool Stays, Deep; public Matrix4x4 Lies = Matrix4x4.Identity; }
    /// <summary>The top of the bridge. It sags a little, which is the only sign.</summary>
    public static float Crown(Vector2 p) { float middle = Upland.Middle(p.X), half = Upland.Half(p.X), u = MathF.Min(1, MathF.Abs(p.Y - middle) / half); return float.Lerp(Upland.Snow(p.X, middle - half), Upland.Snow(p.X, middle + half), Math.Clamp((p.Y - middle) / half * .5f + .5f, 0, 1)) + .045f - .24f * (1 - u * u * u); }
    private static List<Vector2[]> Cells(Vector2[] outline, Vector2[] seeds)
    {
        var cells = new List<Vector2[]>(); foreach (var own in seeds) { var cell = outline.ToList(); foreach (var other in seeds) { if (other == own) continue; var n = other - own; float w = Vector2.Dot(n, (own + other) / 2); var next = new List<Vector2>(); for (int i = 0; i < cell.Count; i++) { var a = cell[i]; var b = cell[(i + 1) % cell.Count]; float da = Vector2.Dot(n, a) - w, db = Vector2.Dot(n, b) - w; if (da <= 0) next.Add(a); if (da < 0 != db < 0) next.Add(a + (b - a) * (da / (da - db))); } cell = next; if (cell.Count < 3) break; } if (cell.Count >= 3) cells.Add([.. cell]); } return cells;
    }
    private static Vector2[] Outline(float x0, float x1, Func<float, float> z0, Func<float, float> z1, uint seed, float wild = 1)
    {
        var list = new List<Vector2>(); const float step = .28f; float R(float t) => .22f * wild * SeededNoise.Fractal(new Vector2(t * 1.3f, seed), 3, seed); for (float x = x0; x < x1; x += step) list.Add(new(x, z1(x) + R(x))); for (float z = z1(x1); z > z0(x1); z -= step) list.Add(new(x1 + 1.6f * R(z + 31), z)); for (float x = x1; x > x0; x -= step) list.Add(new(x, z0(x) + R(x + 57))); for (float z = z0(x0); z < z1(x0); z += step) list.Add(new(x0 + 1.6f * R(z + 93), z)); return [.. list];
    }
    // One piece: snow on its top, broken ice at its sides and below.
    private static Piece Make(Vector2[] cell, Func<Vector2, float> top, Func<Vector2, float> thick, uint seed, float old, float dark = 0)
    {
        var middle = Vector2.Zero; float area = 0; for (int i = 0; i < cell.Length; i++) { middle += cell[i] / cell.Length; var a = cell[i]; var b = cell[(i + 1) % cell.Length]; area += a.X * b.Y - b.X * a.Y; } if (area > 0) Array.Reverse(cell);
        var along = new float[cell.Length + 1]; for (int i = 0; i < cell.Length; i++) along[i + 1] = along[i] + Vector2.Distance(cell[i], cell[(i + 1) % cell.Length]); float round = along[^1]; 
        // Every corner is a point of the mesh, or a sliver of daylight would show between two pieces.
        float fine = MathF.Max(dark > 0 && round < 9 ? .07f : .13f, round / 110); var ring = new List<Vector2>(); for (int i = 0; i < cell.Length; i++) { int cuts = Math.Max(1, (int)MathF.Round((along[i + 1] - along[i]) / fine)); for (int k = 0; k < cuts; k++) ring.Add(Vector2.Lerp(cell[i], cell[(i + 1) % cell.Length], k / (float)cuts)); } Vector2 Edge(float u) => ring[(int)MathF.Round(u * ring.Count) % ring.Count];
        var at = new Vector3(middle.X, top(middle), middle.Y); int around = ring.Count; var white = new Shape(); var broken = new Shape();
        white.Sheet((u, v) => { var p = Vector2.Lerp(Edge(u), middle, v); return new(p.X - at.X, top(p) - at.Y, p.Y - at.Z); }, around, dark > 0 ? 12 : 7, (u, v) => { var p = Vector2.Lerp(Edge(u), middle, v); return dark > 0 ? p + new Vector2(0, 560) : p; }, (u, v) => { if (dark == 0) return new(1, .45f, 0, 1); var p = Vector2.Lerp(Edge(u), middle, v); float off = MathF.Abs(p.Y - Upland.Middle(p.X)); return new(.62f + .5f * FloeShape.Murk(p * .9f, 3, 899), .55f, dark, round < 9 ? .9f : 1 - .55f * Smooth(1.6f, 3.4f, off)); });
        broken.Sheet((u, v) => { var e = Edge(u); float down = 1 - v, deep = thick(e) * down; var q = new Vector3(e.X, -deep, e.Y); float eat = (.10f + .30f * down) * FloeShape.Murk(q * 1.9f, 3, seed + 5) * Smooth(0, .25f, down) + .35f * down * down; var p = Vector2.Lerp(e, middle, MathF.Min(.8f, eat / MathF.Max(.4f, Vector2.Distance(e, middle)))); return new(p.X - at.X, top(e) - deep - (dark > 0 && round > 9 ? .02f : 0) - at.Y, p.Y - at.Z); }, around, 9, (u, v) => new(u * round + seed % 53, 30 + v * 2.2f), (_, v) => new(.85f * Smooth(.55f, .95f, v), old + .25f * (1 - v), dark, .55f + .45f * v));
        broken.Sheet((u, v) => { var e = Edge(u); float eat = .40f * FloeShape.Murk(new Vector3(e.X, -thick(e), e.Y) * 1.9f, 3, seed + 5) + .35f; var rim = Vector2.Lerp(e, middle, MathF.Min(.8f, eat / MathF.Max(.4f, Vector2.Distance(e, middle)))); var p = Vector2.Lerp(middle, rim, v); float deep = float.Lerp(thick(middle) * 1.12f, thick(e), v * v) + (1 - v) * .3f * (FloeShape.Murk(p * 1.7f, 3, seed) - .5f); return new(p.X - at.X, (v > .99f ? top(e) : top(p)) - deep - at.Y, p.Y - at.Z); }, around, 6, (u, v) => { var p = Vector2.Lerp(middle, Edge(u), v); return p + new Vector2(0, 560); }, (_, _) => new(.12f, old + .3f, dark, .6f));
        float H(int k) => SeededNoise.At((int)(seed % 9973), k, 0, 851); return new() { At = at, Deep = dark > 0, Top = white.Build(dark > 0 ? Looks.Cliff : MantisProject.Snow.Ground).Drawn(), Side = broken.Build(Looks.Cliff).Drawn(), Wait = .75f * H(1), Spin = new(1.6f * H(2) - .8f, H(3) - .5f, 1.6f * H(4) - .8f), Drift = new(.6f * H(5) - .3f, 0, .6f * H(6) - .3f) };
    }

    private void Puff(World world, ParticleEffect effect, Vector3 at) => _puffs.Add((effect, at, world.Tick));
    /// <summary>The bridge gives way. It begins under the first dog and runs back to the south.</summary>
    public void Break(World world)
    {
        if (Broke >= 0) return; Broke = world.Tick; _level.Rigid.SetEnabled(_over, false); var at = new Vector3(30, Upland.High, Upland.Bridge.Y); world.Say("collapse", at, -Vector3.UnitY, 1.5f, "bridge"); world.Say("crack", at, Vector3.UnitY, 1.6f, "bridge", "ice"); for (int i = -1; i <= 1; i++) Puff(world, Powder, at + new Vector3(i * 2.4f, -1, i * .8f));
    }
    /// <summary>It gave way before this beat began.</summary>
    public void Open() { if (Broke >= 0) return; Broke = -999; _level.Rigid.SetEnabled(_over, false); }
    /// <summary>Snow that comes down the wall.</summary>
    public void Spill(World world, Vector3 at) { Puff(world, Powder with { Bursts = [new(0, 16)] }, at); world.Say("snowfall", at, -Vector3.UnitY, .8f, "wall"); }
    /// <summary>One part of the thin tongue falls, the outermost first.</summary>
    public bool Thin(World world, int part)
    {
        if (part is < 0 or > 2 || _thinFell[part] >= 0) return false; for (int i = 2; i >= part; i--) if (_thinFell[i] < 0) { _thinFell[i] = world.Tick; _level.Rigid.SetEnabled(_tongue[i], false); Puff(world, Powder, OnShelf(Tongue + (i + .5f) * (End - Tongue) / 3, 0)); } world.Say("collapse", OnShelf(Tongue + (part + .5f) * (End - Tongue) / 3, 0), -Vector3.UnitY, .8f, "tongue"); return true;
    }
    /// <summary>The old bridge has nothing to rest on any more.</summary>
    public void Give(World world) { if (_gave >= 0) return; Thin(world, 0); _gave = world.Tick; foreach (int id in (int[])[.. _shelf, .. _fallen]) _level.Rigid.SetEnabled(id, false); var at = OnShelf(37, 0); world.Say("collapse", at, -Vector3.UnitY, 1.6f, "shelf"); for (int i = -1; i <= 1; i++) Puff(world, Powder, at + new Vector3(i * 2.6f, 0, 0)); }
    public bool Given => _gave >= 0;

    public override void Tick(World world) { _was = Gap; (_wasLine, _line) = (_line, Line); if (Gap < Want) { Gap = MathF.Min(Want, Gap + .32f * World.Dt); if (world.Tick % 16 == 0) world.Say("rumble", new(world.Hero.Feet.X, Upland.High - 20, Upland.Bridge.Y - 3), Vector3.UnitY, 1.2f, "ice"); } if (world.Hero.Feet.Y < Upland.High - 4 && world.Tick % 170 == 20) { float x = world.Hero.Feet.X + 7 * SeededNoise.At(world.Tick, 3, 0, 869) - 2.5f; Puff(world, Sift, new(x, Upland.High - 6, Upland.Middle(x) + (SeededNoise.At(world.Tick, 4, 0, 869) > .5f ? 1.7f : -1.7f))); if (world.Tick % 510 == 20) world.Say("snowfall", new(x, Upland.High - 6, Upland.Bridge.Y), -Vector3.UnitY, .3f, "wall"); }
        if (_puffs.Count > 24) _puffs.RemoveRange(0, 8); }

    // ---- The picture

    public override IEnumerable<float> Load(World world)
    {
        foreach (float done in Looks.Prepare()) yield return .3f * done; if (_south.Count == 0)
        {
            var ds = new List<float>(); for (float d = .35f; d < Deep; d += d < 17 ? .24f : .24f + (d - 17) * .06f) ds.Add(d); ds.Add(Deep); float[] far = [-118, -60, 0, 64, 124, 184], deep = [.. ds], coarse = [.. ds.Where((_, i) => i % 4 == 0)];
            for (int side = 0; side < 2; side++)
            {
                var list = side == 0 ? _south : _north; for (float x = 8; x < 56; x += 8) { list.Add(Wall(side == 0, Range(x, x + 8, .2f), deep)); yield return .3f + .2f * side + .2f * (x - 8) / 48; } for (int i = 0; i + 1 < far.Length; i++) { float a = i == 2 ? 0 : far[i], b = i == 2 ? 8 : i == 3 ? far[4] : far[i + 1]; if (i == 3) a = 56; if (i == 4) (a, b) = (124, 184); list.Add(Wall(side == 0, Range(a, b, 1), coarse)); yield return .5f + .2f * side; }
                for (float x = 24; x < 48; x += 6) { _caps.Add(Top(side == 0, Range(x, x + 6, .1f), Range(0, 5.9f, .1f))); yield return .72f; } _caps.Add(Top(side == 0, Range(-118, 24, 1), Coarse)); _caps.Add(Top(side == 0, Range(48, 184, 1), Coarse)); yield return .75f;
            }
        }
        // Where the walls come together nobody can see a floor, only the dark.
        if (_south.Count > 0 && _dark == null) { var xs = Range(-118, 184, 2); var at = new Vector3[xs.Length * 2]; var tone = new Vector4[at.Length]; for (int i = 0; i < xs.Length; i++) for (int j = 0; j < 2; j++) { at[i * 2 + j] = new(xs[i], Upland.High - Deep + 2, Upland.Middle(xs[i]) + (j * 2 - 1) * (Upland.Half(xs[i]) + 1.6f)); tone[i * 2 + j] = new(0, 1, 1, 0); } _south.Add(_dark = Mesh(at, tone, xs.Length, 2, true, Looks.Cliff)); }
        if (_bridge.Count == 0)
        {
            float Edge(float x, int s) => Upland.Middle(x) + s * (Upland.Half(x) + .45f); var outline = Outline(West, East, x => Edge(x, -1), x => Edge(x, 1), 860); var seeds = new Vector2[17]; for (int i = 0; i < 17; i++) { int a = i % 4, b = i / 4; seeds[i] = new(West + (East - West) * (a + .15f + .7f * SeededNoise.At(i, 1, 0, 861)) / 4, Upland.Bridge.Y - 3.8f + 7.6f * (b + .15f + .7f * SeededNoise.At(i, 2, 0, 861)) / 4.25f); }
            uint n = 870; foreach (var cell in Cells(outline, seeds)) { var piece = Make(cell, Crown, p => .42f + 1.35f * MathF.Pow(MathF.Min(1, MathF.Abs(p.Y - Upland.Middle(p.X)) / Upland.Half(p.X)), 2.4f), n++, .18f); piece.Wait = .28f * MathF.Max(0, piece.At.Z - (Upland.Bridge.Y - 2.4f)) * .55f + .2f * piece.Wait; float edge = MathF.Abs(piece.At.Z - Upland.Bridge.Y); piece.Stays = edge > 2.7f && MathF.Abs(piece.At.X - 30) > 2.4f; _bridge.Add(piece); yield return .8f; }
        }
        if (_old.Count == 0)
        {
            float top = Upland.High - Shelf; float Lies(Vector2 p) { float off = p.Y - Upland.Middle(p.X), bank = Smooth(1.9f, 3.3f, off + .5f * SeededNoise.Fractal(p * .8f, 2, 866)) + Smooth(-1.9f, -3.3f, off + .5f * SeededNoise.Fractal(p * .8f, 2, 867)); return top + .03f + .05f * SeededNoise.Fractal(p * .7f, 3, 862) + .55f * bank * bank * (1 - .8f * Climbed(p.X) * (off > 0 ? 1 : 0)); } var outline = Outline(33.3f, Tongue, x => Upland.Middle(x) - 4.2f, x => Upland.Middle(x) + 4, 863, 3); Vector2[] seeds = [new(34.4f, -522), new(35.6f, -518.4f), new(37.4f, -521.2f), new(38.6f, -518.2f), new(39.9f, -520.9f), new(40.6f, -518.6f)]; uint n = 890; foreach (var cell in Cells(outline, seeds)) { _old.Add(Make(cell, Lies, p => 1.5f + 1.3f * FloeShape.Murk(p * .45f, 2, 864), n++, .42f, .20f)); yield return .92f; }
            float part = (End - Tongue) / 3; outline = Outline(Tongue - .1f, End, x => Upland.Middle(x) - Narrow(x), x => Upland.Middle(x) + Narrow(x), 865, 1.5f); foreach (var cell in Cells(outline, [new(Tongue + part * .5f, -520), new(Tongue + part * 1.5f, -520), new(Tongue + part * 2.5f, -520)])) { _thin.Add(Make(cell, p => Lies(p) - .035f * Smooth(.5f, 0, p.X - Tongue + .1f), _ => .34f, n++, .3f, .16f)); yield return .96f; }
            var north = new float[201]; for (int i = 0; i <= 200; i++) north[i] = Skin(false, 32 + i * .04f, .5f).At.Z; yield return .96f; float North(float x) { float t = Math.Clamp((x - 32) / .04f, 0, 199.9f); int i = (int)t; return float.Lerp(north[i], north[i + 1], t - i); } outline = Outline(32.9f, 38.6f, x => North(x) - .6f, x => North(x) + 1.0f + .35f * SeededNoise.Gradient(x * .9f, 891), 892, .6f); foreach (var cell in Cells(outline, [new(33.6f, -523), new(35.4f, -522.6f), new(37.5f, -523)])) { _eaves.Add(Make(cell, p => Upland.Snow(p.X, p.Y) + .06f - .22f * Smooth(North(p.X), North(p.X) + 1.2f, p.Y), p => .95f - .4f * Smooth(North(p.X), North(p.X) + 1.2f, p.Y), n++, .2f)); yield return .97f; }
            float face = Lip(WallX).Z + .15f; outline = Outline(WallX - 2.2f, WallX + .38f, _ => face - .72f, _ => face + .5f, 893, .5f); _ledge.Add(Make(outline, p => Upland.High - Shelf + Hangs + .72f + .06f * SeededNoise.Fractal(p * 1.3f, 2, 894) + .16f * Smooth(face - .6f, face, p.Y), p => .30f + .42f * Smooth(face - .7f, face, p.Y), 895, .42f, .06f));
            foreach (var (cell, tall, pose, seed) in Rubble()) { var piece = Make(cell, p => .03f * SeededNoise.Fractal(p * 2.1f, 3, seed), _ => tall, seed, .46f, .17f); piece.Lies = Matrix4x4.CreateTranslation(piece.At) * pose; piece.At = default; _rubble.Add(piece); yield return .98f; }
        }
        yield return 1;
    }
    private static Mesh Wall(bool south, float[] xs, float[] ds)
    {
        // The upper rows go round the edge, where the snow of the land takes over.
        const int bend = 5; int tall = ds.Length + bend; float s = south ? 1 : -1; var at = new Vector3[xs.Length * tall]; var tone = new Vector4[at.Length]; Parallel.For(0, xs.Length, i => { for (int j = 0; j < ds.Length; j++) (at[i * tall + j + bend], tone[i * tall + j + bend]) = Skin(south, xs[i], ds[j]); for (int j = 0; j < bend; j++) { var (sn, c) = SinCos((bend - j) / (float)bend * 1.25); at[i * tall + j] = at[i * tall + bend] + new Vector3(0, .35f * sn, s * .35f * (1 - c)); tone[i * tall + j] = new(1, 0, 0, 1); } }); return Mesh(at, tone, xs.Length, tall, !south, Looks.Cliff);
    }
    private static Mesh Top(bool south, float[] xs, float[] back)
    {
        var (points, _) = Cap(south, xs, false, back); int tall = points.Length / xs.Length; return Mesh(points, [.. points.Select(p => { float ice = 0; if (south && p.X is > 24 and < 46) ice = 1 - Loose(p.X, p.Z); return Vector4.Lerp(new(1, .45f, 0, 1), new(.10f, 1, 1, 1), ice); })], xs.Length, tall, south, MantisProject.Snow.Ground);
    }
    private static Mesh Mesh(Vector3[] at, Vector4[] tone, int wide, int tall, bool turn, ShaderMaterial look)
    {
        var points = new Vertex[at.Length]; Parallel.For(0, wide, i => { for (int j = 0; j < tall; j++) { var du = at[Math.Min(wide - 1, i + 1) * tall + j] - at[Math.Max(0, i - 1) * tall + j]; var dv = at[i * tall + Math.Min(tall - 1, j + 1)] - at[i * tall + Math.Max(0, j - 1)]; var n = Vector3.Normalize(Vector3.Cross(du, dv)); int k = i * tall + j; points[k] = new(at[k], turn ? -n : n, tone[k], new(at[k].X, at[k].Y)); } }); return new Mantis.Rendering.Mesh(points, [.. Weave(wide, tall, turn).Select(c => (uint)c)]) { Shading = look }.Drawn();
    }

    // Fine snow that sifts down from the edge and glitters where the day reaches it.
    private static readonly ParticleEffect Sift = new() { Capacity = 260, Bursts = [new(0, 60), new(.4f, 70), new(.9f, 60), new(1.5f, 40)], Lifetime = new(3, 6), Shape = ParticleShape.Sphere, ShapeSize = new(.7f), Direction = -Vector3.UnitY, Spread = .5f, Speed = new(.2f, 1.1f), Gravity = new(0, -1.1f, 0), Drag = .7f, Size = new(.008f, .028f), Opacity = new(0, .9f, .7f, 0), StartColor = new(.86f, .90f, .96f), EndColor = new(.86f, .90f, .96f), Look = ParticleLook.Lit };
    private const float Daylight = 165;
    private static readonly ParticleEffect Powder = new() { Capacity = 90, Bursts = [new(0, 34), new(.25f, 20), new(.6f, 14)], Lifetime = new(1.6f, 4.5f), Shape = ParticleShape.Sphere, ShapeSize = new(1.5f), Direction = Vector3.UnitY, Spread = 1, Speed = new(.6f, 3.4f), Gravity = new(0, -.5f, 0), Drag = 1.4f, Size = new(.7f, 2.0f), SizeCurve = new(.5f, 1.1f, 1.9f, 2.6f), Opacity = new(.0f, .5f, .22f, 0), StartColor = new(.80f, .84f, .90f), EndColor = new(.80f, .84f, .90f), Look = ParticleLook.Lit, SoftDistance = .8f };
    private static readonly Instance[] Still = [new(Matrix4x4.Identity, Vector4.One)];
    public override void Draw(Scene scene, World world, in Sight sight)
    {
        if (_south.Count == 0 || Vector2.Distance(new(sight.Eye.X, sight.Eye.Z), Upland.Bridge) > 420) return; float now = world.Tick - 1 + sight.Blend, gap = float.Lerp(_was, Gap, sight.Blend); foreach (var wall in _south) scene.Batches.Add(new(wall, Still) { StaticTransforms = true, Id = "chasm" });
        Instance[] gone = [new(Matrix4x4.CreateTranslation(0, 0, -gap), Vector4.One)]; foreach (var wall in _north) scene.Batches.Add(new(wall, gone) { Id = "chasm" }); for (int i = 0; i < _caps.Count; i++) scene.Batches.Add(new(_caps[i], i * 2 < _caps.Count ? Still : gone) { Id = "chasm_rim" });
        foreach (var list in (List<Piece>[])[_bridge, _old, _thin, _rubble, _eaves, _ledge]) for (int i = 0; i < list.Count; i++)
        {
            var piece = list[i]; int fell = list == _eaves ? _shed : list == _ledge ? -1 : list == _bridge ? Broke : list == _old || list == _rubble ? _gave : _thinFell[i]; if (list == _rubble && (Broke == -1 || now - Broke < 105)) break; bool falls = list == _bridge ? Broke != -1 : fell >= 0;
            var pose = piece.Lies * Matrix4x4.CreateTranslation(piece.At); if (falls && !piece.Stays) { float t = (now - fell) / 60 - piece.Wait; if (t > 4.5f) continue; if (t < 0) pose.M42 -= .05f * MathF.Max(0, 1 + t * 3); else { float tip = MathF.Min(t, 2) + .25f * t; pose = piece.Lies * Matrix4x4.CreateFromYawPitchRoll(piece.Spin.Y * tip, piece.Spin.X * tip, piece.Spin.Z * tip) * Matrix4x4.CreateTranslation(piece.At + piece.Drift * t - new Vector3(0, .05f + 4.9f * t * t, 0)); } }
            Instance[] one = [new(pose, new(0, 0, 0, 1))]; scene.Batches.Add(new(piece.Top, [new(pose, piece.Deep ? new(0, 0, 0, 1) : Vector4.One)]) { Id = "chasm_snow" }); scene.Batches.Add(new(piece.Side, one) { Id = "chasm_piece" });
        }
        // Down there the day is a strip far above. It gives everybody a soft shadow under the feet.
        float under = Smooth(3, 11, Upland.High - sight.Eye.Y); if (under > 0) { float x = Math.Clamp(sight.Eye.X + 2.6f, 35, 43.5f); sight.Lights.Add(LocalLight.Point(new(x, Upland.High - 5.2f, Upland.Middle(x) + .4f), new Vector3(.62f, .82f, 1) * (Daylight * under), 19) with { Shadows = true, Specular = .5f }); }
        if (Line is { } end) { if (_wasLine is { } from && _line is { } to && Vector3.Distance(from, to) < 1) end = Vector3.Lerp(from, to, sight.Blend); var knot = Lip(Over) + new Vector3(0, 0, -.12f); // As long as nobody is on it, it swings in the draught of the crack, and the loop at its end turns.
            var line = new List<Vector3> { Upland.Way(Over - .3f, knot.Z + 3), knot + new Vector3(-.02f, .05f, .25f), knot + new Vector3(0, .01f, 0) }; if (!Swings) line.Add(end); else { float clock = sight.Seconds; Vector3 Hang(float t) => Vector3.Lerp(knot, end, t) + new Vector3(.62f * t * MathF.Sin(clock * 1.05f - 1.1f * t) + .10f * t * MathF.Sin(clock * 2.7f - 4 * t), .05f * t * t, .16f * t * (MathF.Sin(clock * .8f + 1 - t) - .6f)); for (int i = 1; i <= 14; i++) line.Add(Hang(i / 14f)); var low = line[^1]; float spin = .9f * MathF.Sin(clock * .6f); for (int i = 1; i <= 12; i++) { var (sin, cos) = MathF.SinCos(i * MathF.Tau / 12); line.Add(low + new Vector3(sin * .15f * MathF.Cos(spin), (cos - 1) * .20f, sin * .15f * MathF.Sin(spin))); } }
            Cord.Draw(scene, line, .0105f, end.Y); }
        for (int i = _puffs.Count - 1; i >= 0; i--) { var (effect, at, tick) = _puffs[i]; float age = now - tick; if (age < 0) continue; if (age < 200) _dust.Add(new(effect, (uint)(tick + at.X * 7), at, sight.Seconds - age / 60)); _puffs.RemoveAt(i); } foreach (var dust in _dust) { dust.Advance(sight.Seconds); dust.Draw(scene); } float seconds = sight.Seconds; _dust.RemoveAll(d => d.Finished(seconds));
    }
}
