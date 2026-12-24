using System.Numerics;
using Mantis.Rendering;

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
        public float Core => High.Y - (Ruin ? MathF.Min((High.Y - Low.Y) * .5f, 9) : .1f);
    }
    private readonly List<House> _houses = []; private Mesh? _spikes, _sheaf; private Instance[] _hang = [];

    /// <summary>Raise a house. The height of the street says where its doors stand and up to where the wall must keep to the box.</summary>
    public void Add(Level level, Vector3 low, Vector3 high, float street, bool ruin)
    {
        (low, high) = (Vector3.Min(low, high), Vector3.Max(low, high)); level.Box(low, high); _houses.Add(new(low, high, street, ruin, _houses.Count * 37 + 5));
    }

    private readonly List<Vector3> _sheaves = [];
    /// <summary>A finial like a bound sheaf, as tall as something that stands.</summary>
    public void Sheaf(Level level, Vector3 foot) { level.Box(foot - new Vector3(.33f, .1f, .33f), foot + new Vector3(.33f, 2.4f, .33f)); _sheaves.Add(foot); }
    private static Mesh Bound(ShaderMaterial look)
    {
        const int Round = 20, Rows = 34; var net = new Vector3[(Round + 1) * (Rows + 1)]; for (int j = 0, n = 0; j <= Rows; j++) for (int i = 0; i <= Round; i++, n++)
        {
            float t = (float)j / Rows, a = -i * MathF.Tau / Round, waist = .17f + .15f * MathF.Pow(MathF.Abs(t - .46f) * 2, 1.4f), r = j == Rows ? 0 : waist * (1 + .13f * MathF.Abs(MathF.Sin(a * 5 + t * 1.2f))) * (t > .9f ? MathF.Sqrt(MathF.Max(0, 1 - MathF.Pow((t - .9f) * 10, 2))) * .9f + .1f : 1); if (MathF.Abs(t - .46f) < .05f) r = .235f; if (t < .05f) r = .33f; r *= .93f + .1f * Range.Noise(a * 2 + 9, t * 9); net[n] = new(MathF.Sin(a) * r, -.1f + 2.5f * t, MathF.Cos(a) * r);
        }
        var pile = new Pile(); pile.Net(net, Round + 1, new(.8f), _ => 1); return pile.Mesh(look)!;
    }

    private sealed class Pile
    {
        private readonly List<Vertex> _points = []; private readonly List<uint> _order = [];
        /// <summary>A net of points, `wide` in each row, with normals from the net itself.</summary>
        public void Net(Vector3[] at, int wide, Vector3 colour, Func<int, float> open)
        {
            int high = at.Length / wide; uint first = (uint)_points.Count; for (int j = 0, n = 0; j < high; j++) for (int i = 0; i < wide; i++, n++)
            {
                var u = at[j * wide + Math.Min(i + 1, wide - 1)] - at[j * wide + Math.Max(i - 1, 0)]; var v = at[Math.Min(j + 1, high - 1) * wide + i] - at[Math.Max(j - 1, 0) * wide + i]; var normal = Vector3.Cross(u, v); float l = normal.Length(); _points.Add(new(at[n], l > 1e-9f ? normal / l : Vector3.UnitY, new(colour, open(n)), new(at[n].X, at[n].Z)));
            }
            for (int j = 0; j + 1 < high; j++) for (int i = 0; i + 1 < wide; i++) { uint a = first + (uint)(j * wide + i), b = a + 1, c = a + (uint)wide, d = c + 1; _order.AddRange([a, b, d, a, d, c]); }
        }
        public Mesh? Mesh(ShaderMaterial look) => _points.Count == 0 ? null : new([.. _points], [.. _order]) { Shading = look };
    }

    private static float H(int a, int b, int c) => Masonry.Hash(a, b, 3100 + c);
    private static float Soft(float a, float b, float x) => Range.Smooth(a, b, x);

    // One side of a house, from one corner to the next, with the street to its right hand.
    private static void Side(Pile stone, Pile ice, Pile snow, List<Instance> hang, House h, int side, Vector2 from, Vector2 to)
    {
        float length = Vector2.Distance(from, to); var along = (to - from) / length; var outward = new Vector2(-along.Y, along.X); int seed = h.Seed * 8 + side; float tall = h.High.Y - h.Low.Y; bool street = h.Low.Y < h.Street + 1 && h.High.Y > h.Street + 4;
        Vector3 On(float s, float y, float d) { var p = from + along * s + outward * d; return new(p.X, y, p.Y); }
        // No joint is straight. All stones follow the same bends, so that they still fit.
        Vector3 Bent(float s, float y, float d)
        {
            float ends = Soft(0, 1.4f, MathF.Min(s, length - s)), levels = Soft(0, 1, MathF.Min(y - h.Low.Y, h.High.Y - y)) * (street ? Soft(0, .8f, MathF.Abs(y - h.Street)) : 1);
            return On(s + .62f * ends * (Range.Noise(s / 1.9f + seed, y / 1.3f) - .5f) + .16f * ends * (Range.Noise(s / .5f, y / .45f + seed) - .5f), y + .58f * levels * (Range.Noise(s / 2.4f + seed * 3, y / 1.7f + 9) - .5f) + .13f * levels * (Range.Noise(s / .45f + 5, y / .5f + seed) - .5f), d);
        }
        // Above the reach of a man each few courses step out, so that the street gets narrower toward the sky.
        float Lean(float y) { float over = y - h.Street; return !street || over < 3.2f ? 0 : .38f * MathF.Floor(1 + (over - 3.2f) / 4.4f); }
        var doors = new List<float>(); if (street) for (float s = 2.5f + 4 * H(seed, 0, 1); s < length - 4; s += 6.5f + 6 * H(seed, doors.Count, 2)) doors.Add(s);
        // The courses. The first two are as high as a door.
        var rows = new List<float> { h.Low.Y }; if (street) { rows.Add(h.Street); rows.Add(h.Street + 1.35f); rows.Add(h.Street + 2.7f); rows.Add(h.Street + 3.75f); } while (rows[^1] < h.High.Y - .9f) rows.Add(MathF.Min(h.High.Y, rows[^1] + 1.15f + 1.15f * H(seed, rows.Count, 3))); if (rows[^1] < h.High.Y) rows[^1] = h.High.Y; float Crest(float s) => !h.Ruin ? 99 : h.High.Y - MathF.Min(tall * .5f, 9) * MathF.Pow(Range.Noise(s / 4.5f + seed * 7, 3.3f), 1.6f);
        for (int k = 0; k + 1 < rows.Count; k++)
        {
            float y0 = rows[k], y1 = rows[k + 1]; if (y1 <= h.Street - .8f) continue; bool door = street && k is 1 or 2, lintel = street && k == 3, band = street && k == 4;
            var cuts = new List<float> { 0 }; int n = 0; float next = 0; while (next < length)
            {
                float wide = lintel ? 1.6f + 1.2f * H(seed, k * 64 + n, 4) : 1.3f + 2.1f * H(seed, k * 64 + n, 4); n++; float end = next + wide;
                foreach (float d in doors) { float a = lintel ? d - .8f : d, b = lintel ? d + 2.7f : d + 1.9f; if (!door && !lintel) break; if (next < a - .01f && end > a - .7f) { end = a; break; } if (next >= a - .01f && next < b - .01f) { end = b; break; } }
                if (end > length - .8f) end = length; cuts.Add(end); next = end;
            }
            for (int j = 0; j + 1 < cuts.Count; j++)
            {
                float s0 = cuts[j], s1 = cuts[j + 1]; if (y1 > Crest((s0 + s1) / 2) + .2f && y0 > h.Street + 3) continue; bool open = door && doors.Exists(d => s0 > d - .02f && s0 < d + .5f && s1 < d + 2.1f), window = !open && y0 > h.Street + 5 && H(seed, k * 64 + j, 6) < .045f, top = y1 + .1f >= h.High.Y || rows.Count > k + 2 && h.Ruin && rows[k + 2] > Crest((s0 + s1) / 2) + .2f;
                float lean = Lean(y0 + .05f), push = lean + (y0 < h.Street + 3 ? -.05f + .07f * H(seed, k * 64 + j, 7) : -.06f + .16f * H(seed, k * 64 + j, 7)) + (band ? .16f : 0), hole = open ? .95f : window ? .8f : 0; float tone = .55f + .75f * H(seed, k * 64 + j, 8) * H(seed, k * 64 + j, 18) + .2f * H(seed, k, 19); var colour = new Vector3(tone, tone * (.96f + .05f * H(seed, k * 64 + j, 9)), tone * (.90f + .10f * H(seed, k * 64 + j, 10)));
                float[] Steps(float size) { float worn = .035f + .05f * H(seed, k * 64 + j, 11); int m = Math.Max(2, (int)(size / .30f)); var t = new List<float> { 0, worn * .35f, worn, worn * 2.4f }; for (int q = 1; q < m; q++) { float at = size * q / m; if (at > worn * 3.2f && at < size - worn * 3.2f) t.Add(at); } t.AddRange([size - worn * 2.4f, size - worn, size - worn * .35f, size]); return [.. t]; }
                float[] us = Steps(s1 - s0), vs = Steps(y1 - y0); int wide = us.Length; var net = new Vector3[wide * vs.Length]; var clear = new float[net.Length];
                for (int b = 0, i = 0; b < vs.Length; b++) for (int a = 0; a < wide; a++, i++)
                {
                    float edge = MathF.Min(MathF.Min(us[a], s1 - s0 - us[a]), MathF.Min(vs[b], y1 - y0 - vs[b])), s = s0 + us[a], y = y0 + vs[b], rough = .045f * (Range.Noise(s * 2.1f + seed, y * 2.1f) - .6f) + .02f * (Range.Noise(s * 7 + seed, y * 7) - .5f), corner = MathF.Min(us[a], s1 - s0 - us[a]) + MathF.Min(vs[b], y1 - y0 - vs[b]), chip = .10f * Soft(.30f, .02f, corner + .35f * Range.Noise(s * 3 + seed * 3, y * 3));
                    float round = .10f * (1 - MathF.Sqrt(1 - MathF.Pow(1 - MathF.Min(1, edge / .10f), 2) * .98f)); float d = push + rough - round - chip; if (hole > 0) d = push - .10f - hole * Soft(.02f, .06f, edge); d = float.Lerp(lean - .17f, d, Soft(-.001f, .022f, edge)); net[i] = Bent(s, y, d); clear[i] = hole > 0 ? edge < .03f ? .5f : .12f : Soft(-.01f, .06f, edge);
                }
                stone.Net(net, wide, hole > 0 ? colour * .55f : colour, i => clear[i]);
                // What is left of the top shows its whole thickness, with snow on it.
                if (top) stone.Net([On(s0, y1 - .03f, push - .05f), On(s1, y1 - .03f, push - .05f), On(s0, y1 + .02f, -.6f), On(s1, y1 + .02f, -.6f), On(s0, y1 - .02f, -1.7f), On(s1, y1 - .02f, -1.7f), On(s0, y0 - .5f, -1.8f), On(s1, y0 - .5f, -1.8f)], 2, colour, _ => 1);
                if (top) foreach (float s in (ReadOnlySpan<float>)[s0, s1]) { Vector3 A = On(s, y0, push), B = On(s, y0, -1.7f), C = On(s, y1 - .03f, push), D = On(s, y1 - .03f, -1.7f); if (s == s0) (A, B, C, D) = (B, A, D, C); stone.Net([A, B, C, D], 2, colour, _ => .7f); }
                // Above the floor of a ruin one sees the wall from within as well.
                if (y1 > h.Core) stone.Net([On(s1, MathF.Max(y0 - .1f, h.Core - .4f), -1.7f), On(s0, MathF.Max(y0 - .1f, h.Core - .4f), -1.7f), On(s1, y1, -1.7f), On(s0, y1, -1.7f)], 2, colour, _ => .8f);
                // A step of the wall shows its underside, and long icicles hang from it.
                float before = Lean(y0 - .05f); if (lean > before + .1f && y0 > h.Street + 2) { stone.Net([On(s0, y0 + .05f, before - .9f), On(s1, y0 + .05f, before - .9f), On(s0, y0, push - .05f), On(s1, y0, push - .05f)], 2, colour * .8f, _ => .4f); for (int q = 0; q < 9; q++) { float r = H(seed, k * 640 + j * 10 + q, 12), s = s0 + (s1 - s0) * H(seed, k * 640 + j * 10 + q, 13); if (Range.Noise(s / 2.2f + seed, y0) < .45f) continue; hang.Add(new(Matrix4x4.CreateScale(.5f + r * .8f, .25f + 1.7f * r * r * r, .5f + r * .8f) * Matrix4x4.CreateTranslation(On(s, y0 + .03f, push - .06f - .1f * r)), Vector4.One)); } }
            }
        }
        // Nothing shines through the joints.
        if (tall > 1.5f) stone.Net([On(.5f, h.Low.Y, -1.15f), On(length - .5f, h.Low.Y, -1.15f), On(.5f, h.Core, -1.15f), On(length - .5f, h.Core, -1.15f)], 2, new(.1f), _ => 0);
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

    // Flat stones that one walks on, never more than two fingers from the box.
    private static void Roof(Pile stone, House h)
    {
        float y = h.Ruin ? h.Core : h.High.Y; for (float x = h.Low.X; x < h.High.X - .3f;) { float x1 = x + 1.6f + 1.4f * H(h.Seed, (int)(x * 8), 20); if (x1 > h.High.X - .9f) x1 = h.High.X; for (float z = h.Low.Z; z < h.High.Z - .3f;) { float z1 = z + 1.5f + 1.8f * H(h.Seed, (int)(x * 8) * 97 + (int)(z * 8), 21); if (z1 > h.High.Z - .9f) z1 = h.High.Z; float up = -.05f + .05f * H(h.Seed, (int)(x * 8) + (int)(z * 8) * 89, 22), tone = .6f + .4f * H(h.Seed, (int)(x * 8) + (int)(z * 8) * 83, 23); const float e = .06f; var net = new List<Vector3>(); foreach (float b in (ReadOnlySpan<float>)[z1, z1 - e, z + e, z]) foreach (float a in (ReadOnlySpan<float>)[x, x + e, x1 - e, x1]) net.Add(new(a, y + up - (a == x || a == x1 || b == z || b == z1 ? .06f : 0), b)); stone.Net([.. net], 4, new(tone), i => i % 4 is 1 or 2 && i / 4 is 1 or 2 ? 1 : .3f); z = z1; } x = x1; }
    }

    public override void Lay(World world, Level level) { _houses.Clear(); _sheaves.Clear(); }
    public override IEnumerable<float> Load(World world) { Raise(); yield return 1; }
    private void Raise()
    {
        var made = _houses.AsParallel().AsOrdered().Select(h =>
        {
            var (stone, ice, snow, hang) = (new Pile(), new Pile(), new Pile(), new List<Instance>()); Vector2 a = new(h.Low.X, h.Low.Z), b = new(h.High.X, h.Low.Z), c = new(h.High.X, h.High.Z), d = new(h.Low.X, h.High.Z);
            Side(stone, ice, snow, hang, h, 0, b, a); Side(stone, ice, snow, hang, h, 1, a, d); Side(stone, ice, snow, hang, h, 2, d, c); Side(stone, ice, snow, hang, h, 3, c, b); Roof(stone, h); return (stone, ice, snow, hang);
        }).ToArray();
        var rock = Matter.Round("sandstone", new Wear(.55f, .5f, .30f) { Snow = .85f, Hard = .4f, Uneven = 1, Tint = new(.80f, .82f, .86f, .6f) }); var clear = Matter.Round("clearice", new Wear(.2f, 0, .35f) { Snow = .6f }); var white = Matter.Round("glacier", new Wear(0, 0) { Snow = 1, Hard = .3f });
        _parts = [.. made.SelectMany(m => (Mesh?[])[m.stone.Mesh(rock), m.ice.Mesh(clear), m.snow.Mesh(white)]).OfType<Mesh>()]; _hang = [.. made.SelectMany(m => m.hang)]; _sheaf = Bound(rock); _spikes = new Mesh(Spike().Vertices, Spike().Order) { Shading = clear };
    }
    private Mesh[] _parts = [];
    // An icicle of one metre with its root at the origin.
    private static (Vertex[] Vertices, uint[] Order) Spike()
    {
        const int Round = 7, Rows = 6; var v = new List<Vertex>(); var o = new List<uint>(); for (int j = 0; j <= Rows; j++) for (int i = 0; i <= Round; i++) { float t = (float)j / Rows, a = i * MathF.Tau / Round, r = .055f * MathF.Pow(1 - t, .8f) * (1 + .18f * MathF.Sin(t * 19)); v.Add(new(new(MathF.Sin(a) * r, -t, MathF.Cos(a) * r), new(MathF.Sin(a), -.06f, MathF.Cos(a)), Vector4.One, new(a, t))); }
        for (int j = 0; j < Rows; j++) for (int i = 0; i < Round; i++) { uint a = (uint)(j * (Round + 1) + i), b = a + 1, c = a + Round + 1, d = c + 1; o.AddRange([a, c, d, a, d, b]); } return ([.. v], [.. o]);
    }
    public override void Draw(Scene scene, World world, in Sight sight)
    {
        if (_parts.Length == 0 && _houses.Count > 0) Raise(); foreach (var part in _parts) scene.Batches.Add(new(part, [new(Matrix4x4.Identity, Vector4.One)]) { Id = "cyclopean" }); if (_sheaves.Count > 0) scene.Batches.Add(new(_sheaf!, [.. _sheaves.Select((f, i) => new Instance(Matrix4x4.CreateRotationY(i * 1.7f) * Matrix4x4.CreateTranslation(f), Vector4.One))]) { Id = "sheaves" }); if (_hang.Length > 0) scene.Batches.Add(new(_spikes!, _hang) { Id = "icicles" });
    }
}
