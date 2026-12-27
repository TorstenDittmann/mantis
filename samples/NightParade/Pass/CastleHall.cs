using System.Numerics;
using Mantis.Rendering;
using MantisProject.Homes;
using static System.MathF;

namespace MantisProject.Pass;

/// <summary>
/// The lord's hall, behind the door of the castle in the ice. He sat here when he asked the winter for help, and it came in by the small door in the east.
/// X is east, Y up from the floor and Z south, from the middle of the floor (<see cref="Hall"/>). His seat, the ice round it, each basin, the small door and what the winter has left in the room
/// are parts of their own, because the hunt that is held here moves and breaks them.
/// Facts: castle.fires has a letter for each basin that burns, castle.letter when one has read what lies beside the seat, castle.awake when the ice round the seat has burst, castle.open when the great door stands open.
/// </summary>
internal static partial class Castle
{
    private const float HalfX = Wide - Thick, HalfZ = Deep - Thick, Ceiling = 10.4f, Boarded = 3.0f, Row = 7;
    /// <summary>Where the ten posts stand, from the middle of the floor. They are .95 m thick with their stones.</summary>
    public static readonly Vector2[] Posts = [.. Enumerable.Range(0, 10).Select(i => new Vector2(i < 5 ? -Row : Row, 6.8f * (i % 5 - 2)))];
    /// <summary>The six basins for fire, on the floor between the posts.</summary>
    public static readonly Vector3[] Basins = [.. Enumerable.Range(0, 6).Select(i => new Vector3(i < 3 ? -Row : Row, 0, -10.2f + 6.8f * (i % 3)))];
    /// <summary>The middle of the board that he sits on, and the small door in the east wall, in the middle of its sill.</summary>
    public static readonly Vector3 Seat = new(0, 1.16f, -13.1f), Small = new(HalfX, 0, -HalfZ + 6);
    private static readonly Vector3 Letter = new(1.72f, .62f, -11.9f);
    internal static Vector3 LetterAt => Hall + Letter + new Vector3(-.1f, .03f, 0);
    private static readonly Look Bear = new("canvas", new Wear(.1f, 0) { Both = true, Uneven = .9f, Tint = new(.075f, .055f, .045f, .4f) });
    private static bool Burns(ProjectGame w, int basin) => w.Fact("castle.fires").Contains((char)('a' + basin));
    /// <summary>Whether the eye is in the hall, and whether it can see into it.</summary>
    private static bool Within(Vector3 at) { var p = at - Hall; return Abs(p.X) < Wide - 1.2f && Abs(p.Z) < Deep - .4f && p.Y is > -.5f and < Ceiling; }
    private static bool Open(ProjectGame w) => Is(w, "open");
    public static bool Shows(Canvas canvas, ProjectGame w) => There(w) && (Within(canvas.Eye) || Open(w) && canvas.Eye.Z > Hall.Z + HalfZ - 1 && Vector3.Distance(canvas.Eye, Hall) < 64);

    /// <summary>The map of what falls does not know the ceiling of the hall, because one sees it only from within.</summary>
    public static WeatherShelter? Roof(Canvas canvas) { if (Vector3.Distance(canvas.Eye, Hall) > 60) return null; float more = Within(canvas.Eye) ? 7 : .3f; return new(Hall + new Vector3(-HalfX - more, Ceiling, -HalfZ - more), Hall + new Vector3(HalfX + more, Ceiling + .5f, Deep - .4f + (more > 1 ? more : 0))); }
    public static readonly Homestead Room = new() { House = new("pass-castle-hall", Hall_, 24), At = Hall, Turn = 0, Aloft = true, Near = 34, Room = new(HalfX, 0, HalfZ), Walls = Boxes, Step = 2.6f, Shut = true };
    private static IEnumerable<(Vector3 At, Vector3 Size, float Pitch, Vector3 Color)> Boxes()
    {
        Vector3 wood = new(.11f, .084f, .068f), lime = new(.34f, .35f, .37f), floor = new(.17f, .125f, .095f); yield return (new(0, -.2f, 0), new(2 * HalfX, .4f, 2 * HalfZ), 0, floor); yield return (new(0, Ceiling + .2f, 0), new(2 * HalfX, .4f, 2 * HalfZ), 0, wood);
        foreach (int s in (int[])[-1, 1]) { foreach (var (y0, y1, c) in ((float, float, Vector3)[])[(0, Boarded, wood), (Boarded, Ceiling, lime)]) { yield return (new(s * (HalfX + .3f), (y0 + y1) / 2, 0), new(.6f, y1 - y0, 2 * HalfZ), 0, c); if (s < 0) yield return (new(0, (y0 + y1) / 2, s * (HalfZ + .3f)), new(2 * HalfX, y1 - y0, .6f), 0, c); } foreach (int q in (int[])[-1, 1]) yield return (new(q * (HalfX + 1.6f) / 2, 2.2f, HalfZ + .3f), new(HalfX - 1.6f, 4.4f, .6f), 0, wood); }
        yield return (new(0, (4.4f + Ceiling) / 2, HalfZ + .3f), new(2 * HalfX, Ceiling - 4.4f, .6f), 0, lime); foreach (var p in Posts) yield return (new(p.X, 4.5f, p.Y), new(.8f, 9, .8f), 0, wood);
    }

    // ---------------------------------------------------------------- the room

