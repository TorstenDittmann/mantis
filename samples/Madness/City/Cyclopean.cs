using System.Numerics;
using Mantis.Rendering;
using Mantis.Core;
using System.Runtime.InteropServices;

namespace MantisProject;

/// <summary>
/// Houses of the great city as one meets them on foot: walls of blocks between four and eleven feet long, laid without mortar and worn round by the wind.
/// Each house is a plain box for whoever walks. Its picture keeps to the box as high as a man can reach, and leans out over the street above that.
/// </summary>
internal sealed class Cyclopean : Place
{
    /// <summary>One house. Doors are filled with ice, and a ruin has lost stones along its top.</summary>
    private readonly record struct House(Vector3 Low, Vector3 High, float Street, bool Ruin, int Seed)
    {
        /// <summary>Up to here the house is full of ice and rubble.</summary>
        public float Core => High.Y - (Ruin ? MathF.Min((High.Y - Low.Y) * .5f, Plan == null ? 9 : 2.5f) : .1f);
        /// <summary>The way its stones are cut.</summary>
        public Cut Cut { get; init; } = new();
        /// <summary>The corners of a house that is no box, the way round in which X follows Z. Around its middle it gets narrower by this share for each metre.</summary>
        public Vector2[]? Plan { get; init; }
        public float Taper { get; init; }
        public Vector2 Middle => new((Low.X + High.X) / 2, (Low.Z + High.Z) / 2);
        public float Share(float y) => Plan == null ? 1 : MathF.Max(.02f, 1 - Taper * MathF.Max(0, y - Low.Y));
        public int Sides => Plan?.Length ?? 4;
        public Vector2 Corner(int k) { if (Plan != null) return Plan[k % Plan.Length]; return (k % 4) switch { 0 => new(High.X, Low.Z), 1 => new(Low.X, Low.Z), 2 => new(Low.X, High.Z), _ => new(High.X, High.Z) }; }
        /// <summary>From here on nobody comes near a stone, and it needs fewer corners.</summary>
        public float Far => Plan != null ? Low.Y : Street > -999 ? Street + 13 : float.MaxValue;
    }
    /// <summary>How the stones of a house are cut: how large they are, how well they fit (1 is worn, 0 is as on the first day), their colour, and whether they are black and polished.</summary>
    internal sealed record Cut(float Grain = 1, float Worn = 1, bool Black = false) { public Vector3 Tone { get; init; } = Vector3.One; }
    private readonly List<House> _houses = []; private Mesh? _spikes; private Mesh[] _sheaf = []; private Instance[] _hang = [];

    /// <summary>The way of the player's eyes. Stones far from it, and those that turn their back to it, are simpler. Without a way all are fine.</summary>
    public Vector3[] Way { get; init; } = [];
    // How far a place is from that way, and 1000 when it cannot be seen from the nearest point of it.
    private float Off(Vector3 at, Vector3 outward)
    {
        if (Way.Length == 0) return 0; var best = Way[0]; float most = float.MaxValue; for (int i = 0; i + 1 < Way.Length; i++) { var (a, b) = (Way[i], Way[i + 1]); var way = b - a; var p = a + way * Math.Clamp(Vector3.Dot(at - a, way) / way.LengthSquared(), 0, 1); float far = Vector3.DistanceSquared(p, at); if (far < most) (most, best) = (far, p); }
        foreach (var p in Way) if (Vector3.Dot(p - at, outward) > .3f) return MathF.Sqrt(most); return 1000;
    }

    /// <summary>Raise a house. The height of the street says where its doors stand and up to where the wall must keep to the box.</summary>
    public void Add(Level level, Vector3 low, Vector3 high, float street, bool ruin, Cut? cut = null)
    {
        (low, high) = (Vector3.Min(low, high), Vector3.Max(low, high)); level.Box(low, high); _houses.Add(new(low, high, street, ruin, _houses.Count * 37 + 5) { Cut = cut ?? new() });
    }
    /// <summary>A part that stands high up on a house: a drum, a cone, a star or a needle, by the corners of its plan about its foot.</summary>
    /// <param name="top">How wide it still is at its top, as a share of its foot.</param>
    public void Tower(Level level, Vector3 foot, float high, Vector2[] plan, float top = 1, Cut? cut = null, bool ruin = false)
    {
        var solid = new List<RigidShape>(); for (int k = 0; k < plan.Length; k++)
        {
            var (a, b) = (plan[k], plan[(k + 1) % plan.Length]); var half = new Vector3(0, high / 2, 0); Vector3 P(Vector2 p, float share, float y) => new Vector3(p.X * share, y, p.Y * share) - half; solid.Add(RigidShape.Convex(ConvexHull.FromPoints([P(default, 1, 0), P(a, 1, 0), P(b, 1, 0), P(default, 1, high), P(a, top, high), P(b, top, high)]), half));
        }
        level.Solid([.. solid], foot, null, Stuff.Stone); float wide = plan.Max(p => MathF.Max(MathF.Abs(p.X), MathF.Abs(p.Y))); var middle = new Vector2(foot.X, foot.Z);
        _houses.Add(new(foot - new Vector3(wide, 0, wide), foot + new Vector3(wide, high, wide), -1000, ruin, _houses.Count * 37 + 5) { Cut = cut ?? new(), Plan = [.. plan.Select(p => p + middle)], Taper = (1 - top) / high });
    }
    /// <summary>A plan with so many corners. With <paramref name="deep"/> below 1 there are as many hollows between them.</summary>
    public static Vector2[] Round(int points, float radius, float deep = 1, float turn = 0)
    {
        int n = deep < 1 ? points * 2 : points; var at = new Vector2[n]; for (int k = 0; k < n; k++) { var (sin, cos) = Exact.SinCos(turn + k * MathF.Tau / n); at[k] = (deep < 1 && k % 2 == 1 ? radius * deep : radius) * new Vector2(sin, cos); } return at;
    }

