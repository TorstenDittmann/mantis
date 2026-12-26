using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>A way along the floor of a tunnel, smooth, with a point every metre or so.</summary>
internal sealed class Path
{
    public Vector3[] Points { get; }
    private readonly float[] _far;
    public float Length => _far[^1];

    /// <param name="corners">Points that it passes. It bends softly from one to the next.</param>
    public Path(params Vector3[] corners)
    {
        var points = new List<Vector3> { corners[0] };
        for (int i = 0; i + 1 < corners.Length; i++)
        {
            Vector3 a = corners[Math.Max(0, i - 1)], b = corners[i], c = corners[i + 1], d = corners[Math.Min(corners.Length - 1, i + 2)]; int steps = Math.Max(1, (int)MathF.Ceiling(Exact.Length(c - b)));
            for (int k = 1; k <= steps; k++) { float t = k / (float)steps, u = t * t, v = u * t; points.Add(Scale(a, -.5f * v + u - .5f * t) + Scale(b, 1.5f * v - 2.5f * u + 1) + Scale(c, -1.5f * v + 2 * u + .5f * t) + Scale(d, .5f * v - .5f * u)); }
        }
        Points = [.. points]; _far = new float[Points.Length]; for (int i = 1; i < _far.Length; i++) _far[i] = _far[i - 1] + Exact.Length(Points[i] - Points[i - 1]);
    }

    private int Before(float s) { int i = Array.BinarySearch(_far, s); return Math.Clamp(i < 0 ? ~i - 1 : i, 0, _far.Length - 2); }
    public Vector3 At(float s) { s = Math.Clamp(s, 0, Length); int i = Before(s); return Exact.Lerp(Points[i], Points[i + 1], (s - _far[i]) / MathF.Max(1e-4f, _far[i + 1] - _far[i])); }
    /// <summary>The level direction there, toward the end of the path.</summary>
    public Vector3 Way(float s) { var way = At(MathF.Min(Length, s + .6f)) - At(MathF.Max(0, s - .6f)); way.Y = 0; return Scale(way, 1 / MathF.Max(1e-4f, Exact.Length(way))); }
    /// <summary>To the right of somebody who goes toward the end.</summary>
    public Vector3 Right(float s) { var way = Way(s); return new(-way.Z, 0, way.X); }
    /// <summary>How far along the closest point is, and how far away it is over the ground.</summary>
    public (float S, float Off) Near(Vector3 at)
    {
        float best = 1e9f, s = 0;
        for (int i = 0; i + 1 < Points.Length; i++)
        {
            var (p, q) = (Points[i], Points[i + 1]); float x = q.X - p.X, z = q.Z - p.Z, t = Math.Clamp(((at.X - p.X) * x + (at.Z - p.Z) * z) / MathF.Max(1e-6f, x * x + z * z), 0, 1);
            float ox = p.X + x * t - at.X, oy = (p.Y + (q.Y - p.Y) * t - at.Y) * .5f, oz = p.Z + z * t - at.Z, off = ox * ox + oy * oy + oz * oz; if (off < best) (best, s) = (off, _far[i] + (_far[i + 1] - _far[i]) * t);
        }
        return (s, MathF.Sqrt(best));
    }
    public Path Back() => new(this);
    private Path(Path other) { Points = [.. other.Points.Reverse()]; _far = [.. other._far.Reverse().Select(f => other.Length - f)]; }
}

/// <summary>
/// The tunnels below the polished cave. Something fifteen feet wide has gone through them for a hundred million years. They are carved out of the rock as one
/// field, so forks and chambers have no seams, and what is drawn is what is solid.
/// </summary>
internal sealed class Burrows : Place
{
    // Everything is measured from the polished cave, whose north wall is at -11.4.
    private static readonly Vector3 P = BlindBirds.Polished;
    private static Vector3 To(float x, float y, float z) => P + new Vector3(x, y, z);
    public const float Half = 2.3f;