    /// <summary>One wall from within: boards, plaster over them, and holes with a niche behind each.</summary>
    private static void Inner(Maker m, float half, (float X0, float X1, float Y0, float Y1, float Deep)[] holes, int seed)
    {
        float[] xs = [.. new[] { -half, half }.Concat(holes.SelectMany(h => new[] { h.X0, h.X1 })).Distinct().Order()];
        for (int i = 0; i + 1 < xs.Length; i++)
        {
            float x0 = xs[i], x1 = xs[i + 1], mid = (x0 + x1) / 2; var cut = holes.Where(h => mid > h.X0 && mid < h.X1).ToArray(); float[] ys = [.. new[] { 0, Boarded, Ceiling }.Concat(cut.SelectMany(h => new[] { h.Y0, h.Y1 })).Distinct().Order()];
            for (int k = 0; k + 1 < ys.Length; k++)
            {
                float y0 = ys[k], y1 = ys[k + 1], y = (y0 + y1) / 2; if (cut.Any(h => y > h.Y0 && y < h.Y1)) continue; m.Quad(Looks.Dark, new(x0 - .10f, y0 - .10f, -.055f), new(x1 + .10f, y0 - .10f, -.055f), new(x1 + .10f, y1 + .10f, -.055f), new(x0 - .10f, y1 + .10f, -.055f), Vector3.UnitZ, Vector4.One, default, new(1, 0), Vector2.One, new(0, 1)); float l = x1 - x0; int s = seed * 40 + i * 5 + k;
                if (y < Boarded) { int planks = Math.Max(1, (int)(l / .42f)); m.Sheet(Looks.Smoked, (u, v) => new(x0 + l * u, float.Lerp(y0, y1, v), .035f * Smooth(.88f, .98f, Fract(u * planks * .9999f)) * -1), planks * 3, 1, Vector3.UnitZ, (u, v) => new(v * (y1 - y0), u * l), (u, v) => new(new Vector3(1.5f + .9f * Dice((int)(u * planks * .999f) + s * 30, 81)) * (.6f + .4f * v), 1)); }
                else m.Sheet(Looks.Lime, (u, v) => new(x0 + l * u, float.Lerp(y0, y1, v), .015f * Maker.Wave(u * l, v * 3 + s, 3282)), Math.Max(1, (int)(l / .5f)), Math.Max(1, (int)((y1 - y0) / .6f)), Vector3.UnitZ, (u, v) => new(u * l, v * (y1 - y0)), (u, v) => { float h = float.Lerp(y0, y1, v), soot = Smooth(5.5f, 10.5f, h + Maker.Wave(u * l * .5f, h * .4f, 3283)); return new(new Vector3(.60f, .60f, .62f) * (1 - .72f * soot) * (.9f + .1f * Maker.Wave(u * l, h, 3284)), 1); });
            }
        }
        foreach (var h in holes)
        {
            Vector3 P(float x, float y, float z) => new(x, y, -z); float d = h.Deep; var tone = new Vector4(.45f, .45f, .47f, 1); void Q(Vector3 a, Vector3 b, Vector3 c, Vector3 e, Vector3 n) => m.Quad(Looks.Lime, a, b, c, e, n, tone, default, new(d, 0), new(d, 1.5f), new(0, 1.5f));
            Q(P(h.X0, h.Y0, 0), P(h.X0, h.Y0, d), P(h.X0, h.Y1, d), P(h.X0, h.Y1, 0), Vector3.UnitX); Q(P(h.X1, h.Y0, 0), P(h.X1, h.Y0, d), P(h.X1, h.Y1, d), P(h.X1, h.Y1, 0), -Vector3.UnitX); Q(P(h.X0, h.Y1, 0), P(h.X0, h.Y1, d), P(h.X1, h.Y1, d), P(h.X1, h.Y1, 0), -Vector3.UnitY); Q(P(h.X0, h.Y0, 0), P(h.X0, h.Y0, d), P(h.X1, h.Y0, d), P(h.X1, h.Y0, 0), Vector3.UnitY);
            if (d < 2) m.Quad(Looks.Dark, P(h.X0, h.Y0, d), P(h.X1, h.Y0, d), P(h.X1, h.Y1, d), P(h.X0, h.Y1, d), Vector3.UnitZ, Vector4.One, default, new(1, 0), Vector2.One, new(0, 1)); float w = .24f;
            foreach (float x in (float[])[h.X0, h.X1]) m.Timber(Looks.Smoked, new(x, h.Y0 - (h.Y0 > .1f ? w / 2 : 0), .05f), new(x, h.Y1 + w / 2, .05f), w, .22f, Vector3.UnitX); m.Timber(Looks.Smoked, new(h.X0 - w, h.Y1, .06f), new(h.X1 + w, h.Y1, .06f), w, .24f, Vector3.UnitY); if (h.Y0 > .1f) m.Timber(Looks.Smoked, new(h.X0 - w, h.Y0, .06f), new(h.X1 + w, h.Y0, .06f), w, .24f, Vector3.UnitY);
        }
        m.Timber(Looks.Smoked, new(-half, Ceiling - .25f, .10f), new(half, Ceiling - .25f, .10f), .45f, .30f, Vector3.UnitY);
        // The rail over the boards stops where somebody has cut a door.
        float from = -half; foreach (var h in holes.Where(h => h.Y1 > Boarded && h.Y0 < Boarded).OrderBy(h => h.X0)) { m.Timber(Looks.Smoked, new(from, Boarded, .07f), new(h.X0, Boarded, .07f), .30f, .22f, Vector3.UnitY); from = h.X1; } m.Timber(Looks.Smoked, new(from, Boarded, .07f), new(half, Boarded, .07f), .30f, .22f, Vector3.UnitY);
        for (float x = -half + .2f; x <= half; x += (2 * half - .4f) / MathF.Round(2 * half / 3.4f)) if (!holes.Any(h => x > h.X0 - .3f && x < h.X1 + .3f)) m.Timber(Looks.Smoked, new(x, 0, .08f), new(x, Ceiling, .08f), .34f, .26f, Vector3.UnitX);
    }
    private static readonly float[] Panes = [-10.2f, -3.4f, 3.4f, 10.2f];
    private static Matrix4x4 WallAt(int k) => k switch { 0 => Matrix4x4.CreateTranslation(0, 0, -HalfZ), 1 => Matrix4x4.CreateRotationY(-PI / 2) * Matrix4x4.CreateTranslation(HalfX, 0, 0), 2 => Matrix4x4.CreateRotationY(PI) * Matrix4x4.CreateTranslation(0, 0, HalfZ), _ => Matrix4x4.CreateRotationY(PI / 2) * Matrix4x4.CreateTranslation(-HalfX, 0, 0) };
    private static (float, float, float, float, float)[] Holes(int k) => k switch { 0 => [], 2 => [(-1.6f, 1.6f, 0, 4.4f, Thick), .. new[] { -9.8f, -5.0f, 5.0f, 9.8f }.Select(x => (x - 1.0f, x + 1.0f, 4.9f, 7.4f, .8f))], _ => [.. Panes.Select(x => (x - 1.0f, x + 1.0f, 4.9f, 7.4f, .8f)), .. k == 1 ? new[] { (Small.Z - .6f, Small.Z + .6f, 0f, 2.2f, .9f) } : []] };
    private static void Hall_(Maker m, Maker fine, Maker inside)
    {
        // The floor has been polished by three hundred years of socks.
        m.Quad(Looks.Dark, new(-HalfX - .1f, -.045f, -HalfZ - .1f), new(HalfX + .1f, -.045f, -HalfZ - .1f), new(HalfX + .1f, -.045f, HalfZ + .1f), new(-HalfX - .1f, -.045f, HalfZ + .1f), Vector3.UnitY, Vector4.One, default, new(1, 0), Vector2.One, new(0, 1));
        const int planks = 40; float w = 2 * HalfX / planks; for (int i = 0; i < planks; i++) { float x = -HalfX + (i + .5f) * w, z = -HalfZ, k = 0; while (z < HalfZ) { float end = Min(HalfZ, z + 6 + 4.5f * Dice(i * 9 + (int)k++, 83)); if (HalfZ - end < 1.5f) end = HalfZ; m.Timber(Looks.Floor, new(x, -.03f, z + .003f), new(x, -.03f, end - .003f), w - .005f, .06f, Vector3.UnitX, new Vector3(1.35f, 1.22f, 1.12f) * (.72f + .4f * Dice(i * 9 + (int)k, 84)), .0015f); z = end; } }
        m.Sheet(Looks.Smoked, (u, v) => new((u * 2 - 1) * HalfX, Ceiling, (v * 2 - 1) * HalfZ), 52, 1, -Vector3.UnitY, (u, v) => new(v * 34, u * 26), (u, _) => new(new Vector3(.45f + .5f * Dice((int)(u * 51.99f), 85)), 1)); for (int k = 0; k < 4; k++) { int q = k; In(m, WallAt(k), () => Inner(m, q % 2 == 0 ? HalfX : HalfZ, Holes(q), 90 + q)); }
        m.Box(Stones, new(3.2f, .3f, Thick), new Vector3(0, -.15f, HalfZ + Thick / 2), new(.6f), .01f);
        // Ten posts, each a tree that somebody has looked for.
        for (int i = 0; i < Posts.Length; i++)
        {
            var p = Posts[i]; m.Slab(Stones, new(p.X, .06f, p.Y), new(1.15f, .30f, 1.15f), .1f * i, new(.7f), 9, null, 20); m.Log(Looks.Pillar, new(p.X, .18f, p.Y), new(p.X, 8.95f, p.Y), .44f, .40f, new(.03f * Sin(i * 3), 0, .03f * Cos(i * 5)), new Vector3(1.25f, 1.12f, 1.02f) * (.85f + .3f * Dice(i, 86)), .022f, 22);
            foreach (float y in (float[])[.75f, 4.3f]) m.Tube(Rust, [new(p.X, y, p.Y), new(p.X, y + .20f, p.Y)], _ => .452f, new(.7f), 22, null, 0, true); foreach (bool turn in (bool[])[false, true]) { m.Box(Looks.Smoked, turn ? new(.42f, .40f, 1.9f) : new(1.9f, .40f, .42f), new Vector3(p.X, 8.80f, p.Y), new(.8f), .06f); }
        }
        foreach (int s in (int[])[-1, 1]) m.Timber(Looks.Smoked, new(s * Row, 9.28f, -HalfZ), new(s * Row, 9.28f, HalfZ), .48f, .56f, Vector3.UnitX, null, .008f);
        for (int i = 0; i < 5; i++) { float z = 6.8f * (i - 2), lift = .30f + .12f * Dice(i, 87); m.Log(Looks.Smoked, new(-HalfX, 9.34f, z), new(HalfX, 9.34f, z + .10f), .36f, .31f, new(0, lift, .12f * Sin(i * 2.4f)), new(.9f), .05f, 16); } for (float z = -HalfZ + .85f; z < HalfZ; z += 1.7f) m.Log(Looks.Smoked, new(-HalfX, 10.14f, z), new(HalfX, 10.14f, z), .13f, .11f, new(0, .05f, 0), new(.8f), .04f, 9);
        // Spears stand along the walls. Those that are missing are outside.
        for (int k = 0; k < 8; k++)
        {
            int s = k < 4 ? -1 : 1; float z = Panes[k % 4] + (k == 4 ? 3.0f : 0); if (k == 4) continue; float x = s * (HalfX - .24f); foreach (float y in (float[])[.75f, 1.95f]) inside.Timber(Beam, new(x, y, z - 1.1f), new(x, y, z + 1.1f), .10f, .16f, Vector3.UnitY, new(.7f)); foreach (int e in (int[])[-1, 1]) inside.Timber(Beam, new(x + s * .05f, 0, z + e * 1.05f), new(x + s * .05f, 2.05f, z + e * 1.05f), .12f, .12f, Vector3.UnitX, new(.7f));
            for (int i = 0; i < 8; i++) { if (Dice(k * 8 + i, 88) < .45f) continue; float q = z - .84f + .24f * i; Pike(inside, new(x - s * .16f, .02f, q), Vector3.Normalize(new Vector3(s * .05f, 1, .02f * (Dice(k * 8 + i, 89) - .5f))), 3.0f); }
        }
        Screen_(inside);
    }
    /// <summary>Six panels of gold behind the seat: a winter that somebody painted who sat in a warm room.</summary>
    private static void Screen_(Maker m)
    {
        const float wide = 1.46f, high = 3.55f, turn = .24f; const int n = 6; float x = -n * wide * Cos(turn) / 2;
        for (int i = 0; i < n; i++)
        {
            int k = i; float a = i % 2 == 0 ? turn : -turn; Vector3 from = new(x, .10f, -15.75f + (i % 2 == 0 ? 0 : wide * Sin(turn))), way = new(Cos(a), 0, Sin(a)), out_ = new(-Sin(a), 0, Cos(a)); x += wide * Cos(turn);
            m.Sheet(Screen, (u, v) => from + way * (wide * (.03f + .94f * u)) + new Vector3(0, high * v, 0) + out_ * .022f, 36, 72, out_, (u, v) => new(u * wide, v * high), (u, v) => new(Painted((k + u) * wide, v * high), 1)); m.Quad(Looks.Black, from, from + way * wide, from + way * wide + new Vector3(0, high, 0), from + new Vector3(0, high, 0), -out_, Vector4.One, default, new(1, 0), Vector2.One, new(0, 1));
            foreach (float u in (float[])[.012f, .988f]) m.Timber(Looks.Black, from + way * (wide * u) - new Vector3(0, .10f, 0), from + way * (wide * u) + new Vector3(0, high + .05f, 0), .05f, .06f, way); foreach (float y in (float[])[0, high]) m.Timber(Looks.Black, from + new Vector3(0, y, 0), from + way * wide + new Vector3(0, y, 0), .07f, .06f, Vector3.UnitY);
        }
    }
    /// <summary>Gold that somebody has painted on. As metal it would show the room instead of the picture.</summary>
    private static readonly Look Screen = new("washi", new Wear(.05f, 0) { Uneven = .15f });
    private static Vector3 Painted(float x, float y)
    {
        // Leaves of gold, a hand wide, and where two of them lie over each other it is brighter.
        float leaf = Min(Abs(Fract(x / .24f) - .5f), Abs(Fract(y / .24f) - .5f)); var c = new Vector3(.62f, .40f, .115f) * (.88f + .20f * Dice((int)(x / .24f) * 31 + (int)(y / .24f), 90)) * (leaf > .46f ? 1.14f : 1); float Hills(float seed, float scale) => .5f + .5f * Maker.Wave(x * scale + seed, seed, 3291);
        var moon = new Vector2(x - 6.35f, y - 2.35f).Length(); c = Vector3.Lerp(c, new(.80f, .88f, .98f), Smooth(.60f, .56f, moon)); float far = 1.15f + .95f * Hills(3, .55f) + .10f * Maker.Wave(x * 2.1f, 1, 3292), snow = Smooth(.46f, .30f, far - y + .10f * Maker.Wave(x * 3, y * 2, 3293)); if (y < far) c = Vector3.Lerp(Vector3.Lerp(new(.10f, .16f, .30f), new(.70f, .78f, .92f), snow), c, Smooth(far - .1f, .55f, y) * .55f);
        float near = .30f + .55f * Hills(11, .8f); if (y < near) c = Vector3.Lerp(new(.78f, .86f, .98f), new(.40f, .50f, .72f), Smooth(near, 0, y));
        // One old pine over three of the panels.
        float t = Math.Clamp((y - .1f) / 2.7f, 0, 1), trunk = 1.0f + 2.5f * t * t + .22f * Sin(t * 7), thick = .27f * (1.12f - t); if (Abs(x - trunk) < thick && y < 2.75f) c = new Vector3(.13f, .075f, .075f) * (.7f + .6f * Smooth(-thick, thick, x - trunk + .05f * Maker.Wave(x * 9, y * 9, 3294)));
        foreach (var (px, py, r) in Needles) { float d = new Vector2((x - px) / 1.75f, y - py + .10f * Maker.Wave(x * 6, py, 3295)).Length() / r; if (d > 1 || y < py - r * .42f) continue; c = y > py + r * .34f - .05f * Abs(Sin(x * 19)) ? new(.82f, .88f, .98f) : new Vector3(.045f, .13f, .12f) * (.75f + .5f * Abs(Sin(x * 9 + y * 5))); }
        return c;
    }
    private static readonly (float, float, float)[] Needles = [(.75f, 1.55f, .36f), (1.95f, 1.30f, .30f), (1.35f, 2.35f, .40f), (2.55f, 2.10f, .34f), (3.30f, 2.85f, .42f), (2.35f, 3.05f, .34f), (4.25f, 2.35f, .30f), (.55f, .85f, .22f)];

