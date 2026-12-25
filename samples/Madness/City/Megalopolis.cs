using System.Numerics;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>Where the buildings of the great city stand, in coordinates of <see cref="Range"/>: along warped streets, thick at the heart, with squares and the empty bed of the river.</summary>
internal static class CityPlan
{
    /// <summary>One building: which kind, its foot, how it is turned and its size.</summary>
    public readonly record struct House(int Kind, Vector3 At, float Turn, Vector3 Size, int Seed)
    {
        /// <summary>How far it has sunk over to one side, in radians.</summary>
        public float Lean { get; init; }
    }
    /// <summary>In front of the landing place the city begins here (Z). To both sides it climbs the feet of the mountains.</summary>
    public const float Edge = -26450;
    private const float Cell = 42, Big = 430, Huge = 1350;

    /// <summary>The middle of the snow road (X) that leads down from the pass and into the first street. It stays free, the plane lands on it.</summary>
    public static float Road(float z) => float.Lerp(2450, Range.Landing.X, Range.Smooth(-21900, -24600, z));
    /// <summary>True on the broad avenue that leaves the landing place to the east. Its ice stays free, because a plane that is too heavy for the slope needs a long run.</summary>
    private static bool Avenue(float x, float z, float wider)
    {
        Vector2 at = new(x, z), a = new(Range.Landing.X, Range.Landing.Z), way = new(3010, 440); return Vector2.Distance(at, a + way * Math.Clamp(Vector2.Dot(at - a, way) / way.LengthSquared(), 0, 1)) < 70 + wider;
    }
    // How deep a place lies in the city, in metres from its edge.
    private static float Deep(float x, float z) => Edge + 4300 * Range.Smooth(200, 620, MathF.Abs(x - Road(z))) + 420 * (Range.Noise(x / 340, z / 340) - .5f) - z;
    private static float Steep(float x, float z) { float h = Range.Height(x, z); return MathF.Max(MathF.Abs(Range.Height(x + 20, z) - h), MathF.Abs(Range.Height(x, z + 20) - h)) / 20; }

