using System.Collections.Concurrent;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.Intrinsics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>An opening in a wall in metres along it and up. An arched one is round or pointed above <paramref name="Spring"/>.</summary>
/// <param name="Radius">Set for a pointed arch of two true arcs of that radius.</param>
internal readonly record struct Gap(float From, float To, float Bottom, float Top, float Spring = 1e9f, bool Pointed = true, float Radius = 0)
{
    /// <summary>Where the opening begins and ends at a height, or an empty span.</summary>
    public (float From, float To) At(float height)
    {
        if (height < Bottom || height > Top) return (0, 0);
        float middle = (From + To) / 2, half = (To - From) / 2; if (height <= Spring) return (From, To);
        float t = (height - Spring) / (Top - Spring), wide = Radius > 0 ? Max(0, Sqrt(Max(0, Radius * Radius - (height - Spring) * (height - Spring))) - (Radius - half)) : Pointed ? half * (1 - Pow(t, 1.75f)) : half * Sqrt(Max(0, 1 - t * t));
        return (middle - wide, middle + wide);
    }
}

/// <summary>
/// Lays stone on stone. Walls are faces of single stones in courses, everything else is hewn blocks. All of it is sorted into cells
/// with three levels of detail, and light that the sky sends into corners is measured once against the solids.
/// Call <see cref="Finish"/> when the building is done and <see cref="AppendTo"/> in every picture.
/// </summary>
internal sealed class Masonry
{
    // A stone in a wall: 36 cm tall in the kit, stretched by at most a sixth to fit its course.
    private const float Tall = .36f; private static readonly float[] Lengths = [.40f, .55f, .74f, .98f];
    private const int Variants = 4, Kinds = 4 * Variants * 2;
    private static readonly Lazy<Shape[][]> Kit = new(() => [.. Enumerable.Range(0, Kinds).AsParallel().AsOrdered().Select(k => Enumerable.Range(0, 3).Select(level =>
    {
        var shape = new Shape(); shape.WallStone(Lengths[k / 2 / Variants], Tall, (uint)(k * 977 + 5), level, (k & 1) * .034f); return shape;
    }).ToArray())]);

    private sealed class Cell
    {
        public readonly List<Instance>[] Stones = new List<Instance>[Kinds];
        public readonly Dictionary<ShaderMaterial, Shape[]> Blocks = [];
    }
    private readonly record struct Setting(int Kind, Matrix4x4 Place, Vector3 At, Vector3 Normal, float Number, float Wet, float Sky, ShaderMaterial Look);
    private readonly Dictionary<(int, int, int, ShaderMaterial), Cell> _cells = [];
    private readonly List<Setting> _settings = [];
    private readonly List<(ShaderMaterial Look, Vector3 At, Action<Shape, int> Build, int Part)> _works = [];
    private readonly Shape _core = new(); private readonly ShaderMaterial _look; private readonly ResidentScene _near = new(), _solid = new() { Occluder = true }; private readonly ResidentScene[] _parts = [new(), new()];
    private readonly float _cell;
    public Exposure? Light { get; set; }
    /// <summary>Whether the freely built parts that follow can be seen from the floor of the chapel.</summary>
    public bool Seen { get; set; }
    public int StoneCount => _settings.Count;
    public int Triangles { get; private set; }
    /// <summary>Size of the freely built parts in memory.</summary>
    public long Bytes { get; private set; }

    public Masonry(ShaderMaterial look, float cell = 10) => (_look, _cell) = (look, cell);

    // ---------------------------------------------------------------- courses

    private static readonly float[] Joints = MakeJoints(); private const int Below = 420;
    private static float[] MakeJoints()
    {
        // Courses run at the same height through the whole castle, so that they meet at every corner.
        var up = new float[900]; for (int i = Below + 1; i < up.Length; i++) up[i] = up[i - 1] + .27f + .19f * new Dice(i, 7).Next(); for (int i = Below - 1; i >= 0; i--) up[i] = up[i + 1] - .27f - .19f * new Dice(i, 7).Next(); return up;
    }
    /// <summary>The height of joint number k. Joint 0 lies at the height of the ward.</summary>
    public static float Joint(int k) => Joints[Math.Clamp(k + Below, 0, Joints.Length - 1)];
    public static int CourseAt(float height) { int i = Array.BinarySearch(Joints, height); return (i >= 0 ? i : ~i - 1) - Below; }