    /// <summary>Down from the cave to the four, and on into the dark.</summary>
    public static readonly Path Down = new(To(0, 0, -9), To(0, -.6f, -22), To(-3, -2.4f, -38), To(-6, -4.6f, -56), To(-2, -6.6f, -74), To(3, -8, -90), To(4, -9, -112), To(0, -12, -140));
    /// <summary>The way round, when the way back is shut: out of the side of the first one and through the hill to the forks.</summary>
    public static readonly Path Round = new(To(-5.4f, -4, -50), To(4, -4.6f, -52), To(18, -6, -59), To(30, -7.2f, -73), To(47, -7.6f, -79), To(62, -6.6f, -70), To(69, -5.4f, -53), To(82, -5, -41), To(99, -4.8f, -44), To(111, -4.4f, -33), To(110, -3.8f, -17), To(100, -3.4f, -7));
    /// <summary>From fork to fork and back into the cave. The five points of the star show it.</summary>
    public static readonly Path Home = new(To(100, -3.4f, -7), To(84, -3, -8), To(70, -2.6f, -14), To(54, -2.2f, -21), To(38, -1.6f, -26), To(22, -.9f, -28), To(9, -.2f, -24), To(5.2f, 0, -15), To(5.2f, 0, -9));
    /// <summary>The other mouths. Each comes back to the next fork, but later.</summary>
    public static readonly Path[] Wrong =
    [
        new(To(100, -3.4f, -7), To(98, -3.4f, 5), To(86, -3.6f, 11), To(74, -3.4f, 6), To(69, -2.8f, -5), To(70, -2.6f, -14)),
        new(To(70, -2.6f, -14), To(66, -3.4f, -28), To(54, -4.2f, -36), To(42, -3.4f, -37), To(38, -1.6f, -26)), new(To(70, -2.6f, -14), To(57, -1.2f, -6), To(44, -.8f, -9), To(38, -1.6f, -26)),
    ];
    /// <summary>Where one has to choose.</summary>
    public static readonly Vector3[] Forks = [To(100, -3.4f, -7), To(70, -2.6f, -14), To(38, -1.6f, -26)];
    /// <summary>The way out: from the cave up to the vault. Nobody has polished it.</summary>
    public static readonly Path Out = new(To(0, 0, 9), To(0, 0, 14), To(0, 6, 52), BlindBirds.Mouth, BlindBirds.Mouth + new Vector3(0, 0, 14));
    /// <summary>Where the roof of the way out is cracked, in metres along it.</summary>
    public static readonly float[] Arches = [27, 47, 64];
    public static IEnumerable<Path> All => [Down, Round, Home, .. Wrong, Out];

    // ---- The rock

    private const float Cell = .4f; private const int Block = 8;
    private readonly record struct Bit(Vector3 A, Vector3 B, int Path);
    private readonly record struct Triangle(int A, int B, int C);
    private sealed class Carved { public readonly List<Vector3> Points = []; public readonly List<Vector3> Normals = []; public readonly List<int> Order = []; }
    private static Carved? s_carved; private static TriangleMesh? s_solid; private static readonly object s_one = new();
    // It is carved in slices from north to south, so that a browser with its one thread never stands still for long. s_cutting goes on with the next one.
    private static IEnumerator<Carved>? s_cutting; private const int Slices = 24;