    // ---------------------------------------------------------------- what stands in it

    /// <summary>A low step of black lacquer, and on it the seat of somebody three metres tall. It folds, as the seats in a camp do.</summary>
    private static readonly House Throne = new("pass-castle-seat", (m, fine, _) =>
    {
        const float y = .28f; m.Box(Looks.Black, new(4.6f, y, 3.7f), new Vector3(0, y / 2, -.05f), null, .03f); foreach (int s in (int[])[-1, 1]) { fine.Box(Gilt, new(4.62f, .035f, .02f), new Vector3(0, y - .045f, -.05f + s * 1.852f), null, .004f); fine.Box(Gilt, new(.02f, .035f, 3.72f), new Vector3(s * 2.302f, y - .045f, -.05f), null, .004f); }
        float top = Seat.Y; foreach (int s in (int[])[-1, 1]) foreach (int d in (int[])[-1, 1]) m.Tube(Looks.Black, [new(s * .62f, y + .03f, d * .56f), new(s * .60f, (y + top) / 2, 0), new(s * .60f, top, -d * .50f)], _ => .048f, null, 9); foreach (int d in (int[])[-1, 1]) { m.Tube(Looks.Black, [new(-.74f, y + .05f, d * .56f), new(.74f, y + .05f, d * .56f)], _ => .055f, null, 9, null, 0, true); m.Tube(Looks.Black, [new(-.72f, top, d * .50f), new(.72f, top, d * .50f)], _ => .050f, null, 9, null, 0, true); }
        // The skin of a bear lies over it, with the hair to the outside.
        m.Sheet(Bear, (u, v) => { float z = float.Lerp(.86f, -.60f, v), hang = z > .52f ? (z - .52f) : 0; return new((u - .5f) * (1.24f + .10f * Maker.Wave(v * 6, u, 3296)), top + .035f - .06f * Sin(Min(1, v * 1.25f) * PI) * Sin(u * PI) - hang * 1.5f + .012f * Maker.Wave(u * 16, v * 16, 3297), Min(z, .54f + .3f * hang)); }, 20, 24, Vector3.UnitY, (u, v) => new(u, v * 1.4f));
        // One rail goes round his back and ends under his hands.
        float R(float a) => .70f + .06f * Cos(a); m.Tube(Looks.Black, [.. Enumerable.Range(0, 25).Select(i => { float q = i / 24f * 2 - 1, a = q * PI * .5f; float ahead = Abs(q) > .62f ? (Abs(q) - .62f) * 2.0f : 0; return new Vector3(Sin(a) * R(a), top + .62f + .46f * Pow(Cos(a), 1.3f) - .10f * ahead, -.52f * Cos(a) + ahead * .85f - .05f); })], t => .050f + .022f * Pow(Abs(2 * t - 1), 8), null, 10, null, 0, true);
        foreach (int s in (int[])[-1, 1]) { m.Tube(Looks.Black, [new(s * .62f, top, .10f), new(s * .69f, top + .57f, .22f)], _ => .036f, null, 8); m.Tube(Looks.Black, [new(s * .60f, top, -.36f), new(s * .55f, top + .88f, -.40f)], _ => .036f, null, 8); for (int k = 0; k < 2; k++) fine.Tube(Gilt, [new(s * .62f, y + .16f, (k * 2 - 1) * .46f), new(s * .615f, y + .24f, (k * 2 - 1) * .41f)], _ => .056f, null, 10, null, 0, true); fine.Stone(Gilt, new(s * .60f, (y + top) / 2, 0), new(.16f, .13f, .13f), 0, 0, null, 12); }
        m.Sheet(Looks.Black, (u, v) => new((u - .5f) * (.44f + .10f * v), top + .02f + 1.04f * v, -.46f - .16f * Sin(v * PI * .5f) + .05f * Sin(v * PI * 1.5f)), 4, 12, Vector3.UnitZ, (u, v) => new(u * .5f, v)); fine.Tube(Gilt, [.. Enumerable.Range(0, 25).Select(i => new Vector3(.15f * Cos(i * Tau / 24), top + .74f + .15f * Sin(i * Tau / 24), -.565f))], _ => .012f, null, 6); m.Box(Looks.Black, new(1.0f, .09f, .42f), new Vector3(0, y + .10f, .98f), null, .03f);
        // Beside it a small table: paper, a stone for ink, and a brush that lies where he let it fall.
        var t0 = Letter - (Seat with { Y = 0 }); m.Box(Looks.Black, new(.95f, .04f, .58f), new Vector3(t0.X, t0.Y - .025f, t0.Z), null, .008f); foreach (int s in (int[])[-1, 1]) m.Box(Looks.Black, new(.05f, t0.Y - .045f - y, .50f), new Vector3(t0.X + s * .40f, (t0.Y - .045f + y) / 2, t0.Z), null, .006f);
        fine.Sheet(Looks.Paper, (u, v) => new(t0.X - .10f + (u - .5f) * .52f, t0.Y + .004f + .05f * Pow(Abs(2 * u - 1), 6), t0.Z + .04f + (v - .5f) * .28f), 16, 1, Vector3.UnitY, (u, v) => new(u * .5f, v * .28f), (_, _) => new(.8f, .78f, .72f, 1)); foreach (var (a, l) in ((float, float)[])[(.10f, .16f), (.03f, .20f), (-.05f, .07f)]) fine.Quad(Looks.Dark, new(t0.X - .10f + a, t0.Y + .012f, t0.Z - .06f), new(t0.X - .085f + a, t0.Y + .012f, t0.Z - .06f), new(t0.X - .087f + a, t0.Y + .012f, t0.Z - .06f + l), new(t0.X - .098f + a, t0.Y + .012f, t0.Z - .06f + l), Vector3.UnitY, Vector4.One, default, new(1, 0), Vector2.One, new(0, 1));
        fine.Box(Looks.Dark, new(.12f, .035f, .19f), new Vector3(t0.X + .32f, t0.Y + .015f, t0.Z + .02f), null, .008f); fine.Tube(Looks.Bamboo, [new(t0.X + .20f, .295f, t0.Z + .52f), new(t0.X + .02f, .295f, t0.Z + .66f)], _ => .008f, null, 7, null, 0, true);
    }, 4);
    /// <summary>One point of ice: broad and heavy where it stands, with five flat sides, and bent a little by the wind that made it.</summary>
    private static void Spike(Maker m, Vector3 foot, Vector3 way, Vector3 bend, float l, float thick, int seed) => m.Tube(Snow.Ice, [.. Enumerable.Range(0, 6).Select(k => { float t = k / 5f; return foot + way * (l * t) + bend * (l * .28f * t * t); })], t => thick * (t < .12f ? 1.25f - t * 2 : 1.01f * Pow(1 - t, .85f)) + .003f, new(.75f, .001f, 0), 5, (t, q) => 1 + .30f * Cos(q * 2 + seed), seed);
    /// <summary>What the winter has built round him: open to the front, and leaning away from the small door.</summary>
    private static readonly House Casket = new("pass-castle-casket", (m, _, _) =>
    {
        var wind = Vector3.Normalize(new Vector3(-1, 0, -.12f));
        m.Sheet(Snow.Ice, (u, v) => { float a = u * Tau, front = Smooth(.2f, .9f, Cos(a)), r = float.Lerp(.95f, (2.7f + 1.6f * Maker.Wave(Cos(a) * 2, Sin(a) * 2, 3301)) * (1 + .5f * Max(0, -Sin(a))), v), h = (1.15f - .75f * front) * Pow(1 - v, 1.7f) * (.12f + .88f * Smooth(0, .16f, v)) * (1 + .35f * Maker.Wave(Cos(a) * v * 7, Sin(a) * v * 7, 3302)); return new(Sin(a) * r * 1.1f, .26f * Smooth(1, .7f, v) + h - .03f * v, Cos(a) * r); }, 40, 9, Vector3.UnitY, (u, v) => new(u, v), (_, v) => new(.35f + .4f * v, .001f, 0, .14f));
        // Nine great points, each of them alone in its direction, and round the foot of each two that stayed small. Those behind him reach over his head.
        for (int i = 0; i < 9; i++)
        {
            float a = 1.45f + (Tau - 2.15f) * (i + .5f * Dice(i, 91)) / 9, back = .5f - .5f * Cos(a), l = (.75f + 3.1f * back * (i % 2 == 0 ? 1 : .52f)) * (.85f + .3f * Dice(i, 93)) * (1 + .3f * Max(0, -Sin(a))); var out_ = new Vector3(Sin(a), 0, Cos(a)); Spike(m, out_ * (1.40f + .55f * Dice(i, 92)) + new Vector3(0, .10f, 0), Vector3.Normalize(out_ * .38f + wind * .26f + new Vector3(0, 1, 0)), wind * .45f, l, .13f + .105f * l, i);
            foreach (int s in (int[])[-1, 1]) { float b = a + s * (.20f + .10f * Dice(i, (uint)(s + 95))), small = l * (.24f + .20f * Dice(i, (uint)(s + 97))); var o = new Vector3(Sin(b), 0, Cos(b)); Spike(m, o * (1.75f + .6f * Dice(i, (uint)(s + 99))) + new Vector3(0, .06f, 0), Vector3.Normalize(o * .75f + wind * .3f + new Vector3(0, 1, 0)), o * .3f, small, .08f + .12f * small, i * 3 + s); }
        }
    }, 5) { Casts = 0b0001 };
    private static readonly House Basin = new("pass-castle-basin", (m, fine, _) =>
    {
        m.Turned(Rust, new(0, .70f, 0), [new(0, 0), new(.20f, .01f), new(.40f, .12f), new(.50f, .30f), new(.54f, .32f), new(.545f, .36f), new(.50f, .36f), new(.46f, .30f), new(.36f, .17f), new(0, .13f)], new(.75f), 24); for (int i = 0; i < 3; i++) { float a = i * Tau / 3 + .4f; Vector3 d = new(Sin(a), 0, Cos(a)); m.Tube(Rust, [d * .50f + new Vector3(0, 1.0f, 0), d * .47f + new Vector3(0, .72f, 0), d * .40f + new Vector3(0, .40f, 0), d * .52f + new Vector3(0, .04f, 0), d * .60f + new Vector3(0, .03f, 0)], t => .036f - .008f * t, new(.8f), 8, null, 0, true); }
        m.Tube(Rust, [.. Enumerable.Range(0, 25).Select(i => new Vector3(.415f * Sin(i * Tau / 24), .40f, .415f * Cos(i * Tau / 24)))], _ => .018f, new(.8f), 6); for (int i = 0; i < 9; i++) { float a = i * 2.4f, r = .10f + .22f * Dice(i, 95); fine.Log(Looks.Smoked, new(Sin(a) * r - .22f * Cos(a), .96f + .02f * i, Cos(a) * r + .22f * Sin(a)), new(Sin(a) * r + .22f * Cos(a), 1.02f + .02f * i, Cos(a) * r - .22f * Sin(a)), .040f, .034f, default, new(.35f), .08f, 7); }
    }, .8f);
    private static readonly House Leaf_ = new("pass-castle-small-door", (m, _, _) =>
    {
        for (int i = 0; i < 4; i++) m.Timber(Beam, new(-.45f + .30f * i, .02f, 0), new(-.45f + .30f * i, 2.18f, 0), .296f, .06f, Vector3.UnitX, new Vector3(.45f + .25f * Dice(i, 96)), .003f); foreach (float y in (float[])[.35f, 1.80f]) m.Box(Rust, new(1.12f, .09f, .02f), new Vector3(0, y, .040f), null, .005f); m.Tube(Rust, [.. Enumerable.Range(0, 17).Select(i => new Vector3(.42f + .055f * Sin(i * Tau / 16), 1.05f + .055f * Cos(i * Tau / 16), .06f))], _ => .010f, null, 6);
    }, 1.3f);
    /// <summary>His cloths. The wind out of the small door has found them, and they have kept its shape.</summary>
    private static readonly House Cloths = new("pass-castle-cloths", (m, _, _) =>
    {
        for (int i = 0; i < 8; i++)
        {
            float x = i < 4 ? -Row : Row, z = Panes[i % 4]; var way = Vector3.Normalize(new Vector3(x - Small.X, 0, z - Small.Z)); float force = Math.Clamp(1.7f - .055f * Vector2.Distance(new(x, z), new(Small.X, Small.Z)), .5f, 1.4f); int k = i;
            m.Sheet(White, (u, v) => { float s = (u - .5f) * 1.7f, pull = force * Pow(v, 1.4f) * (1 + .22f * Sin(u * 9 + k)); return new Vector3(x, 9.0f - 4.6f * v + .55f * pull * pull * .5f, z + s * (1 - .12f * v)) + way * pull + new Vector3(.10f * Sin(u * 11 + v * 3 + k) * v, 0, 0); }, 22, 26, Vector3.UnitX, (u, v) => new(u * 1.7f, v * 4.6f), (u, v) => { float d = new Vector2((u - .5f) * 1.7f, (v - .34f) * 4.6f).Length(); var p = new Vector2((u - .5f) * 1.7f, (v - .34f) * 4.6f); bool sign = d is < .56f and > .45f || d < .40f && Enumerable.Range(-1, 3).Any(q => { float t = (.30f - p.Y) / .62f; return t is > 0 and < 1 && Abs(p.X - q * .28f * t) < .045f * (1.15f - t); }); return new(sign || v > .955f ? new Vector3(.10f) : new Vector3(.95f) * (1 - .2f * v), 1); });
            m.Tube(Looks.Black, [new(x, 9.01f, z - .92f), new(x, 9.01f, z + .92f)], _ => .022f, null, 7);
        }
    }, 18) { Casts = 0b0011 };
    /// <summary>All other ice in the room: what stops the windows, what has crept over the floor and up the posts, and what hangs from the beams.</summary>
    private static readonly House Crept = new("pass-castle-crept", (m, _, _) =>
    {
        for (int k = 1; k < 4; k++) { int q = k; In(m, WallAt(k), () => { foreach (var (x0, x1, y0, y1, deep) in Holes(q)) { if (y0 < 1) continue; float e = q * 7 + x0; m.Sheet(Snow.Ice, (u, v) => new(float.Lerp(x0, x1, u), float.Lerp(y0, y1, v), -.42f + .30f * Sin(u * PI) * Sin(v * PI) * (1 + .5f * Maker.Wave(u * 3 + e, v * 3, 3303))), 7, 8, Vector3.UnitZ, (u, v) => new(u, v), (_, _) => new(.65f, .001f, 0, .55f)); Curtain(m, new(x0, y0 + .10f, .02f), new(x1, y0 + .10f, .02f), Vector3.UnitZ, 1.2f + 1.0f * Dice(q * 9 + (int)x0, 101), .10f, 70 + (int)(e * 3), -9); } }); }
        // Round the small door it is thickest, and there it gives light, because behind the door there is no night and no day.
        foreach (int s in (int[])[-1, 0, 1]) m.Sheet(Snow.Ice, (u, v) => { float q = u * 2 - 1, y = s == 0 ? 2.24f + (.34f + .10f * Maker.Wave(q * 3, 4, 3309)) * (v - .5f) : 2.36f * (1 - v), wide = s == 0 ? 0 : .13f + .16f * Pow(1 - y / 2.5f, 2) + .06f * Maker.Wave(y * 3, s, 3309), z = s == 0 ? q * .85f : s * (.64f + .10f * q + wide * q * .5f), thick = .16f * Sqrt(Max(0, 1 - Pow(s == 0 ? 2 * v - 1 : q, 2))) * (s == 0 ? 1.15f : Smooth(0, .10f, v)) * (1 + .5f * Maker.Wave(y * 5, z * 5, 3310)); return new(Small.X - .14f - thick, y, Small.Z + z); }, 14, 20, -Vector3.UnitX, (u, v) => new(u, v), (_, _) => new(.6f, .001f, 0, .28f));
        // Here it broke in: on both sides of the door it stands along the wall like water that somebody has thrown, the highest beside the frame.
        for (int i = 0; i < 14; i++)
        {
            int s = i % 2 == 0 ? -1 : 1, k = i / 2; float z = s * (1.15f + .62f * k + .25f * Dice(i, 102)), l = (3.3f - .43f * k) * (.75f + .5f * Dice(i, 103)); if (Abs(Small.Z + z) > HalfZ - .2f) continue;
            Spike(m, new(Small.X - .10f - .25f * Dice(i, 104), .02f, Small.Z + z), Vector3.Normalize(new Vector3(-.26f - .20f * Dice(i, 105), 1, s * (.16f + .10f * k))), new(-.35f, -.10f, s * .35f), l, .12f + .10f * l, 200 + i); if (k < 5) Spike(m, new(Small.X - .35f - .3f * Dice(i, 106), .02f, Small.Z + z + .28f), Vector3.Normalize(new Vector3(-1, .9f, s * .4f)), new(0, -.2f, 0), l * .33f, .06f + .05f * l, 230 + i);
        }
        // It has run from the small door to the seat, and from there to the great door.
        void Tongue(Vector2 a, Vector2 b, float wide, int seed) { var way = b - a; float l = way.Length(); way /= l; var side = new Vector2(-way.Y, way.X); m.Sheet(Snow.Ice, (u, v) => { float s = v * 2 - 1, w = wide * (1.45f - .85f * u) * (.72f + .42f * Maker.Wave(u * l * .33f, seed + (s > 0 ? 3 : 8), 3304) + .16f * Maker.Wave(u * l * .9f, s > 0 ? 3 : 8, 3305)) * Smooth(0, .06f, Min(u, 1 - u)) + .05f; var p = a + way * (l * u) + side * (s * w); return new(p.X, .030f * Pow(1 - s * s, .6f) * (1 + .4f * Maker.Wave(p.X * 1.4f, p.Y * 1.4f, 3306)) - .008f, p.Y); }, (int)(l * 2), 7, Vector3.UnitY, (u, v) => new(u, v), (_, _) => new(.55f, .001f, .80f, .05f)); }
        Tongue(new(Small.X, Small.Z), new(1.2f, -12.0f), 1.3f, 1); Tongue(new(0, -12.6f), new(0, HalfZ + 2.8f), 1.7f, 2); Tongue(new(-1, -10), new(-6.6f, 3.0f), 1.25f, 3); Tongue(new(1, -9), new(6.4f, 7.0f), 1.0f, 4);
        for (int i = 0; i < Posts.Length; i++)
        {
            var p = Posts[i]; var from = Vector2.Normalize(new Vector2(Small.X, Small.Z) - p); float base_ = Atan2(from.X, from.Y), high = 1.4f + 3.6f * Smooth(24, 5, Vector2.Distance(p, new(Small.X, Small.Z))); int k = i;
            m.Sheet(Snow.Ice, (u, v) => { float a = base_ + (u - .5f) * 4.4f, edge = Sin(u * PI), top = high * edge * (.42f + .75f * Pow(Abs(Sin(u * PI * 2.5f + k * 1.7f)), .7f)), y = top * v, r = .455f + .20f * edge * (1 - v) * (1 + .4f * Maker.Wave(u * 14, y * 1.2f + k, 3308)) + .55f * edge * Pow(1 - v, 9) - .03f * Smooth(.8f, 1, v) - .02f * (1 - Smooth(0, .15f, edge)); return new(p.X + Sin(a) * r, y - .01f, p.Y + Cos(a) * r); }, 16, 9, new(from.X, .1f, from.Y), (u, v) => new(u, v), (_, v) => new(.5f - .2f * v, .001f, 0, 1), (u, v, n) => { float a = base_ + (u - .5f) * 4.4f; return Vector3.Dot(n, new(Sin(a), .3f, Cos(a))) < 0 ? -n : n; });
        }
        // From the beams it hangs in few places, longer the nearer they are to the small door.
        for (int i = 0; i < 5; i++) for (int s = 0; s < 4; s++) { float z = 6.8f * (i - 2) + .05f, x = -11 + 6 * s, near = Smooth(27, 4, Vector2.Distance(new(x + 2, z), new(Small.X, Small.Z))); int k = i * 4 + s; if (Dice(k, 107) > .35f + .7f * near) continue; float l = 1.4f + 2.4f * Dice(k, 108); x += (4 - l) * Dice(k, 109); Curtain(m, new(x, 9.16f, z), new(x + l, 9.16f, z), Vector3.UnitZ, 1.0f + 2.1f * near, .02f, 400 + k, -9); }
        // Somebody has walked here with bare feet, and where she stepped it has frozen. Eleven steps, and eleven back, beside each other.
        for (int i = 0; i < 22; i++)
        {
            bool back = i >= 11; int n = i % 11; float t = (n + .5f) / 11; Vector2 a = new(Small.X - .5f, Small.Z + 1.75f), b = new(3.6f, -11.2f + 1.3f), way = Vector2.Normalize(b - a) * (back ? -1 : 1), side = new(-way.Y, way.X); var at = Vector2.Lerp(a, b, back ? 1 - t : t) + side * ((n % 2 == 0 ? .075f : -.075f) + (back ? -.42f : 0)) + new Vector2(0, back ? 0 : -.2f); float s = n % 2 == 0 ? 1 : -1;
            Vector3 P(float x, float z, float y) { var q = at + side * (x * s) + way * z; return new(q.X, y, q.Y); } m.Sheet(Snow.Ice, (u, v) => { float g = u * Tau, z = Cos(g) * .112f, x = Sin(g) * (.030f + .013f * Smooth(-.02f, .08f, z)) + .006f * Cos(g * 2); return P(x * v, z * v, .012f - .010f * v * v); }, 16, 3, Vector3.UnitY, (u, v) => new(u, v), (_, _) => new(1, .001f, 0, .25f)); for (int q = 0; q < 5; q++) m.Stone(Snow.Ice, P(-.030f + .016f * q, .128f - .0045f * q * q * .6f, .006f), new(.017f - .0018f * q, .012f, .020f), 0, 0, new(1, .001f, 0), 6);
        }
    }, 24) { Casts = 0b0001, Layers = Shades.Fine /* The moon comes through the ice of the windows. */ };

