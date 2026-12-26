using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Homes;
using MantisProject.Island;
using static System.MathF;

// Whoever changes the shape here has it made ahead again by prepare.sh, which looks for the words "float Stands(". See Pass/RootsAhead.cs.
namespace MantisProject.Pass;

/// <summary>
/// The shape of the hall of roots. X is east, Y up from the middle of its floor and Z south. The land lies <see cref="Land"/> above that floor.
/// Air is where one can be: the room, the hollow in its north wall, two side ways and the way down. Earth is all that lies under the hill and is not air, and through both of them go the roots.
/// The land, what stops whoever walks and the picture all ask the same functions.
/// </summary>
internal static partial class Roots
{
    /// <summary>The middle of the floor. It lies on whole metres, because the ground has a point at each of them. The road ends where the way down begins.</summary>
    internal const float X0 = -1194, Z0 = 714, Land = 6.2f;
    private const float RoomX = 11.6f, RoomZ = 8.6f, Way_ = 1.12f, Side = 1.0f;
    private static readonly Lazy<float> Level_ = new(() => Isle.Before(X0, Z0) - Land);
    /// <summary>How high the middle of the floor lies in the world.</summary>
    private static float Level => Level_.Value;
    private static float S(float a, float b, float x) { x = Math.Clamp((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x); }
    private static float Dice(int k, uint row = 0) => Maker.Dice(k, 3300 + row);

    // ---------------------------------------------------------------- seen from above

    private static Vector2[] Bent(int each, params Vector2[] p)
    {
        var all = new List<Vector2>(); Vector2 Of(int i) => p[Math.Clamp(i, 0, p.Length - 1)]; for (int i = 0; i + 1 < p.Length; i++) for (int k = 0; k < each; k++) { float t = k / (float)each; all.Add(.5f * (2 * Of(i) + (Of(i + 1) - Of(i - 1)) * t + (2 * Of(i - 1) - 5 * Of(i) + 4 * Of(i + 1) - Of(i + 2)) * t * t + (3 * Of(i) - Of(i - 1) - 3 * Of(i + 1) + Of(i + 2)) * t * t * t)); } all.Add(p[^1]); return [.. all];
    }
    /// <summary>The way down, from the end of the road to the south side of the room, and the two ways behind the walls.</summary>
    private static readonly Vector2[] Down = Bent(6, new(-19, 3.6f), new(-16.2f, 6.2f), new(-12.6f, 9.6f), new(-8, 12.3f), new(-3.4f, 13.4f), new(-.5f, 11.8f), new(0, 9.2f), new(0, 7)), East = Bent(6, new(9.4f, -4.4f), new(12.9f, -3.5f), new(14.4f, 0), new(12.9f, 3.7f), new(9.2f, 4.6f)), West = Bent(6, new(-9.2f, -4.6f), new(-12.9f, -3.7f), new(-14.2f, -.4f), new(-12.7f, 3.1f), new(-9.4f, 4.2f));
    private static float[] Runs(Vector2[] line) { var all = new float[line.Length]; for (int i = 1; i < line.Length; i++) all[i] = all[i - 1] + Vector2.Distance(line[i - 1], line[i]); return all; }
    private static readonly float[] DownRuns = Runs(Down); private static readonly float Long = DownRuns[^1];
    /// <summary>How far a point is from a line, and how far along it.</summary>
    private static (float Off, float Along) To(Vector2[] line, float x, float z, float[]? runs = null)
    {
        float best = float.MaxValue, s = 0; for (int i = 0; i + 1 < line.Length; i++) { Vector2 a = line[i], d = line[i + 1] - a; float t = Math.Clamp(((x - a.X) * d.X + (z - a.Y) * d.Y) / d.LengthSquared(), 0, 1), ox = a.X + d.X * t - x, oz = a.Y + d.Y * t - z, off = ox * ox + oz * oz; if (off < best) { best = off; if (runs != null) s = float.Lerp(runs[i], runs[i + 1], t); } } return (Sqrt(best), s);
    }
    /// <summary>1 on the wall of the room, less inside.</summary>
    private static float Ring(float x, float z) { float a = Atan2(z / RoomZ, x / RoomX); return Sqrt(x * x / (RoomX * RoomX) + z * z / (RoomZ * RoomZ)) / (1 + .035f * Sin(a * 3 + .7f) + .025f * Sin(a * 7 + 2)); }
    private static float Room_(float x, float z) { float e = Ring(x, z), k = Sqrt(x * x / (RoomX * RoomX * RoomX * RoomX) + z * z / (RoomZ * RoomZ * RoomZ * RoomZ)); return e < .3f ? -6 : e * (e - 1) / k; }
    private static float Hollow_(float x, float z) { float a = Abs(x) - 3, b = Max(-11.6f - z, z + 6); return a > 0 && b > 0 ? Sqrt(a * a + b * b) : Max(a, b); }
    private static float Ramp(float s) => float.Lerp(Land + .02f, .40f, Math.Clamp(.35f * S(0, Long - 1.5f, s) + .65f * Math.Clamp((s - .8f) / (Long - 3), 0, 1), 0, 1));
    private static float Bowl(float x, float z) { float e = Min(Ring(x, z), 1.15f); return .45f * e * e; }

    /// <summary>What is known of a point seen from above: how far it is from each part of the air (less than nothing in it), how high the floor and the ceiling lie, how high the hill, and how far down the way one is.</summary>
    private readonly record struct Spot(float Room, float Hollow, float Sides, float Down, float Floor, float Path, float Ceiling, float Hill, float Along)
    {
        public float Edge => Min(Min(Room, Hollow), Min(Sides, Down));
        public static Spot operator +(Spot a, Spot b) => new(a.Room + b.Room, a.Hollow + b.Hollow, a.Sides + b.Sides, a.Down + b.Down, a.Floor + b.Floor, a.Path + b.Path, a.Ceiling + b.Ceiling, a.Hill + b.Hill, a.Along + b.Along);
        public static Spot operator *(Spot a, float t) => new(a.Room * t, a.Hollow * t, a.Sides * t, a.Down * t, a.Floor * t, a.Path * t, a.Ceiling * t, a.Hill * t, a.Along * t);
    }
    private static Spot Seen(float x, float z)
    {
        float room = Room_(x, z), hollow = Hollow_(x, z), sides = Min(To(East, x, z).Off, To(West, x, z).Off) - Side; var (off, s) = To(Down, x, z, DownRuns); float down = off - Way_, e = Ring(x, z), path = Ramp(s), into = S(.90f, 1.06f, e) * (z > 0 ? 1 : 0), inner = Min(Min(room, hollow), sides);
        float floor = float.Lerp(Bowl(x, z), path, down < inner ? into : 0), ceiling = 6 - 3.3f * Pow(Min(e, 1.2f), 2.3f);
        // The hill: low over the whole room, higher over the way down, and beside its open part two banks.
        float hill = 1.35f * S(4.4f, 1.0f, Min(inner, down + 6 * S(3.7f, 4.7f, path))) + .5f * S(8, 0, Sqrt(x * x + z * z)), roof = path + 3.1f - Land, over = Max(0, roof) * S(3.9f, 1.4f, down) * S(4.6f, 4.1f, path), bank = .95f * S(4.3f, 2.2f, down) * S(.1f, 1.4f, down) * S(5.75f, 4.6f, path) + .10f * S(3.6f, 1.6f, down); return new(room, hollow, sides, down, floor, path, ceiling, Land - .16f + Max(hill, Max(over, bank)), s);
    }

    // ---------------------------------------------------------------- the land and what stops whoever walks

    /// <summary>The land with the hall dug into it. The island asks for it.</summary>
    public static float Dig(float x, float z, float land)
    {
        x -= X0; z -= Z0; if (x is < -24 or > 22 || z is < -17 or > 20) return land; if (Abs(x) < 1.01f && Abs(z) < 2.01f) return Level - Deep - .35f; var p = Seen(x, z); if (p.Edge > 1.7f) return land; return Min(land, Level + p.Floor - .02f);
    }
    /// <summary>The grave in the middle of the floor. One climbs out of it at its south end, where the earth has slid.</summary>
    private const float Deep = 1.3f, GraveX = .85f, GraveZ = 1.60f; private static readonly (float Z0, float Z1, float Top)[] Slid = [(.30f, .68f, -.98f), (.68f, 1.08f, -.64f), (1.08f, 1.60f, -.30f)];
    /// <summary>Whether something that grows there would stand on the hill or in the way.</summary>
    public static bool Stands(float x, float z, float round) { x -= X0; z -= Z0; return x is > -26 and < 24 && z is > -20 and < 22 && Seen(x, z).Edge < 4.2f + round; }
    /// <summary>The eight roots that hold the roof: where they stand and how thick they are.</summary>
    public static readonly Vector3[] Pillars = [.. new (float, float)[] {(24, .62f), (63, .56f), (119, .66f), (158, .55f), (205, .68f), (243, .54f), (297, .60f), (338, .64f) }.Select((p, i) => new Vector3(6.7f * Cos(p.Item1 * PI / 180), p.Item2, 4.9f * Sin(p.Item1 * PI / 180)))];

    public static void Solids(Plan plan)
    {
        var none = new Vector4(1, 1, 1, 0); Vector3 At(float x, float y, float z) => new(X0 + x, Level + y, Z0 + z); void Box(float x0, float x1, float z0, float z1, float y0, float y1) => plan.Box(At((x0 + x1) / 2, y0, (z0 + z1) / 2), new(x1 - x0, y1 - y0, z1 - z0), 0, none);
        foreach (var p in Pillars) plan.Post(At(p.X, -1, p.Z), p.Y, 9);
        // Round posts follow the walls, so that one slides along them, and boxes fill the hill behind.
        bool Shut(Spot p) => p.Down > Min(Min(p.Room, p.Hollow), p.Sides) || p.Path < 5.6f; var posts = new List<Vector2>(); const float r = .9f;
        foreach (float out_ in (float[])[r - .12f, 3.0f]) { int first = posts.Count; for (float x = -23; x <= 21; x += .22f) for (float z = -16; z <= 19; z += .22f) { var p = Seen(x, z); if (Abs(p.Edge - out_) > .16f || !Shut(p)) continue; var at = new Vector2(x, z); bool free = true; for (int i = first; i < posts.Count; i++) if (Vector2.DistanceSquared(posts[i], at) < .74f * .74f) { free = false; break; } if (free) posts.Add(at); } }
        foreach (var p in posts) plan.Post(At(p.X, -1, p.Y), r, Seen(p.X, p.Y).Hill + 1.6f);
        for (int z = -16; z < 19; z++) { int from = 0; bool open = false; for (int x = -23; x <= 22; x++) { var p = Seen(x + .5f, z + .5f); bool full = x < 22 && p.Edge is > 1.4f and < 3.3f && Shut(p); if (full && !open) { from = x; open = true; } else if (!full && open) { Box(from, x, z, z + 1, -1, Land + .8f); open = false; } } }
        // Round the grave the ground begins to fall a metre too early.
        Box(-2.1f, -GraveX, -3.1f, 3.1f, -Deep - .2f, .03f); Box(GraveX, 2.1f, -3.1f, 3.1f, -Deep - .2f, .03f); Box(-GraveX, GraveX, -3.1f, -GraveZ, -Deep - .2f, .03f); Box(-GraveX, GraveX, GraveZ, 3.1f, -Deep - .2f, .03f); Box(-GraveX, GraveX, -GraveZ, GraveZ, -Deep - .6f, -Deep); foreach (var (z0, z1, top) in Slid) Box(-GraveX, GraveX, z0, z1, -Deep - .2f, top);
    }

    // ---------------------------------------------------------------- the roots

    /// <summary>One root: the line that it follows, how thick it is there, how softly it goes over into what it touches, and whether it lies outside in the weather.</summary>
    private sealed class Root(Vector3[] line, float[] thick, float soft, bool wild)
    {
        public readonly Vector3[] Line = line; public readonly float[] Thick = thick, Runs = new float[line.Length]; public readonly Vector3[] Side = new Vector3[line.Length]; public readonly float Soft = soft, Turns = Max(1, Round(thick.Max() * Tau / .9f)); public readonly bool Wild = wild;
        public Root Ready()
        {
            for (int i = 1; i < Line.Length; i++) Runs[i] = Runs[i - 1] + Vector3.Distance(Line[i - 1], Line[i]); var way = Vector3.Normalize(Line[1] - Line[0]); var x = Vector3.Normalize(Vector3.Cross(way, Abs(way.Y) > .9f ? Vector3.UnitX : Vector3.UnitY));
            for (int i = 0; i < Line.Length; i++) { way = Vector3.Normalize(Line[Math.Min(i + 1, Line.Length - 1)] - Line[Math.Max(i - 1, 0)]); x = Vector3.Normalize(x - way * Vector3.Dot(x, way)); Side[i] = x; } return this;
        }
        public Vector3 At(float t) { t = Math.Clamp(t, 0, 1) * (Line.Length - 1); int i = Math.Min((int)t, Line.Length - 2); return Vector3.Lerp(Line[i], Line[i + 1], t - i); }
        public float Wide(float t) { t = Math.Clamp(t, 0, 1) * (Line.Length - 1); int i = Math.Min((int)t, Line.Length - 2); return float.Lerp(Thick[i], Thick[i + 1], t - i); }
        /// <summary>The picture on it: round it in whole tiles, and along it.</summary>
        public Vector2 On(Vector3 p)
        {
            float best = float.MaxValue; int at = 0; float how = 0; for (int i = 0; i + 1 < Line.Length; i++) { var d = Line[i + 1] - Line[i]; float t = Math.Clamp(Vector3.Dot(p - Line[i], d) / d.LengthSquared(), 0, 1), off = Vector3.DistanceSquared(p, Line[i] + d * t) / (Thick[i] * Thick[i]); if (off < best) (best, at, how) = (off, i, t); }
            var way = Vector3.Normalize(Line[at + 1] - Line[at]); var x = Vector3.Normalize(Vector3.Lerp(Side[at], Side[at + 1], how)); var o = p - Vector3.Lerp(Line[at], Line[at + 1], how); return new(Atan2(Vector3.Dot(o, Vector3.Cross(way, x)), Vector3.Dot(o, x)) / Tau * Turns, float.Lerp(Runs[at], Runs[at + 1], how) / 1.9f);
        }
    }
    private static Root Grow(Vector3[] through, float from, float to, float soft = .12f, bool wild = false, float wander = .10f, int seed = 0)
    {
        var path = Curve.Through(through); int n = Math.Max(6, (int)(path.Length / .28f)); var line = new Vector3[n + 1]; var thick = new float[n + 1];
        for (int i = 0; i <= n; i++) { float t = i / (float)n, s = t * path.Length; line[i] = path.At(s).Position + new Vector3(Maker.Wave(s * .9f, seed, 3301), .6f * Maker.Wave(s * .9f, seed, 3302), Maker.Wave(s * .9f, seed, 3303)) * wander * Sin(PI * Min(1, t * 1.4f)); thick[i] = float.Lerp(from, to, t) * (1 + .16f * Maker.Wave(s * 1.7f, seed, 3304)); } return new Root(line, thick, soft, wild).Ready();
    }
    /// <summary>How high the ceiling is. It comes down to the walls in a bow.</summary>
    private static float Roof(float x, float z) { float room = Room_(x, z), top = 6 - 3.3f * Pow(Min(Ring(x, z), 1.2f), 2.3f), low = 0, high = 7; if (room > -.05f) return 2; for (int i = 0; i < 14; i++) { float y = (low + high) / 2; if (Grown.Only(room, y - top, 1.5f) < 0) low = y; else high = y; } return low; }
    /// <summary>The wall at a height, seen from the middle of the floor.</summary>
    private static Vector3 Wall(float around, float y) { float low = .5f, high = 1.1f; for (int i = 0; i < 14; i++) { float e = (low + high) / 2, x = RoomX * e * Cos(around), z = RoomZ * e * Sin(around); if (Grown.Only(Room_(x, z), y - (6 - 3.3f * Pow(Min(Ring(x, z), 1.2f), 2.3f)), 1.5f) < 0) low = e; else high = e; } return new(RoomX * low * Cos(around), y, RoomZ * low * Sin(around)); }
    private const float StumpX = -.6f, StumpZ = -1.4f;
    /// <summary>First the strands of the pillars, three for each, then what runs along the ceiling and down the walls, then the rest.</summary>
    private static readonly Lazy<Root[]> All_ = new(() =>
    {
        var all = new List<Root>(); int seed = 0;
        for (int i = 0; i < Pillars.Length; i++) for (int k = 0; k < 3; k++)
        {
            var p = Pillars[i]; float a = k * Tau / 3 + Dice(i, 1) * 6, r = p.Y, twist = (Dice(i, 2) < .5f ? -1 : 1) * 2.1f, high = Roof(p.X, p.Z), foot = r * (1.9f + 1.3f * Dice(i * 3 + k, 3)); Vector3 At(float turn, float off, float y) => new(p.X + off * Cos(a + turn), y, p.Z + off * Sin(a + turn)); var top = At(twist * 1.35f, r * 2.6f, 0); if (Ring(top.X, top.Z) > .95f) top *= .95f / Ring(top.X, top.Z);
            all.Add(Grow([At(0, foot, Bowl(p.X, p.Z) - .16f), At(.1f, foot * .55f, Bowl(p.X, p.Z) + .16f), At(twist * .2f, r * .50f, 1.0f), At(twist * .5f, r * .40f, high * .45f), At(twist * .85f, r * .44f, high * .72f), At(twist * 1.1f, r * 1.0f, high - .25f), top with { Y = Roof(top.X, top.Z) + .06f }], r * .46f, r * .44f, .10f, false, .05f, ++seed));
            var last = all[^1]; for (int q = 0; q < last.Thick.Length; q++) { float t = q / (float)(last.Thick.Length - 1); last.Thick[q] *= t < .12f ? .45f + 4.6f * t : 1 - .18f * Sin(PI * Math.Clamp((t - .12f) / .8f, 0, 1)); }
        }
        // From the stump over the ceiling and down the walls. They leave out the hollow and the way in.
        for (int i = 0; i < 26; i++)
        {
            float a = (i + .6f * Dice(i, 4)) * Tau / 26, from = .10f + .22f * Dice(i, 5), thick = .19f + .20f * Dice(i, 6); bool north = Abs(Sin(a) + 1) < .10f, south = Abs(Sin(a) - 1) < .035f; var line = new List<Vector3>();
            for (float e = from; e < .86f; e += .15f) { float b = a + .16f * Maker.Wave(e * 4, i, 3305); var p = new Vector3(RoomX * e * Cos(b), 0, RoomZ * e * Sin(b)); line.Add(p with { Y = Roof(p.X, p.Z) + thick * .25f }); }
            if (!north && !south) { float b = a + .10f * Maker.Wave(4, i, 3305), low = .45f; for (int k = 0; k < 6; k++) { float t = k / 5f, c = b + .10f * Maker.Wave(t * 3 + 9, i, 3306); line.Add(Wall(c, float.Lerp(3.5f, low + .05f, t))); } float o = .80f - .12f * Dice(i, 7), g = b + .25f * (Dice(i, 8) - .5f); line.Add(new(RoomX * o * Cos(g), .22f, RoomZ * o * Sin(g))); }
            all.Add(Grow([.. line], thick * 1.25f, thick * .55f, .16f, false, .10f, 100 + i));
        }
        // Two lift the edge of the hollow, and some have grown into it.
        foreach (int s in (int[])[-1, 1]) { all.Add(Grow([new(s * 4.6f, .2f, -5.9f), new(s * 3.35f, 1.0f, -7.5f), new(s * 3.0f, 2.8f, -7.9f), new(s * 1.6f, 4.1f, -7.6f), new(-s * .6f, 4.5f, -7.2f), new(-s * 2.6f, 4.35f, -5.6f)], .42f, .24f, .18f, false, .08f, 140 + s)); for (int k = 0; k < 5; k++) { float x = s * (.5f + .62f * k); all.Add(Grow([new(x * 1.1f, 4.35f, -7.4f), new(x, 4.1f, -9.2f), new(x * .98f, 3.0f - .2f * k, -11.5f), new(x * .9f, 1.2f, -11.7f), new(x * .8f, .2f, -10.8f + .2f * k)], .20f - .012f * k, .13f, .12f, false, .10f, 150 + k * 2 + s)); } }
        // Over the way down they lie across it, and four go along with it.
        for (float s = 9.0f; s < Long - 1.6f; s += .95f + .5f * Dice((int)(s * 7), 9)) { var m = On(s); var n = On(s + .1f) - m; n = Vector2.Normalize(new(-n.Y, n.X)); float y = Ramp(s), w = Way_ + .10f, lean = .5f * (Dice((int)(s * 9), 10) - .5f), r = s < 10 ? .30f : .13f + .09f * Dice((int)(s * 9), 11); Vector3 P(float off, float up, float on) { var q = On(Math.Clamp(s + on, 0, Long)); return new(q.X + n.X * off, y + up, q.Y + n.Y * off); } all.Add(Grow([P(-w - .55f, -.2f, -lean), P(-w - .04f, 1.1f, -lean), P(-w * .72f, 2.05f, -lean * .5f), P(0, 2.50f, 0), P(w * .72f, 2.0f, lean * .5f), P(w + .04f, 1.0f, lean), P(w + .5f, -.2f, lean)], r, r * .75f, .12f, false, .08f, 200 + (int)(s * 5))); }
        for (int k = 0; k < 4; k++) { float off = (k - 1.5f) * .62f; all.Add(Grow([.. Enumerable.Range(0, 9).Select(i => { float s = float.Lerp(8.4f, Long, i / 8f); var m = On(s); var n = On(Min(Long, s + .1f)) - On(Max(0, s - .1f)); n = Vector2.Normalize(new(-n.Y, n.X)); float o = off + .35f * Maker.Wave(i * .9f, k, 3307); return new Vector3(m.X + n.X * o, Ramp(s) + 2.42f - .28f * o * o, m.Y + n.Y * o); })], .13f + .05f * Dice(k, 12), .15f, .10f, false, .06f, 260 + k)); var thick = all[^1].Thick; for (int q = 0; q < thick.Length; q++) thick[q] *= 1 - .82f * S(.72f, 1, q / (float)(thick.Length - 1)); }
        // Outside: from the stump down over the hill and into the ground around it. Those over the way part before it.
        for (int i = 0; i < 17; i++)
        {
            float a = (i + .5f * Dice(i, 13)) * Tau / 17, thick = (.30f + .26f * Dice(i, 14)) * (i % 4 == 1 && Sin(a) < .3f ? 2.3f : 1), far = 10.5f + 5 * Dice(i, 15); var line = new List<Vector3>(); for (int k = 0; k <= 7; k++) { float t = k / 7f, d = 2.4f + (far - 2.4f) * t, b = a + .30f * Maker.Wave(t * 3, i, 3308); var p = new Vector2(StumpX + d * 1.12f * Cos(b), StumpZ + d * .88f * Sin(b)); line.Add(new(p.X, Seen(p.X, p.Y).Hill + 1.35f * Exp(-t * 5) - .05f - .42f * t * t, p.Y)); } all.Add(Grow([.. line], thick, thick * .34f, .22f, true, .16f, 300 + i));
        }
        // Two of the greatest have crossed their feet over the way in, and between them one goes down.
        foreach (int s in (int[])[-1, 1])
        {
            const float at = 9.2f; var m = On(at); var on = Vector2.Normalize(On(at + .1f) - m); var n = new Vector2(-on.Y, on.X) * s; float y = Ramp(at); Vector3 P(float off, float up, float along) { var q = m + n * off + on * along; return new(q.X, y + up, q.Y); }
            var over = P(-1.5f, 0, 2.2f); var half = Vector3.Lerp(over, new(StumpX, 0, StumpZ), .45f) + new Vector3(n.X, 0, n.Y) * -.8f; var home = Vector3.Lerp(over, new(StumpX, 0, StumpZ), .82f); all.Add(Grow([P(3.4f, .9f, -2.2f), P(2.45f, .75f, -1.0f), P(1.95f, 1.6f, -.35f), P(1.15f, 2.78f, .05f), P(-.2f, 3.32f, s * .35f + .4f), over with { Y = Seen(over.X, over.Z).Hill + .30f }, half with { Y = Seen(half.X, half.Z).Hill + .25f }, home with { Y = Seen(home.X, home.Z).Hill + .9f }], .42f, .74f, .22f, true, .08f, 360 + s)); 
        }
        // The banks beside the open part of the way are held by roots as well.
        foreach (int s in (int[])[-1, 1]) for (int k = 0; k < 3; k++) all.Add(Grow([.. Enumerable.Range(0, 7).Select(i => { float q = float.Lerp(1.5f + k, 11.5f, i / 6f); var m = On(q); var n = On(q + .1f) - m; n = Vector2.Normalize(new(-n.Y, n.X)); float o = s * (Way_ + .35f + .62f * k + .25f * Maker.Wave(i * .8f, k * 3 + s, 3309)); var p = m + n * o; return new Vector3(p.X, Seen(p.X, p.Y).Hill - .03f, p.Y); })], .15f + .05f * k, .42f - .07f * k, .18f, true, .10f, 330 + k * 2 + s));
        return [.. all];
    });
    private static Vector2 On(float s) { int i = 1; while (i < Down.Length - 1 && DownRuns[i] < s) i++; return Vector2.Lerp(Down[i - 1], Down[i], Math.Clamp((s - DownRuns[i - 1]) / (DownRuns[i] - DownRuns[i - 1]), 0, 1)); }

    // ---------------------------------------------------------------- earth and air

    private const float Cell = .125f; private const int Wide = 384, Tall_ = 312; private const float West_ = -25, North_ = -18.5f;
    /// <summary>What is known of each point from above, on a grid, because a line is slow to ask.</summary>
    private static readonly Draft<Spot[]> Table = new(() => { var all = new Spot[Wide * Tall_]; void Row(int k) { for (int i = 0; i < Wide; i++) all[k * Wide + i] = Seen(West_ + i * Cell, North_ + k * Cell); } if (OperatingSystem.IsBrowser()) for (int k = 0; k < Tall_; k++) Row(k); else Backstage.For(0, Tall_, Row); return all; });
    private static Spot Look_(Spot[] t, float x, float z) { x = Math.Clamp((x - West_) / Cell, 0, Wide - 1.001f); z = Math.Clamp((z - North_) / Cell, 0, Tall_ - 1.001f); int i = (int)x, k = (int)z; float u = x - i, v = z - k; ref readonly Spot a = ref t[k * Wide + i], b = ref t[k * Wide + i + 1], c = ref t[(k + 1) * Wide + i], d = ref t[(k + 1) * Wide + i + 1]; return (a * (1 - u) + b * u) * (1 - v) + (c * (1 - u) + d * u) * v; }

    /// <summary>How far a point is from the earth: less than nothing in it.</summary>
    private static float Earth(Spot s, Vector3 p)
    {
        float room = Grown.Only(s.Room, p.Y - s.Ceiling, 1.5f), hollow = Grown.Only(s.Hollow, p.Y - 4.15f, 1.6f), sides = Grown.Only(s.Sides, p.Y - s.Floor - 2.25f, 1.1f), down = Grown.Only(s.Down, p.Y - s.Path - 2.45f, 1.3f); float air = Grown.Both(Grown.Both(room, hollow, .5f), Grown.Both(sides, down, .3f), .5f);
        float low = Math.Clamp((p.Y - s.Floor) * 1.6f, .10f, 1); air += low * (.17f * Grown.Noise(p * .75f, 31) + .07f * Grown.Noise(p * 2.3f, 32)); air = Grown.Only(air, s.Floor + .022f - p.Y + .010f * Grown.Noise(p * 1.9f, 33), .16f);
        float hill = p.Y - s.Hill + .10f * Grown.Noise(p * .8f, 34) * S(0, .5f, s.Hill - Land + .1f); return Max(-air, hill);
    }
    /// <summary>The broken trunk on the hill. It was seven metres thick, and nobody has cut it down. What is left are five great splinters round a hollow, the highest to the west, where the storm came from.</summary>
    private static float Stump(Vector3 p)
    {
        float x = p.X - StumpX, z = p.Z - StumpZ, up = p.Y - Land - 1.2f, r = Sqrt(x * x + z * z), a = Atan2(z, x); if (r > 8 || up < -1.6f) return Max(r - 5.5f, -1.6f - up);
        float ribs = .30f * Sin(a * 5 + .8f * Sin(a * 2)) + .10f * Sin(a * 13 + 1.3f), wide = 3.05f - .13f * Max(0, up) + 1.75f * Exp(-Max(0, up + .5f) * .85f) + ribs * (1 + .5f * Exp(-Max(0, up))), tooth = Pow(Abs(Sin(a * 2.5f + .9f)), .8f), high = 2.4f + 4.4f * tooth * (.60f + .40f * Cos(a - PI)) + 2.6f * S(.2f, 1, Cos(a - PI)) * tooth + .35f * Grown.Noise(new(x * 1.7f, 0, z * 1.7f), 41) - 3.0f * S(2.5f, .6f, r); return Max((r - wide) * .85f, (up - high) * .5f) + .04f * Grown.Noise(p * 1.6f, 43);
    }
    private const int Ground_ = -1, Trunk = -2;

    private static Grown.Near? Around(Spot[] table, Root[] all, Vector3 middle, float round)
    {
        // The parts of the roots that can be felt here.
        var near = new List<(int Root, int At)>(); for (int r = 0; r < all.Length; r++) { var root = all[r]; for (int i = 0; i + 1 < root.Line.Length; i++) { var d = root.Line[i + 1] - root.Line[i]; float t = Math.Clamp(Vector3.Dot(middle - root.Line[i], d) / d.LengthSquared(), 0, 1); if (Vector3.Distance(middle, root.Line[i] + d * t) < round + Max(root.Thick[i], root.Thick[i + 1]) + .45f) near.Add((r, i)); } }
        var mid = Look_(table, middle.X, middle.Z); bool stump = Abs(Stump(middle)) < round * 1.8f + .8f; if (near.Count == 0 && !stump && Abs(Earth(mid, middle)) > round * 1.7f + .6f) return null; var parts = near.ToArray();
        float Wood(Vector3 p, float to, out int whose, out float bare)
        {
            // Each root is the nearest of its parts, and lies softly in what it touches.
            whose = Ground_; float best = float.MaxValue, d = to; int k = 0;
            while (k < parts.Length)
            {
                int r = parts[k].Root; var root = all[r]; float own = float.MaxValue; for (; k < parts.Length && parts[k].Root == r; k++) { int i = parts[k].At; var a = root.Line[i]; var way = root.Line[i + 1] - a; float t = Math.Clamp(Vector3.Dot(p - a, way) / way.LengthSquared(), 0, 1), off = Vector3.Distance(p, a + way * t) - (root.Thick[i] + (root.Thick[i + 1] - root.Thick[i]) * t); if (off < own) own = off; }
                if (own < best) { best = own; whose = r; } d = Grown.Both(d, own, root.Soft);
            }
            bare = S(.10f, -.02f, best - to); if (bare < .02f) whose = Ground_; return d;
        }
        float Far(Vector3 p) { var s = Look_(table, p.X, p.Z); float d = Earth(s, p); if (stump) d = Grown.Both(d, Stump(p), .35f); if (parts.Length > 0) { d = Wood(p, d, out _, out _); } return d + .020f * Grown.Noise(p * 5.5f, 51) * Math.Clamp((p.Y - s.Floor) * 3, .15f, 1); }
        int Whose(Vector3 p) { var s = Look_(table, p.X, p.Z); float d = Earth(s, p), trunk = stump ? Stump(p) : 99; Wood(p, Min(d, trunk), out int who, out _); return who >= 0 ? who : trunk < d + .10f ? Trunk : Ground_; }
        float Bare(Vector3 p) { var s = Look_(table, p.X, p.Z); float d = Earth(s, p), trunk = stump ? Stump(p) : 99; Wood(p, Min(d, trunk), out _, out float bare); return Max(bare, S(.10f, -.02f, trunk - d)); } return new(Far, Whose, Bare);
    }
    /// <summary>Whether a piece of the skin is ever seen: not under the land around the hill, and not in the grave, which has walls of its own.</summary>
    private static bool Shown(Spot[] table, Vector3 p) { var s = Look_(table, p.X, p.Z); return !(p.Y > Land - .6f && s.Hill < Land - .06f && s.Edge > 2.4f) && !(Abs(p.X) < GraveX + .05f && Abs(p.Z) < GraveZ + .05f && p.Y < .2f); }
    private static readonly Draft<(Vector3[] Points, Vector3[] Normals, float[] Bare, (int A, int B, int C, int Part)[] Faces)> Skin = new(() => Skinned(Cell)), Rough = new(() => Skinned(.34f));
    private static (Vector3[], Vector3[], float[], (int, int, int, int)[]) Skinned(float cell) { var table = Table.Value; var all = All_.Value; return Grown.Skin(new(-23.5f, -.6f, -15.5f), new(20.5f, 18.6f, 18.5f), cell, (m, r) => Around(table, all, m, r), p => Shown(table, p)); }
    /// <summary>The first point of the skin on a straight way through the air, and where it looks there.</summary>
    private static (Vector3 At, Vector3 Out)? Touch(Vector3 from, Vector3 way, float far = 14)
    {
        var table = Table.Value; var all = All_.Value; float at = 0; while (at < far) { var p = from + way * at; if (Around(table, all, p, .5f) is not { } here) { at += .5f; continue; } float d = here.Far(p); if (d < .004f) { const float e = .05f; var n = new Vector3(here.Far(p + new Vector3(e, 0, 0)) - here.Far(p - new Vector3(e, 0, 0)), here.Far(p + new Vector3(0, e, 0)) - here.Far(p - new Vector3(0, e, 0)), here.Far(p + new Vector3(0, 0, e)) - here.Far(p - new Vector3(0, 0, e))); return n.LengthSquared() < 1e-9f ? null : (p, Vector3.Normalize(n)); } at += Max(.01f, d * .6f); }
        return null;
    }
}
