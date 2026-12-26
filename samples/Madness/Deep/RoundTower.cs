using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// The oldest building of the city, seen from its bottom: two hundred feet wide, sixty high and open to the sky. A ramp of stone winds up along the wall to the
/// ice, and above it runs one carved band of the size of heroes. Three sledges stand where the ramp begins.
/// </summary>
internal sealed class RoundTower : Place
{
    private static readonly Vector3 T = Petrol.Tower; private const float R = Petrol.Round;
    /// <summary>How high the ramp climbs, where it begins as a turn around the middle, and how far around it goes.</summary>
    public const float High = 18.3f, From = 3.5f, Turns = 7.04f; private const float Wide = 5.2f, Thick = 1.15f; private const int Cells = 132, Across = 3;

    // Clockwise from the south, seen from above, as in the vault.
    private static Vector3 Way(float a) { var (s, c) = Exact.SinCos(a); return new(s, 0, c); }
    private static Vector3 At(float a, float r, float y) => T + Exact.Scale(Way(a), r) + new Vector3(0, y, 0);
    private static float Hash(int a, int b) { uint h = (uint)a * 374761393u + (uint)b * 668265263u; h = (h ^ (h >> 13)) * 1274126177u; return ((h ^ (h >> 16)) & 0xFFFF) / 65535f; }
    private static float Turn(int i) => From + i * Turns / Cells; private static float Rise(int i) => i * High / Cells;
    /// <summary>How many of the three rows of slabs are gone at a piece of the ramp. They have broken off at the open side.</summary>
    private static int Lost(int i) => i < 6 || i > Cells - 4 ? 0 : Hash(i / 2, 7) < .13f || Hash(i, 3) < .07f ? 1 : 0;
    private static float Inner(int i) => R - Wide + Lost(i) * Wide / Across;
    /// <summary>The archways: two that are open, and those that are choked.</summary>
    private static readonly float[] Open = [0, MathF.PI], Choked = [.62f, 1.25f, 1.90f, 2.52f, 5.50f];
    private const float Arch = 1.75f, Tall = 3.6f, Low = 3.4f;
    private static float Off(float a, float b) { float d = MathF.Abs(a - b) % MathF.Tau; return MathF.Min(d, MathF.Tau - d) * R; }
    private static bool Hole(float a, float y, float more = 0) { foreach (float b in Open) if (Off(a, b) < Arch + more && y < Tall + more) return true; foreach (float b in Choked) if (Off(a, b) < Arch + more && y < Low + more) return true; return false; }

    /// <summary>The floor is ice, and in the middle lies the snow that fell through the open top.</summary>
    public static float Floor(float x, float z)
    {
        float r = MathF.Sqrt(x * x + z * z), rim = Math.Clamp((R - 1.5f - r) / 6, 0, 1), way = Math.Clamp((MathF.Abs(x) - 1.6f) / 3, 0, 1); float hill = MathF.Max(0, 1 - ((x - 6) * (x - 6) + (z - 3) * (z - 3)) / 150); return rim * (.34f * (Mason.Noise(new Vector2(x, z) * .16f + new Vector2(40, 40)) - .3f) * MathF.Max(way, .15f) + .95f * hill * hill * way) + Drift(MathF.Atan2(x, z), r);
        // Snow leans on the wall, and leaves the archways free.
        static float Drift(float a, float r) { float free = 9; foreach (float b in Open) free = MathF.Min(free, Off(a + MathF.Tau, b + MathF.Tau)); foreach (float b in Choked) free = MathF.Min(free, Off(a + MathF.Tau, b)); float up = Math.Clamp((r - R + 5) / 5, 0, 1); return .75f * up * up * Math.Clamp((free - 2.2f) / 3, 0, 1) * (.5f + Mason.Noise(new Vector2(a * 5, 3))); }
    }

    private readonly Rubble _rubble = new(), _heap = new(); private readonly Halls _ways = new();
    /// <summary>The rooms around it, for whoever adds some, and the passage that comes from the city.</summary>
    public Halls Ways => _ways; public Room South { get; }
    public RoundTower()
    {
        // The way in from the city, and the way on that goes down to the dark.
        var mood = new RoomMood(.45f, .05f, .5f, .3f); var south = _ways.Passage("tower-in", T + new Vector3(0, 0, 66.3f), T + new Vector3(0, 0, R - .15f), 3.3f, 3.7f, mood, 611); _ways.Open(south, T + new Vector3(0, 0, R - .15f)); South = south; var north = _ways.Passage("tower-out", T - new Vector3(0, 0, R - .15f), T - new Vector3(0, 0, 48), 3.3f, 3.7f, mood, 612); _ways.Open(north, T - new Vector3(0, 0, R - .15f));
        int seed = 600; foreach (float a in Choked) { _rubble.Heap(At(a, R + .9f, 0), 2.0f, 3.2f, 46, 1.15f, seed++); _rubble.Heap(At(a, R - .9f, 0), 2.6f, 1.5f, 34, .9f, seed++); }
        // A large heap hides the sledges from the way in.
        foreach (var (x, z, wide, high, n) in ((float, float, float, float, int)[])[(-14.6f, 1.6f, 3.4f, 2.7f, 60), (-18.6f, .4f, 2.6f, 1.9f, 40), (-12.4f, 3.6f, 2.0f, 1.3f, 26)]) _heap.Heap(T + new Vector3(x, Floor(x, z) - .1f, z), wide, high, n, 1.7f, seed++);
        for (int i = 0; i < 9; i++) { float a = Hash(i, 91) * MathF.Tau, r = 9 + 15 * Hash(i, 92); if (Off(a, 0) < 5 || Off(a, MathF.PI) < 5 || a is > 3.6f and < 5.6f) continue; _rubble.Heap(At(a, r, Floor(MathF.Sin(a) * r, MathF.Cos(a) * r)), 1.2f + Hash(i, 93), .5f + .6f * Hash(i, 94), 22, 1.1f, 640 + i); }
    }