    private readonly List<(Matrix4x4 At, int Kind)> _sheaves = [];
    // How much of a star stone still stands.
    private static readonly float[] Left = [1, .62f, .34f, .62f, .34f];
    /// <summary>A stone with five edges, a little thicker in its middle and as tall as something that stands. A broken one has its head beside it.</summary>
    public void Sheaf(Level level, Vector3 foot, int broken = 0) { level.Box(foot - new Vector3(.33f, .1f, .33f), foot + new Vector3(.33f, 2.4f * Left[broken], .33f)); _sheaves.Add((Matrix4x4.CreateRotationY(_sheaves.Count * 1.7f) * Matrix4x4.CreateTranslation(foot), broken)); }
    /// <summary>The stump of a great column with five edges. It fills a box of twice its radius.</summary>
    public void Stump(Level level, Vector3 foot, float radius, float high, float turn)
    {
        int kind = 3 + (_sheaves.Count & 1); level.Solid([RigidShape.Box(new(radius, high / 2 + .4f, radius))], foot + new Vector3(0, high / 2 - .4f, 0), Exact.Turn(Vector3.UnitY, turn), Stuff.Stone);
        _sheaves.Add((Matrix4x4.CreateTranslation(0, .02f, 0) * Matrix4x4.CreateScale(radius / .31f, high / (2.4f * Left[kind]), radius / .31f) * Matrix4x4.CreateFromQuaternion(Exact.Turn(Vector3.UnitY, turn)) * Matrix4x4.CreateTranslation(foot - new Vector3(0, .5f, 0)), kind));
    }
    private static Mesh Bound(ShaderMaterial look, int broken)
    {
        // Seen from above it is a star with five blunt points. Dots in groups of five are cut into its flat sides, and its edges have lost pieces.
        bool great = broken >= 3; int seed = broken; var pile = new Pile(); Star(0, Left[broken], broken, Matrix4x4.Identity);
        if (broken is 1 or 2) Star(Left[broken] + .02f, 1, broken + 7, Matrix4x4.CreateTranslation(0, -2.4f * Left[broken] - .1f, 0) * Matrix4x4.CreateRotationZ(1.46f) * Matrix4x4.CreateRotationY(broken * 2.2f) * Matrix4x4.CreateTranslation(new Vector3(MathF.Sin(broken * 2.2f + 1.3f), 0, MathF.Cos(broken * 2.2f + 1.3f)) * .75f + new Vector3(0, .22f, 0)));
        return pile.Mesh(look)!;
        void Star(float from, float to, int own, Matrix4x4 place)
        {
            seed = own; bool whole = to == 1; int round = great ? 120 : 80, rows = (int)((to - from) * (great ? 170 : 70)) + 6; var net = new Vector3[(round + 1) * (rows + 1)]; var dark = new float[net.Length]; var edge = new float[round + 1]; var brink = new float[round + 1]; for (int j = 0, n = 0; j <= rows; j++) for (int i = 0; i <= round; i++, n++)
            {
                float a = -i * MathF.Tau / round, t = float.Lerp(from, whole ? 1 : to + .05f, MathF.Min(1, j / (whole ? rows - 3f : rows))), y = 2.4f * t, r = Side(a, y, out dark[n]);
                // A whole one closes in a worn dome. A broken one ends at the break, and has a face of its own there with a sharp edge around it.
                if (whole) { float end = MathF.Max(0, j - (rows - 3)) / 3f; y += .05f * end; r *= 1 - end; }
                else { float rim = Plain(a, to), top = 2.4f * to + Break(MathF.Sin(a) * rim, MathF.Cos(a) * rim, seed); if (y > top || j == rows) { y = top; r = Side(a, y, out dark[n]); } }
                if (j == rows) (edge[i], brink[i]) = (r, y); if (from > 0 && j == 0) r = 0; if (from == 0 && t < .04f) r *= 1.12f;
                net[n] = Vector3.Transform(new(MathF.Sin(a) * r, y - (from == 0 ? .1f * MathF.Max(0, 1 - t / to) : 0), MathF.Cos(a) * r), place);
            }
            pile.Net(net, round + 1, new(1.7f, 1.8f, 1.66f), i => dark[i]); if (whole) return;
            const int Rings = 14; var face = new Vector3[(round + 1) * (Rings + 1)]; for (int j = 0, n = 0; j <= Rings; j++) for (int i = 0; i <= round; i++, n++)
            {
                float a = -i * MathF.Tau / round, r = edge[i] * (1 - j / (float)Rings), x = MathF.Sin(a) * r, z = MathF.Cos(a) * r; face[n] = Vector3.Transform(new(x, j == 0 ? brink[i] : 2.4f * to + Break(x, z, seed) - (j is > 0 and < Rings ? .010f * Range.Noise(x * 45 + seed, z * 45) : 0), z), place);
            }
            pile.Net(face, round + 1, new(1.9f, 1.95f, 1.8f), _ => 1);
        }
        static float Off(float a) { float turn = a / MathF.Tau * 5; return MathF.Abs(turn - MathF.Round(turn)) * 2; }
        static float Plain(float a, float t) => (.215f + .075f * MathF.Exp(-MathF.Pow((t - .45f) / .27f, 2))) * (1.13f - .42f * MathF.Pow(Off(a), .75f));
        // How far the side is from the middle at this height, and how open it lies there.
        float Side(float a, float y, out float open)
        {
            float off = Off(a), x = MathF.Sin(a) * 3, z = MathF.Cos(a) * 3, r = Plain(a, y / 2.4f);
            r -= .055f * Soft(.62f, great ? .67f : .8f, Range.Noise(x + seed * 5, y * 2.3f + z)) * Soft(.5f, 0, off) + .012f * Range.Noise(x * 4 + seed, y * 9 + z * 4); open = 1;
            // A great one is built of drums that have shifted a little, with a joint between them.
            if (great) { float drum = y / .27f, bed = MathF.Abs(drum - MathF.Round(drum)), joint = Soft(.035f, .012f, bed); r += .012f * (H((int)MathF.Floor(drum), seed, 71) - .5f) - .016f * joint; open -= .7f * joint; }
            float cut = 0; for (int g = 0; g < 4; g++) { float v = (y - .55f - g * .45f) / .05f, u = (off - 1) * 3.2f; for (int q = 0; q < 5; q++) { float b = q * MathF.Tau / 5, du = u - 1.7f * MathF.Sin(b) * .55f, dv = v - 1.7f * MathF.Cos(b); cut = MathF.Max(cut, 1 - (du * du * 1.5f + dv * dv) / .45f); } }
            r -= .022f * Math.Clamp(cut * 2, 0, 1); open *= 1 - .75f * Math.Clamp(cut * 2, 0, 1); return r;
        }
        // Hard stone breaks along flat faces: the lowest of a few leaning planes is what is left.
        static float Break(float x, float z, int seed)
        {
            float low = .05f + .35f * x - .15f * z; for (int k = 0; k < 5; k++) { float a = (k + H(k, seed, 72) * .8f) * MathF.Tau / 5, lean = .3f + .7f * H(k, seed, 73); low = MathF.Min(low, .07f + .10f * H(k, seed, 74) - lean * (MathF.Sin(a) * x + MathF.Cos(a) * z)); }
            return low - .03f;
        }
    }

    private sealed class Pile
    {
        private readonly List<Vertex> _points = []; private readonly List<uint> _order = [];
        /// <summary>A net of points, `wide` in each row, with normals from the net itself.</summary>
        public void Net(Vector3[] at, int wide, Vector3 colour, Func<int, float> open, Func<Vector3, float>? tone = null)
        {
            int high = at.Length / wide; uint first = (uint)_points.Count; for (int j = 0, n = 0; j < high; j++) for (int i = 0; i < wide; i++, n++)
            {
                var u = at[j * wide + Math.Min(i + 1, wide - 1)] - at[j * wide + Math.Max(i - 1, 0)]; var v = at[Math.Min(j + 1, high - 1) * wide + i] - at[Math.Max(j - 1, 0) * wide + i]; var normal = Vector3.Cross(u, v); float l = normal.Length(); _points.Add(new(at[n], l > 1e-9f ? normal / l : Vector3.UnitY, new(colour * (tone?.Invoke(at[n]) ?? 1), open(n)), new(at[n].X, at[n].Z)));
            }
            for (int j = 0; j + 1 < high; j++) for (int i = 0; i + 1 < wide; i++) { uint a = first + (uint)(j * wide + i), b = a + 1, c = a + (uint)wide, d = c + 1; _order.AddRange([a, b, d, a, d, c]); }
        }
        /// <summary>Put another pile on top of this one.</summary>
        public void Take(Pile other) { uint first = (uint)_points.Count; _points.AddRange(other._points); foreach (uint i in other._order) _order.Add(first + i); }
        public int Points => _points.Count;
        public Mesh? Mesh(ShaderMaterial look) => _points.Count == 0 ? null : new([.. _points], [.. _order]) { Shading = look };
    }