    /// <summary>How much of the light in the windows is the day, from 0 to 1.</summary>
    internal static float Day(ProjectGame w) => Smooth(5.4f, 7.5f, w.Hour) * (1 - Smooth(16.6f, 18.8f, w.Hour));
    /// <summary>Whether what falls through one of the west windows meets this place in the hall.</summary>
    internal static bool Falls(Vector3 at)
    {
        var p = at - Hall; if (p.X < -HalfX + .2f || p.Y < -.2f) return false; var way = p - Moon_; float t = (-HalfX - Moon_.X) / way.X, y = Moon_.Y + way.Y * t, z = Moon_.Z + way.Z * t; if (y is < 4.7f or > 7.6f) return false; foreach (float pane in Panes) if (Abs(z - pane) < 1.2f) return true; return false;
    }
    private const float Board = 23.9f; private static readonly Vector3 Pane = new(-HalfX, 6.15f, 0), Moon_ = Pane + new Vector3(-22, 11, 0);
    /// <summary>What the moon sees of the west wall: a board across its way, just inside the outer face, with a hole for each window. The keep outside the board does not stop it, and nothing but the windows lets it in. Only its shadow is drawn.</summary>
    private static readonly House Sieve = new("pass-castle-west", (m, _, _) =>
    {
        var way = Vector3.Normalize(Pane - Moon_); Vector3 On(float y, float z) { var to = new Vector3(-HalfX, y, z) - Moon_; return Moon_ + to * (Board / Vector3.Dot(to, way)); }
        float[] zs = [-22, .. Panes.SelectMany(z => (float[])[z - 1, z + 1]), 22], ys = [-9, 4.9f, 7.4f, 18];
        for (int i = 0; i < zs.Length - 1; i++) for (int k = 0; k < 3; k++) if (k != 1 || i % 2 == 0) foreach (int s in (int[])[-1, 1]) { Vector3 a = On(ys[k], zs[i]), b = On(ys[k], zs[i + 1]), c = On(ys[k + 1], zs[i + 1]), d = On(ys[k + 1], zs[i]); if (s > 0) m.Quad(Looks.Dark, a, b, c, d, way, Vector4.One, default, new(1, 0), Vector2.One, new(0, 1)); else m.Quad(Looks.Dark, d, c, b, a, -way, Vector4.One, default, new(1, 0), Vector2.One, new(0, 1)); }
    }, 24) { Casts = 0 };
    /// <summary>When the ice has gone, there is paper in the windows as in any other house.</summary>
    private static readonly House Papers = new("pass-castle-papers", (m, _, _) => { for (int k = 1; k < 4; k++) { int q = k; In(m, WallAt(k), () => { foreach (var (x0, x1, y0, y1, _) in Holes(q)) { if (y0 < 1) continue; m.Quad(Looks.Lit, new(x0, y0, -.30f), new(x1, y0, -.30f), new(x1, y1, -.30f), new(x0, y1, -.30f), Vector3.UnitZ, Vector4.One, default, new(2, 0), new(2, 2.5f), new(0, 2.5f)); for (int i = 1; i < 5; i++) m.Timber(Looks.Smoked, new(float.Lerp(x0, x1, i / 5f), y0, -.27f), new(float.Lerp(x0, x1, i / 5f), y1, -.27f), .035f, .04f, Vector3.UnitX); for (int i = 1; i < 5; i++) m.Timber(Looks.Smoked, new(x0, float.Lerp(y0, y1, i / 5f), -.27f), new(x1, float.Lerp(y0, y1, i / 5f), -.27f), .035f, .04f, Vector3.UnitY); } }); } }, 24) { Throws = false };
    private static IEnumerable<House> HallParts => [Papers, Sieve, Room.House, Throne, Casket, Basin, Leaf_, Cloths, Crept, .. Guards_.Value];
    private static void HallSolids(Action<float, float, float, float, float, float> box)
    {
        // The middle in x and z, the foot, and how wide, high and deep, all from the middle of the floor.
        foreach (var p in Posts) box(p.X, p.Y, 0, .95f, 9, .95f); foreach (var b in Basins) box(b.X, b.Z, 0, 1.05f, 1.05f, 1.05f); box(0, Seat.Z - .05f, 0, 4.6f, .28f, 3.7f); box(0, Seat.Z - .05f, .28f, 1.4f, 1.8f, 1.15f); box(Letter.X, Letter.Z, .28f, .95f, .34f, .58f); box(0, -15.6f, 0, 8.8f, 3.6f, .55f);
        for (int k = 0; k < 8; k++) if (k != 4) box((k < 4 ? -1 : 1) * (HalfX - .3f), Panes[k % 4], 0, .6f, 2.1f, 2.3f);
    }