    // ---- Solids

    private static void Slab(Halls.Hull shape, int i)
    {
        var (a, b, r, y, z) = (Turn(i), Turn(i + 1), Inner(i), Rise(i), Rise(i + 1)); shape.Quad(At(a, R, y), At(b, R, z), At(b, r, z), At(a, r, y)); shape.Quad(At(a, r, y), At(b, r, z), At(b, r, z - Thick), At(a, r, y - Thick));
        shape.Quad(At(a, r, y - Thick), At(b, r, z - Thick), At(b, R, z - Thick), At(a, R, y - Thick)); if (i > 0 && Inner(i - 1) < r) shape.Quad(At(a, Inner(i - 1), y), At(a, r, y), At(a, r, y - Thick), At(a, Inner(i - 1), y - Thick)); if (i + 1 < Cells && Inner(i + 1) < r) shape.Quad(At(b, Inner(i + 1), z), At(b, r, z), At(b, r, z - Thick), At(b, Inner(i + 1), z - Thick));
    }
    // What holds the ramp: stones that stick out of the wall below it, and piles of them where it is not too high.
    private static IEnumerable<Marks.Block> Bearers()
    {
        for (int i = 12; i < Cells - 2; i += 4)
        {
            float a = Turn(i), y = Rise(i) - Thick; var way = Way(a); var side = new Vector3(way.Z, 0, -way.X); yield return new(At(a, R - 1.95f, y - .42f), side, Vector3.UnitY, way, new(.62f, .42f, 2.1f), .5f); if (y > 2.2f) yield return new(At(a, R - 1.05f, y - 1.18f), side, Vector3.UnitY, way, new(.50f, .36f, 1.15f), .8f); if (y > 3.2f) yield return new(At(a, R - .55f, y - 1.82f), side, Vector3.UnitY, way, new(.46f, .30f, .65f), .4f);
        }
        foreach (int i in (int[])[26, 32, 43, 62])
        {
            float a = Turn(i), top = Rise(i) - Thick; var way = Way(a); var side = new Vector3(way.Z, 0, -way.X); int n = Math.Max(1, (int)(top / 1.15f)); float each = (top + .3f) / n;
            for (int k = 0; k < n; k++) yield return new(At(a, R - Wide + .95f, -.3f + each * (k + .5f)), Exact.Scale(side, Exact.SinCos(k * .05f).Cos) + Exact.Scale(way, Exact.SinCos(k * .05f).Sin), Vector3.UnitY, Exact.Scale(way, Exact.SinCos(k * .05f).Cos) - Exact.Scale(side, Exact.SinCos(k * .05f).Sin), new(k == n - 1 ? 1.0f : .78f - .02f * (k % 3), each / 2 - .012f, k == n - 1 ? .95f : .74f), k % 3 == 1 ? 1.4f : .5f);
        }
        // The frames of the archways.
        foreach (float a in (float[])[.. Open, .. Choked]) { bool open = Open.Contains(a); float tall = open ? Tall : Low; var way = Way(a); var side = new Vector3(way.Z, 0, -way.X); for (int k = -1; k <= 1; k += 2) for (int j = 0; j < 3; j++) yield return new(At(a, R + .12f, tall / 3 * (j + .5f)) + Exact.Scale(side, k * (Arch + .42f)), side, Vector3.UnitY, way, new(.46f, tall / 6 - .012f, .55f), .4f + .4f * Hash(j, (int)(a * 10) + k)); yield return new(At(a, R + .05f, tall + .48f), side, Vector3.UnitY, way, new(Arch + 1.1f, .48f, .62f), 1.1f); }
    }