    /// <summary>The number of the way out, the only one that nothing has polished.</summary>
    private const int Rough = 6;
    /// <summary>How much further in rough rock stands. Its floor is nearly level, so that nobody trips.</summary>
    private static float Lumps(Vector3 p, in Bit b)
    {
        float up = Math.Clamp((p.Y - Exact.Lerp(b.A, b.B, .5f).Y - .5f) * .8f, .08f, 1), start = Math.Clamp((p.Z - P.Z - 12) / 5, 0, 1); return start * up * ((Cloud(Scale(p, .9f)) - .5f) * .75f + (Cloud(Scale(p, 2.1f) + new Vector3(31, 7, 3)) - .5f) * .30f);
    }
    private static float Cloud(Vector3 p)
    {
        int x = (int)MathF.Floor(p.X), y = (int)MathF.Floor(p.Y), z = (int)MathF.Floor(p.Z); float u = p.X - x, v = p.Y - y, w = p.Z - z; u = u * u * (3 - 2 * u); v = v * v * (3 - 2 * v); w = w * w * (3 - 2 * w);
        static float At(int x, int y, int z) { uint h = (uint)x * 374761393u + (uint)y * 668265263u + (uint)z * 2147483647u; h = (h ^ (h >> 13)) * 1274126177u; return ((h ^ (h >> 16)) & 0xFFFF) / 65535f; }
        static float Mix(float a, float b, float t) => a + (b - a) * t;
        return Mix(Mix(Mix(At(x, y, z), At(x + 1, y, z), u), Mix(At(x, y + 1, z), At(x + 1, y + 1, z), u), v), Mix(Mix(At(x, y, z + 1), At(x + 1, y, z + 1), u), Mix(At(x, y + 1, z + 1), At(x + 1, y + 1, z + 1), u), v), w);
    }
    private static float Beside(Vector3 p, in Bit b)
    {
        float x = b.B.X - b.A.X, z = b.B.Z - b.A.Z, t = Math.Clamp(((p.X - b.A.X) * x + (p.Z - b.A.Z) * z) / MathF.Max(1e-6f, x * x + z * z), 0, 1), ox = p.X - b.A.X - x * t, oz = p.Z - b.A.Z - z * t; return ox * ox + oz * oz;
    }
    private static float Bore(Vector3 p, in Bit b)
    {
        float x = b.B.X - b.A.X, z = b.B.Z - b.A.Z, t = Math.Clamp(((p.X - b.A.X) * x + (p.Z - b.A.Z) * z) / MathF.Max(1e-6f, x * x + z * z), 0, 1), ox = p.X - b.A.X - x * t, oz = p.Z - b.A.Z - z * t;
        const float round = 1.25f; float side = MathF.Sqrt(ox * ox + oz * oz) - Half + round, y = MathF.Abs(p.Y - (b.A.Y + (b.B.Y - b.A.Y) * t) - Half) - Half + round;
        float qx = MathF.Max(side, 0), qy = MathF.Max(y, 0); return MathF.Sqrt(qx * qx + qy * qy) + MathF.Min(MathF.Max(side, y), 0) - round;
    }
    private static float Hall(Vector3 p, Vector3 middle, Vector3 half, float round)
    {
        float x = MathF.Abs(p.X - middle.X) - half.X + round, y = MathF.Abs(p.Y - middle.Y) - half.Y + round, z = MathF.Abs(p.Z - middle.Z) - half.Z + round, qx = MathF.Max(x, 0), qy = MathF.Max(y, 0), qz = MathF.Max(z, 0);
        return MathF.Sqrt(qx * qx + qy * qy + qz * qz) + MathF.Min(MathF.Max(x, MathF.Max(y, z)), 0) - round;
    }
    private static float Field(Vector3 p, List<Bit> bits)
    {
        float d = Hall(p, P + new Vector3(0, 3.5f, 0), new(7.6f, 3.5f, 11.4f), 1.2f); 
        // Only the closest piece of each path counts, or every slope would be a staircase of overlapping ends.
        for (int i = 0; i < bits.Count;)
        {
            int path = bits[i].Path, best = i; float off = 1e9f; for (; i < bits.Count && bits[i].Path == path; i++) { float o = Beside(p, bits[i]); if (o < off) (off, best) = (o, i); }
            float bore = Bore(p, bits[best]); if (path == Rough && MathF.Abs(bore) < 1) bore += Lumps(p, bits[best]); // The mouths of the tunnels are rubbed round. The floor stays even.
            float soft = .9f * Math.Clamp((p.Y - P.Y - .3f) / .9f, 0, 1), near = MathF.Max(0, soft - MathF.Abs(d - bore)); d = MathF.Min(d, bore) - (soft > 0 ? near * near / (4 * soft) : 0);
        }
        foreach (var fork in Forks) d = MathF.Min(d, Hall(p, fork + new Vector3(0, 2.6f, 0), new(4.2f, 2.6f, 4.2f), 2.4f)); foreach (var (middle, half, round) in Marks.Hollows) d = MathF.Min(d, Hall(p, middle, half, round));
        return MathF.Min(d, LastHall.Up.Field(p));
    }