    private static float H(int a, int b, int c) => Masonry.Hash(a, b, 3100 + c);
    private static float Soft(float a, float b, float x) => Range.Smooth(a, b, x);

    // The band above the doors: a line of zigzag below and above, and between them groups of dots, always in fives. `t` runs from its foot to its top.
    private static float Carved(float s, float t, int seed)
    {
        float saw = MathF.Abs(s / .34f - MathF.Floor(s / .34f) - .5f) * .16f, cut = 0; cut = MathF.Max(cut, 1 - MathF.Abs(t - .10f - saw) / .045f); cut = MathF.Max(cut, 1 - MathF.Abs(t - .74f - saw) / .045f); int group = (int)MathF.Floor(s / 1.15f); float x = s - (group + .5f) * 1.15f, y = (t - .49f) * 1.05f;
        if (H(seed, group, 25) > .14f) for (int q = 0; q < 5; q++) { float a = q * MathF.Tau / 5 + 6.28f * H(seed, group, 26), far = q < 4 || H(seed, group, 27) > .3f ? .165f : 0; float dx = x - far * MathF.Sin(a), dy = y - far * MathF.Cos(a); cut = MathF.Max(cut, 1.3f * (1 - (dx * dx + dy * dy) / .0056f)); }
        float worn = Soft(.25f, .6f, Range.Noise(s / 2.7f + seed * 5, 4.4f)); return -.055f * Math.Clamp(cut, 0, 1) * (.35f + .65f * worn);
    }
    private static List<float> Doors(int seed, float length) { var doors = new List<float>(); for (float s = 2.5f + 4 * H(seed, 0, 1); s < length - 4; s += 6.5f + 6 * H(seed, doors.Count, 2)) doors.Add(s); return doors; }
    /// <summary>The door in the east wall of a house that is nearest to a place: the middle of its sill, and it looks along +X.</summary>
    public Vector3 Door(Vector3 near)
    {
        var best = near; float most = float.MaxValue; foreach (var h in _houses) if (MathF.Abs(h.High.X - near.X) < .1f) foreach (float d in Doors(h.Seed * 8 + 3, h.High.Z - h.Low.Z)) { var at = new Vector3(h.High.X, h.Street, h.High.Z - d - .95f); if (Vector3.Distance(at, near) < most) (best, most) = (at, Vector3.Distance(at, near)); } return best;
    }