    /// <summary>How a wall is laid.</summary>
    /// <param name="Boss">Share of rough bosses at a height.</param>
    /// <param name="Loss">How likely a stone is missing at a point.</param>
    /// <param name="Wet">Damp from 0 to 1 at a point.</param>
    /// <param name="Scale">Two or three lays larger stones, for walls that are only seen from afar.</param>
    /// <param name="Age">Share of the usual decay: bulges, sagging courses, and patches where the dressed face has fallen from the rubble behind.</param>
    public sealed record Way(int Seed = 1, Func<Vector3, float>? Boss = null, Func<Vector3, float>? Loss = null, Func<Vector3, float>? Wet = null, float Sky = 1, ShaderMaterial? Look = null, int Scale = 1, float Age = 1);

    // An old wall leans out here and there and its courses sag. The solids stay flat, so this keeps within a hand's breadth.
    private static float Bulge(Vector3 p) => .018f + .022f * Relief.Noise(p * .23f, 41) + .008f * Relief.Noise(p * .8f, 42);
    private static float Sag(Vector3 p) => .020f * Relief.Noise(new(p.X * .17f, p.Y * .11f, p.Z * .17f), 43);
    // Where the face has come off: about 1 in patches a stride wide, 0 elsewhere.
    private static float Bare(Vector3 p, int seed) => Relief.Smooth(.42f, .56f, Relief.Cloud(p * new Vector3(.42f, .36f, .42f) + new Vector3(seed * 3.7f, 0, 0), 2, 44));

    /// <summary>
    /// A wall face from <paramref name="foot"/> along a path. <paramref name="path"/> gives the place and the outward normal for a distance
    /// along the wall, at height zero. The face reaches from one height to another, both in world metres.
    /// </summary>
    public void Face(float length, float bottom, float top, Func<float, (Vector3 At, Vector3 Out)> path, Way way, params ReadOnlySpan<Gap> gaps)
    {
        List<float> before = [], now = []; List<(float, float)> runs = [];
        int big = way.Scale; for (int k = CourseAt(bottom + .001f); Joint(k) < top - .001f; k += big)
        {
            float low = Max(bottom, Joint(k)), high = Min(top, Joint(k + big)), tall = high - low, middle = (low + high) / 2; if (tall < .07f) continue;
            var dice = new Dice(way.Seed, k, 91); (before, now) = (now, before); now.Clear();
            runs.Clear(); runs.Add((0, length));
            foreach (var gap in gaps)
            {
                var (a, b) = gap.At(middle); if (b - a < .02f) continue;
                for (int r = runs.Count - 1; r >= 0; r--) { var (c, d) = runs[r]; if (b <= c || a >= d) continue; runs.RemoveAt(r); if (d - b > .05f) runs.Insert(r, (b, d)); if (a - c > .05f) runs.Insert(r, (c, a)); }
            }
            foreach (var (start, end) in runs)
            {
                float u = start;
                while (u < end - .02f)
                {
                    float left = end - u, wide = left;
                    if (left > 1.05f * big)
                        for (int attempt = 0; attempt < 5; attempt++)
                        {
                            wide = Lengths[dice.Pick(4)] * big * dice.Range(.9f, 1.12f) * Math.Clamp(tall / Tall / big, .75f, 1.1f); if (left - wide < .32f * big) wide = left * .5f;
                            float joint = u + wide; bool clear = true; foreach (float j in before) if (Abs(j - joint) < .09f) clear = false; if (clear) break;
                        }
                    else if (left > .8f * big && dice.Chance(.6f)) wide = left * dice.Range(.42f, .58f);
                    var (at, n) = path(u + wide / 2); at.Y = middle; now.Add(u + wide); u += wide;
                    if (way.Loss != null && dice.Next() < way.Loss(at)) continue;
                    bool old = way.Age > 0 && big == 1 && way.Look == null; float deep = 0;
                    if (old)
                    {
                        float mid = u - wide / 2, clear = Min(Min(mid, length - mid), Min(at.Y - bottom, top - at.Y)); foreach (var gap in gaps) if (at.Y > gap.Bottom - .8f && at.Y < gap.Top + .8f) clear = Min(clear, Max(gap.From - mid, mid - gap.To));
                        bool bare = clear > .8f && dice.Next() < way.Age * Bare(at, way.Seed); deep = way.Age * Bulge(at); at.Y += way.Age * Sag(at);
                        if (bare)
                        {
                            // The field stones that fill the wall, bedded in mortar and set back.
                            int count = Math.Max(1, (int)MathF.Round(wide / .27f)); for (int k2 = 0; k2 < count; k2++)
                            {
                                float each = wide / count; var (q, o) = path(u - wide + (k2 + .5f) * each); q.Y = at.Y + dice.Swing(.02f);
                                Set((dice.Chance(.7f) ? 0 : Variants) + dice.Pick(Variants), dice.Chance(.55f), q, o, each * 1.12f, tall * dice.Range(.98f, 1.12f), deep - .078f + dice.Swing(.012f), dice.Swing(.30f), StoneLook.Rubble);
                            }
                            continue;
                        }
                        // Now and then two flat stones make up one course.
                        if (wide < .62f && tall > .3f && dice.Chance(.12f)) { float cut = tall * dice.Range(.4f, .6f), middleY = at.Y; foreach (bool upper in (bool[])[false, true]) { at.Y = middleY + (upper ? cut / 2 : (cut - tall) / 2); Set((wide > .47f ? Variants : 0) + dice.Pick(Variants), false, at, n, wide, upper ? tall - cut : cut, deep + dice.Swing(.008f), dice.Chance(.5f) ? PI : 0, null); } continue; }
                    }
                    bool boss = way.Boss != null && dice.Next() < way.Boss(at); int size = 0; for (int i = 1; i < 4; i++) if (Abs(Lengths[i] * big - wide) < Abs(Lengths[size] * big - wide)) size = i;
                    Set(size * Variants + dice.Pick(Variants), boss, at, n, wide, tall, deep + dice.Swing(.007f) - (dice.Chance(.04f) ? .02f : 0), (dice.Chance(.5f) ? PI : 0) + dice.Swing(.006f), null);

                    void Set(int shape, bool rough, Vector3 at, Vector3 n, float wide, float tall, float proud, float turn, ShaderMaterial? look)
                    {
                        var up = Vector3.UnitY; var along = Vector3.Cross(up, n); var spin = Matrix4x4.CreateScale(wide / Lengths[shape / Variants], tall / Tall, 1) * Matrix4x4.CreateRotationZ(turn) * Matrix4x4.CreateTranslation(0, 0, proud);
                        var stand = new Matrix4x4(along.X, along.Y, along.Z, 0, up.X, up.Y, up.Z, 0, n.X, n.Y, n.Z, 0, at.X, at.Y, at.Z, 1);
                        _settings.Add(new(shape * 2 + (rough ? 1 : 0), spin * stand, at, n, dice.Next(), way.Wet?.Invoke(at) ?? 0, way.Sky, look ?? way.Look ?? _look));
                    }
                }
            }
        }
    }