    private static List<Bit>? s_bits;
    private static List<Bit> Bits { get { if (s_bits != null) return s_bits; var all = new List<Bit>(); int number = 0; foreach (var path in All) { for (int i = 0; i + 1 < path.Points.Length; i++) all.Add(new(path.Points[i], path.Points[i + 1], number)); number++; } return s_bits = all; } }
    /// <summary>How far a point is from the rock, less than 0 where it is free.</summary>
    internal static float Open(Vector3 p) => Field(p, Bits);

    private static Carved Carve() { while (s_carved == null) Cut(); return s_carved; }
    private static void Cut()
    {
        // The checks play several worlds at once, and all of them cut the same rock.
        lock (s_one) { if (s_carved != null) return; s_cutting ??= Cutting().GetEnumerator(); var so_far = s_cutting.Current; if (!s_cutting.MoveNext()) { s_carved = so_far; s_cutting = null; } }
    }
    private static IEnumerable<Carved> Cutting()
    {
        var all = Bits;
        var low = new Vector3(1e9f); var high = new Vector3(-1e9f); foreach (var bit in all) { low = Vector3.Min(low, Vector3.Min(bit.A, bit.B)); high = Vector3.Max(high, Vector3.Max(bit.A, bit.B)); } low -= new Vector3(9, 4, 13); high += new Vector3(9, 10, 6);
        const float wide = Cell * Block; int nx = (int)((high.X - low.X) / wide) + 1, ny = (int)((high.Y - low.Y) / wide) + 1, nz = (int)((high.Z - low.Z) / wide) + 1; var carved = new Carved(); var found = new Dictionary<(int, int, int), int>(); var bits = new List<Bit>();
        const int size = Block + 2; var values = new float[size * size * size]; var inside = new Vector3(wide / 2); const float reach = wide * .87f + Cell * 2;
        int Index(int x, int y, int z) => (z * size + y) * size + x;
        // Every block that the surface can cross. Its samples begin one cell before it, so that it owns all the edges at its lower sides.
        for (int bz = 0; bz < nz; bz++)
        {
            for (int by = 0; by < ny; by++) for (int bx = 0; bx < nx; bx++) Room(bx, by, bz); if (bz * Slices / nz != (bz + 1) * Slices / nz) yield return carved;
        }
        void Room(int bx, int by, int bz)
        {
            var corner = low + new Vector3(bx, by, bz) * wide; var middle = corner + inside; bits.Clear(); foreach (var bit in all) if (Bore(middle, bit) < reach) bits.Add(bit);
            float about = Field(middle, bits); if (about > reach || about < -reach) return;
            for (int z = 0; z < size; z++) for (int y = 0; y < size; y++) for (int x = 0; x < size; x++) values[Index(x, y, z)] = Field(corner + new Vector3(x - 1, y - 1, z - 1) * Cell, bits);
            int Point(int x, int y, int z)
            {
                var key = (bx * Block + x, by * Block + y, bz * Block + z); if (found.TryGetValue(key, out int at)) return at;
                Vector3 sum = default; int count = 0;
                for (int e = 0; e < 12; e++)
                {
                    int axis = e >> 2, u = e & 1, v = (e >> 1) & 1; var (ax, ay, az) = axis == 0 ? (0, u, v) : axis == 1 ? (u, 0, v) : (u, v, 0); var (cx, cy, cz) = axis == 0 ? (1, u, v) : axis == 1 ? (u, 1, v) : (u, v, 1);
                    float p = values[Index(x + ax, y + ay, z + az)], q = values[Index(x + cx, y + cy, z + cz)]; if (p < 0 == q < 0) continue; float t = p / (p - q); sum += new Vector3(x - 1 + ax + (cx - ax) * t, y - 1 + ay + (cy - ay) * t, z - 1 + az + (cz - az) * t); count++;
                }
                // Onto the rock itself, or slopes would show steps.
                var spot = corner + Scale(sum, Cell / count); var way = Vector3.UnitY; const float h = .05f;
                for (int k = 0; k < 3; k++) { float d = Field(spot, bits); way = new(Field(spot + new Vector3(h, 0, 0), bits) - Field(spot - new Vector3(h, 0, 0), bits), Field(spot + new Vector3(0, h, 0), bits) - Field(spot - new Vector3(0, h, 0), bits), Field(spot + new Vector3(0, 0, h), bits) - Field(spot - new Vector3(0, 0, h), bits)); way = Scale(way, 1 / MathF.Max(1e-6f, Exact.Length(way))); if (k < 2) spot -= Scale(way, Math.Clamp(d, -.15f, .15f)); }
                carved.Points.Add(spot); carved.Normals.Add(-way); return found[key] = carved.Points.Count - 1;
            }
            void Quad(int a, int b, int c, int d, bool turn) => carved.Order.AddRange(turn ? [a, c, b, a, d, c] : [a, b, c, a, c, d]);
            for (int z = 1; z <= Block; z++) for (int y = 1; y <= Block; y++) for (int x = 1; x <= Block; x++)
            {
                bool here = values[Index(x, y, z)] < 0;
                if (here != values[Index(x + 1, y, z)] < 0) Quad(Point(x, y - 1, z - 1), Point(x, y, z - 1), Point(x, y, z), Point(x, y - 1, z), here);
                if (here != values[Index(x, y + 1, z)] < 0) Quad(Point(x - 1, y, z - 1), Point(x - 1, y, z), Point(x, y, z), Point(x, y, z - 1), here);
                if (here != values[Index(x, y, z + 1)] < 0) Quad(Point(x - 1, y - 1, z), Point(x, y - 1, z), Point(x, y, z), Point(x - 1, y, z), here);
            }
        }
        yield return carved;
    }