    // One side of a house, from one corner to the next, with the street to its right hand.
    private void Side(Pile stone, Pile ice, Pile snow, List<Instance> hang, House h, int side, Vector2 from, Vector2 to, int odd)
    {
        // How far a face runs on at each end when it lies further out, so that it meets the face around the corner.
        float Meet(int k) { var (a, b, c) = (h.Corner(k + h.Sides - 1), h.Corner(k), h.Corner(k + 1)); var u = Vector2.Normalize(b - a); var v = Vector2.Normalize(c - b); return (u.X * v.Y - u.Y * v.X) * -1 / (1 + Vector2.Dot(u, v)); } float meet0 = Meet(side), meet1 = Meet(side + 1);
        float length = Vector2.Distance(from, to); var along = (to - from) / length; var outward = new Vector2(-along.Y, along.X); int seed = h.Seed * 8 + side; float grain = h.Cut.Grain, old = h.Cut.Worn; float tall = h.High.Y - h.Low.Y; bool street = h.Low.Y < h.Street + 1 && h.High.Y > h.Street + 4;
        Vector3 On(float s, float y, float d) { var p = from + along * s; if (h.Plan != null) p = h.Middle + (p - h.Middle) * h.Share(y); p += outward * d; return new(p.X, y, p.Y); }
        // No joint is straight. All stones follow the same bends, so that they still fit.
        Vector3 Bent(float s, float y, float d)
        {
            float ends = Soft(0, 1.4f, MathF.Min(s, length - s)), levels = Soft(0, 1, MathF.Min(y - h.Low.Y, h.High.Y - y)) * (street ? Soft(0, .8f, MathF.Abs(y - h.Street)) : 1);
            return On(s + .62f * ends * (Range.Noise(s / 1.9f + seed, y / 1.3f) - .5f) + .16f * ends * (Range.Noise(s / .5f, y / .45f + seed) - .5f), y + .58f * ends * levels * (Range.Noise(s / 2.4f + seed * 3, y / 1.7f + 9) - .5f) + .13f * ends * levels * (Range.Noise(s / .45f + 5, y / .5f + seed) - .5f), d);
        }
        // Above the reach of a man each few courses step out, so that the street gets narrower toward the sky.
        float Lean(float y) { float over = y - h.Street; return !street || over < 3.2f ? 0 : .38f * MathF.Floor(1 + (over - 3.2f) / 4.4f); }
        var doors = street ? Doors(seed, length) : [];
        // The courses. The first two are as high as a door.
        var rows = new List<float> { h.Low.Y }; if (street) { rows.Add(h.Street); rows.Add(h.Street + 1.35f); rows.Add(h.Street + 2.7f); rows.Add(h.Street + 3.75f); } while (rows[^1] < h.High.Y - .9f) rows.Add(MathF.Min(h.High.Y, rows[^1] + grain * (1.15f + 1.15f * H(h.Seed, rows.Count, 3)))); if (rows[^1] < h.High.Y) rows[^1] = h.High.Y; // The top has worn down in long waves, straight through whatever stone was in the way. Two sides of a house meet at one height.
        float Corner(int k) => .45f * MathF.Pow(H(h.Seed, k % h.Sides, 42), 1.5f);
        float Worn(float s) { float w = .85f * MathF.Pow(Range.Noise(s / 13 + seed * 7, 3.3f), 1.7f), near = MathF.Min(7, length * .4f); return float.Lerp(float.Lerp(Corner(side + 1), w, Soft(0, near, length - s)), Corner(side), Soft(near, 0, s)); }
        float Crest(float s) => !h.Ruin ? 99 : MathF.Max(MathF.Min(h.High.Y, h.Street + 3.4f), h.High.Y - MathF.Min(MathF.Min(tall * .5f, 9), (h.High.Y - h.Street) * .33f) * (Worn(s) + Soft(0, .8f, MathF.Min(s, length - s)) * (.10f * Range.Noise(s / 2.3f + seed, 8.1f) + .03f * Range.Noise(s / .5f, seed))));
        float Out(float s, float d) => s <= 0 ? -d * meet0 : s >= length - .001f ? length + d * meet1 : s;
        for (int k = 0; k + 1 < rows.Count; k++)
        {
            float y0 = rows[k], y9 = rows[k + 1]; if ((k & 1) != odd || y9 <= h.Street - .8f) continue; bool door = street && k is 1 or 2, lintel = street && k == 3, band = street && k == 4;
            var cuts = new List<float> { 0 }; int n = 0; float next = 0; while (next < length)
            {
                float wide = 1.6f + 1.2f * H(seed, k * 64 + n, 4); if (!lintel) wide = grain * (1.3f + 2.1f * H(seed, k * 64 + n, 4)); n++; float end = next + wide;
                foreach (float d in doors) { float a = lintel ? d - .8f : d, b = lintel ? d + 2.7f : d + 1.9f; if (!door && !lintel) break; if (next < a - .01f && end > a - .7f) { end = a; break; } if (next >= a - .01f && next < b - .01f) { end = b; break; } }
                if (end > length - .8f) end = length; cuts.Add(end); next = end;
            }
            for (int j = 0; j + 1 < cuts.Count; j++)
            {
                float y1 = y9, s0 = cuts[j], s1 = cuts[j + 1]; 
                // Time takes whole stones, and only a few of those that are left are broken across.
                float rest = !h.Ruin ? 99 : Crest(s0 <= 0 ? 0 : s1 >= length - .001f ? length : (s0 + s1) / 2) + (s0 <= 0 || s1 >= length - .001f ? 0 : grain * .9f * (H(seed, k * 64 + j, 65) - .5f)), c0 = y1, c1 = y1; if (k > 0 && rest < (y0 + y1) / 2) continue; if (h.Ruin && rest < y1 + .6f && s0 > 0 && s1 < length - .001f && H(seed, k * 64 + j, 66) < .45f) { float bite = (y1 - y0) * .55f * H(seed, k * 64 + j, 67); if (H(seed, k * 64 + j, 68) < .5f) c0 -= bite; else c1 -= bite; } bool open = door && doors.Exists(d => s0 > d - .02f && s0 < d + .5f && s1 < d + 2.1f), window = !open && y0 > h.Street + 5 && H(seed, k * 64 + j, 6) < .045f, top = y1 + .1f >= h.High.Y || MathF.Min(rest, MathF.Min(Crest(s0), Crest(s1))) < y1 + 1.6f * grain; float Rim(float s) => float.Lerp(c0, c1, Math.Clamp((s - s0) / (s1 - s0), 0, 1));
                if (open) { if (k == 2) continue; y1 = c0 = c1 = rows[3]; } bool burrow = !open && street && k == 1 && s1 - s0 > 1.5f && H(seed, k * 64 + j, 28) < .3f;
                bool first = s0 <= 0, last = s1 >= length - .001f; // The stones at a corner lie as far out as those around it.
                (int whose, int which) = first ? (h.Seed * 8 + 7, k * 64 + side) : last ? (h.Seed * 8 + 7, k * 64 + (side + 1) % h.Sides) : (seed, k * 64 + j); float lean = Lean(y0 + .05f), push = lean + (y0 < h.Street + 3 ? -.05f + .05f * H(whose, which, 7) : -.04f + .06f * H(whose, which, 7) + .22f * MathF.Pow(H(whose, which, 7), 24)) + (band ? .16f : 0), hole = open ? MathF.Min(h.High.X - h.Low.X, h.High.Z - h.Low.Z) > 7 ? 2.1f : .95f : window ? .8f : 0; float tone = .74f + .20f * H(seed, k * 64 + j, 8) * H(seed, k * 64 + j, 18) + .08f * H(seed, k, 19); tone *= .72f + .5f * Range.Noise(s0 / 9 + seed, y0 / 5) + (H(seed, k * 64 + j, 24) < .05f ? .16f : 0);  var colour = h.Cut.Tone * new Vector3(tone, tone * (.96f + .05f * H(seed, k * 64 + j, 9)), tone * (.90f + .10f * H(seed, k * 64 + j, 10)));
                float off = Off(On((s0 + s1) / 2, y0 + .5f, 0), new(outward.X, 0, outward.Y)); bool far = y0 > h.Far || off > 9; band &= !far; burrow &= !far; float[] Steps(float size) { if (far) { float rim = .07f * MathF.Max(.4f, old); if (off > 55) return [0, rim, size - rim, size]; int some = Math.Max(1, (int)(size / 1.6f)); return [0, rim, rim * 2.5f, .. Enumerable.Range(1, some).Select(q => size * q / (some + 1f)), size - rim * 2.5f, size - rim, size]; } if (band || burrow) { int fine = Math.Max(4, (int)(size / .055f)); return [.. Enumerable.Range(0, fine + 1).Select(q => size * q / fine)]; } float worn = .035f + .05f * H(seed, k * 64 + j, 11); int m = Math.Max(2, (int)(size / .30f)); var t = new List<float> { 0, worn * .35f, worn, worn * 2.4f }; for (int q = 1; q < m; q++) { float at = size * q / m; if (at > worn * 3.2f && at < size - worn * 3.2f) t.Add(at); } t.AddRange([size - worn * 2.4f, size - worn, size - worn * .35f, size]); return [.. t]; }
                // Some stones still have the sharp edge of the first day, others are worn round or have lost a corner, and none lies quite flat.
                float soft = old * MathF.Pow(H(whose, which, 61), 1.6f), broad = .035f + .21f * soft, deep = (.03f + .10f * soft) * (.3f + .7f * old), hurt = MathF.Pow(H(seed, k * 64 + j, 62), 2 + 3 * (1 - old)), tilt = old * .07f * (H(seed, k * 64 + j, 63) - .5f), nod = old * .07f * (H(seed, k * 64 + j, 64) - .5f);
                float[] us = Steps(s1 - s0), vs = Steps(y1 - y0); int wide = us.Length; var net = new Vector3[wide * vs.Length]; var clear = new float[net.Length];
                for (int b = 0, i = 0; b < vs.Length; b++) for (int a = 0; a < wide; a++, i++)
                {
                    float ahead = first ? us[a] : 9, behind_ = last ? s1 - s0 - us[a] : 9, turn_ = MathF.Min(ahead, behind_), calm = Soft(.02f, .4f, turn_), edge = MathF.Min(MathF.Min(first ? 9 : us[a], last ? 9 : s1 - s0 - us[a]), MathF.Min(vs[b], y1 - y0 - vs[b])), s = s0 + us[a], y = y0 + vs[b], rough = calm * (.15f + .85f * old) * (.045f * (Range.Noise(s * 2.1f + seed, y * 2.1f) - .6f) + .02f * (Range.Noise(s * 7 + seed, y * 7) - .5f)), corner = MathF.Min(us[a], s1 - s0 - us[a]) + MathF.Min(vs[b], y1 - y0 - vs[b]), chip = calm * MathF.Min(1, old * 1.3f) * (.06f + .10f * hurt) * Soft(.18f + .34f * hurt, .02f, corner + .35f * Range.Noise(s * 3 + seed * 3, y * 3));
                    float round = deep * (1 - MathF.Sqrt(1 - MathF.Pow(1 - MathF.Min(1, edge / broad), 2) * .98f)), upper = Soft(.22f, 0, y1 - y0 - vs[b]); round += .06f * upper * upper * (.3f + soft) + calm * tilt * (us[a] / (s1 - s0) - .5f) + .10f * (.3f + old) * MathF.Pow(1 - Soft(0, .22f, turn_), 2) + calm * nod * (vs[b] / (y1 - y0) - .5f); if (far && edge > .01f) edge = 9; float d = push + rough - round - chip; if (hole > 0) d = push - .10f - hole * Soft(.02f, .06f, edge); if (burrow) { float dx = us[a] - (s1 - s0) / 2, dy = vs[b] - .5f, turn = MathF.Atan2(dx, dy), five = MathF.Sqrt(dx * dx + dy * dy) * MathF.Cos(turn - MathF.Tau / 5 * MathF.Round(turn / (MathF.Tau / 5))); d -= 1.9f * Soft(.44f, .41f, five) + .05f * Soft(.56f, .53f, five); } if (band) d += Carved(s, (y - y0) / (y1 - y0), seed); d = float.Lerp(lean - (y0 > h.Street + 5 ? .10f : .20f), d, Soft(-.001f, .022f, edge)); if (first) s -= d * meet0 * (1 - us[a] / (s1 - s0)); if (last) s += d * meet1 * us[a] / (s1 - s0); net[i] = Bent(s, open ? y : MathF.Min(y, Rim(us[a] + s0)), d); clear[i] = hole > 0 ? edge < .03f ? .5f : .12f : d < lean - .5f ? .06f : Soft(-.02f, .13f, edge);
                }
                stone.Net(net, wide, hole > 0 ? colour * .55f : colour, i => clear[i], street ? at => { float up = at.Y - h.Street - .5f * Range.Noise(at.X / 2 + at.Z / 2, seed); return .5f + 1.05f * Soft(.35f, .8f, up) + 1.3f * Soft(.9f, 1.3f, up) * Soft(2.6f, 1.6f, up) + .5f * Soft(3.5f, 11, up); } : null);
                // High up there were more windows once than time has left open.
                bool closed = hole == 0 && !burrow && tall > 12 && y0 > h.Street + 9 && s1 - s0 > 1.3f && H(seed, k * 64 + j, 82) < .15f;
                if (window || closed)
                {
                    // Where a light can stand behind a hole, see Lights.
                    const int Fine = 5; float middle = (s0 + s1) / 2, half = closed ? MathF.Min(.55f, (s1 - s0) / 2 - .3f) : (s1 - s0) / 2 - .06f, rim = closed ? .22f * (y1 - y0) : .06f, deepest = closed ? push + .10f : push - .06f - hole; var pane = new Vertex[Fine * Fine];
                    for (int b = 0, i = 0; b < Fine; b++) for (int a = 0; a < Fine; a++, i++) { float s = middle + half * (a / (Fine - 1f) * 2 - 1), y = float.Lerp(y0 + rim, y1 - rim, b / (Fine - 1f)); pane[i] = new(Bent(s, y, deepest), new(outward.X, 0, outward.Y), new(H(seed, k * 64 + j, 81), y1 - y0 - 2 * rim, 0, 1), new(s - middle, y - y0 - rim)); }
                    // What it throws on the stones around it lies close before them, twice as large.
                    const float Spill = 1.7f; var glow = new Vertex[Fine * Fine]; for (int b = 0, i = 0; b < Fine; b++) for (int a = 0; a < Fine; a++, i++) { float s = middle + (half + Spill) * (a / (Fine - 1f) * 2 - 1), y = float.Lerp(y0 + rim - Spill, y1 - rim + Spill, b / (Fine - 1f)); glow[i] = new(Bent(s, y, push + .30f), pane[i].Normal, pane[i].Color with { Z = half }, new(s - middle, y - y0 - rim)); }
                    _panes.Add((seed, k * 64 + j, [.. pane, .. glow]));
                }
                // Close behind the joints lies more stone, bent as they are. Whoever looks up from the street sees no sky between two rows.
                if (hole == 0 && !burrow)
                {
                    int Wide = far ? 3 : 7, High = far ? 2 : 4; var behind = new Vector3[Wide * High]; for (int b = 0, i = 0; b < High; b++) for (int a = 0; a < Wide; a++, i++)
                    {
                        float s = float.Lerp(MathF.Max(.32f, s0 - .07f), MathF.Min(length - .32f, s1 + .07f), a / (Wide - 1f)), y = float.Lerp(MathF.Max(h.Low.Y, y0 - .07f), y1 + .07f, b / (High - 1f)); behind[i] = Bent(s, MathF.Min(MathF.Min(y, h.High.Y - .02f), Rim(s) - .04f), lean - .30f - .06f * b / (High - 1f));
                    }
                    stone.Net(behind, Wide, new(.16f), _ => 0);
                }
                // What is left of the top shows its whole thickness, with snow on it.
                if (top) stone.Net([Bent(Out(s0, push), c0 - .03f, push - .05f), Bent(Out(s1, push), c1 - .03f, push - .05f), Bent(s0, c0 + .02f, -.6f), Bent(s1, c1 + .02f, -.6f), Bent(s0, c0 - .02f, -1.7f), Bent(s1, c1 - .02f, -1.7f), Bent(s0, y0 - .5f, -1.8f), Bent(s1, y0 - .5f, -1.8f)], 2, colour, _ => 1);
                if (top) foreach (float s in (ReadOnlySpan<float>)[s0, s1]) { float foot = MathF.Min(y0, (s == s0 ? c0 : c1) - .05f); Vector3 A = Bent(s, foot, push), B = Bent(s, foot, -1.7f), C = Bent(s, (s == s0 ? c0 : c1) - .03f, push), D = Bent(s, (s == s0 ? c0 : c1) - .03f, -1.7f); if (s == s0) (A, B, C, D) = (B, A, D, C); stone.Net([A, B, C, D], 2, colour, _ => .7f); }
                // Above the floor of a ruin one sees the wall from within as well.
                if (y1 > h.Core) stone.Net([On(s1, MathF.Max(y0 - .1f, h.Core - .4f), -1.7f), On(s0, MathF.Max(y0 - .1f, h.Core - .4f), -1.7f), On(s1, MathF.Max(c1, y0), -1.7f), On(s0, MathF.Max(c0, y0), -1.7f)], 2, colour, _ => .8f);
                // Nor does the sky shine through the joints of a wall without a house behind it.
                stone.Net([On(MathF.Max(.3f, s0 - .4f), y0 - .5f, -1.3f), On(MathF.Min(length - .3f, s1 + .4f), y0 - .5f, -1.3f), On(MathF.Max(.3f, s0 - .4f), MathF.Max(c0, y0) - .15f, -1.3f), On(MathF.Min(length - .3f, s1 + .4f), MathF.Max(c1, y0) - .15f, -1.3f)], 2, new(.1f), _ => 0);
                // A step of the wall shows its underside, and long icicles hang from it.
                float before = k == 0 ? lean : Lean(rows[k - 1] + .05f); if (lean > before + .1f && y0 > h.Street + 2) { int Wide = far ? 3 : 7; float[] deep_ = [before - .9f, before - .35f, before, push - .05f]; stone.Net([.. deep_.SelectMany(d => Enumerable.Range(0, Wide).Select(a => Bent(float.Lerp(Out(s0, d) - .02f, Out(s1, d) + .02f, a / (Wide - 1f)), y0 + (d < before - .1f ? .06f : .01f), d)))], Wide, colour * .8f, _ => .4f); for (int q = off > 40 ? 9 : far ? 5 : 0; q < 9; q++) { float r = H(seed, k * 640 + j * 10 + q, 12), s = s0 + (s1 - s0) * H(seed, k * 640 + j * 10 + q, 13); if (Range.Noise(s / 2.2f + seed, y0) < .53f) continue; hang.Add(new(Matrix4x4.CreateScale(.5f + r * .8f, .25f + 1.7f * r * r * r, .5f + r * .8f) * Matrix4x4.CreateTranslation(Bent(s, y0 + .05f, push - .10f - .1f * r)), Vector4.One)); } }
            }
        }
        if (odd == 1) return; // Nothing shines through the joints.
        float core = MathF.Min(h.High.X - h.Low.X, h.High.Z - h.Low.Z) > 7 ? 2.5f : 1.15f;
        if (tall > 1.5f) stone.Net([On(.5f, h.Low.Y, -core), On(length - .5f, h.Low.Y, -core), On(.5f, h.Core, -core), On(length - .5f, h.Core, -core)], 2, new(.1f), _ => 0);
        // Old ice fills the doors up to the sill of the snow and higher.
        foreach (float d in doors)
        {
            float full = .7f + 1.9f * H(seed, (int)(d * 10), 14); var net = new List<Vector3>(); for (int b = 0; b <= 6; b++) for (int a = 0; a <= 6; a++) { float s = d + .02f + 1.86f * a / 6, y = h.Street + full * b / 6; net.Add(On(s, y, -.22f - .5f * (b / 6f) * (b / 6f) + .14f * Range.Noise(s * 2.3f + seed, y * 1.7f))); } for (int a = 0; a <= 6; a++) net.Add(On(d + .02f + 1.86f * a / 6, h.Street + full + .05f, -1.2f)); ice.Net([.. net], 7, Vector3.One, _ => 1);
        }
        // Wind has laid snow along the foot of the wall.
        if (street) { int m = Math.Max(2, (int)(length / .6f)); var net = new List<Vector3>(); for (int b = 0; b <= 6; b++) for (int a = 0; a <= m; a++) { float s = length * a / m, t = b / 6f, big = .25f + .9f * MathF.Pow(Range.Noise(s / 3.1f + seed * 3, 7.7f), 1.5f) * (1 + .6f * Soft(2.5f, 0, MathF.Min(s, length - s))); net.Add(On(s, h.Street - .04f + big * .55f * (1 - t) * (1 - t) + .02f * Range.Noise(s * 2, b), (1 - t) * -.12f + t * (big * 1.5f + .1f))); } snow.Net(Turned(net, m + 1), m + 1, Vector3.One, _ => 1); }
    }
    // The rows of a net from the other end, so that its front looks up.
    private static Vector3[] Turned(List<Vector3> net, int wide) { var turned = new List<Vector3>(); for (int j = net.Count / wide - 1; j >= 0; j--) turned.AddRange(net.GetRange(j * wide, wide)); return [.. turned]; }