    /// <summary>A straight wall face between two points on the ground plan. Its outside is on the right-hand side of the way from a to b, seen from above.</summary>
    public void Wall(Vector2 a, Vector2 b, float bottom, float top, Way way, params ReadOnlySpan<Gap> gaps)
    {
        var d = b - a; float length = d.Length(); d /= length; var n = new Vector3(-d.Y, 0, d.X);
        Face(length, bottom, top, u => (new(a.X + d.X * u, 0, a.Y + d.Y * u), n), way, gaps);
    }

    /// <summary>A round tower's face from one angle to another. Angle zero looks along +Z and grows toward +X. The radius may change with height.</summary>
    public void Round(Vector3 centre, Func<float, float> radius, float from, float to, float bottom, float top, Way way, params ReadOnlySpan<Gap> gaps)
    {
        // Lay it in rings, because a tapering tower needs fewer stones higher up.
        for (int k = CourseAt(bottom + .001f); Joint(k) < top - .001f; k++)
        {
            float low = Max(bottom, Joint(k)), high = Min(top, Joint(k + 1)), r = radius((low + high) / 2); if (high - low < .07f) continue;
            var here = new List<Gap>(); foreach (var g in gaps) here.Add(g with { From = (g.From - from) * r, To = (g.To - from) * r });
            Face((to - from) * r, low, high, u => { float a = from + u / r; return (new(centre.X + Sin(a) * r, 0, centre.Z + Cos(a) * r), new(Sin(a), 0, Cos(a))); }, way with { Seed = way.Seed * 31 + k }, here.ToArray());
        }
    }