    public override void Lay(World world, Level level)
    {
        level.Mist = MantisProject.Forks.Mist; Marks.Lay(level); LastHall.Up.Lay(level); for (int i = 0; i <= Slices; i++) level.Later.Enqueue(() => { if (s_solid == null) Cut(); });
        level.Later.Enqueue(() => { if (s_solid == null) { s_solid = new([.. Carve().Points], [.. Carve().Order]); if (Work.Light) Stock.Passing(() => (s_solid, s_carved) = (null, null)); } if (Work.Light && _parts.Count > 0) s_carved = null; level.Solid([RigidShape.Triangles(s_solid)], default, null, Stuff.Polished); });
        level.Zones.Add(new("burrows", To(-12, -16, -150), To(118, 8, -11.4f), "tunnel") { Shelter = 1, Warmer = 14 }); level.Zones.Add(new("polished", P - new Vector3(8, 1, 12), P + new Vector3(8, 8, 12), "cave") { Shelter = 1, Warmer = 12 });
        level.Zones.Add(new("tunnel", P + new Vector3(-3, -1, 11.5f), BlindBirds.Mouth + new Vector3(3, 6, 0), "tunnel") { Shelter = 1, Warmer = 10 });
    }

    // ---- The picture

    private static readonly Instance[] One = [new(Matrix4x4.Identity, Vector4.One)];
    private List<(Batch Batch, Vector3 Middle)> _parts = [];
    /// <summary>The way down in full detail, by Deep: before and behind the hole that leads around.</summary>
    private Bore[] _bores = [new(Down, 3.2f, 38), new(Down, 47, 104, (54, "master"), (62, "mock"))];
    /// <summary>Rock that the burrows are cut from. Instances with 1 in the first value of their data are slabs with a sign.</summary>
    internal static ShaderMaterial Rock => s_rock ??= Stock.Of("shoggoth").Surface("burrow_rock").CreateMaterial(new PbrMaterial(Vector4.One, 0, .4f), new MaterialState { Blend = MaterialBlend.Opaque, Cull = MaterialCull.Back }).With("stone", MantisProject.Bore.Picture("bore", true)).With("stonedata", MantisProject.Bore.Picture("bore")).With("worn", MantisProject.Bore.Picture("borewear"));
    private static ShaderMaterial? s_rock;
    /// <summary>Where on a wall something has written with slime, and how far that reaches.</summary>
    public Vector4 Dots { get; set; }
    private Forks _forks = new(); private Marks _marks = new();
    // Whoever falls here finds everything as it was. To carve it a second time takes longer than the first, because the rock itself is gone by then.
    private static (List<(Batch, Vector3)> Parts, Bore[] Bores, Forks Forks, Marks Marks)? s_made;
    public override IEnumerable<float> Load(World world)
    {
        if (s_made is { } made) { (_parts, _bores, _forks, _marks) = made; LastHall.Up.Again(); yield break; }
        // Pieces of twelve metres, so that what lies behind the next bend is left out.
        s_rock = null; _forks.Load(); foreach (float part in _marks.Load()) yield return part * .1f; foreach (float part in LastHall.Up.Load()) yield return .1f + part * .1f; while (s_carved == null) { Cut(); yield return .2f; } var rock = Carve(); var pieces = new Dictionary<(int, int), List<int>>();
        foreach (var bore in _bores) foreach (float part in bore.Load()) yield return .2f + part * .3f; bool Covered(int i) { foreach (var bore in _bores) if (bore.Covers(rock.Points[rock.Order[i]]) && bore.Covers(rock.Points[rock.Order[i + 1]]) && bore.Covers(rock.Points[rock.Order[i + 2]])) return true; return false; }
        for (int i = 0; i < rock.Order.Count; i += 3) { if (i % 6000 == 0) yield return .5f; if (Covered(i)) continue; var p = rock.Points[rock.Order[i]]; var key = ((int)MathF.Floor(p.X / 12), (int)MathF.Floor(p.Z / 12)); if (!pieces.TryGetValue(key, out var list)) pieces[key] = list = []; list.Add(i); }
        int done = 0;
        foreach (var list in pieces.Values)
        {
            var place = new Dictionary<int, uint>(); var points = new List<Vertex>(); var order = new List<uint>(); var middle = Vector3.Zero;
            foreach (int i in list) for (int k = 0; k < 3; k++)
            {
                int from = rock.Order[i + k]; if (!place.TryGetValue(from, out uint to)) { place[from] = to = (uint)points.Count; var (p, n) = (rock.Points[from], rock.Normals[from]); middle += p; points.Add(new(p, n, new(1 - (MathF.Abs(p.X - P.X) < 6 ? Math.Clamp((p.Z - P.Z - 12) / 5, 0, 1) : 0), MantisProject.Forks.Warm(p), MathF.Max(MantisProject.Forks.Cold(p), Marks.Cold(p)), 1), MathF.Abs(n.Y) > .6f ? new(p.X, p.Z) : MathF.Abs(n.X) > MathF.Abs(n.Z) ? new(p.Z, p.Y) : new(p.X, p.Y))); }
                order.Add(to);
            }
            _parts.Add((new(new Mesh([.. points], [.. order]) { Shading = Rock }.Drawn(), [new(Matrix4x4.Identity, Vector4.One)]) { Id = "burrow" }, middle / points.Count)); yield return .5f + .5f * ++done / pieces.Count;
        }
        if (Work.Light && s_solid != null) s_carved = null; s_made = (_parts, _bores, _forks, _marks); Stock.Passing(() => s_made = null);
    }
    public override void Draw(Scene scene, World world, in Sight sight)
    {
        // It leaves fresh slime where it is.
        var it = world.Find<Shoggoth>("it"); var trail = it != null ? new Vector4(it.Feet + new Vector3(0, 2, 0), 1) : default; var rock = Rock.With("dots", Dots).With("trail", trail); _forks.Draw(scene, sight); _marks.Draw(scene, sight, rock); LastHall.Up.Draw(scene, world, sight, rock); var ahead = sight.Eye - new Vector3(0, 1.7f, 0) + sight.Forward * 5; MantisProject.Bore.Shine(world, sight, All.MinBy(path => path.Near(ahead).Off)!); foreach (var bore in _bores) bore.Draw(scene, Dots, trail);
        foreach (var (batch, middle) in _parts) { var to = middle - sight.Eye; float far = to.Length(); if (far < 14 || far < 60 && Vector3.Dot(to, sight.Forward) > -2) scene.Batches.Add(new(batch.Mesh.WithShading(rock), One) { Id = "burrow" }); }
    }
}