    // What came down from the rim, half sunk in the ice.
    private static IEnumerable<Marks.Block> Fallen()
    {
        for (int i = 0; i < 26; i++)
        {
            float a = Hash(i, 51) * MathF.Tau, r = 8 + 19 * MathF.Sqrt(Hash(i, 52)), x = Exact.Scale(Way(a), r).X, z = Exact.Scale(Way(a), r).Z; if (MathF.Abs(x) < 4 || x is > -27 and < -9 && z is > -16 and < 8 || a is > 3.3f and < 4.0f && r > 22) continue; float big = .6f + .9f * Hash(i, 53) * Hash(i, 54); var half = new Vector3(big * (.8f + .7f * Hash(i, 55)), big * .62f, big * (.7f + .3f * Hash(i, 56)));
            var turn = Exact.Turn(Vector3.UnitY, Hash(i, 57) * 6.28f) ; var lean = Exact.Turn(Vector3.Normalize(new Vector3(1, 0, .4f)), .22f * (Hash(i, 58) - .5f) * 2); Vector3 On(Vector3 v) => Exact.Rotate(Exact.Rotate(v, turn), lean); yield return new(T + new Vector3(x, Floor(x, z) + half.Y * (.25f + .5f * Hash(i, 59)), z), On(Vector3.UnitX), On(Vector3.UnitY), On(Vector3.UnitZ), half, 1.2f + Hash(i, 60));
        }
    }

    // What still stands on the rim, and the higher ruins behind it that kept the wind off. Nobody can touch them.
    private static IEnumerable<Marks.Block> Rim()
    {
        for (int i = 0; i < 84; i++)
        {
            if (Hash(i, 71) < .30f) continue; float a = (i + .6f * Hash(i, 72)) * MathF.Tau / 84, tall = .55f + .75f * Hash(i, 73); var way = Way(a); var side = new Vector3(way.Z, 0, -way.X); var lean = Exact.Turn(way, .30f * (Hash(i, 74) - .5f) * (Hash(i, 75) < .5f ? 1 : .2f)); var tip = Exact.Turn(side, .16f * (Hash(i, 76) - .5f)); Vector3 On(Vector3 v) => Exact.Rotate(Exact.Rotate(v, tip), lean);
            yield return new(At(a, R + .75f, Crown(a) - .35f + tall), On(side), On(Vector3.UnitY), On(way), new(.8f + .9f * Hash(i, 77), tall, .8f), 1.2f + Hash(i, 78)); if (Hash(i, 79) < .35f) yield return new(At(a, R + .9f, Crown(a) + tall * 2 + .1f), On(side), On(Vector3.UnitY), On(way), new(.6f + .5f * Hash(i, 80), .5f, .7f), 1.8f);
        }
        foreach (var (a, far, wide, high) in ((float, float, float, float)[])[(1.0f, 12, 9, 34), (1.55f, 17, 7, 41), (2.05f, 13, 10, 31), (4.1f, 15, 8, 37), (4.75f, 12, 11, 30), (5.5f, 20, 7, 44)])
        {
            // Each pile ends somewhere, and nothing lies on a stone that is not there.
            var way = Way(a); var side = new Vector3(way.Z, 0, -way.X); int seed = (int)(a * 100); const int N = 6; float each = wide * 2 / N; for (int k = 0; k < N; k++) { float middle = 1 - MathF.Abs(k - 2.5f - 1.5f * (Hash(seed, 3) - .5f)) / 3.6f, top = 16 + (high - 16) * Math.Clamp(middle * 1.25f + .35f * (Hash(k, seed) - .5f), 0, 1); for (int row = 0; 13 + row * 2.4f < top; row++) yield return new(At(a, R + far + .5f * Hash(row * 3 + k, seed + 1), 14.2f + row * 2.4f) + Exact.Scale(side, (k - (N - 1) / 2f) * each), side, Vector3.UnitY, way, new(each / 2 - .02f, 1.18f, 2.2f), 14.2f + row * 2.4f + 2.4f > top ? 1.5f : 0); }
        }
    }
    // Snow on top of what is level enough: how it lies, wide, high and deep.
    private static Mesh Cap()
    {
        const int N = 26, M = 9; var v = new List<Vertex>(); var o = new List<uint>(); for (int r = 0; r <= M; r++) for (int k = 0; k <= N; k++) { float q = r / (float)M, a = k % N * MathF.Tau / N; var (s, c) = MathF.SinCos(a); float square = 1 / MathF.Pow(MathF.Pow(MathF.Abs(s), 6) + MathF.Pow(MathF.Abs(c), 6), 1 / 6f), soft = .9f + .16f * Mason.Noise(new Vector2(s, c) * 2.3f + new Vector2(7, 7)); v.Add(new(new(s * square * q * soft, MathF.Pow(MathF.Max(0, 1 - q * q * q), .6f) * (.75f + .5f * Mason.Noise(new Vector2(s, c) * q * 2 + new Vector2(3, 3))) - .08f, c * square * q * soft), default, Vector4.One, new(s * q, c * q))); }
        for (int r = 0; r < M; r++) for (int k = 0; k < N; k++) { uint a = (uint)(r * (N + 1) + k), b = a + N + 1; o.AddRange([a, b, b + 1, a, b + 1, a + 1]); }
        for (int r = 0; r <= M; r++) for (int k = 0; k <= N; k++) { Vector3 On(int i, int j) => v[Math.Clamp(i, 0, M) * (N + 1) + (j + N) % N].Position; var n = r == 0 ? Vector3.UnitY : Vector3.Cross(On(r + 1, k) - On(r - 1, k), On(r, k + 1) - On(r, k - 1)); if (n.Y < 0) n = -n; int at = r * (N + 1) + k; v[at] = v[at] with { Normal = Vector3.Normalize(n + new Vector3(0, 1e-5f, 0)) }; }
        return new([.. v], [.. o]) { Shading = Snow.Block };
    }