    // One worn block of a wall, from its four corners.
    private static void Face(Pile pile, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 front, int seed, float deep)
    {
        const int M = 11; var net = new Vector3[M * M]; float w = Vector3.Distance(a, b), t = MathF.Max(Vector3.Distance(a, c), Vector3.Distance(b, d)); float tone = 1.35f + .45f * H(seed, 1, 31); float[] cut = [0, .03f, .09f, .22f, .36f, .5f, .64f, .78f, .91f, .97f, 1];
        for (int j = 0, i = 0; j < M; j++) for (int k = 0; k < M; k++, i++) { float u = cut[k], v = cut[j], edge = MathF.Min(MathF.Min(u, 1 - u) * w, MathF.Min(v, 1 - v) * t); var at = Vector3.Lerp(Vector3.Lerp(a, b, u), Vector3.Lerp(c, d, u), v); float slack = MathF.Min(1, MathF.Min(w, t)); at += slack * new Vector3(.22f * (Range.Noise(at.Z / 1.1f + at.Y * 1.3f, at.X / 1.1f + 7) - .5f), .34f * (Range.Noise(at.X / 1.3f + 3, at.Z / 1.3f + at.Y * .4f) - .5f), .22f * (Range.Noise(at.X / 1.1f - at.Y * 1.3f, at.Z / 1.1f + 19) - .5f)); float corner = (MathF.Min(u, 1 - u) * w + MathF.Min(v, 1 - v) * t) * 1.6f; net[i] = at - front * (.16f * Soft(.5f, .05f, corner + .4f * H(seed, i % M / 5 * 2 + i / M / 5, 33)) + deep * .5f * H(seed, 0, 30) + .09f * Soft(.09f, 0, edge) + .03f * Range.Noise(at.X * 1.7f + seed, at.Z * 1.7f + at.Y)); }
        pile.Net(net, M, new(tone), i => i % M is 0 or M - 1 || i / M is 0 or M - 1 ? .1f : 1);
    }

