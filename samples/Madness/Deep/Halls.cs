using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>How a room is kept. Frost, damp, dust and ice on the ground go from 0 to 1.</summary>
internal sealed record RoomMood(float Frost = .25f, float Damp = .3f, float Dust = .6f, float Ice = 0, float Grit = .3f)
{
    public Vector4 Look => new(Frost, Damp, Dust, Ice);
    /// <summary>The tone of the stone before the photograph.</summary>
    public Vector3 Tone { get; init; } = new(.60f, .63f, .64f);
    /// <summary>What the courses show, from the lowest up, and again from the start above that. "story", "ornament", "dots", "map", "copy" or "plain".</summary>
    public string[] Courses { get; init; } = ["ornament", "story", "ornament", "story", "ornament", "story"];
    /// <summary>The history that the pictures tell, or null for anything.</summary>
    public string? History { get; init; }
}

/// <summary>A gap in a wall: a door of five sides, an arch, or a place that another piece fills. Measured on the wall, from its left end and up from the floor.</summary>
/// <param name="Rows">Its left and right side at some heights, from the lowest up.</param>
internal sealed record Gap(int Wall, (float Y, float Left, float Right)[] Rows, bool Frame)
{
    public (float Left, float Right)? At(float y)
    {
        for (int i = 0; i + 1 < Rows.Length; i++) { var (a, b) = (Rows[i], Rows[i + 1]); if (y < a.Y - 1e-4f || y > b.Y + 1e-4f) continue; float t = b.Y - a.Y < 1e-5f ? 0 : Math.Clamp((y - a.Y) / (b.Y - a.Y), 0, 1); return (a.Left + (b.Left - a.Left) * t, a.Right + (b.Right - a.Right) * t); }
        return null;
    }
    /// <summary>The way round it, counter-clockwise from the lower left corner.</summary>
    public Vector2[] Outline() { var right = Rows.Select(r => new Vector2(r.Right, r.Y)); var left = Rows.Reverse().Where(r => r.Right - r.Left > .01f).Select(r => new Vector2(r.Left, r.Y)); return [.. right, .. left]; }
}

/// <summary>A room of any outline with upright walls. Its floor may slope.</summary>
internal sealed class Room
{
    /// <summary>The corners of the floor, clockwise as seen from above.</summary>
    public required Vector3[] Floor { get; init; }
    public required float High { get; init; }
    public required string Name { get; init; }
    public RoomMood Mood { get; init; } = new();
    public int Seed { get; init; }
    /// <summary>How far the roof draws in above the last course, or zero for a flat one.</summary>
    public float Corbel { get; init; } = .7f;
    public bool Roofed { get; init; } = true;
    public bool Ribbed { get; init; }
    /// <summary>Something else is the floor here, such as stones that give way.</summary>
    public bool Floorless { get; init; }
    public List<Gap> Gaps { get; } = [];
    public Vector3 Low { get { var v = Floor[0]; foreach (var p in Floor) v = Vector3.Min(v, p); return v; } }
    public Vector3 Top { get { var v = Floor[0]; foreach (var p in Floor) v = Vector3.Max(v, p); return v + new Vector3(0, High, 0); } }
    public Vector3 Middle { get { var v = Vector3.Zero; foreach (var p in Floor) v += p; return v / Floor.Length; } }

    public float Length(int wall) => Exact.Length(Flat(Floor[(wall + 1) % Floor.Length] - Floor[wall]));
    /// <summary>A wall as its viewer inside sees it, with metres from its left end and up from the floor.</summary>
    public Face Wall(int wall) { var way = Floor[(wall + 1) % Floor.Length] - Floor[wall]; return new(Floor[wall], Exact.Scale(way, 1 / Exact.Length(Flat(way))), Vector3.UnitY); }
    /// <summary>The wall that comes closest to a point, and how far along it that is.</summary>
    public (int Wall, float At) Nearest(Vector3 at)
    {
        float best = 1e9f; (int, float) found = default;
        for (int i = 0; i < Floor.Length; i++) { var face = Wall(i); float u = Math.Clamp(Exact.Dot(Flat(at - face.At), Flat(face.Right)), 0, Length(i)); float far = Exact.Length(Flat(at - face.At) - Exact.Scale(Flat(face.Right), u)); if (far < best) (best, found) = (far, (i, u)); }
        return found;
    }
    public static Vector3 Flat(Vector3 v) => new(v.X, 0, v.Z);
}