    /// <summary>All buildings with a foot in a rectangle of the range, always the same ones.</summary>
    public static IEnumerable<float> Houses(float x0, float z0, float x1, float z1, List<House> into)
    {
        var all = new List<House>[(int)MathF.Ceiling((z1 - z0) / Cell) + 1]; int first = (int)MathF.Floor(z0 / Cell);
        foreach (float done in Work.Steps([.. Enumerable.Range(0, all.Length)], row =>
        {
            var list = new List<House>(); int j = first + row; for (int i = (int)MathF.Floor(x0 / Cell); i * Cell < x1; i++)
            {
                float H(int n) => Masonry.Hash(i, j, 400 + n); float px = (i + .5f) * Cell, pz = (j + .5f) * Cell;
                // Far away most cells stay empty whatever the ground is like. The streets bend by less than 80 metres, so that can be said before anything is measured.
                float least = Vector2.Distance(new(px, pz), new(2500, -21600)) - 80; if (least > 11000 && H(3) > .82f * (least < 14000 ? .42f : least < 23000 ? .18f : .07f)) continue;
                float bend = Range.Noise(px / 1700, pz / 1700) - .5f;
                // Streets bend, and every now and then one is wide.
                float x = px + (H(0) - .5f) * 11 + 90 * bend, z = pz + (H(1) - .5f) * 11 + 90 * (Range.Noise(px / 1500 + 9, pz / 1500) - .5f), deep = Deep(x, z); if (deep < 0 && !Drowned(x, z, deep, H(12)) || ((i % 13 + 13) % 13 == 0 || (j % 17 + 17) % 17 == 0) && H(2) < .85f) continue; float river = Range.River(x, z); if (river < 105 + 50 * Range.Noise(x / 150, z / 150)) continue;
                // Far away one large building stands for several.
                float away = Vector2.Distance(new(x, z), new(2500, -21600)), keep = away < 8500 ? 1 : away < 14000 ? .42f : away < 23000 ? .18f : .07f, stand = away < 8500 ? 1 : away < 14000 ? 1.4f : away < 23000 ? 2 : 3.1f, thin = Range.Smooth(.20f, .34f, Range.Noise(px / 420 + 40, pz / 420)) * .87f + .08f; 
                // Where the city is whole, twelve houses stand on one low terrace with a street around it. Seen from the air these are its quarters, and between them lie ruins.
                int qi = (int)MathF.Floor(i / 5f), qj = (int)MathF.Floor(j / 4f), own = i - qi * 5, line = j - qj * 4; bool quarter = away < 11000 && Quarter(qi, qj); if (quarter && (own == 0 || line == 0)) continue; if (H(3) > (quarter ? .95f : thin * .85f * keep * (deep < 0 ? 1 : Range.Smooth(-200, 500, deep) * .7f + .3f))) continue;
                // Around a great building nothing else has room.
                if (Bare(x, z) || Among(x, z, 0) || Avenue(x, z, 10) || Realm(x, z, 1) >= 0) continue; bool room = true; for (int b = -1; b <= 1 && room; b++) for (int a = -1; a <= 1; a++) if (Landmark((int)MathF.Floor(x / Big) + a, (int)MathF.Floor(z / Big) + b, Big) is { } mark && Vector2.Distance(new(mark.At.X, mark.At.Z), new(x, z)) < 25 * mark.Size.X + 12 || Landmark((int)MathF.Floor(x / Huge) + a, (int)MathF.Floor(z / Huge) + b, Huge) is { } great && Vector2.Distance(new(great.At.X, great.At.Z), new(x, z)) < 25 * great.Size.X + 12) { room = false; break; }
                if (!room || away < 9000 && Steep(x, z) > .8f) continue;
                float heart = Range.Noise(x / 900 + 3, z / 900 + 8), size = (.78f + .62f * H(4) * H(4) + .3f * heart) * stand, tall = size / MathF.Sqrt(stand) * (.6f + .5f * H(5) + .5f * H(10) * H(10) * H(10)) * (.38f + 1.5f * heart * heart * heart + .35f * heart); int kind = (int)(H(6) * Masonry.Kinds); if (kind % 9 == 8 && H(11) < .75f) kind -= 7; if (kind % 9 is 5 or 2 or 7) size *= .8f;
                // Boxes of one width would look like a town of our own time: some turn into cones and bulbs, and here and there a very wide one lies between them.
                if (kind % 9 is 1 or 7 && H(14) < .45f) kind = kind - kind % 9 + (H(15) < .6f ? 0 : 6); if (H(16) < .045f) { kind = kind - kind % 9 + (H(17) < .5f ? 5 : 2); size *= 2.1f; tall *= 1.25f; } if (quarter) tall *= 1.1f + .9f * Masonry.Hash(qi, qj, 471);
                float sunk = deep < 0 ? (.25f + .5f * H(13)) * 14 * size : 0; list.Add(new(kind, new(x, Range.Height(x, z) - .5f - sunk, z), bend * 3 + MathF.Floor(H(7) * 4) * MathF.PI / 2 + (H(8) - .5f) * (quarter ? .05f : .15f), new(size, tall, size), (int)(H(9) * 1000)) { Lean = H(18) < .07f ? .04f + .14f * H(19) : 0 });
            }
            return list;
        }, all)) yield return done;
        for (int b = (int)MathF.Floor(z0 / (4 * Cell)); b * 4 * Cell < z1; b++) for (int a = (int)MathF.Floor(x0 / (5 * Cell)); a * 5 * Cell < x1; a++)
        {
            if (!Quarter(a, b)) continue; float px = (a * 5 + 3) * Cell, pz = (b * 4 + 2.5f) * Cell, bend = Range.Noise(px / 1700, pz / 1700) - .5f; var at = Middle(a, b); if (Vector2.Distance(new(at.X, at.Y), new(2500, -21600)) > 11000 || Range.River(at.X, at.Y) < 230 || Deep(at.X, at.Y) < 160 || Bare(at.X, at.Y) || Among(at.X, at.Y, 90) || Realm(at.X, at.Y, 1.08f) >= 0 || Avenue(at.X, at.Y, 100) || Steep(at.X, at.Y) > .12f || Crowned(at.X, at.Y, 105)) continue;
            float H(int n) => Masonry.Hash(a, b, 480 + n); into.Add(new(7 + 9 * (int)(H(0) * 6), new(at.X, Range.Height(at.X, at.Y) - 2, at.Y), bend * .4f, new(2.75f, .9f + .7f * H(1), 5.2f), (int)(H(2) * 1000)));
        }
        yield return 1; var marks = new List<House>(); foreach (float grid in (float[])[Big, Huge]) for (int b = (int)MathF.Floor(z0 / grid); b * grid < z1; b++) for (int a = (int)MathF.Floor(x0 / grid); a * grid < x1; a++) if (Landmark(a, b, grid) is { } mark) marks.Add(mark); yield return 1; into.AddRange(all.SelectMany(l => l)); into.AddRange(marks); yield return 1; for (int g = 0; g < Giants.Length; g++) for (int ring = 0; ring < 24; ring++) { Rows(g, ring, marks, into); yield return 1; } into.AddRange(Rampart()); into.AddRange(Rulers()); yield return 1; into.AddRange(Clinging(x0, x1)); yield return 1;
    }
    // Is this quarter, five cells by four, still a whole one? They lie together, and more of them toward the heart of the city.
    private static bool Quarter(int a, int b) { var at = Middle(a, b); return Range.Noise(at.X / 800 + 21, at.Y / 800) * .75f + .25f * Masonry.Hash(a, b, 470) > .44f && Deep(at.X, at.Y) > 60; }
    private static Vector2 Middle(int a, int b) { float px = (a * 5 + 3) * Cell, pz = (b * 4 + 2.5f) * Cell; return new(px + 90 * (Range.Noise(px / 1700, pz / 1700) - .5f), pz + 90 * (Range.Noise(px / 1500 + 9, pz / 1500) - .5f)); }
    private static bool Crowned(float x, float z, float wider) { foreach (float grid in (float[])[Big, Huge]) for (int b = -1; b <= 1; b++) for (int a = -1; a <= 1; a++) if (Landmark((int)MathF.Floor(x / grid) + a, (int)MathF.Floor(z / grid) + b, grid) is { } mark && Vector2.Distance(new(mark.At.X, mark.At.Z), new(x, z)) < 25 * mark.Size.X + wider) return true; return false; }
    // The town around each giant was laid out from it: streets in rings with five corners, five broad ways that lead to it, and every ring turned a little
    // against the one before, so that no way is straight. Whose town is this?
    private static int Realm(float x, float z, float wider) { int best = -1; float least = wider; for (int g = 0; g < Giants.Length; g++) { float far = Vector2.Distance(new(x, z), new(Giants[g].X, Giants[g].Z)) / (1450 * Giants[g].Size); if (far < least) (best, least) = (g, far); } return best; }
    private static void Rows(int g, int ring, List<House> marks, List<House> into)
    {
        var (gx, gz, scale) = Giants[g]; float away = Vector2.Distance(new(gx, gz), new(2500, -21600)), wide = away < 9000 ? 1 : away < 14000 ? 1.45f : 2.1f, deep = 150 * wide, inner = 600 * scale + ring * deep; if (inner > 1500 * scale) return; int n = 0; float H(int k) => Masonry.Hash(g * 40 + ring, n, 1500 + k);
        var near = marks.Where(m => Vector2.Distance(new(m.At.X, m.At.Z), new(gx, gz)) < 1700 * scale + 400).ToArray(); float turn = Masonry.Hash(g, 3, 1200) * 6.28f + .42f * (g % 2 == 0 ? 1 : -1) * inner / 1000;
        bool Free(float x, float z, float room) { if (Realm(x, z, 1) != g || Deep(x, z) < 90 || Range.River(x, z) < 120 + room || Avenue(x, z, 10 + room) || Steep(x, z) > .45f || MathF.Abs(x - Road(z)) < 190 && z > Edge) return false; foreach (var m in Guards) if (Vector2.Distance(new(m.X, m.Z), new(x, z)) < 26 * m.Wide + room) return false; foreach (var m in near) if (Vector2.Distance(new(m.At.X, m.At.Z), new(x, z)) < 25 * m.Size.X + room) return false; return true; }
        for (int side = 0; side < 5; side++)
        {
            float a = turn + side * MathF.Tau / 5; var outward = new Vector2(MathF.Sin(a), MathF.Cos(a)); var along = new Vector2(outward.Y, -outward.X); for (int row = 0; row < 5; row++)
            {
                // Two rows of long houses, wall to wall, and others across them close a court. In the courts stand the towers.
                float r = inner + (row switch { 0 => 30, 1 => 107, 2 => 56, 3 => 80, _ => 68 }) * wide, half = r * .7265f - 42 * wide, piece = 80 * wide; int count = (int)(2 * half / piece); for (int i = 0; i < count; i++)
                {
                    n++; float s = -half + (i + .5f) * 2 * half / count; int place = (i + ring * 2) % 5; if (row != 3 && place == 4 || row == 4 && place is 1 or 2) continue; if (row == 4) s += (place == 0 ? -.36f : .36f) * piece; else if (row is 2 or 3) s += (H(14) - .5f) * .7f * piece; var p = new Vector2(gx, gz) + outward * r + along * s; float bend = 46 * (Range.Noise(p.X / 520 + 5, p.Y / 520) - .5f) + 20 * (Range.Noise(p.X / 170, p.Y / 170 + 5) - .5f); p += outward * bend * wide; float x = p.X, z = p.Y, ruin = Range.Noise(x / 380 + 60, z / 380), centre = 1 - (inner - 600 * scale) / (900 * scale); if (ruin < .30f && H(1) < .7f || H(2) < .05f || !Free(x, z, row is 2 or 3 ? 20 * wide : 34 * wide)) continue;
                    if (row is not (2 or 3))
                    {
                        int kind = 7 + 9 * (int)(H(3) * 6); var foot = Masonry.Kind(kind)[0].Radius; float high = (.75f + .9f * H(4) + .7f * centre) * MathF.Sqrt(wide); into.Add(new(kind, new(x, Range.Height(x, z) - 2, z), MathF.Atan2(-along.Y, along.X) + (H(5) < .5f ? MathF.PI : 0) + (row == 4 ? MathF.PI / 2 : 0), new((row == 4 ? 30 * wide : piece * (.53f + .03f * H(6))) / foot.X, high, (17 + 6 * H(15)) * wide / foot.Y), (int)(H(7) * 1000)));
                    }
                    else if (H(8) < .72f)
                    {
                        int kind = ((int[])[0, 9, 18, 27, 36, 45, 4, 6, 15, 24, 3, 12, 8, 17, 5, 2])[(int)(H(9) * 16)]; float size = (.75f + .7f * H(10)) * wide * (kind % 9 is 5 or 2 or 4 ? .75f : 1), tall = size / MathF.Sqrt(wide) * (.8f + 1.5f * H(11) * H(11) + 1.3f * centre * H(12)); into.Add(new(kind, new(x, Range.Height(x, z) - 1, z), a + H(13) * 6.28f, new(size, tall, size), (int)(H(7) * 1000)));
                    }
                }
            }
        }
    }
    // The giants rule the picture from the gap. Each is a hill of masonry: a heart, rings of towers around it that get lower, and bridges between them.
    private static readonly (float X, float Z, float Size)[] Giants = [(3950, -28350, 1.75f), (1150, -29300, 1.15f), (6500, -29400, 1.35f), (-1500, -31800, 1.7f), (2750, -34200, 1.9f), (9900, -30800, 1.3f), (6300, -38500, 2.3f), (-5600, -38000, 2.1f), (12000, -38000, 2.2f), (900, -45000, 2.7f)];
    // Two rows of towers stand along the road from the pass to the first street, and the first ones are higher than whoever comes through the gap.
    private static readonly (int Kind, float X, float Z, float Wide, float High)[] Guards = [(3, 2075, -22420, 4.0f, 14.5f), (18, 3010, -22420, 4.4f, 17), (12, 1820, -22960, 3.4f, 12), (30, 3260, -23060, 4.2f, 17), (0, 2020, -23700, 4.4f, 15), (21, 3420, -23820, 3.6f, 11), (39, 2330, -24480, 3.2f, 12), (9, 3560, -24700, 4.2f, 13), (12, 2520, -25500, 3.2f, 10), (3, 3480, -25680, 3.4f, 13), (18, 2690, -26450, 3, 12), (0, 3330, -26560, 3.2f, 11)];
    /// <summary>How many towers stand beside the road. Each is a kind of its own, after the bridge.</summary>
    public static int Watching => Guards.Length;
    public static (Vertex[] Vertices, uint[] Order) Guard(int i, int level) { var g = Guards[i]; float at = Range.Height(g.X, g.Z) - 12; return Masonry.Tower(g.Kind, g.Wide, g.High, level, i * 31 + 5, (x, z) => Range.Height(g.X + x, g.Z + z) - at); }
    private static bool Among(float x, float z, float wider) { foreach (var g in Guards) if (Vector2.Distance(new(x, z), new(g.X, g.Z)) < 26 * g.Wide + wider) return true; foreach (var g in Giants) if (Vector2.Distance(new(x, z), new(g.X, g.Z)) < 540 * g.Size + wider) return true; return false; }
    // Kinds that get narrower toward the sky and have lost their tops.
    private static readonly int[] Tapered = [.. Enumerable.Range(0, Masonry.Kinds).Where(k => k % 9 is 0 && Masonry.Kind(k)[0].Ruin is > .12f and < .7f)];
    private static List<House> Rulers()
    {
        var list = new List<House>(); int n = 0; foreach (var (gx, gz, scale) in Giants)
        {
            int g = n++; float H(int k) => Masonry.Hash(g, k, 1200); float ground = Range.Height(gx, gz); void Put(int kind, float x, float y, float z, Vector3 size, float turn, int k) => list.Add(new(kind, new(gx + x, y, gz + z), turn, size, (int)(H(k + 500) * 1000)));
            // The plinth is one enormous stepped block, and everything else stands on it or leans against it.
            Put(2, 0, ground - 20, 0, new Vector3(13, 6.5f, 13) * scale, H(0) * 6.28f, 0); Put(Tapered[(int)(H(1) * Tapered.Length)], 0, ground + 60 * scale, 0, new Vector3(6.5f, 15, 6.5f) * scale, H(2) * 6.28f, 1); int at = 10;
            // Five towers stand around the heart, ten around these and fifteen outside, all upright and narrower toward their broken tops. Walls and bridges join them.
            float start = H(3) * 6.28f; for (int ring = 0; ring < 3; ring++)
            {
                int towers = 5 * (ring + 1); float far = (175 + 150 * ring) * scale; (Vector3 Foot, float High)? last = null, first = null; for (int i = 0; i <= towers; i++, at += 7)
                {
                    bool again = i == towers; if (!again && ring > 0 && H(at) < .10f * ring) { last = null; continue; } float a = start + (i + (ring == 1 ? .5f : 0) + .12f * ring * (H(at + 1) - .5f)) / towers * MathF.Tau, r = far * (.94f + .12f * H(at + 2)), size = (4.4f - 1.0f * ring) * (.8f + .3f * H(at + 3)) * scale, x = MathF.Sin(a) * r, z = MathF.Cos(a) * r, high = size * (2.9f - .5f * ring) * (.6f + .7f * H(at + 4)); var foot = new Vector3(x, Range.Height(gx + x, gz + z) - 10 - ground, z);
                    if (again) { if (first is not { } f) break; (foot, high) = f; } else Put(Tapered[(int)(H(at + 5) * Tapered.Length)], x, foot.Y + ground, z, new(size * .72f, high, size * .72f), H(at + 6) * 6.28f, at);
                    if (last is { } p && (ring == 0 || H(at + 5) < .7f))
                    {
                        var d = foot - p.Foot; float wide = new Vector2(d.X, d.Z).Length(), turn = MathF.Atan2(-d.Z, d.X), low = MathF.Min(p.High, high) * 26; void Join(float y, float tall, float deep) => list.Add(new(Bridge, new(gx + (foot.X + p.Foot.X) / 2, ground + y, gz + (foot.Z + p.Foot.Z) / 2), turn, new(wide, tall, deep), at)); Join(low * (.45f + .2f * H(at + 6)), 9 * scale, 11 * scale); if (ring == 0) Join(low * .24f, 12 * scale, 15 * scale);
                        list.Add(new(Bridge, new(gx + (foot.X + p.Foot.X) / 2, MathF.Min(foot.Y, p.Foot.Y) + ground, gz + (foot.Z + p.Foot.Z) / 2), turn, new(wide, (34 - 7 * ring) * scale, 17 * scale), at + 1));
                    }
                    last = (foot, high); first ??= last;
                }
            }
        }
        for (int i = 0; i < Guards.Length; i++) { var g = Guards[i]; list.Add(new(Bridge + 1 + i, new(g.X, Range.Height(g.X, g.Z) - 12, g.Z), 0, Vector3.One, (int)(g.X % 1000))); }
        return list;
    }
    /// <summary>The number of the kind that is a bridge: one metre long, wide and high, along X.</summary>
    public const int Bridge = Masonry.Kinds;
    // Bare squares, and two avenues that lead from the landing place to the first giant and along the river.
    private static bool Bare(float x, float z)
    {
        int a = (int)MathF.Floor(x / 1250), b = (int)MathF.Floor(z / 1250); for (int q = -1; q <= 1; q++) for (int p = -1; p <= 1; p++) { float cx = (a + p + .2f + .6f * Masonry.Hash(a + p, b + q, 1300)) * 1250, cz = (b + q + .2f + .6f * Masonry.Hash(a + p, b + q, 1301)) * 1250, r = 90 + 130 * Masonry.Hash(a + p, b + q, 1302); if (MathF.Max(MathF.Abs(x - cx), MathF.Abs(z - cz) * 1.3f) < r) return true; }
        static float Off(float x, float z, float x0, float z0, float x1, float z1) { float t = Math.Clamp(((x - x0) * (x1 - x0) + (z - z0) * (z1 - z0)) / ((x1 - x0) * (x1 - x0) + (z1 - z0) * (z1 - z0)), 0, 1); return Vector2.Distance(new(x, z), new(x0 + t * (x1 - x0), z0 + t * (z1 - z0))); }
        return Off(x, z, 3000, -26300, 3950, -28350) < 48 || Off(x, z, 3950, -28350, 2750, -34200) < 45 || Off(x, z, 3950, -28350, 6500, -29400) < 38 || Off(x, z, 3950, -28350, 1150, -29300) < 38;
    }
    // Outside the city the ice has swallowed the suburbs, and only their tops look out. The way of a landing plane stays free.
    private static bool Drowned(float x, float z, float deep, float chance) => MathF.Abs(x - Road(z)) > 210 + 60 * Range.Noise(z / 130, 5) && z < -24700 && chance < .20f * Range.Smooth(-2900, -150, deep) * Range.Smooth(.30f, .62f, Range.Noise(x / 330 + 70, z / 330));
    /// <summary>The outer wall of the city, in the zigzag of a star, broken in many places.</summary>
    private static List<House> Rampart()
    {
        var list = new List<House>(); const float Step = 24; for (int i = 0; i < 200; i++)
        {
            float H(int n) => Masonry.Hash(i, 3, 800 + n); float x = 600 + i * Step, t = x / 1040, saw = MathF.Abs(t - MathF.Floor(t) - .5f) * 2, z = -25380 - 520 * saw; if (MathF.Abs(x - Range.Landing.X) < 230 || Range.Noise(x / 170, 8) < .36f || Range.River(x, z) < 110) continue;
            bool tower = i % 11 == 0; float size = tower ? 2.4f : 1.5f; list.Add(new(tower ? 0 : 1 + 9 * (int)(H(0) * 6), new(x, Range.Height(x, z) - 3 - 7 * H(1), z), (t - MathF.Floor(t) < .5f ? 1 : -1) * MathF.Atan(1), new(size * 1.3f, size * (1.1f + .5f * H(2)), size * .6f), (int)(H(3) * 1000)));
        }
        return list;
    }
    /// <summary>Cubes, ramparts and stumps of towers that cling to the slopes on both sides of the pass, far above any place where one could live.</summary>
    private static List<House> Clinging(float x0, float x1)
    {
        const float Step = 58; var list = new List<House>(); for (int j = (int)(-24500 / Step); j < -11000 / Step; j++) for (int i = (int)(MathF.Max(x0, -4500) / Step); i * Step < MathF.Min(x1, 9500); i++)
        {
            float H(int n) => Masonry.Hash(i, j, 700 + n); float x = (i + H(0)) * Step, z = (j + H(1)) * Step, crowd = Range.Noise(x / 620 + 17, z / 620); if (H(2) > Range.Smooth(.62f, .85f, crowd) * .8f) continue; float y = Range.Height(x, z); if (y < 1650 || y > 5200) continue;
            float gx = (Range.Height(x + 15, z) - Range.Height(x - 15, z)) / 30, gz = (Range.Height(x, z + 15) - Range.Height(x, z - 15)) / 30, steep = MathF.Sqrt(gx * gx + gz * gz); if (steep is < .35f or > 2.6f) continue;
            if (MathF.Abs(x - Range.Gap.X) < 520) continue; float size = .55f + .7f * H(3) * H(3), r = 13 * size; int kind = (int)(H(4) * 6) * 9 + (H(5) < .68f ? 1 : H(5) < .85f ? 7 : 3); list.Add(new(kind, new(x, y - MathF.Min(steep, 1.4f) * r * .55f, z), MathF.Atan2(gx, gz), new(size, size * (.7f + .8f * H(6)), size), (int)(H(7) * 1000)));
        }
        return list;
    }
    private static readonly int[] Great = [2, 11, 20, 29, 9, 27, 45, 5, 14, 23, 8, 17, 26, 35, 0, 9, 6, 24], Greatest = [2, 11, 20, 38, 0, 9, 18, 4, 13, 22, 5, 14];
    /// <summary>A building that one sees over all the others. The greatest are like hills, and some of them were hills.</summary>
    // Every house asks for the great buildings around it, and most of them ask for the same ones.
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<(int, int, float), House?> Marks = Stock.Passing(new System.Collections.Concurrent.ConcurrentDictionary<(int, int, float), House?>());
    private static House? Landmark(int a, int b, float grid) => Marks.TryGetValue((a, b, grid), out var known) ? known : Marks[(a, b, grid)] = Raised(a, b, grid);
    private static House? Raised(int a, int b, float grid)
    {
        float H(int n) => Masonry.Hash(a, b, 500 + n + (int)grid); bool huge = grid == Huge; if (H(0) > (huge ? .85f : .8f)) return null; float x = (a + .2f + .6f * H(1)) * grid, z = (b + .2f + .6f * H(2)) * grid, size = huge ? 4.2f + 5 * H(3) * H(3) : 1.5f + 2.6f * H(3) * H(3); if (Deep(x, z) < (huge ? 350 : 60) || Range.River(x, z) < 130 + size * 30 || Steep(x, z) > .5f || Among(x, z, 26 * size) || Avenue(x, z, 26 * size)) return null;
        if (!huge) for (int v = -1; v <= 1; v++) for (int u = -1; u <= 1; u++) if (Landmark((int)MathF.Floor(x / Huge) + u, (int)MathF.Floor(z / Huge) + v, Huge) is { } great && Vector2.Distance(new(great.At.X, great.At.Z), new(x, z)) < 25 * great.Size.X + 30 * size) return null;
        var kinds = huge ? Greatest : Great; return new(kinds[(int)(H(4) * kinds.Length)], new(x, Range.Height(x, z) - size, z), H(5) * 6.28f, new(size, size * (huge ? 1.05f + .8f * H(6) : .75f + .5f * H(6)), size), (int)(H(7) * 1000)) { Lean = !huge && H(8) < .14f ? .07f + .07f * H(9) : 0 };
    }
}