    // A free wall that stands in pieces, each as high as its solid. Both sides, both ends and the snow on top.
    private static void Piece(Pile flat, Pile stone, Stretch t)
    {
        var way = t.To - t.From; float length = way.Length(); way /= length; var right = Vector3.Normalize(Vector3.Cross(way, Vector3.UnitY)); var half = right * (t.Thick / 2); int rows = Math.Max(1, (int)MathF.Round(t.High / 1.1f)), wide = Math.Max(1, (int)MathF.Round(length / 1.9f)); int seed = t.Seed * 97;
        Vector3 At(float s, float y, float side) => t.From + way * s + half * side + new Vector3(0, y, 0);
        for (int k = -1; k < rows; k++)
        {
            float y0 = k < 0 ? -1.6f : t.High * k / rows, y1 = t.High * (k + 1) / rows; if (k < 0) y1 = 0;
            for (int side = -1; side <= 1; side += 2)
            {
                float cut = k % 2 == 0 && wide > 1 ? .45f : 0; for (int j = 0; j <= wide; j++)
                {
                    float a = Math.Clamp((j - cut) * length / wide, 0, length), b = Math.Clamp((j + 1 - cut) * length / wide, 0, length); if (b - a < .05f) continue;
                    if (side > 0) Face(stone, At(a, y0, 1), At(b, y0, 1), At(a, y1, 1), At(b, y1, 1), right, seed + k * 13 + j + 3, .07f); else Face(stone, At(b, y0, -1), At(a, y0, -1), At(b, y1, -1), At(a, y1, -1), -right, seed + k * 13 + j + 51, .07f);
                }
            }
            Face(stone, At(length, y0, 1), At(length, y0, -1), At(length, y1, 1), At(length, y1, -1), way, seed + k + 81, .07f); Face(stone, At(0, y0, -1), At(0, y0, 1), At(0, y1, -1), At(0, y1, 1), -way, seed + k + 91, .07f);
        }
        Face(flat, At(0, t.High, -1), At(0, t.High, 1), At(length, t.High, -1), At(length, t.High, 1), Vector3.UnitY, seed + 95, .04f);
    }
    private readonly record struct Stretch(Vector3 From, Vector3 To, float High, float Thick, int Seed);
    private readonly List<Stretch> _stretches = [];
    /// <summary>A free wall between two points on the land. It has lost blocks, so that its pieces differ in height.</summary>
    public void Wall(Level level, Func<float, float, Vector3> on, Vector2 from, Vector2 to, float high, float thick, int seed, float ruin = .5f)
    {
        float length = Vector2.Distance(from, to); int n = Math.Max(1, (int)MathF.Round(length / 3.8f)); for (int i = 0; i < n; i++)
        {
            Vector2 a = Vector2.Lerp(from, to, (float)i / n), b = Vector2.Lerp(from, to, (float)(i + 1) / n), m = (a + b) / 2; float y = on(m.X, m.Y).Y, h = high * (1 - ruin * H(seed, i, 40) * H(seed, i, 41)); h = MathF.Max(1.1f, MathF.Round(h / 1.1f) * 1.1f); var way = b - a; float half = way.Length() / 2;
            level.Solid([RigidShape.Box(new(half, h / 2 + .8f, thick / 2))], new(m.X, y + h / 2 - .8f, m.Y), Exact.Turn(Vector3.UnitY, -MathF.Atan2(way.Y, way.X)), Stuff.Stone); _stretches.Add(new(new(a.X, y, a.Y), new(b.X, y, b.Y), h, thick, seed * 40 + i));
        }
    }