    // ---------------------------------------------------------------- blocks and freely built parts

    /// <summary>Anything that is not a wall: the builder runs once for each level of detail, 0 is the finest.</summary>
    public void Work(Vector3 at, Action<Shape, int> build, ShaderMaterial? look = null) => _works.Add((look ?? _look, at, build, Seen ? 1 : 0));

    /// <summary>One hewn block that stands on its own, turned by <paramref name="turn"/>.</summary>
    public void Block(Vector3 centre, Vector3 size, Quaternion turn, uint seed, float bevel = .02f, float rough = .008f, float chips = .3f, float sky = 1, ShaderMaterial? look = null, float open = 1)
    {
        float number = new Dice(seed).Next();
        Work(centre, (shape, level) => shape.Hew(size, p => centre + Vector3.Transform(p, turn), new(open, .5f, number, sky), seed, level, bevel, rough, chips), look);
    }
    public void Block(Vector3 low, Vector3 high, uint seed, float bevel = .02f, float rough = .008f, float chips = .3f, float sky = 1, ShaderMaterial? look = null, float open = 1) =>
        Block((low + high) / 2, high - low, Quaternion.Identity, seed, bevel, rough, chips, sky, look, open);

    /// <summary>
    /// The wedge stones of an arch. <paramref name="across"/> points along the span and <paramref name="axis"/> through the wall; the ring lies on top of
    /// <paramref name="half"/> metres of clear opening. A radius larger than that makes the arch pointed. Angles count from each springing up and are in radians.
    /// </summary>
    /// <param name="rows">Stones behind each other through the wall.</param>
    public void Arch(Vector3 centre, Vector3 across, Vector3 axis, float half, float ring, float deep, int rows, uint seed, float radius = 0, float stone = .42f, float fromLeft = 0, float fromRight = 0, float toLeft = 9, float toRight = 9, float sky = 1, ShaderMaterial? look = null, float bevel = .02f, float chips = .25f, Func<int, int, bool>? gone = null)
    {
        if (radius < half) radius = half; float peak = Acos((radius - half) / radius); int number = 0;
        foreach (int side in (int[])[-1, 1])
        {
            float from = side < 0 ? fromLeft : fromRight, to = Min(peak, side < 0 ? toLeft : toRight); int count = Math.Max(1, (int)MathF.Round((to - from) * radius / stone)); var middle = centre - across * side * (radius - half);
            for (int k = 0; k < count; k++) for (int r = 0; r < rows; r++)
            {
                number++; if (gone != null && gone(side * (k + 1), r)) continue; float a0 = from + (to - from) * k / count, a1 = from + (to - from) * (k + 1) / count, am = (a0 + a1) / 2, each = deep / rows; var dice = new Dice((int)seed, number); float proud = dice.Swing(.008f), slip = dice.Swing(.008f);
                var size = new Vector3((a1 - a0) * (radius + ring / 2) - .012f, ring - .01f, each - .012f); float zed = -deep / 2 + (r + .5f) * each + slip; var at = middle + across * side * Cos(am) * (radius + ring / 2) + new Vector3(0, Sin(am) * (radius + ring / 2), 0) + axis * zed; float tone = dice.Next();
                Vector3 Place(Vector3 p) { float a = am + p.X / (radius + ring / 2), far = radius + ring / 2 + p.Y + proud; return middle + across * side * Cos(a) * far + new Vector3(0, Sin(a) * far, 0) + axis * (zed + p.Z); }
                // Keep the winding right on both sides of the arch.
                bool mirror = Vector3.Dot(Vector3.Cross(across, Vector3.UnitY), axis) * side < 0 ? false : true; uint s = seed * 131 + (uint)number;
                Work(at, (shape, level) => shape.Hew(size, mirror ? p => Place(p with { X = -p.X, }) : Place, new(1, .5f, tone, sky), s, level, bevel, .007f, chips), look);
            }
        }
    }