    // ---------------------------------------------------------------- the picture and the hands

    private static readonly ParticleEmitter[]?[] _flames = new ParticleEmitter[]?[6];
    private static void DrawHall(Canvas canvas, ProjectGame w)
    {
        if (!Shows(canvas, w)) return; var here = Matrix4x4.CreateTranslation(Hall); bool thawed = Thawed(w); float glow = Homestead.Glow(canvas), t = canvas.Time; var seat = Matrix4x4.CreateTranslation(Seat with { Y = 0 }) * here;
        Throne.Draw(canvas, seat); Cloths.Draw(canvas, here); Leaf_.Draw(canvas, Matrix4x4.CreateTranslation(0, 0, -.22f) * WallAt(1) with { M43 = Small.Z } * here);
        if (!thawed)
        {
            Crept.Draw(canvas, here, light: glow); if (!Is(w, "awake")) Casket.Draw(canvas, seat, light: glow);
            // The light of the day comes in through a hand's breadth of ice, and by night the ice gives back what it has.
            float noon = Day(w); float seen = glow * (w.Running is Great.Enough ? 6.4f - 5.2f * noon : 1.3f - .3f * noon); /* Whoever fights here has to see where he puts his feet. By night the ice by the seat is turquoise and the far side violet, so that a dark lord stands before a colour. */ Vector3 Ice(Vector3 night) => Vector3.Lerp(night, new(1.02f, 1.13f, 1.22f), noon) * seen; var blue = Ice(new(.30f, .74f, .88f)); canvas.Lights.Add(LocalLight.Point(Hall + Seat + new Vector3(0, 2.6f, 3.6f), blue * 10.0f, 21) with { Scatter = .25f }); foreach (int x in (int[])[-1, 1]) foreach (int z in (int[])[-1, 1]) canvas.Lights.Add(LocalLight.Point(Hall + new Vector3(x * 10.6f, 5.9f, z * 6.8f), (x < 0 ? blue : Ice(new(.62f, .50f, 1))) * 11.0f, 19, false) with { Scatter = .15f });
            // Through the four windows in the west it falls onto the floor, a cold sheet for each. Who steps into one is seen, and throws a long shadow.
            Sieve.Draw(canvas, here, RenderPass.Shadow); canvas.Lights.Add(LocalLight.Spot(Hall + Moon_, Vector3.Lerp(new(.26f, .72f, 1), new(.58f, .54f, .46f), noon) * glow * 24f, 62, Vector3.Normalize(Pane - Moon_), .54f, .58f, true) with { Falloff = 0, Near = Board - .2f, Scatter = 1.2f });
            canvas.Lights.Add(LocalLight.Point(Hall + Small + new Vector3(-1.1f, 1.5f, 0), new Vector3(.50f, .70f, .92f) * glow * 4, 9, false) with { Scatter = .4f });
        }
        else
        {
            float day = Smooth(5.4f, 7.5f, w.Hour) * (1 - Smooth(16.6f, 18.8f, w.Hour)); Papers.Draw(canvas, here, RenderPass.Color, light: glow * (.03f + 1.6f * day)); if (day > .01f) foreach (int x in (int[])[-1, 1]) foreach (int z in (int[])[-1, 1]) canvas.Lights.Add(LocalLight.Point(Hall + new Vector3(x * 10.0f, 6.0f, z * 6.8f), new Vector3(1, .93f, .82f) * glow * day * 9, 19, false) with { Scatter = .15f });
        }
        for (int i = 0; i < Basins.Length; i++)
        {
            var at = Hall + Basins[i]; Basin.Draw(canvas, Matrix4x4.CreateRotationY(i * 1.3f) * Matrix4x4.CreateTranslation(at), copy: i); if (!Burns(w, i)) continue;
            var fire = at + new Vector3(0, 1.10f, 0); foreach (var one in _flames[i] ??= [new(EffectLibrary.Flames(.50f), 3230 + (uint)i, fire, 0), new(EffectLibrary.Embers(.30f), 3240 + (uint)i, fire + new Vector3(0, .1f, 0), 0)]) { one.Advance(t); one.Draw(canvas.Scene); }
            float q = t + i * 3.7f; canvas.Lights.Add(LocalLight.Point(fire + new Vector3(.03f * Sin(q * 7), .55f, .03f * Cos(q * 5)), new Vector3(1, .42f, .13f) * 2.4f * (1 + .10f * Sin(q * 8.3f) + .08f * Sin(q * 21.7f)), 14, Vector3.Distance(canvas.Eye, at) < 11) with { Scatter = .3f });
        }
    }
    private static IEnumerable<Handle> InHall(ProjectGame w)
    {
        var p = w.Hunter.Feet - Hall; for (int i = 0; i < Basins.Length; i++) { int k = i; if (!Burns(w, i) && Vector3.Distance(p, Basins[i]) < 3) yield return new("castle.basin" + i, Hall + Basins[i] + new Vector3(0, 1.1f, 0), "Light the basin", g => { g.Facts["castle.fires"] = g.Fact("castle.fires") + (char)('a' + k); g.Cue("kindle", Hall + Basins[k] + new Vector3(0, 1.1f, 0), 1); if (g.Fact("castle.fires").Length == 1) g.Tell("It burns as if it had to remember how.", 300); }) { Reach = 2.1f, Fights = true }; }
        if (Vector3.Distance(p, Letter) < 3.5f) yield return new("castle.letter", Hall + Letter + new Vector3(-.1f, .03f, 0), "Read what he wrote last", g => { g.Facts["castle.letter"] = "1"; g.Tell("“Come,” it says. “I shall not ask what it costs. And when my gate has held, I shall say to you: enough.” The ink is still wet, and hard.", 560); }) { Reach = 2.3f, Fights = true };
        if (Vector3.Distance(p, Small) < 3.5f) yield return new("castle.small", Hall + Small + new Vector3(-.1f, 1.1f, 0), "Listen at the small door", g => g.Tell(Next(g, "castle.small", "Behind it there is no room. There is a wind, and it is going away from here.", "A small wet mark on the wood, at the height of a mouth. It has frozen."), 380)) { Reach = 2.2f };
    }
}