    /// <summary>A bridge of one thick stone from house to house. At both ends two courses step out of the wall and hold it.</summary>
    public void Lintel(Level level, Vector3 low, Vector3 high, float from, float to, bool east = false)
    {
        (low, high) = (Vector3.Min(low, high), Vector3.Max(low, high)); Add(level, low, high, -1000, false); for (int side = 0; side < 2; side++) for (int step = 0; step < 2; step++)
        {
            float wall = side == 0 ? from : to, into = side == 0 ? 1 : -1, reach = .95f - .45f * step, top = low.Y - .62f * step; if (east) Add(level, new(wall - into * .3f, top - .62f, low.Z - .28f), new(wall + into * reach, top + .02f, high.Z + .28f), -1000, false); else Add(level, new(low.X - .28f, top - .62f, wall - into * .3f), new(high.X + .28f, top + .02f, wall + into * reach), -1000, false);
        }
    }

    // A way of slabs that leads up, on walls of blocks down to the street.
    private static void Slope(Pile flat, Pile stone, Vector3 from, Vector3 to, float wide)
    {
        var way = to - from; float length = way.Length(); way /= length; var right = Vector3.Normalize(Vector3.Cross(way, Vector3.UnitY)); var up = Vector3.Cross(right, way); int n = Math.Max(2, (int)(length / 1.7f));
        for (int i = 0; i < n; i++)
        {
            Vector3 p = from + way * (length * i / n), q = from + way * (length * (i + 1) / n); float half = wide / 2, split = half * (.5f * H(i, 7, 32) - .25f); Vector3 l = right * -half, m = right * split, r = right * half;
            Face(flat, p + l, p + m, q + l, q + m, up, i * 2 + 900, .05f); Face(flat, p + m, p + r, q + m, q + r, up, i * 2 + 901, .05f);
            // The two sides, as many courses as there is room for below the slabs.
            foreach (int side in (ReadOnlySpan<int>)[1, -1]) for (float y = from.Y - .3f; y < q.Y - .05f; y += .95f)
            {
                Vector3 A = p + right * (side * half), B = q + right * (side * half); float a1 = MathF.Min(A.Y, y + .95f), b1 = MathF.Min(B.Y, y + .95f); if (MathF.Max(a1, b1) < y + .05f) continue; a1 = MathF.Max(a1, y); var (a, b, c, d) = (A with { Y = y }, B with { Y = y }, A with { Y = a1 }, B with { Y = b1 }); if (side < 0) (a, b, c, d) = (b, a, d, c);
                Face(stone, a, b, c, d, right * side, i * 40 + (int)(y * 3) + side + 2000, .08f);
            }
        }
    }
    private readonly List<(Vector3 From, Vector3 To, float Wide)> _slopes = [];
    /// <summary>A ramp of slabs from one point up to another.</summary>
    public void Slope(Level level, Vector3 from, Vector3 to, float wide) { level.Ramp(from, to, wide, Stuff.Rock, drawn: false); _slopes.Add((from, to, wide)); }

    // Flat stones that one walks on, never more than two fingers from the box.
    private static void Roof(Pile stone, House h)
    {
        float y = h.Ruin ? h.Core : h.High.Y; for (float x = h.Low.X; x < h.High.X - .3f;) { float x1 = x + 1.6f + 1.4f * H(h.Seed, (int)(x * 8), 20); if (x1 > h.High.X - .9f) x1 = h.High.X; for (float z = h.Low.Z; z < h.High.Z - .3f;) { float z1 = z + 1.5f + 1.8f * H(h.Seed, (int)(x * 8) * 97 + (int)(z * 8), 21); if (z1 > h.High.Z - .9f) z1 = h.High.Z; float up = -.05f + .05f * H(h.Seed, (int)(x * 8) + (int)(z * 8) * 89, 22), tone = .6f + .4f * H(h.Seed, (int)(x * 8) + (int)(z * 8) * 83, 23); const float e = .06f; var net = new List<Vector3>(); foreach (float b in (ReadOnlySpan<float>)[z1, z1 - e, z + e, z]) foreach (float a in (ReadOnlySpan<float>)[x, x + e, x1 - e, x1]) net.Add(new(a, y + up - (a == x || a == x1 || b == z || b == z1 ? .06f : 0), b)); stone.Net([.. net], 4, new(tone), i => i % 4 is 1 or 2 && i / 4 is 1 or 2 ? 1 : .3f); z = z1; } x = x1; }
    }

    // The top of a part that is no box: snow and slabs, a little lower than its rim.
    private static void Cap(Pile stone, House h)
    {
        const int Rings = 5; float y = h.Core; int n = h.Sides; var net = new Vector3[(n + 1) * (Rings + 1)]; for (int j = 0, i = 0; j <= Rings; j++) for (int k = 0; k <= n; k++, i++) { var p = h.Middle + (h.Corner(k) - h.Middle) * h.Share(y) * (1 - j / (float)Rings); net[i] = new(p.X, y - .1f + .3f * Range.Noise(p.X / 2 + h.Seed, p.Y / 2) * j / Rings, p.Y); } stone.Net(net, n + 1, new(.8f), _ => 1);
    }