/// <summary>
/// Rooms below the ice, joined by doors. A chapter describes them, and this lays the solids and dresses every stone. Walls are laid in courses three
/// feet high that carry carvings, above a foot of plain blocks.
/// </summary>
internal sealed class Halls : Place
{
    /// <summary>Three feet, the height of every carved band, and the height at which the first begins.</summary>
    public const float Band = .9144f, Foot = .6f;
    public List<Room> Rooms { get; } = []; private readonly List<(Room A, Gap GapA, Room B, Gap GapB, RoomMood Mood)> _ways = [];
    public Rubble Rubble { get; } = new();
    /// <summary>The panels at which the histories begin. Whoever hides one draws something else there.</summary>
    public Dictionary<string, Panel> Panels { get; } = [];
    internal sealed class Panel { public required string History; public required Room Room; public required Vector3 LowerLeft, Right, Out; public required float Wide, High; public bool Hidden; internal Batch? Batch; }

    // ---- Describing

    public Room Add(Room room)
    {
        // Every wall faces the middle, whichever way the corners were given.
        float area = 0; for (int i = 0; i < room.Floor.Length; i++) { var (a, b) = (room.Floor[i], room.Floor[(i + 1) % room.Floor.Length]); area += a.X * b.Z - b.X * a.Z; } if (area < 0) Array.Reverse(room.Floor); Rooms.Add(room); return room;
    }
    /// <summary>A room with four corners between two points of its floor.</summary>
    public Room Box(string name, Vector3 low, Vector3 high, RoomMood mood, int seed = 0, float corbel = .7f, bool roofed = true, bool floorless = false) => Add(new() { Floorless = floorless, Name = name, Floor = [low, new(high.X, low.Y, low.Z), new(high.X, low.Y, high.Z), new(low.X, low.Y, high.Z)], High = high.Y - low.Y, Mood = mood, Seed = seed, Corbel = corbel, Roofed = roofed });
    /// <summary>A passage between two points of its floor. It may climb, and then ribs lie across it, for beings that did not step.</summary>
    public Room Passage(string name, Vector3 from, Vector3 to, float wide, float high, RoomMood mood, int seed = 0)
    {
        var way = Room.Flat(to - from); way = Exact.Scale(way, 1 / Exact.Length(way)); var side = new Vector3(-way.Z, 0, way.X) * (wide / 2); return Add(new() { Name = name, Floor = [from - side, to - side, to + side, from + side], High = high, Mood = mood, Seed = seed, Corbel = MathF.Min(.35f, wide * .16f), Ribbed = MathF.Abs(to.Y - from.Y) > .3f });
    }

    /// <summary>A door of five sides between two rooms that lie side by side: narrow at the foot, widest at the shoulders, and pointed.</summary>
    public void Door(Room a, Room b, Vector3 at, float wide = 2.3f, float high = 3.66f, RoomMood? mood = null) { var (x, y) = (Cut(a, at, wide, high), Cut(b, at, wide, high)); _ways.Add((a, x, b, y, mood ?? a.Mood)); }
    private static Gap Cut(Room room, Vector3 at, float wide, float high) { var (wall, u) = room.Nearest(at); var gap = new Gap(wall, [(0, u - wide * .41f, u + wide * .41f), (high * .64f, u - wide / 2, u + wide / 2), (high, u, u)], true); room.Gaps.Add(gap); return gap; }
    /// <summary>A gap that ends a passage in full width, where another place goes on.</summary>
    public void Open(Room room, Vector3 at) { var (wall, _) = room.Nearest(at); float long_ = room.Length(wall); room.Gaps.Add(new(wall, [(0, 0, long_), (room.High, 0, long_)], false)); }
    /// <summary>A flat panel for a carving that comes alive, three courses high or as given.</summary>
    public Panel History(Room room, Vector3 at, string history, float wide = 5.49f, float high = Band * 3)
    {
        var (wall, u) = room.Nearest(at); room.Gaps.Add(new(wall, [(Foot, u - wide / 2, u + wide / 2), (Foot + high, u - wide / 2, u + wide / 2)], false)); var face = room.Wall(wall); return Panels[history] = new() { History = history, Room = room, LowerLeft = face.Point(new(u - wide / 2, Foot)), Right = face.Right, Out = face.Out, Wide = wide, High = high };
    }

    // ---- Solids