    /// <summary>The dark inside of a wall behind its stones. It throws the wall's shadow and hides what lies behind.</summary>
    public void Core(Vector3 low, Vector3 high)
    {
        var c = new Skin(.12f, .5f, -1, 0).Color; Vector3 P(int x, int y, int z) => new(x == 0 ? low.X : high.X, y == 0 ? low.Y : high.Y, z == 0 ? low.Z : high.Z);
        _core.Face(P(0, 0, 1), P(1, 0, 1), P(1, 1, 1), P(0, 1, 1), c); _core.Face(P(1, 0, 0), P(0, 0, 0), P(0, 1, 0), P(1, 1, 0), c);
        _core.Face(P(1, 0, 1), P(1, 0, 0), P(1, 1, 0), P(1, 1, 1), c); _core.Face(P(0, 0, 0), P(0, 0, 1), P(0, 1, 1), P(0, 1, 0), c);
        _core.Face(P(0, 1, 1), P(1, 1, 1), P(1, 1, 0), P(0, 1, 0), c); _core.Face(P(0, 0, 0), P(1, 0, 0), P(1, 0, 1), P(0, 0, 1), c);
    }
    public void Core(Action<Shape> build) => build(_core);

    /// <summary>A round core that may taper.</summary>
    public void Drum(Vector3 centre, Func<float, float> radius, float bottom, float top, int sides = 32, float from = 0, float to = Tau)
    {
        var c = new Skin(.12f, .5f, -1, 0).Color; int rings = Math.Max(1, (int)((top - bottom) / 2.5f));
        Vector3 P(int j, float y) { float a = from + (to - from) * j / sides, r = radius(y); return new(centre.X + Sin(a) * r, y, centre.Z + Cos(a) * r); }
        for (int j = 0; j < sides; j++)
        {
            for (int k = 0; k < rings; k++) { float y0 = bottom + (top - bottom) * k / rings, y1 = bottom + (top - bottom) * (k + 1) / rings; _core.Face(P(j, y0), P(j + 1, y0), P(j + 1, y1), P(j, y1), c); }
            var m = new Vector3(centre.X, top, centre.Z); uint a = _core.Add(m, Vector3.UnitY, c), b = _core.Add(P(j, top), Vector3.UnitY, c), d = _core.Add(P(j + 1, top), Vector3.UnitY, c); _core.Triangle(a, b, d);
        }
    }

    // ---------------------------------------------------------------- finish and draw

    // How far the middle and the farthest level stray from the finest in metres, and how near one must stand to need the finest at all.
    private const float Middle = .007f, Rough = .036f; private static readonly float Close = OperatingSystem.IsBrowser() ? 4.5f : 9;
    /// <summary>Distance in metres from a point to the nearest place where the player can walk.</summary>
    public Func<Vector3, float>? Walked { get; init; }
    // There is much stone, and little wood and iron.
    private float Span(ShaderMaterial look) => look == _look || look == StoneLook.Sheltered ? _cell * 2 : _cell * 4;
    private static (int, int, int, ShaderMaterial) Key(Vector3 p, ShaderMaterial look, float cell) => ((int)Floor(p.X / cell), (int)Floor(p.Y / cell), (int)Floor(p.Z / cell), look);