    public override void Lay(World world, Level level) { _houses.Clear(); _sheaves.Clear(); _slopes.Clear(); _stretches.Clear(); _panes.Clear(); _lights = null; }
    public override IEnumerable<float> Load(World world) { foreach (float done in Raise()) yield return done; }
    private IEnumerable<float> Raise()
    {
        var rock = Matter.Round("sandstone", new Wear(.55f, .5f, .30f) { Snow = .5f, Hard = .4f, Uneven = 1, Tint = new(.95f, .94f, .92f, .7f) }); var level = Matter.Round("sandstone", new Wear(.55f, .5f, .30f) { Snow = .9f, Hard = .4f, Uneven = 1, Tint = new(.80f, .82f, .86f, .6f) }); var clear = Matter.Round("clearice", new Wear(.2f, 0, .35f) { Snow = .6f }); var black = Matter.Round("sandstone", new Wear(.10f, .15f, .10f, .9f) { Snow = .5f, Hard = .4f, Uneven = .6f, Relief = .25f, Tint = new(.24f, .225f, .22f, .25f) }); var white = Matter.Round("glacier", new Wear(0, 0) { Snow = 1, Hard = .3f });
        // A finished net goes to the graphics card before the next one is made. All of them at once are more than a page can hold.
        var all = new List<Mesh>(); void Put(Pile pile, ShaderMaterial look) { if (pile.Mesh(look) is { } mesh) all.Add(mesh.Drawn()); }
        var (flat, sides) = (new Pile(), new Pile()); foreach (var (from, to, wide) in _slopes) { Slope(flat, sides, from, to, wide); yield return .05f; }
        foreach (var piece in _stretches) { Piece(flat, sides, piece); if (sides.Points > 40000) { Put(sides, rock); sides = new(); } yield return .1f; } Put(flat, level); Put(sides, rock);
        // A house is made in steps, its sides in two halves each and its roof, and put together from them.
        var steps = _houses.SelectMany(h => Enumerable.Range(0, h.Sides * 2 + 1).Select(k => (House: h, Part: k))).ToArray(); var hung = new List<Instance>(); (Pile stone, Pile ice, Pile snow, List<Instance> hang, Pile roof) whole = (new(), new(), new(), [], new()); foreach (float done in Work.Stream(steps, step =>
        {
            var (h, part) = step; var (stone, ice, snow, hang, roof) = (new Pile(), new Pile(), new Pile(), new List<Instance>(), new Pile());
            if (part == h.Sides * 2) { if (h.Plan == null) Roof(roof, h); else Cap(roof, h); } else Side(stone, ice, snow, hang, h, part / 2, h.Corner(part / 2), h.Corner(part / 2 + 1), part & 1); return (stone, ice, snow, hang, roof);
        }, (i, p) =>
        {
            var (house, part) = steps[i]; hung.AddRange(p.hang); if (part == 0) whole = p; else { whole.stone.Take(p.stone); whole.ice.Take(p.ice); whole.snow.Take(p.snow); whole.roof.Take(p.roof); }
            if (part == house.Sides * 2) { Put(whole.stone, house.Cut.Black ? black : rock); Put(whole.roof, level); Put(whole.ice, clear); Put(whole.snow, white); }
        })) yield return .1f + .65f * done;
        _parts = [.. all]; _hang = [.. hung]; var bound = new Mesh[Left.Length]; var sheaf = Matter.Round("sandstone", new Wear(.35f, .7f, .42f) { Snow = .55f, Hard = .4f, Uneven = 1, Relief = 1.5f, Tint = new(1.16f, 1.13f, 1.06f, .5f) }); foreach (float done in Work.Steps([.. Enumerable.Range(0, Left.Length)], k => Bound(sheaf, k), bound)) yield return .8f + .2f * done; _sheaf = bound; _spikes = new Mesh(Spike().Vertices, Spike().Order) { Shading = Matter.Round("clearice", new Wear(.1f, .3f, .75f) { Snow = .5f, Tint = new(1.05f, 1, .97f, .35f) }) }; yield return 1;
    }
    private Mesh[] _parts = [];
    private readonly System.Collections.Concurrent.ConcurrentBag<(int, int, Vertex[] Points)> _panes = [];
    private Mesh? _lights;
    /// <summary>One of them: its middle, where it looks, the number that says when it wakes, and how large it is.</summary>
    public readonly record struct Lit(Vector3 At, Vector3 Out, float Own, float Size);
    /// <summary>All that <see cref="Lights"/> has put together.</summary>
    public List<Lit> Panes { get; } = [];
    /// <summary>What shines out of the windows, for whoever remembers the houses as they were.</summary>
    /// <param name="nobody">The window nearest to this place never wakes. Nobody is at home there.</param>
    public Mesh? Lights(Vector3? nobody = null)
    {
        if (_lights != null || _panes.IsEmpty) return _lights; Panes.Clear(); var points = new List<Vertex>(); var order = new List<uint>(); var all = _panes.OrderBy(p => p.Item1).ThenBy(p => p.Item2).ToArray(); Vector3 Middle(Vertex[] pane) => pane[12].Position;
        if (nobody is { } near && all.Where(p => Vector3.Dot(near - Middle(p.Points), p.Points[0].Normal) > 0).OrderBy(p => Vector3.DistanceSquared(Middle(p.Points), near)).FirstOrDefault().Points is { } dark) for (int i = 0; i < dark.Length; i++) dark[i] = dark[i] with { Color = dark[i].Color with { X = 2 } };
        foreach (var (_, _, pane) in all)
        {
            Panes.Add(new(Middle(pane), pane[0].Normal, pane[0].Color.X, MathF.Min(3, pane[0].Color.Y * Vector3.Distance(pane[0].Position, pane[4].Position))));
            uint first = (uint)points.Count; const uint wide = 5; points.AddRange(pane); for (uint net = 0; net < 2; net++) for (uint b = 0; b + 1 < wide; b++) for (uint a = 0; a + 1 < wide; a++) { uint q = first + net * wide * wide + b * wide + a; order.AddRange([q, q + 1, q + wide + 1, q, q + wide + 1, q + wide]); }
        }
        return _lights = new([.. points], [.. order]) { Shading = Stock.Core.Surface("sky_pane").CreateMaterial(new PbrMaterial(Vector4.One, 0, 1), new MaterialState { Blend = MaterialBlend.Premultiplied, Cull = MaterialCull.None, DepthWrite = false, Order = -6 }) };
    }
    // An icicle of one metre with its root at the origin.
    private static (Vertex[] Vertices, uint[] Order) Spike()
    {
        const int Round = 7, Rows = 6; var v = new List<Vertex>(); var o = new List<uint>(); for (int j = 0; j <= Rows; j++) for (int i = 0; i <= Round; i++) { float t = (float)j / Rows, a = i * MathF.Tau / Round, r = .055f * MathF.Pow(1 - t, .8f) * (1 + .18f * MathF.Sin(t * 19)); v.Add(new(new(MathF.Sin(a) * r, -t, MathF.Cos(a) * r), new(MathF.Sin(a), -.06f, MathF.Cos(a)), Vector4.One, new(a, t))); }
        for (int j = 0; j < Rows; j++) for (int i = 0; i < Round; i++) { uint a = (uint)(j * (Round + 1) + i), b = a + 1, c = a + Round + 1, d = c + 1; o.AddRange([a, c, d, a, d, b]); } return ([.. v], [.. o]);
    }
    public override void Draw(Scene scene, World world, in Sight sight)
    {
        if (_parts.Length == 0 && _houses.Count > 0) foreach (float _ in Raise()) { } foreach (var part in _parts) scene.Batches.Add(new(part, [new(Matrix4x4.Identity, Vector4.One)]) { Id = "cyclopean" }); for (int k = 0; k < _sheaf.Length; k++) if (_sheaves.Any(s => s.Kind == k)) scene.Batches.Add(new(_sheaf[k], [.. _sheaves.Where(s => s.Kind == k).Select(s => new Instance(s.At, Vector4.One))]) { Id = "sheaves" }); if (_hang.Length > 0 && Vector3.Distance(_hang[0].Model.Translation, sight.Eye) < (world.Role is Fly ? 150 : 1500)) scene.Batches.Add(new(_spikes!, _hang) { Id = "icicles" });
    }
}