    public override void Lay(World world, Level level)
    {
        _ways.Lay(world, level); if (!world.Facts.Contains(Bare)) Sheet.Cover();
        level.Later.Enqueue(() =>
        {
            var wall = new Halls.Hull(); const int N = 180; for (int i = 0; i < N; i++) { float a = i * MathF.Tau / N, b = (i + 1) * MathF.Tau / N, low = 0; foreach (float open in Open) if (Off((a + b) / 2, open) < Arch) low = Tall; wall.Quad(At(b, R, low), At(a, R, low), At(a, R, High + 5), At(b, R, High + 5)); } wall.Lay(level, Stuff.Stone);
            var ramp = new Halls.Hull(); for (int i = 0; i < Cells; i++) Slab(ramp, i); ramp.Quad(At(From, R, -1), At(From, R - Wide, -1), At(From, R - Wide, 0), At(From, R, 0)); ramp.Lay(level, Stuff.Stone);
        });
        level.Later.Enqueue(() => { var floor = new Halls.Hull(); foreach (var (a, b, c, d) in Ground()) floor.Quad(a, b, c, d); floor.Lay(level, Stuff.Ice); });
        foreach (var b in (Marks.Block[])[.. Bearers(), .. Fallen()]) level.Solid([RigidShape.Box(b.Half)], b.At, Quaternion.CreateFromRotationMatrix(new(b.X.X, b.X.Y, b.X.Z, 0, b.Y.X, b.Y.Y, b.Y.Z, 0, b.Z.X, b.Z.Y, b.Z.Z, 0, 0, 0, 0, 1)), Stuff.Stone);
        level.Pressed.AddRange(Pressed()); level.Snowy = (x, z) => MathF.Abs(x - T.X) < R + 1 && (x - T.X) * (x - T.X) + (z - T.Z) * (z - T.Z) < R * R ? T.Y + Floor(x - T.X, z - T.Z) : float.NaN; for (int i = 0; i < 3; i++) level.Solid([RigidShape.Box(new(.36f, .40f, 1.25f))], Stand(i) + new Vector3(0, .42f, 0), Exact.Turn(Vector3.UnitY, Heads), Stuff.Wood); level.Later.Enqueue(() => _rubble.Lay(level)); level.Later.Enqueue(() => _heap.Lay(level)); level.Zones.Add(new("tower-in", T + new Vector3(-2, -1, R), T + new Vector3(2, 5, 66.4f), "tunnel") { Shelter = 1 }); level.Zones.Add(new("tower-out", T - new Vector3(2, 1, 49), T + new Vector3(2, 5, -R), "tunnel") { Shelter = 1 }); level.Zones.Add(new("tower", T - new Vector3(31, 1, 31), T + new Vector3(31, 40, 31), "tower") { Shelter = .8f });
    }
    private const int Rings = 44, Parts = 150;
    private static Vector3 Lies(int ring, int part) { float r = (R + .3f) * ring / Rings; var p = Exact.Scale(Way(part % Parts * MathF.Tau / Parts), r); return T + p + new Vector3(0, Floor(p.X, p.Z), 0); }
    private static IEnumerable<(Vector3 A, Vector3 B, Vector3 C, Vector3 D)> Ground() { for (int r = 0; r < Rings; r++) for (int k = 0; k < Parts; k++) yield return (Lies(r, k), Lies(r + 1, k), Lies(r + 1, k + 1), Lies(r, k + 1)); }

    // ---- The picture