    public void Finish()
    {
        var kit = Kit.Value; var light = Light; var settings = _settings;
        var order = Enumerable.Range(0, settings.Count).GroupBy(i => Key(settings[i].At, settings[i].Look, _cell)).ToArray(); foreach (var cell in order) _cells[cell.Key] = new();
        Parallel.ForEach(order, group =>
        {
            Vector3 low = new(1e9f), high = new(-1e9f); foreach (int i in group) { low = Vector3.Min(low, settings[i].At); high = Vector3.Max(high, settings[i].At); }
            var near = light?.Near(low, high); var cell = _cells[group.Key];
            foreach (int i in group)
            {
                var s = settings[i]; (cell.Stones[s.Kind] ??= []).Add(new(s.Place, new(s.Number, .12f + .88f * (near?.Reach(s.At + s.Normal * .12f, s.Normal) ?? 1), 1 - s.Wet, s.Sky * (near?.Fall(s.At + s.Normal * .25f) ?? 1))));
            }
        });
        var meshes = new Dictionary<(ShaderMaterial, int, int), Mesh>(); var boxes = kit.Select(k => Box(k[0])).ToArray();
        // The renderer picks a level by the size of its error on the screen.
        ReadOnlySpan<float> stray = [0, Middle, Rough, float.PositiveInfinity];
        foreach (var ((_, _, _, look), cell) in _cells)
            for (int kind = 0; kind < Kinds; kind++)
            {
                if (cell.Stones[kind] is not { } list) continue; Instance[] stones = [.. list];
                for (int level = 0; level < 3; level++)
                {
                    if (!meshes.TryGetValue((look, kind, level), out var mesh)) meshes[(look, kind, level)] = mesh = kit[kind][level].Finish(look);
                    _near.Add(new Batch(mesh, stones) { Passes = RenderPass.Color }, [ResidentRange.Detail(boxes[kind], stray[level], stray[level + 1], perInstance: true)]);
                }
                Triangles += stones.Length * kit[kind][0].Triangles;
            }
        // Freely built parts, merged by cell and look. The two finer levels share a cell, and the farthest one is merged over eight of them.
        // Where nobody can stand close, the finest level is left out.
        var groups = _works.GroupBy(w => (Cell: Key(w.At, w.Look, Span(w.Look)), w.Part)).ToArray(); var built = new Shape?[groups.Length][];
        void Grow(int g)
        {
            var (x, y, z, look) = groups[g].Key.Cell; float span = Span(look); var corner = new Vector3(x, y, z) * span; var near = light?.Near(corner - new Vector3(2), corner + new Vector3(span + 2)); var known = new Dictionary<long, (float, float)>();
            bool[] close = [.. groups[g].Select(w => (Walked?.Invoke(w.At) ?? 0) < Close)]; built[g] = new Shape?[3];
            for (int level = Array.IndexOf(close, true) < 0 ? 1 : 0; level < 3; level++)
            {
                var shape = new Shape(); int number = 0; foreach (var work in groups[g]) { int first = shape.Vertices.Count; work.Build(shape, close[number++] ? level : Math.Max(1, level)); Shade(shape, first, near, known); }
                built[g][level] = shape;
            }
        }
        // A browser has one thread and little memory, so there every group grows just before it is finished.
        bool thrifty = OperatingSystem.IsBrowser(); if (!thrifty) Parallel.For(0, groups.Length, Grow);
        Instance[] one = [new(Matrix4x4.Identity, Vector4.One)]; Dictionary<ShaderMaterial, Shape> late = new() { [StoneLook.Shaft] = new(), [StoneLook.Gloom] = new() };
        foreach (var wide in Enumerable.Range(0, groups.Length).GroupBy(g => { var ((x, y, z, look), part) = groups[g].Key; return (x >> 1, y >> 1, z >> 1, look, part); }))
        {
            if (thrifty) foreach (int g in wide) Grow(g);
            var look = wide.Key.look; var parts = _parts[wide.Key.part]; if (late.TryGetValue(look, out var thin)) { foreach (int g in wide) { thin.Append(built[g][1]!, Matrix4x4.Identity); built[g] = []; } continue; } var far = new Shape(); foreach (int g in wide) far.Append(built[g][2]!, Matrix4x4.Identity);
            // What is too small to see from afar has nothing on the farthest level.
            var around = Box(far); foreach (int g in wide) for (int level = 0; level < 2; level++) if (built[g][level] is { Vertices.Count: > 0 } s) { var b = Box(s); around = new(Vector3.Min(around.Min, b.Min), Vector3.Max(around.Max, b.Max)); }
            foreach (int g in wide)
            {
                var (fine, middle) = (built[g][0], built[g][1]!); if (middle.Vertices.Count == 0) continue; var box = Box(fine is { Vertices.Count: > 0 } ? fine : middle);
                // A small part has only its finest level, because every level is one more draw.
                if (fine is { Triangles: > 0 and < 2000 }) { parts.Add(new Batch(fine.Finish(look), one) { Passes = RenderPass.Color }, [ResidentRange.Detail(around, 0, Rough)]); Triangles += fine.Triangles; continue; }
                if (fine != null) parts.Add(new Batch(fine.Finish(look), one) { Passes = RenderPass.Color }, [ResidentRange.Detail(box, 0, Middle)]);
                parts.Add(new Batch(middle.Finish(look), one) { Passes = RenderPass.Color }, [ResidentRange.Detail(box, fine != null ? Middle : 0), ResidentRange.Detail(around, 0, Rough)]);
                Triangles += (fine ?? middle).Triangles;
            }
            // The meshes hold copies, so the lists can go before the next group needs memory.
            foreach (int g in wide) { foreach (var s in built[g]) Bytes += s == null ? 0 : s.Vertices.Count * 48L + s.Indices.Count * 4L; built[g] = []; }
            if (far.Vertices.Count == 0) continue; var mesh = far.Finish(look); if (look != StoneLook.Shade) parts.Add(new Batch(mesh, one) { Passes = RenderPass.Color }, [ResidentRange.Detail(around, Rough)]);
            if (look != StoneLook.Kettle) parts.Add(new Batch(mesh, one) { Passes = RenderPass.Shadow, ShadowMotion = ShadowVertexMotion.Fixed });
        }
        // Arrows are too thin for shadow maps, and the short rays that shade contacts would step right over them. So they are drawn after everything else.
        _late = [.. late.Where(p => p.Value.Vertices.Count > 0).OrderBy(p => p.Key == StoneLook.Shaft).Select(p => new Batch(p.Value.Finish(p.Key), one) { Passes = RenderPass.Transparent })];
        if (_core.Vertices.Count > 0) _solid.Add(new Batch(_core.Finish(_look), [new(Matrix4x4.Identity, Vector4.One)]));
        _works.Clear();

        [MethodImpl(MethodImplOptions.AggressiveOptimization)] static void Shade(Shape shape, int first, Exposure? light, Dictionary<long, (float, float)> known)
        {
            if (light == null) return; var all = System.Runtime.InteropServices.CollectionsMarshal.AsSpan(shape.Vertices)[first..]; long last = -1; (float, float) lit = default;
            // Corners that lie close together share a measurement, on all levels of detail.
            foreach (ref var v in all)
            {
                var n = v.Normal; int side = Abs(n.Y) > .7f ? n.Y > 0 ? 1 : 2 : Abs(n.X) > Abs(n.Z) ? n.X > 0 ? 3 : 4 : n.Z > 0 ? 5 : 6; var p = v.Position;
                long key = ((((long)Floor(p.X * 1.6f) & 0xfffff) << 20 | (long)Floor(p.Y * 1.6f) & 0xfffff) << 20 | (long)Floor(p.Z * 1.6f) & 0xfffff) << 3 | (long)side;
                if (key != last) { last = key; if (!known.TryGetValue(key, out lit)) known[key] = lit = (light.Reach(p + n * .12f, n), light.Fall(p + n * .12f + new Vector3(0, .1f, 0))); }
                var c = v.Color; v = v with { Color = new(c.X * (.12f + .88f * lit.Item1), c.Y, c.Z, c.W * lit.Item2) };
            }
        }
    }