    public override void Lay(World world, Level level) { foreach (var room in Rooms) level.Later.Enqueue(() => Solid(level, room)); foreach (var way in _ways) level.Later.Enqueue(() => Solid(level, way.A, way.GapA, way.B, way.GapB)); level.Later.Enqueue(() => Rubble.Lay(level)); }

    private static void Solid(Level level, Room room)
    {
        var shape = new Hull(); var up = new Vector3(0, room.High, 0); var middle = room.Middle;
        for (int i = 0; i < room.Floor.Length; i++) { var (a, b) = (room.Floor[i], room.Floor[(i + 1) % room.Floor.Length]); if (!room.Floorless) shape.Add(middle, b, a); if (room.Roofed) shape.Add(middle + up, a + up, b + up); }
        for (int wall = 0; wall < room.Floor.Length; wall++) { var face = room.Wall(wall); foreach (var piece in Pieces(room, wall, 0, room.High, solid: true)) shape.Quad(face.Point(piece[0]), face.Point(piece[1]), face.Point(piece[2]), face.Point(piece[3])); }
        shape.Lay(level, Stuff.Stone);
    }
    private static void Solid(Level level, Room a, Gap x, Room b, Gap y)
    {
        var shape = new Hull(); var (p, q) = Rim(a, x, b, y); for (int i = 0; i < p.Length; i++) { int k = (i + 1) % p.Length; shape.Quad(p[i], p[k], q[k], q[i]); } shape.Lay(level, Stuff.Stone);
    }
    // The outline of a door on both sides of its wall, point by point.
    private static (Vector3[] Near, Vector3[] Far) Rim(Room a, Gap x, Room b, Gap y) { var (f, g) = (a.Wall(x.Wall), b.Wall(y.Wall)); var o = y.Outline(); var near = x.Outline().Select(p => f.Point(p)).ToArray(); return (near, [.. near.Select(p => o.Select(r => g.Point(r)).MinBy(r => Exact.Length(r - p)))]); }