    private readonly List<Batch> _drawn = [];
    /// <summary>Where the three sledges stand, side by side.</summary>
    public static Vector3 Stand(int i) { var side = Vector3.TransformNormal(Vector3.UnitX, Matrix4x4.CreateRotationY(Heads)); var at = new Vector3(-20.5f, 0, -8.6f) + side * ((i - 1) * 1.22f) + new Vector3(0, 0, .3f * (Hash(i, 33) - .5f)); return T + at with { Y = Floor(at.X, at.Z) }; }
    // Their fronts point at the way down.
    private const float Heads = -.76f;
    /// <summary>A place on the long box of the second sledge, so far along it from its middle.</summary>
    public static Vector3 Shelf(float along) => Vector3.Transform(SledgeLook.Places[4] + new Vector3(.03f * MathF.Sign(along), .195f, along), Pose(1));
    private static Matrix4x4 Pose(int i) => Matrix4x4.CreateRotationY(Heads + .05f * (Hash(i, 34) - .5f)) * Matrix4x4.CreateTranslation(Stand(i));
    // The third carries nothing but what lies below its tarpaulin.
    private static readonly string[][] Loads = [["fuel", "food", "wireless", "rope", "books"], ["books", "tent", "dynamite", "fuel", "rifle"], []];
    /// <summary>Gedney and Juno.</summary>
    public Wrapped Sheet { get; } = new(Pose(2));
    /// <summary>The way the sledges were dragged: from the passage around the heap of stones.</summary>
    private static readonly Vector2[] Drag = [new(.2f, 30), new(-.4f, 24), new(-1.8f, 18.5f), new(-3.9f, 13.4f), new(-6.4f, 9.2f), new(-8.6f, 5.0f), new(-9.9f, .8f), new(-11.6f, -3.4f), new(-14.6f, -6.6f), new(-18.2f, -7.6f)];
    /// <summary>Where the tracks bend around the heap, and one sees the sledges.</summary>
    public static Vector3 Bend => T + new Vector3(-8.2f, Floor(-8.2f, .4f), .4f);
    private static Vector2 Along(float s) { s = Math.Clamp(s, 0, .9999f) * (Drag.Length - 1); int i = (int)s; var (a, b, c, d) = (Drag[Math.Max(0, i - 1)], Drag[i], Drag[i + 1], Drag[Math.Min(Drag.Length - 1, i + 2)]); float t = s - i; return .5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * (t * t) + (3 * b - a - 3 * c + d) * (t * t * t)); }
    // How much of the ice lies below snow. The wind goes around at the foot of the wall and keeps a ring of it bare.
    private static float Snowed(float x, float z) { float far = MathF.Sqrt(x * x + z * z), wild = Mason.Noise(new Vector2(x, z) * .22f) * .6f + Mason.Noise(new Vector2(x, z) * .7f + new Vector2(5, 9)) * .4f - .5f; return Math.Clamp(1.10f - Math.Clamp(1 - MathF.Abs(far - 21) / 7, 0, 1) * 1.0f + 1.1f * wild, .12f, 1); }
    // Three sledges one after the other, and the feet of those who pulled them.
    private static IEnumerable<Press> Old()
    {
        var at = new Vector2(T.X, T.Z); const int N = 110; for (int k = 0; k < 3; k++)
        {
            float off = (k - 1) * .85f; Vector2 On(float s, float aside) { var here = Along(s); var d = Vector2.Normalize(Along(s + .004f) - Along(s - .004f)); return at + here + new Vector2(-d.Y, d.X) * (aside + off + .35f * MathF.Sin(s * 9 + k * 2.1f)); }
            for (int i = 0; i < N; i++) { float s = i / (float)N, z = (i + 1) / (float)N; for (int side = -1; side <= 1; side += 2) yield return new(On(s, side * .30f), On(z, side * .30f), .042f, .62f - .12f * k, Press.Kind.Runner, Hash(i, k)); }
            for (int i = 0; i < 44; i++) { float s = (i + .3f * Hash(i, k + 40)) / 44, aside = (i % 2 == 0 ? .34f : -.34f) + .1f * (Hash(i, k + 44) - .5f); if (k < 2) yield return new(On(s, aside), On(s + .003f, aside), .25f, .7f, Press.Kind.Star, Hash(i, k + 48)); }
        }
    }
    // Where the ice is bare nothing holds a print.
    private static IEnumerable<Press> Pressed() { foreach (var p in Old()) { float deep = Math.Clamp((Snowed(p.A.X - T.X, p.A.Y - T.Z) - .30f) / .35f, 0, 1); if (deep > .03f) yield return p with { Depth = p.Depth * deep }; } }
    // One stone by its corners, counter-clockwise as one looks at it.
    private static void Set(Mason mason, ReadOnlySpan<Vector3> s, Vector3 tone, float proud, float wear, float rough) { var right = Vector3.Normalize(s[1] - s[0]); var middle = (s[0] + s[1] + s[2] + s[3]) / 4; var up = middle - s[0]; up = Vector3.Normalize(up - right * Vector3.Dot(up, right)); Span<Vector2> flat = stackalloc Vector2[4]; for (int i = 0; i < 4; i++) flat[i] = new(Vector3.Dot(s[i] - s[0], right), Vector3.Dot(s[i] - s[0], up)); mason.Stone(new Face(s[0], right, up), flat, tone, proud, wear, rough, .05f, step: .55f); }
    private static Batch Still(Mesh mesh, string id) => new(mesh.Drawn(), [new(Matrix4x4.Identity, Vector4.One)]) { Id = id, StaticTransforms = true };
    // How much light gets below the ramp to a place on the wall, from 0 to 1.
    private static float Under(float a, float y)
    {
        float turn = a - From; turn -= MathF.Floor(turn / MathF.Tau) * MathF.Tau; float light = 1; for (; turn < Turns; turn += MathF.Tau) { float down = turn * High / Turns - Thick - y; if (down > -.5f) light = MathF.Min(light, .34f + .66f * Math.Clamp(down / 6.5f, 0, 1)); } return light;
    }
    private static float Crown(float a) => High + 1.2f + 2.6f * (Mason.Noise(new Vector2(MathF.Sin(a), MathF.Cos(a)) * 3.1f + new Vector2(9, 4)) - .4f);

    public override IEnumerable<float> Load(World world)
    {
        foreach (float part in _ways.Load(world)) yield return part * .06f; foreach (float part in SledgeLook.Pack([.. Loads.SelectMany(l => l).Distinct()])) yield return .06f + .04f * part;
        _drawn.Clear(); var look = DeepFinish.Stone(new(.35f, .10f, .45f, 0), .25f); var tone = new Vector3(.58f, .60f, .61f);
        // The wall, in quarters, so that what lies behind is left out. Its stones are larger than a man.
        const float Row = 1.95f; int rows = (int)((High + 5) / Row); const int Long = 64, Quarter = 16; float done = 0;
        for (int q = 0; q < Long / Quarter; q++)
        {
            var mason = new Mason(5100 + q); for (int row = 0; row < rows; row++)
            {
                for (int k = 0; k < Quarter; k++)
                {
                    float shift = row % 2 * .5f + .22f * Hash(row, 17), a = (q * Quarter + k + shift) * MathF.Tau / Long, b = a + MathF.Tau / Long, y = row * Row, z = y + Row; if (y > Crown((a + b) / 2) || Hole((a + b) / 2, y + .4f, .3f)) continue;
                    Set(mason, [At(b, R, y), At(a, R, y), At(a, R, z), At(b, R, z)], tone * ((1.02f - .02f * (row % 3)) * Under((a + b) / 2, y + Row / 2)), mason.Next(-.05f, .05f), 3.4f, .045f);
                }
                if (mason.Part(look) is { } part) _drawn.Add(Still(part, "tower-wall")); if (row % 2 == 1) yield return done += .008f;
            }
            if (mason.Mesh(look) is { } rest) _drawn.Add(Still(rest, "tower-wall")); yield return done;
        }
        // Behind the joints and in the choked archways it is dark.
        {
            var v = new List<Vertex>(); var o = new List<uint>(); for (int i = 0; i <= 96; i++) { float a = i * MathF.Tau / 96; var n = -Way(a); foreach (float y in (float[])[-1, High - .6f]) v.Add(new(At(a, R + (Choked.Any(c => Off(a, c) < 3) ? 2.6f : .14f), y), n, new(.08f, .08f, .08f, .2f), new(a * R, y))); } for (uint i = 0; i < 96; i++) if (!Open.Any(b => Off((i + .5f) * MathF.Tau / 96, b) < 2)) { uint a = i * 2; o.AddRange([a, a + 1, a + 3, a, a + 3, a + 2]); }
            // Above an open archway it goes on, down to the lintel.
            for (int i = 0; i < 96; i++) if (Open.Any(b => Off((i + .5f) * MathF.Tau / 96, b) < 2)) { uint at = (uint)v.Count; foreach (int k in (int[])[i, i + 1]) foreach (float y in (float[])[4.3f, High - .6f]) { float a = k * MathF.Tau / 96; v.Add(new(At(a, R + .14f, y), -Way(a), new(.08f, .08f, .08f, .2f), new(a * R, y))); } o.AddRange([at, at + 1, at + 3, at, at + 3, at + 2]); }
            // And within the stones of its frame, or the day shows between two of them.
            foreach (float b in Open) foreach (int k in (int[])[-1, 1])
            {
                var way = Way(b); var side = new Vector3(way.Z, 0, -way.X); uint at = (uint)v.Count; foreach (float off in (float[])[k > 0 ? Arch + .9f : -Arch - .03f, k > 0 ? Arch + .03f : -Arch - .9f]) foreach (float y in (float[])[-1, 4.3f]) v.Add(new(At(b, R + .3f, y) + Exact.Scale(side, off), -way, new(.08f, .08f, .08f, .2f), new(off, y))); bool seen = Vector3.Dot(Vector3.Cross(v[(int)at + 2].Position - v[(int)at].Position, v[(int)at + 3].Position - v[(int)at].Position), way) < 0; o.AddRange(seen ? [at, at + 2, at + 3, at, at + 3, at + 1] : [at, at + 3, at + 2, at, at + 1, at + 3]);
            }
            for (int i = 0; i < Cells; i++)
            {
                const float In = .13f; var (a, b, r, y, z) = (Turn(i), Turn(i + 1), Inner(i) + In, Rise(i), Rise(i + 1));
                foreach (var (p, q, w, x) in ((Vector3, Vector3, Vector3, Vector3)[])[(At(a, r, y - In), At(a, R, y - In), At(b, R, z - In), At(b, r, z - In)), (At(a, R, y - Thick + In), At(a, r, y - Thick + In), At(b, r, z - Thick + In), At(b, R, z - Thick + In)), (At(b, r, z - Thick + In), At(a, r, y - Thick + In), At(a, r, y - In), At(b, r, z - In))])
                {
                    uint at = (uint)v.Count; var n = Vector3.Normalize(Vector3.Cross(q - p, x - p)); foreach (var c in (Vector3[])[p, q, w, x]) v.Add(new(c, n, new(.08f, .08f, .08f, .2f), new(c.X, c.Z))); o.AddRange([at, at + 1, at + 2, at, at + 2, at + 3]);
                }
            }
            _drawn.Add(Still(new([.. v], [.. o]) { Shading = DeepFinish.Stone(new(0, 0, 0, 0), 0) }, "tower-dark"));
        }
        // The ramp: slabs above, blocks at its open side, and what one sees of it from below.
        var top = new Mason(5201); var edge = new Mason(5202); for (int i = 0; i < Cells; i++)
        {
            var (a, b, y, z) = (Turn(i), Turn(i + 1), Rise(i), Rise(i + 1)); float r = Inner(i); for (int k = Lost(i); k < Across; k++) { float p = R - Wide + k * Wide / Across, q = p + Wide / Across; Set(top, [At(a, p, y), At(a, q, y), At(b, q, z), At(b, p, z)], tone * 1.25f, top.Next(-.012f, .012f), 2.6f, .02f); }
            Set(edge, [At(b, r, z - Thick), At(a, r, y - Thick), At(a, r, y - .38f), At(b, r, z - .38f)], tone * 1.0f, -.03f, 3.2f, .035f); Set(edge, [At(b, r, z - .38f), At(a, r, y - .38f), At(a, r, y), At(b, r, z)], tone * 1.22f, .03f, 2.4f, .02f); Set(edge, [At(a, R, y - Thick), At(a, r, y - Thick), At(b, r, z - Thick), At(b, R, z - Thick)], tone * .55f, edge.Next(-.03f, .03f), 1.6f, .03f);
            if (Lost(i) > 0) { if (Lost(i - 1) == 0) Set(edge, [At(a, r, y - Thick), At(a, R - Wide, y - Thick), At(a, R - Wide, y), At(a, r, y)], tone * .9f, 0, 3, .05f); if (Lost(i + 1) == 0) Set(edge, [At(b, R - Wide, z - Thick), At(b, r, z - Thick), At(b, r, z), At(b, R - Wide, z)], tone * .9f, 0, 3, .05f); }
            if (i % 12 == 11) yield return done += .012f;
        }
        _drawn.Add(Still(top.Mesh(DeepFinish.Stone(new(.95f, 0, .5f, .5f), .4f))!, "tower-ramp")); _drawn.Add(Still(edge.Mesh(look)!, "tower-edge")); yield return done;
        {
            // The stones on the ice lie before one's feet, those that hold the ramp hang above.
            var points = new List<Vertex>(); var order = new List<uint>(); int seed = 1500; foreach (var (b, fine) in ((Marks.Block, float)[])[.. Bearers().Select(b => (b, b.At.Y > T.Y + 4 ? .15f : .075f)), .. Fallen().Select(b => (b, .065f))])
            {
                Marks.Hew(points, order, b, seed++, new Vector4(tone * .92f, 1), fine); if (points.Count > 60_000) Lay("tower-bearers"); if (seed % 3 == 0) yield return done += .001f;
            }
            Lay("tower-bearers"); void Lay(string id) { if (points.Count == 0) return; _drawn.Add(Still(new([.. points], [.. order]) { Shading = look }, id)); points.Clear(); order.Clear(); }
        }
        {
            // The ruins of the rim in four parts, and snow on whatever is flat. They stand 17 metres above and 20 away.
            var caps = new List<Instance>(); var all = Rim().ToArray(); int seed = 1700; for (int part = 0; part < 4; part++)
            {
                var points = new List<Vertex>(); var order = new List<uint>(); for (int i = part * all.Length / 4; i < (part + 1) * all.Length / 4; i++) { Marks.Hew(points, order, all[i], seed++, new Vector4(tone * (all[i].Raw > 0 ? .95f : .72f), 1), .24f); if (i % 3 == 0) yield return done; } _drawn.Add(Still(new([.. points], [.. order]) { Shading = look }, "tower-rim"));
            }
            foreach (var b in (Marks.Block[])[.. all, .. Fallen()])
            {
                if (b.Y.Y < .97f) continue; float thick = .14f + .16f * Hash(caps.Count, 61); var at = b.At + b.Y * (b.Half.Y - .04f); caps.Add(new(new(b.X.X * b.Half.X * .97f, b.X.Y * b.Half.X * .97f, b.X.Z * b.Half.X * .97f, 0, b.Y.X * thick, b.Y.Y * thick, b.Y.Z * thick, 0, b.Z.X * b.Half.Z * .97f, b.Z.Y * b.Half.Z * .97f, b.Z.Z * b.Half.Z * .97f, 0, at.X, at.Y, at.Z, 1), new(.3f, 0, 0, 1)));
            }
            _drawn.Add(new(Cap(), [.. caps]) { Id = "tower-caps", StaticTransforms = true });
        }
        // The one band of carvings. It climbs with the ramp, as high as two men, and what stands on it is larger than life.
        if (Relief.Band("story", 2, 210 / 3.4f, "coming") is { } carved)
        {
            const float Tall_ = 3.1f, Foot = 1.15f; const int Steps = 420, Up = 4; var v = new List<Vertex>(); var o = new List<uint>(); for (int i = 0; i <= Steps; i++) { float t = i / (float)Steps, a = From + .12f + t * (Turns - .3f), y = High * (a - From) / Turns + Foot; for (int k = 0; k <= Up; k++) { float u = k / (float)Up; v.Add(new(At(a, R - .07f, y + u * Tall_), -Way(a), new(tone * 1.06f, 1), new(-(a - From) * R * Halls.Band / Tall_, u * Halls.Band))); } }
            for (int i = 0; i < Steps; i++) { float a = From + .12f + (i + .5f) / Steps * (Turns - .3f), y = High * (a - From) / Turns + Foot; if (y + Tall_ > Crown(a)) continue; for (int k = 0; k < Up; k++) { uint p = (uint)(i * (Up + 1) + k), q = p + Up + 1; o.AddRange([q, p, p + 1, q, p + 1, q + 1]); } }
            _drawn.Add(Still(new([.. v], [.. o]) { Shading = carved }, "tower-band"));
        }
        // Two rows of stones stand out of the wall and hold the band between them.
        var frame = new Mason(5203); for (int i = 2; i < Cells - 2; i++)
        {
            var (a, b) = (Turn(i), Turn(i + 1)); foreach (float up in (float[])[1.15f - .42f, 1.15f + 3.1f])
            {
                float y = Rise(i) + up, z = Rise(i + 1) + up; const float H = .42f, Out = .30f; if (z + H > Crown((a + b) / 2)) continue; Set(frame, [At(b, R - Out, z), At(a, R - Out, y), At(a, R - Out, y + H), At(b, R - Out, z + H)], tone * 1.12f, 0, 2.4f, .02f); Set(frame, [At(b, R - Out, z + H), At(a, R - Out, y + H), At(a, R, y + H), At(b, R, z + H)], tone * 1.25f, 0, 1.6f, .02f); Set(frame, [At(b, R, z), At(a, R, y), At(a, R - Out, y), At(b, R - Out, z)], tone * .5f, 0, 1.6f, .02f);
            }
            if (i % 16 == 0) yield return done += .004f;
        }
        _drawn.Add(Still(frame.Mesh(look)!, "tower-frame"));
        yield return .9f;
        {
            var v = new List<Vertex>(); var o = new List<uint>(); for (int r = 0; r <= Rings; r++) for (int k = 0; k < Parts; k++) { var p = Lies(r, k); float x = p.X - T.X, z = p.Z - T.Z, snow = Snowed(x, z); const float e = .3f; var n = Vector3.Normalize(new(Floor(x - e, z) - Floor(x + e, z), 2 * e, Floor(x, z - e) - Floor(x, z + e))); v.Add(new(p, n, new(.10f + .9f * snow, .5f, 1 - snow, 1), new(x, z))); }
            for (int r = 0; r < Rings; r++) for (int k = 0; k < Parts; k++) { uint a = (uint)(r * Parts + k), b = (uint)(r * Parts + (k + 1) % Parts), c = a + Parts, d = b + Parts; o.AddRange([a, c, d, a, d, b]); } _drawn.Add(Still(new([.. v], [.. o]) { Shading = Snow.Ground }, "tower-floor"));
        }
        foreach (float share in Sheet.Load()) yield return .9f + .1f * share;
        yield return 1;
    }

    /// <summary>A place on the ramp, a turn around the middle that lies between <see cref="From"/> and its end, away from the broken edge.</summary>
    public static Vector3 Ramp(float turn) => At(turn, R - Wide + 1.75f, (turn - From) / Turns * High);
    /// <summary>The fact that says that the tarpaulin is off.</summary>
    public const string Bare = "petrol.bare";
    public override void Tick(World world) => Sheet.Tick(world.Facts.Contains(Bare) ? 1 : world.Role is Walk { Aimed.Id: "tarpaulin" } walk ? walk.Share * .55f : 0);
    public override void Draw(Scene scene, World world, in Sight sight)
    {
        _ways.Draw(scene, world, sight); if (Vector3.Distance(sight.Eye, T) > 75) return; foreach (var batch in _drawn) scene.Batches.Add(batch); for (int i = 0; i < 3; i++) SledgeLook.Still(scene, Pose(i), Loads[i]); Sheet.Draw(scene, sight); _heap.Draw(scene, () => DeepFinish.Stone(new(.42f, .10f, .45f, 0), .25f)); _rubble.Draw(scene, () => DeepFinish.Stone(new(.5f, 0, .4f, 0), .2f, 0, "slate"));
        // The snow throws the sky back, from below and from every side: without it whoever stands before the wall is a black shape.
        int lit = 0; foreach (var being in world.Beings) { var way = sight.Eye - being.Feet; way.Y = 0; float far = way.Length(); if (being is not (Person or OldOne) || far is > 16 or < .5f || Vector3.Distance(being.Feet with { Y = T.Y }, T) > R - 1 || lit++ > 2) continue; sight.Lights.Add(LocalLight.Point(being.Feet + way / far * 1.3f + new Vector3(0, .45f, 0), new Vector3(.62f, .76f, 1) * 1.6f, 4.2f) with { Specular = 0, Scatter = 0 }); }
    }
}