    private static BatchBounds Box(Shape shape)
    {
        Vector3 low = new(1e9f), high = new(-1e9f); foreach (var v in shape.Vertices) { low = Vector3.Min(low, v.Position); high = Vector3.Max(high, v.Position); } return new(low, high);
    }

    /// <summary>Draws the building, or only what can be seen from the floor of the chapel.</summary>
    public void AppendTo(Scene scene, bool chapel = false)
    {
        _solid.AppendTo(scene); _near.AppendTo(scene); _parts[1].AppendTo(scene); if (chapel) return;
        _parts[0].AppendTo(scene); scene.Batches.AddRange(_late);
    }
    private Batch[] _late = [];
}

/// <summary>Measures how much of the sky a point sees past the solids of the castle.</summary>
internal sealed class Exposure
{
    private static readonly Vector3[] Ways = Spread(44), Inverse = [.. Ways.Select(w => Vector3.One / w)], Up = [new(1e-4f, 1, 1e-4f), new(.28f, .96f, 1e-4f), new(-.28f, .96f, 1e-4f), new(1e-4f, .96f, .28f), new(1e-4f, .96f, -.28f)], UpInverse = [.. Up.Select(w => Vector3.One / w)];
    private const float Far = 40;
    private readonly (Vector3 Low, Vector3 High)[] _boxes;

    public Exposure(IEnumerable<PhysicsBox> solids) => _boxes = [.. solids.Where(b => b.Center.Y > -500).Select(b => (b.Center - b.HalfSize + new Vector3(.03f), b.Center + b.HalfSize - new Vector3(.03f)))];
    private Exposure((Vector3, Vector3)[] boxes) => _boxes = boxes;

    /// <summary>The same measure for points inside a box, with only the solids that matter there.</summary>
    public Exposure Near(Vector3 low, Vector3 high) { low -= new Vector3(Far); high += new Vector3(Far); return new([.. _boxes.Where(b => b.High.X > low.X && b.Low.X < high.X && b.High.Y > low.Y && b.Low.Y < high.Y && b.High.Z > low.Z && b.Low.Z < high.Z)]); }