/// <summary>
/// The great city as a picture: tens of thousands of buildings, each in five levels of detail that the graphics card chooses. It has no solids.
/// A chapter that is played on foot leaves out the part it builds by itself.
/// </summary>
/// <param name="origin">The point of the range that is the origin of the chapter.</param>
/// <param name="own">What the chapter builds itself, as least X, least Z, most X and most Z in its own coordinates.</param>
internal sealed class Megalopolis(Vector3 origin = default, Vector4? own = null) : Place
{
    private static Mesh[][]? _kinds; private static BatchBounds[] _boxes = []; private static ShaderMaterial? _look; private static Vector3 _of; private ResidentScene? _town;
    /// <summary>The stone of the city for a chapter with this origin.</summary>
    public static ShaderMaterial Wall(Vector3 origin) => Stock.Of("land").Surface("land_wall").CreateMaterial(new PbrMaterial(Vector4.One, 0, .8f)).With("cdhome", new Vector4(origin, 0)).With("cdslab", Matter.Pictures("sandstone").Facts).With("cdgrit", Matter.Pictures("slate").Facts).With("cdsnow", Matter.Pictures("glacier").Facts);

    public override void Lay(World world, Level level) { }
    public override IEnumerable<float> Load(World world) { foreach (float done in Raise()) yield return done; }
    private IEnumerable<float> Raise()
    {
        if (_look == null || _of != origin || _kinds == null)
        {
            (_look, _of) = (Wall(origin), origin); yield return .05f; const int Levels = 5; int[] all = [.. Enumerable.Range(0, (Masonry.Kinds + 1 + CityPlan.Watching) * Levels)]; (Vertex[] Vertices, uint[] Order) One(int i) => i / Levels == Masonry.Kinds ? Span() : i / Levels > Masonry.Kinds ? CityPlan.Guard(i / Levels - Masonry.Kinds - 1, i % Levels) : Masonry.Build(Masonry.Kind(i / Levels), i % Levels);
            // Together they are 2.5 million points. So each one goes to the graphics card before the next is made.
            var kinds = new Mesh[all.Length / Levels][]; var boxes = new BatchBounds[kinds.Length]; Stock.Passing(() => (_kinds, _look) = (null, null));
            foreach (float done in Work.Stream(all, One, (i, made) => { var mesh = new Mesh(made.Vertices, made.Order) { Shading = _look }; if (i % Levels == 0) (kinds[i / Levels], boxes[i / Levels]) = (new Mesh[Levels], Box(mesh)); kinds[i / Levels][i % Levels] = mesh.Drawn(); })) yield return .05f + .4f * done;
            (_kinds, _boxes) = (kinds, boxes);
        }
        yield return .5f; var houses = new List<CityPlan.House>(); foreach (float done in CityPlan.Houses(-14000, -66000, 20000, CityPlan.Edge + 4800, houses)) yield return .5f + .2f * done;
        if (own is { } o) houses.RemoveAll(h => h.At.X - origin.X > o.X && h.At.X - origin.X < o.Z && h.At.Z - origin.Z > o.Y && h.At.Z - origin.Z < o.W); yield return .7f; if (Environment.GetEnvironmentVariable("MAD_COUNT") != null) Console.Error.WriteLine($"{houses.Count} houses");
        var town = new ResidentScene(); foreach (var kind in houses.GroupBy(h => h.Kind).OrderBy(g => g.Key)) { Settle(town, kind.Key, [.. kind]); yield return .8f; } _town = town; yield return 1;
    }
    // It is a method of its own because as a part of the loader it crashed the runtime now and then.
    private void Settle(ResidentScene town, int kind, CityPlan.House[] houses)
    {
        // Neighbours lie next to each other in the list, so that whole blocks of the city can be skipped at once.
        static uint Weave(float x, float z) { uint a = (uint)((x + 40000) / 90), b = (uint)((z + 80000) / 90), c = 0; for (int i = 0; i < 12; i++) c |= (a >> i & 1) << 2 * i | (b >> i & 1) << 2 * i + 1; return c; }
        Instance Of(CityPlan.House h) => new(Matrix4x4.CreateScale(h.Size) * Matrix4x4.CreateRotationZ(h.Lean) * Matrix4x4.CreateRotationY(h.Turn) * Matrix4x4.CreateTranslation(h.At - origin), new(h.Seed / 1000f, 0, 0, 1));
        var list = houses.OrderBy(h => Weave(h.At.X, h.At.Z)).ToArray(); Instance[] all = [.. list.Select(Of)]; var levels = _kinds![kind]; var box = _boxes[kind];
        if (kind == CityPlan.Bridge) { town.Add(new Batch(levels[0], all) { Id = "city bridges" }); return; }
        float rough = kind > CityPlan.Bridge ? 2.6f : 1; for (int l = 0; l < levels.Length; l++) town.Add(new Batch(levels[l], all) { Passes = RenderPass.Color, Id = "city" }, [ResidentRange.Detail(box, Masonry.Error[l] * rough, l + 1 < levels.Length ? Masonry.Error[l + 1] * rough : float.PositiveInfinity, perInstance: true)]);
        // From a plane the last part of the sun's map is so wide that a house is two or three points in it, and there the roughest shape does.
        foreach (var tile in list.GroupBy(h => ((int)MathF.Floor(h.At.X / 2000), (int)MathF.Floor(h.At.Z / 2000))))
        {
            Instance[] here = [.. tile.Select(Of)]; if (own != null) { town.Add(new Batch(levels[3], here) { Passes = RenderPass.Shadow, Id = "city shadow" }); continue; }
            town.Add(new Batch(levels[3], here) { Passes = RenderPass.Shadow, ShadowCascades = 7, Id = "city shadow" }); town.Add(new Batch(levels[^1], here) { Passes = RenderPass.Shadow, ShadowCascades = 8, Id = "city shadow far" });
        }
    }
    // A bridge of the unit size: a road with a parapet over a flat arch.
    private static (Vertex[] Vertices, uint[] Order) Span()
    {
        var v = new List<Vertex>(); var o = new List<uint>(); void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d) { var n = Vector3.Normalize(Vector3.Cross(b - a, d - a)); uint k = (uint)v.Count; foreach (var p in (ReadOnlySpan<Vector3>)[a, b, c, d]) v.Add(new(p, n, new(.8f, 0, .4f, 1), new(p.X * 40, p.Y * 5))); o.AddRange([k, k + 1, k + 2, k, k + 2, k + 3]); }
        const int Parts = 10; for (int i = 0; i < Parts; i++) { float a = (float)i / Parts - .5f, b = a + 1f / Parts, u = -4.2f * a * a, w = -4.2f * b * b; Quad(new(a, u, .5f), new(b, w, .5f), new(b, 1, .5f), new(a, 1, .5f)); Quad(new(b, w, -.5f), new(a, u, -.5f), new(a, 1, -.5f), new(b, 1, -.5f)); Quad(new(a, 1, .5f), new(b, 1, .5f), new(b, 1, -.5f), new(a, 1, -.5f)); Quad(new(a, u, -.5f), new(b, w, -.5f), new(b, w, .5f), new(a, u, .5f)); }
        return ([.. v], [.. o]);
    }
    private static BatchBounds Box(Mesh mesh) { var (min, max) = (new Vector3(float.MaxValue), new Vector3(float.MinValue)); foreach (var v in mesh.Vertices) { min = Vector3.Min(min, v.Position); max = Vector3.Max(max, v.Position); } return new(min, max); }

    public override void Draw(Scene scene, World world, in Sight sight)
    {
        if (_town == null) foreach (float _ in Raise()) ; int first = scene.Batches.Count; _town!.AppendTo(scene); Thrift.Keep(scene, first);
        // Frost smoke lies between the houses, and the great ones stand out of it.
        // Clouds lie over it. They are closed for whoever comes through the gap, and torn away when the plane has passed the lip. For ten seconds the whole city lies bare, and then they gather again.
        if (scene.Atmosphere is not { } air || world.Air.Deep >= .5f || air.Density >= .0015f) return; float north = sight.Eye.Z + origin.Z, near = Range.Smooth(-15500, -20300, north); if (near <= 0) return; float plateau = Range.Plateau - origin.Y, passed = Range.Smooth(-20800, -21350, north);
        // Whoever stands in the haze looks through its whole depth at once. A thicker, thinner haze that ends earlier keeps the sky free of grain.
        // From the ground the clouds would cover the feet of the towers, which then hang in the air. There only the high ice clouds of the sky are left.
        float down = Range.Smooth(700, 150, sight.Eye.Y - plateau);
        // South of the mountains the land falls away and no haze lies over it. Whoever looks out there from high up would see it as a grey bar under the horizon.
        float haze = 1 - .97f * near * (1 - down) * Range.Smooth(-.5f, 0, sight.Forward.Z);
        scene.Atmosphere = air with
        {
            Height = float.Lerp(air.Height, plateau + 45, near), Falloff = float.Lerp(air.Falloff, 1 / float.Lerp(95, 420, down), near), Density = float.Lerp(air.Density, float.Lerp(.0005f, .00016f, down), near) * haze, Distance = float.Lerp(45000, 9000, down), HalfResolution = true, Anisotropy = .4f, Ambient = air.Ambient * (1 - .5f * near), SunIntensity = air.SunIntensity * (1 + 1.3f * near),
            Clouds = new CloudLayer { Coverage = float.Lerp(.84f, .42f * Range.Smooth(-23300, -25400, north), passed) * near, Base = plateau + 240, Thickness = float.Lerp(620, 460, passed), Density = MathF.Max(1e-6f, .03f * (1 - down)), FeatureSize = 1500, Towers = .9f, Travel = new(1250 - origin.X, 500 - origin.Z), Shadow = .6f },
        };
    }
}