    /// <summary>A shape out of triangles that share their corners.</summary>
    internal sealed class Hull
    {
        private readonly List<Vector3> _points = []; private readonly Dictionary<(int, int, int), int> _known = []; private readonly List<int> _faces = [];
        private int Point(Vector3 p) { var key = ((int)MathF.Round(p.X * 500), (int)MathF.Round(p.Y * 500), (int)MathF.Round(p.Z * 500)); if (_known.TryGetValue(key, out int i)) return i; _known[key] = i = _points.Count; _points.Add(p); return i; }
        public void Add(Vector3 a, Vector3 b, Vector3 c) { int i = Point(a), j = Point(b), k = Point(c); if (i == j || j == k || k == i || Exact.Length(Vector3.Cross(_points[j] - _points[i], _points[k] - _points[i])) < 1e-4f) return; _faces.AddRange([i, j, k]); }
        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d) { Add(a, b, c); Add(a, c, d); }
        public void Lay(Level level, Stuff stuff) { if (_faces.Count > 0) level.Solid([RigidShape.Triangles(new TriangleMesh([.. _points], [.. _faces]))], Vector3.Zero, null, stuff); }
    }

    /// <summary>The parts of a wall between two heights that no gap takes, as pieces with level edges. Each is lower left, lower right, upper right, upper left.</summary>
    private static List<Vector2[]> Pieces(Room room, int wall, float low, float high, bool solid = false)
    {
        var gaps = room.Gaps.Where(g => g.Wall == wall && (!solid || g.Frame || g.Rows[0].Y < .1f)).ToArray(); var cuts = new SortedSet<float> { low, high }; foreach (var gap in gaps) foreach (var row in gap.Rows) if (row.Y > low + .01f && row.Y < high - .01f) cuts.Add(row.Y);
        var pieces = new List<Vector2[]>(); float length = room.Length(wall); var levels = cuts.ToArray();
        for (int i = 0; i + 1 < levels.Length; i++)
        {
            float a = levels[i], b = levels[i + 1]; float x0 = 0, x1 = 0; const float In = .001f;
            foreach (var gap in gaps.Where(g => g.At(a + In) != null && g.At(b - In) != null).OrderBy(g => g.At(a + In)!.Value.Left)) { var (l0, r0) = gap.At(a)!.Value; var (l1, r1) = gap.At(b)!.Value; Put(x0, l0, l1, x1); (x0, x1) = (r0, r1); }
            Put(x0, length, length, x1); void Put(float p, float q, float r, float s) { if (q - p > .01f || r - s > .01f) pieces.Add([new(p, a), new(q, a), new(r, b), new(s, b)]); }
        }
        return pieces;
    }

    // ---- Stones

    private readonly List<(Room Room, Batch Batch)> _drawn = [];

    public override IEnumerable<float> Load(World world)
    {
        float done = 0; foreach (var room in Rooms) { foreach (var batch in Dress(room)) { if (batch is { } b) _drawn.Add((room, b)); yield return done / Rooms.Count; } done++; }
        foreach (var way in _ways) { var mason = new Mason(way.A.Seed * 31 + _drawn.Count); Jamb(mason, way.A, way.GapA, way.B, way.GapB, way.Mood); if (mason.Mesh(DeepFinish.Stone(way.Mood.Look, way.Mood.Grit)) is { } mesh) { _drawn.Add((way.A, Still(mesh, "door"))); } yield return 1; }
        foreach (var panel in Panels.Values) { var mason = new Mason(7); Flat(mason, panel); panel.Batch = Still(mason.Mesh(Relief(("story", 0, panel.Wide, panel.History)) ?? DeepFinish.Stone(panel.Room.Mood.Look))!, "history-" + panel.History); yield return 1; }
    }
    private static Batch Still(Mesh mesh, string id) => new(mesh.Drawn(), [new(Matrix4x4.Identity, Vector4.One)]) { Id = id, StaticTransforms = true };
    // The carvings. In a chapter that does not load them the course stays plain.
    private static ShaderMaterial? Relief((string Kind, int Seed, float Metres, string? History) band) => MantisProject.Relief.Band(band.Kind, band.Seed, band.Metres, band.History);

    // Behind the joints it is dark, whatever stands or shines behind a wall.
    private static Batch Behind(Room room)
    {
        // The slabs of the roof are large and hang crooked, so there it stays further away.
        const float In = .075f, Over = .32f; var points = new List<Vertex>(); var order = new List<uint>(); int n = room.Floor.Length; var foot = Inset(room.Floor, -In);
        // Below stairs and above them it follows the slope, or it would come through the slabs at one end.
        var n0 = Vector3.Normalize(Vector3.Cross(room.Floor[1] - room.Floor[0], room.Floor[^1] - room.Floor[0])); float steep = 1 / MathF.Abs(n0.Y); for (int i = 0; i < n; i++) foot[i].Y = room.Floor[0].Y - (n0.X * (foot[i].X - room.Floor[0].X) + n0.Z * (foot[i].Z - room.Floor[0].Z)) / n0.Y;
        void Lay(Vector3 out_, params ReadOnlySpan<Vector3> corners) { uint first = (uint)points.Count; bool seen = Vector3.Dot(Vector3.Cross(corners[1] - corners[0], corners[2] - corners[0]), out_) > 0; foreach (var p in corners) points.Add(new(p, out_, new(.004f, .004f, .004f, 1), new(p.X + p.Z, p.Y))); for (uint i = 1; i + 1 < corners.Length; i++) order.AddRange(seen ? [first, first + i, first + i + 1] : [first, first + i + 1, first + i]); }
        for (int wall = 0; wall < n; wall++)
        {
            var face = room.Wall(wall); float length = room.Length(wall); foreach (var piece in Pieces(room, wall, 0, room.High)) Lay(face.Out, [.. piece.Select(p => face.Point(new(p.X < .01f ? -In : p.X > length - .01f ? length + In : p.X, p.Y > room.High - .01f ? p.Y + Over * steep : p.Y < .01f ? -In : p.Y), -In))]);
        }
        if (!room.Floorless) Lay(Vector3.UnitY, [.. foot.Reverse().Select(p => p - new Vector3(0, In * steep, 0))]); if (room.Roofed) Lay(-Vector3.UnitY, [.. foot.Select(p => p + new Vector3(0, room.High + Over * steep, 0))]);
        return Still(new([.. points], [.. order]) { Shading = DeepFinish.Stone(default, 0) }, "joints");
    }

    private static IEnumerable<Batch?> Dress(Room room)
    {
        yield return Behind(room);
        var mood = room.Mood; var mason = new Mason(room.Seed * 7919 + 13); var plain = DeepFinish.Stone(mood.Look with { W = 0 }, mood.Grit);
        // The foot, then course after course. A carved course runs round the whole room as one strip.
        for (int wall = 0; wall < room.Floor.Length; wall++) Course(mason, room, wall, 0, Foot, mood.Tone * .92f, .03f, 0, false); yield return null;
        float top = room.High - (room.Roofed ? room.Corbel * .9f : 0); int courses = Math.Max(0, (int)((top - Foot) / Band + .02f));
        for (int k = 0; k < courses; k++)
        {
            string kind = mood.Courses[k % mood.Courses.Length]; float low = Foot + k * Band, along = 0; for (int wall = 0; wall < room.Floor.Length; wall++) along += room.Length(wall); var carved = kind == "plain" ? null : Relief((kind, room.Seed * 100 + k, along, mood.History)); var strip = carved != null ? new Mason(room.Seed * 977 + k) : mason; float start = 0;
            for (int wall = 0; wall < room.Floor.Length; wall++) { Course(strip, room, wall, low, low + Band, mood.Tone, 0, start, carved != null); start += room.Length(wall); } yield return carved != null && strip.Mesh(carved) is { } mesh ? Still(mesh, "band") : null; if (mason.Part(plain) is { } part) yield return Still(part, "walls");
        }
        float rest = Foot + courses * Band; if (top - rest > .04f) for (int wall = 0; wall < room.Floor.Length; wall++) Course(mason, room, wall, rest, top, mood.Tone, .02f, 0, false);
        foreach (var gap in room.Gaps) if (gap.Frame) Frame(mason, room, gap); yield return null;
        // The roof draws in like the inside of a lid, and great slabs lie on it.
        if (room.Roofed)
        {
            var rim = room.Floor.Select(p => p + new Vector3(0, top, 0)).ToArray(); var inner = Inset(rim, room.Corbel * 1.15f); for (int i = 0; i < inner.Length; i++) inner[i].Y = room.Floor[i].Y + room.High; int n = rim.Length;
            if (room.Corbel > .01f) for (int i = 0; i < n; i++)
            {
                var (a, b, c, d) = (rim[i], rim[(i + 1) % n], inner[(i + 1) % n], inner[i]); var right = b - a; right = Vector3.Normalize(right); var up = d - a; up = Vector3.Normalize(up - right * Vector3.Dot(up, right)); var face = new Face(a, right, up); Vector2 P(Vector3 v) => new(Vector3.Dot(v - a, right), Vector3.Dot(v - a, up)); Row(mason, face, [P(a), P(b), P(c), P(d)], mood.Tone * .9f, .01f, 1.5f, .02f);
            }
            var roof = new Face(inner[0], Vector3.UnitX, Slope(inner, Vector3.UnitZ)); int parts = Parts(inner); for (int i = 0; i < parts; i++) { mason.Pave(roof, [.. inner.Select(p => new Vector2(p.X - inner[0].X, p.Z - inner[0].Z))], 2.6f, mood.Tone * .85f, 1.3f, .03f, .2f, null, i, parts); yield return mason.Part(plain) is { } part ? Still(part, "walls") : null; }
        }
        if (mason.Mesh(plain) is { } walls) yield return Still(walls, "walls");
        if (room.Floorless) yield break; var ground = new Mason(room.Seed * 101 + 5); var outline = room.Floor.Select(p => new Vector2(p.X - room.Floor[0].X, room.Floor[0].Z - p.Z)).Reverse().ToArray(); var level = new Face(room.Floor[0], Vector3.UnitX + new Vector3(0, Slope(room.Floor, Vector3.UnitX).Y, 0), -Slope(room.Floor, Vector3.UnitZ));
        var under = DeepFinish.Stone(mood.Look, mood.Grit); if (room.Ribbed) Ribs(ground, room); else { int parts = 2 * Parts(room.Floor); for (int i = 0; i < parts; i++) { ground.Pave(level, outline, 1.55f, mood.Tone * .95f, 1.4f, .016f, room.Seed * .37f, p => Mason.Noise(p * .9f + new Vector2(room.Seed)) * .03f, i, parts); yield return ground.Part(under) is { } part ? Still(part, "floor") : null; } }
        yield return ground.Mesh(under) is { } floor ? Still(floor, "floor") : null;
    }
    // A page stands still while it lays a floor, so a large one is laid in parts.
    private static int Parts(Vector3[] corners) => 1 + (int)((corners.Max(p => p.X) - corners.Min(p => p.X)) * (corners.Max(p => p.Z) - corners.Min(p => p.Z)) / 600);
    // One metre along an axis on the plane of these corners.
    private static Vector3 Slope(Vector3[] corners, Vector3 axis) { var n = Vector3.Normalize(Vector3.Cross(corners[1] - corners[0], corners[^1] - corners[0])); return axis - Vector3.UnitY * (Vector3.Dot(axis, n) / n.Y); }
    private static Vector3[] Inset(Vector3[] corners, float by)
    {
        int n = corners.Length; var result = new Vector3[n];
        for (int i = 0; i < n; i++) { var a = Vector3.Normalize(Room.Flat(corners[i] - corners[(i + n - 1) % n])); var b = Vector3.Normalize(Room.Flat(corners[(i + 1) % n] - corners[i])); var (p, q) = (new Vector3(-a.Z, 0, a.X), new Vector3(-b.Z, 0, b.X)); result[i] = corners[i] + (p + q) * (by / MathF.Max(.3f, 1 + Vector3.Dot(p, q))); }
        return result;
    }

    private static void Course(Mason mason, Room room, int wall, float low, float high, Vector3 tone, float proud, float start, bool carved)
    {
        var face = room.Wall(wall); foreach (var piece in Pieces(room, wall, low, high)) if (carved) Row(mason, face with { At = face.At + face.Up * low }, [.. piece.Select(p => p - new Vector2(0, low))], tone, 0, 2.1f, 0, new Vector2(start, 0)); else Row(mason, face, piece, tone, proud, high - low > .8f ? 2.1f : 1.6f, .014f);
    }
    // Cut a long piece into stones of uneven length.
    private static void Row(Mason mason, in Face face, Vector2[] piece, Vector3 tone, float proud, float long_, float rough, Vector2? strip = null)
    {
        var (a, b, c, d) = (piece[0], piece[1], piece[2], piece[3]); float at = MathF.Max(a.X, d.X) + .35f, end = MathF.Min(b.X, c.X) - .35f; var (low, up) = (a, d); at += mason.Next(.3f, 1) * long_ * .8f;
        for (; at < end; at += long_ * mason.Next(.55f, 1.45f)) { var (p, q) = (new Vector2(at, a.Y), new Vector2(at + mason.Next(-.05f, .05f), d.Y)); Set(low, p, q, up, face); (low, up) = (p, q); } Set(low, b, c, up, face);
        void Set(Vector2 p, Vector2 q, Vector2 r, Vector2 s, in Face f) { Span<Vector2> corners = stackalloc Vector2[4]; int n = 0; corners[n++] = p; if (q.X - p.X > .02f) corners[n++] = q; corners[n++] = r; if (r.X - s.X > .02f) corners[n++] = s; if (n > 2) mason.Stone(f, corners[..n], tone, proud + (strip != null ? 0 : mason.Next(-.008f, .014f)), 1, rough, flat: strip != null, shift: strip ?? default); }
    }
    private static void Ribs(Mason mason, Room room)
    {
        var (a, b, c, d) = (room.Floor[0], room.Floor[1], room.Floor[2], room.Floor[3]); var way = b - a; float length = way.Length(), wide = Vector3.Distance(a, d); var up = Vector3.Normalize(way); var right = Vector3.Normalize(d - a); var face = new Face(a, right, up); if (face.Out.Y < 0) face = new Face(d, -right, up); int rows = (int)(length / .62f);
        for (int i = 0; i < rows; i++) { float y = i * length / rows, h = length / rows, m = wide * mason.Next(.3f, .7f); mason.Stone(face, [new(0, y), new(m, y), new(m, y + h * .72f), new(0, y + h * .72f)], room.Mood.Tone, 0, 2.6f, .012f); mason.Stone(face, [new(m, y), new(wide, y), new(wide, y + h * .72f), new(m, y + h * .72f)], room.Mood.Tone, 0, 2.6f, .012f); mason.Stone(face, [new(0, y + h * .72f), new(wide, y + h * .72f), new(wide, y + h), new(0, y + h)], room.Mood.Tone * 1.05f, .035f, 2.8f, .01f); }
    }
    // Five stones around a door stand out from the wall a little, and the way through is lined with others.
    private static void Frame(Mason mason, Room room, Gap gap)
    {
        var face = room.Wall(gap.Wall); var rim = gap.Outline(); int n = rim.Length; var outer = new Vector2[n]; const float Wide = .42f;
        for (int i = 0; i < n; i++) { var a = Vector2.Normalize(rim[i] - rim[(i + n - 1) % n]); var b = Vector2.Normalize(rim[(i + 1) % n] - rim[i]); var (p, q) = (new Vector2(a.Y, -a.X), new Vector2(b.Y, -b.X)); outer[i] = rim[i] + (p + q) * (Wide / MathF.Max(.3f, 1 + Vector2.Dot(p, q))); } outer[0].Y = outer[^1].Y = 0;
        for (int i = 1; i < n; i++) mason.Stone(face, [rim[i - 1], outer[i - 1], outer[i], rim[i]], room.Mood.Tone * 1.06f, .045f, 1.5f, .012f, .06f);
    }
    private static void Jamb(Mason mason, Room a, Gap x, Room b, Gap y, RoomMood mood)
    {
        var (near, far) = Rim(a, x, b, y); int n = near.Length;
        for (int i = 0; i < n; i++)
        {
            var (p, q, r, s) = (near[i], near[(i + 1) % n], far[(i + 1) % n], far[i]); var right = Vector3.Normalize(q - p); float wide = Vector3.Distance(p, q), deep = Vector3.Distance(p, s); if (deep < .05f || wide < .05f) continue; var up = Vector3.Normalize(s - p); int rows = Math.Max(1, (int)(deep / .95f + .4f)); var face = new Face(p, right, up);
            for (int k = 0; k < rows; k++) { float v = k * deep / rows, w = (k + 1) * deep / rows; if (wide > 1.9f) { float m = wide * mason.Next(.35f, .65f); mason.Stone(face, [new(0, v), new(m, v), new(m, w), new(0, w)], mood.Tone, .01f, 1.4f); mason.Stone(face, [new(m, v), new(wide, v), new(wide, w), new(m, w)], mood.Tone, .01f, 1.4f); } else mason.Stone(face, [new(0, v), new(wide, v), new(wide, w), new(0, w)], mood.Tone, .01f, 1.4f); }
        }
    }
    private static void Flat(Mason mason, Panel panel)
    {
        // Three courses of long flat stones, with metres from the lower left corner.
        int rows = Math.Max(1, (int)MathF.Round(panel.High / Band)); var face = new Face(panel.LowerLeft, panel.Right, Vector3.UnitY);
        for (int k = 0; k < rows; k++) { float low = k * panel.High / rows, high = (k + 1) * panel.High / rows; Row(mason, face, [new(0, low), new(panel.Wide, low), new(panel.Wide, high), new(0, high)], panel.Room.Mood.Tone, 0, 2.6f, 0, Vector2.Zero); }
    }

    private static readonly RigidFilter Still_ = new() { Dynamic = false };
    /// <summary>What the torch hits throws light back into the room. That is most of what one sees beside its beam.</summary>
    public static void Bounce(World world, in Sight sight, float strength = 1)
    {
        if (!world.Hero.Lit) return; var right = Vector3.Normalize(Vector3.Cross(sight.Forward, Vector3.UnitY)); var up = Vector3.Cross(right, sight.Forward); Span<(float X, float Y, float Share)> rays = [(0, 0, .4f), (-.2f, .06f, .2f), (.2f, .06f, .2f), (0, -.22f, .2f)];
        foreach (var (x, y, share) in rays)
        {
            var way = Vector3.Normalize(sight.Forward + right * x + up * y); if (!world.Level.Rigid.CastRay(sight.Eye, sight.Eye + way * 30, out var hit, Still_)) continue; float far = hit.Fraction * 30, spread = .3f + far * .3f;
            // As if the lit spot were a lamp that lies a little before the wall.
            sight.Lights.Add(LocalLight.Point(hit.Point + hit.Normal * MathF.Min(1.6f, .35f + far * .22f), new Vector3(1, .80f, .58f) * (strength * share * 9f * MathF.Min(1, .25f + far * .25f) / (1 + far * far * .012f)), 9 + spread) with { Specular = 0, Scatter = .05f });
        }
    }

    public override void Draw(Scene scene, World world, in Sight sight)
    {
        Bounce(world, sight); Rubble.Draw(scene, () => DeepFinish.Stone(new(.1f, .5f, .5f, 0), .05f, 0, "slate"));
        foreach (var (_, batch) in _drawn) scene.Batches.Add(batch); foreach (var panel in Panels.Values) if (!panel.Hidden && panel.Batch is { } batch) scene.Batches.Add(batch);
    }
}