    private static Vector3[] Spread(int count)
    {
        var a = new Vector3[count]; for (int i = 0; i < count; i++) { float y = 1 - (i + .5f) / count * 2, r = Sqrt(1 - y * y), t = i * 2.3999632f + .1f; a[i] = new(Cos(t) * r, y, Sin(t) * r); } return a;
    }

    /// <summary>Light from all sides that reaches a face, 0 to 1. The sky counts fully and the ground a third.</summary>
    [MethodImpl(MethodImplOptions.AggressiveOptimization)] public float Reach(Vector3 at, Vector3 normal)
    {
        Span<float> room = stackalloc float[Room]; int count = Gather(room, at, normal); float got = 0, all = 0;
        for (int i = 0; i < Ways.Length; i++)
        {
            float turned = Vector3.Dot(Ways[i], normal); if (turned <= .05f) continue; float w = turned * (Ways[i].Y > -.05f ? 1 : .35f); all += w; got += w * Relief.Smooth(0, Far, Nearest(room, count, Inverse[i]));
        }
        return all > 0 ? Pow(got / all, .75f) : 0;
    }

    /// <summary>Whether snow falls here: 1 under the open sky, 0 under a roof, soft at the edge.</summary>
    public float Fall(Vector3 at) { Span<float> room = stackalloc float[Room]; int count = Gather(room, at, new(0, .9f, 0)); float open = 0; foreach (var way in UpInverse) if (Nearest(room, count, way) >= Far) open += .2f; return open; }

    // The boxes that rays into the half space along the normal can hit, seen from the point, in groups of eight: low x, y, z and high x, y, z.
    private int Room => (_boxes.Length + 7) / 8 * 48;
    [MethodImpl(MethodImplOptions.AggressiveOptimization)] private int Gather(Span<float> room, Vector3 at, Vector3 normal)
    {
        int count = 0;
        foreach (ref readonly var box in _boxes.AsSpan())
        {
            Vector3 low = box.Low - at, high = box.High - at; if (Vector3.Dot(Vector3.Max(low * normal, high * normal), Vector3.One) < 0 || Vector3.Max(Vector3.Max(low, -high), default).LengthSquared() > Far * Far) continue;
            int o = count / 8 * 48 + count % 8; (room[o], room[o + 8], room[o + 16], room[o + 24], room[o + 32], room[o + 40]) = (low.X, low.Y, low.Z, high.X, high.Y, high.Z); count++;
        }
        // What is left of the last group is far behind every ray.
        for (int k = count; k % 8 != 0; k++) { int o = k / 8 * 48 + k % 8; (room[o], room[o + 8], room[o + 16], room[o + 24], room[o + 32], room[o + 40]) = (1e9f, 1e9f, 1e9f, 1e9f, 1e9f, 1e9f); }
        return count;
    }

    [MethodImpl(MethodImplOptions.AggressiveOptimization)] private static float Nearest(ReadOnlySpan<float> room, int count, Vector3 inverse)
    {
        var best = Vector256.Create(Far); Vector256<float> x = Vector256.Create(inverse.X), y = Vector256.Create(inverse.Y), z = Vector256.Create(inverse.Z);
        for (int o = 0; o < (count + 7) / 8 * 48; o += 48)
        {
            var g = room.Slice(o, 48); Vector256<float> ax = Vector256.Create(g) * x, ay = Vector256.Create(g[8..]) * y, az = Vector256.Create(g[16..]) * z, bx = Vector256.Create(g[24..]) * x, by = Vector256.Create(g[32..]) * y, bz = Vector256.Create(g[40..]) * z;
            var enter = Vector256.Max(Vector256.Max(Vector256.Min(ax, bx), Vector256.Min(ay, by)), Vector256.Min(az, bz)); var leave = Vector256.Min(Vector256.Min(Vector256.Max(ax, bx), Vector256.Max(ay, by)), Vector256.Max(az, bz));
            best = Vector256.ConditionalSelect(Vector256.LessThanOrEqual(enter, leave) & Vector256.GreaterThan(leave, Vector256<float>.Zero), Vector256.Min(best, Vector256.Max(enter, Vector256<float>.Zero)), best);
        }
        var half = Vector128.Min(best.GetLower(), best.GetUpper()); return Min(Min(half[0], half[1]), Min(half[2], half[3]));
    }
}
