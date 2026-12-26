using System.Numerics;
using Mantis.Game;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Homes;
using MantisProject.Island;
using static System.MathF;

namespace MantisProject.Coast;

/// <summary>The cave of the diving women. From outside it is a black hole below a leaning slab. From inside there is no land and no sky, only large faces of rock that are lit by the water. See <see cref="Cave"/>.</summary>
internal static class CavePicture
{
    private static readonly Look Stone = Ledges.Reef, Night = new("ash", default) { Plain = new(new(.001f, .0015f, .002f, 1), 0, 1) }, Fibre = new("straw", new Wear(.3f, .1f) { Uneven = .6f, Both = true, Tint = new(.80f, .75f, .62f, .85f) }),
        White = new("washi", new Wear(.1f, .1f) { Both = true, Tint = new(1.05f, 1.04f, 1.0f, 1) }), Thread = new("ash", default) { Plain = new(new(.52f, .022f, .016f, 1), 0, .9f) }, Red = new("ash", default) { Plain = new(new(.50f, .020f, .015f, 1), 0, .8f) }, Tub = new("cedar", new Wear(.4f, .4f, .05f) { Uneven = 1, Tint = new(.95f, .78f, .56f, 1) });
    private static ShaderMaterial Glow(MaterialBlend blend) => Assets.Load(typeof(Cave).Assembly).Surface("coast_cavelight").CreateMaterial(new PbrMaterial(Vector4.One, 0, 1), new MaterialState { Blend = blend, Cull = MaterialCull.None, Fog = false });
    /// <summary>What shines by itself: planes of one colour, which <see cref="Lit"/> gives, and the net on the roof.</summary>
    private static readonly Look Planes = new("ash", default) { Own = () => Glow(MaterialBlend.Opaque) }, Net = new("ash", default) { Own = () => Glow(MaterialBlend.Add) };
    private static Vector4 Lit(float r, float g, float b) => new(r, g, b, .5f);
    private static float Dice(int i, uint k = 0) => Maker.Dice(i, 4850 + k);

    // ---------------------------------------------------------------- rock seen from within

    /// <summary>A wall out of flat pieces, each with a colour of its own. <paramref name="heart"/> says which point a piece looks at.</summary>
    private static void Facets(Maker m, Func<float, float, Vector3> at, int across, int up, Func<Vector3, Vector3> heart, Func<Vector3, Vector3, int, Vector4> color, Func<Vector3, bool>? gone = null)
    {
        for (int j = 0; j < up; j++) for (int i = 0; i < across; i++)
        {
            Vector3 P(int x, int y) => at(x / (float)across, y / (float)up); Vector3 a = P(i, j), b = P(i + 1, j), c = P(i + 1, j + 1), d = P(i, j + 1); bool turn = (i * 7 + j * 3) % 2 == 0;
            foreach (var (p, q, r) in turn ? new[] { (a, b, c), (a, c, d) } : [(a, b, d), (b, c, d)])
            {
                var middle = (p + q + r) / 3; if (gone?.Invoke(middle) == true) continue; var n = Vector3.Cross(q - p, r - p); if (n.LengthSquared() < 1e-8f) continue; n = Vector3.Normalize(n); if (Vector3.Dot(n, heart(middle) - middle) < 0) n = -n;
                var side = Vector3.Normalize(Vector3.Cross(n, Abs(n.Y) > .9f ? Vector3.UnitX : Vector3.UnitY)); var over = Vector3.Cross(side, n); Vector2 Uv(Vector3 v) => new Vector2(Vector3.Dot(v, side), Vector3.Dot(v, over)) * .55f; m.Quad(Stone, p, q, r, r, n, color(middle, n, i * 31 + j * 7), Uv(p), Uv(q), Uv(r), Uv(r));
            }
        }
    }
    /// <summary>Wet and dark up to the full sea, a white line of shells there, and above it the bare rock.</summary>
    private static Vector4 Tone(Vector3 p, Vector3 n, int i) => Ledges.Dyed(p with { Y = p.Y + .25f }, new Vector3(1.25f, 1.2f, 1.1f) * (.72f + .5f * Dice(i)));

    /// <summary>The section of the low way, from the ground on one side over the roof to the other.</summary>
    private static Vector3 Bore(float u, float z)
    {
        float t = u * 2 - 1, side = Sign(t), q = Abs(t); const float corner = .42f; float x = q < corner ? q / corner * Cave.Half * .80f : Cave.Half * (.80f + .28f * Min(1, (q - corner) / .16f)), y = q < corner ? Cave.Roof + .10f - .22f * Pow(q / corner, 3) : float.Lerp(Cave.Roof - .12f, -Cave.Deep, Pow((q - corner) / (1 - corner), 1.1f));
        int k = (int)Round(u * 40), l = (int)Round(z * 10); float rough = Dice(k * 97 + l) - .5f, more = Dice(k * 53 + l * 3, 1) - .5f; return new(Cave.Middle(z) + side * x + .45f * rough, y + (q < corner ? .20f * Abs(more) : .5f * more), z);
    }
    private static readonly (Vector3 N, float D)[] Walls = [.. Enumerable.Range(0, 24).Select(i => { float a = i * 2.399f + .5f * Dice(i, 2), h = -.15f + 1.1f * Dice(i, 3); var n = Vector3.Normalize(new Vector3(Cos(a), h * h * Sign(h), Sin(a))); return (n, float.Lerp(Cave.Round - .6f, 6.4f, Max(0, n.Y)) + 1.0f * Dice(i, 4)); })];
    /// <summary>The hall: what is left between two dozen planes, so that its faces are as large as doors.</summary>
    private static Vector3 Wall(float u, float v)
    {
        float a = u * Tau, h = v < .34f ? -PI / 2 * 0 : (v - .34f) / .66f * PI / 2; if (v < .34f) { var foot = Reach(new(Cos(a), 0, Sin(a))); return Cave.Hall + foot * (1 + .02f * (Dice((int)Round(u * 48), 5) - .5f)) with { } + new Vector3(0, -Cave.Deep * (1 - v / .34f), 0); }
        return Cave.Hall + Reach(new(Cos(a) * Cos(h), Sin(h), Sin(a) * Cos(h)));
    }
    private static Vector3 Reach(Vector3 way) { float least = 10.5f; foreach (var (n, d) in Walls) { float goes = Vector3.Dot(n, way); if (goes > .05f) least = Min(least, d / goes); } return way * least; }

    /// <summary>Where the light comes in below the water, seen from the middle of the hall.</summary>
    private static readonly Vector3 Opens = Vector3.Normalize(new(-.80f, 0, .60f)), Beside = new(Opens.Z, 0, -Opens.X);
    private static readonly House Rock = new("cave-rock", (m, fine, _) =>
    {
        Facets(m, (u, v) => Bore(u, v * (Cave.Long + 1.2f)), 20, 15, p => new(Cave.Middle(p.Z), -1, p.Z), Tone);
        Facets(m, Wall, 72, 24, _ => Cave.Hall + new Vector3(0, .5f, 0), Tone, p =>
        {
            if (p.Z < Cave.Hall.Z && Abs(p.X - Cave.Middle(p.Z)) < Cave.Half + .15f && p.Y < Cave.Roof + .1f) return true; var o = p - Cave.Hall; return Vector3.Dot(o, Opens) > 0 && Pow(Vector3.Dot(o, Beside) / 3.9f, 2) + Pow((o.Y + 2.9f) / 1.9f, 2) < 1;
        });
        // The ground: sand that rises to the walls.
        Facets(m, (u, v) => { float x = (u - .5f) * 22, z = (v - .5f) * 22, r = Sqrt(x * x + z * z); return Cave.Hall + new Vector3(x, -Cave.Deep + .012f * r * r + .5f * (Dice((int)(u * 60) * 71 + (int)(v * 60), 6) - .5f), z); }, 16, 16, p => p + Vector3.UnitY, (p, n, i) => new(new Vector3(1.5f, 1.45f, 1.25f) * (.8f + .4f * Dice(i, 7)), 1));
        // Slabs that stand round the edge and hang over the way in, all with the lean of this coast.
        void One(Vector3 foot, Vector3 size, float aside, float on, float turn, int own) { var lean = Quaternion.CreateFromAxisAngle(Vector3.UnitY, turn) * Quaternion.CreateFromAxisAngle(Vector3.UnitZ, aside) * Quaternion.CreateFromAxisAngle(Vector3.UnitX, on); Crag.Cut(m, Stone, Crag.Slab(foot, size, lean, own), .10f, (p, n, rim) => Ledges.Dyed(p with { Y = p.Y + .25f }, Ledges.Lit(n, rim) * (.95f + .3f * Dice(own, 8))), Ledges.Lines(own)); }
        One(new(Cave.Middle(18) - 3.1f, -5.2f, 18.9f), new(2.4f, 9.0f, 2.6f), .14f, .05f, .2f, 970); One(new(Cave.Middle(18) + 3.3f, -5.2f, 18.7f), new(2.8f, 7.4f, 2.4f), .10f, .02f, -.3f, 971); One(new(Cave.Middle(18) + .2f, Cave.Roof - .06f, 18.6f), new(6.8f, 3.0f, 2.6f), .05f, .06f, 0, 972);
        One(new(9.4f, -5.2f, 25), new(3.4f, 6.6f, 4.2f), .16f, -.05f, .3f, 973); One(new(-6.4f, -5.2f, 23.0f), new(3.2f, 8.4f, 3.0f), .12f, .1f, -.6f, 974); One(new(8.0f, -5.2f, 31.4f), new(3.6f, 9.6f, 3), .15f, .06f, .9f, 975); One(new(-3.2f, -5.2f, 34.6f), new(3.2f, 8.2f, 2.6f), .14f, -.04f, .1f, 976);
        // The shelf. It is flat, and hands have made it flatter.
        One(new(Cave.Shelf.X, -5.2f, Cave.Shelf.Z + .5f), new(6.4f, 5.2f + Cave.Shelf.Y - .04f, 3.2f), 0, 0, .06f, 977); m.Slab(Looks.Field, Cave.Shelf + new Vector3(0, -.10f, -.1f), new(5.2f, .16f, 1.5f), .06f, new(1.0f, .98f, .92f), 6, sides: 10);
        // The rope: from an iron ring in the first stone to one in the last.
        for (int s = 0; s < 3; s++) { var path = new Vector3[121]; for (int i = 0; i <= 120; i++) { float z = -.9f + i / 120f * 19.6f, a = i * 1.3f + s * Tau / 3; path[i] = new Vector3(Cave.Middle(z), Cave.Rope, z) + new Vector3(Cos(a), Sin(a), 0) * .020f; } m.Tube(Fibre, path, _ => .024f, new(.9f + .08f * s), 6); }
        for (int i = 0; i < 5; i++) { float z = -.6f + i * 4.7f; m.Tube(Looks.Iron, [new(Cave.Middle(z), Cave.Roof + .3f, z), new(Cave.Middle(z) + .03f, Cave.Rope + .10f, z), new(Cave.Middle(z), Cave.Rope - .05f, z), new(Cave.Middle(z) - .05f, Cave.Rope + .04f, z)], _ => .018f, null, 7); }
    }, 24);

    /// <summary>The star in one line, and the lattice beside it, as the women sew them against what lives below.</summary>
    private static void Star(Maker m, Vector3 at, Vector3 right, Vector3 up, float r, bool whole)
    {
        Vector3 P(int i) { float a = PI / 2 + i * 4 * PI / 5; return at + right * (Cos(a) * r) + up * (Sin(a) * r); } for (int i = 0; i < (whole ? 5 : 4); i++) m.Tube(Thread, [P(i), P(i + 1)], _ => .015f, null, 5); if (!whole) { var end = P(4); m.Tube(Red, [end, end + right * .05f - up * .10f + Vector3.UnitY * .03f, end + right * .02f - up * .24f + Vector3.UnitY * .02f], _ => .008f, null, 5); m.Tube(Looks.Iron, [end + right * .02f - up * .24f + Vector3.UnitY * .02f, end + right * .07f - up * .36f + Vector3.UnitY * .03f], _ => .011f, new(2.2f), 5, null, 0, true); }
    }
    private static Vector3 _eighth; private static readonly House[] Eighth = [.. new[] { false, true }.Select(whole => new House("cave-star-" + (whole ? "whole" : "gap"), (m, _, _) => Star(m, default, Vector3.UnitX, Vector3.UnitY, .185f, whole), 1))];
    private static readonly House Cloths = new("cave-cloths", (m, fine, _) =>
    {
        // They hang on one cord, side by side, and below each lies what its woman dived with. The last one lacks a stitch.
        const float High = 1.72f; var right = Vector3.UnitX; Vector3 Cord(float t) => Cave.Shelf + new Vector3(float.Lerp(-2.85f, 2.05f, t), High + .34f * (t * 2 - 1) * (t * 2 - 1), .10f + .05f * Sin(t * 9));
        var cord = new Vector3[41]; for (int i = 0; i <= 40; i++) cord[i] = Cord(i / 40f); m.Tube(Fibre, cord, _ => .020f, null, 6); foreach (int end in (int[])[0, 40]) m.Timber(Looks.Iron, cord[end] + new Vector3(0, .02f, -.08f), cord[end] + new Vector3(0, -.06f, .9f), .05f, .05f, Vector3.UnitY);
        for (int i = 0; i < 8; i++)
        {
            int own = i; float mid = (i + .5f) / 8; bool last = i == 7; float wide = .46f + .05f * Dice(i, 10), l = 1.02f + .16f * Dice(i, 11); Vector3 Hangs(float a, float b) { var top = Cord(mid + (a - .5f) * wide / 4.9f); float x = (a - .5f), fall = b * l; return top + new Vector3(-x * .10f * b + .02f * Sin(fall * 6 + own), -fall - .05f * b * Cos(x * 5), -.03f - .05f * Sin(a * 10 + own * 2) * (.3f + b) - .05f * b); }
            m.Sheet(White, Hangs, 10, 8, -Vector3.UnitZ, (a, b) => new(a * .5f, b), (a, b) => new(new Vector3(.93f + .09f * Sin(a * 10 + own * 2)) * new Vector3(1, 1 - .03f * (own % 3), 1 - .06f * (own % 3)), 1)); if (!last) Star(m, Hangs(.5f, .50f) + new Vector3(0, 0, -.045f), right, Vector3.UnitY, .185f, true); else _eighth = Hangs(.5f, .50f) + new Vector3(0, 0, -.045f);
            m.Tube(White, [Hangs(.5f, .01f) + new Vector3(-.05f, .01f, -.03f), Hangs(.5f, 0) + new Vector3(0, .05f, 0), Hangs(.5f, .01f) + new Vector3(.05f, -.02f, .03f)], _ => .022f, null, 6); if (!last) Before(m, fine, i, Cave.Shelf + new Vector3(float.Lerp(-2.6f, 2.05f, mid), .0f, -.62f));
        }
        // Three of the tubs that swam above them while they were below.
        foreach (var (x, y, z, lean) in ((float, float, float, float)[])[(-2.35f, .0f, .35f, 0), (-2.25f, .32f, .38f, .12f), (2.35f, .0f, .35f, 0)])
        {
            var at = Cave.Shelf + new Vector3(x, y, z); var turn = Quaternion.CreateFromAxisAngle(Vector3.UnitX, lean); m.Turned(Tub, at, [new(.0f, .02f), new(.24f, .0f), new(.30f, .30f), new(.27f, .30f), new(.22f, .05f), new(0, .05f)], null, 14, turn); foreach (float h in (float[])[.08f, .22f]) { var ring = new Vector3[25]; for (int i = 0; i <= 24; i++) { float a = i / 24f * Tau, r = .245f + .2f * h; ring[i] = at + Vector3.Transform(new Vector3(Cos(a) * r, h, Sin(a) * r), turn); } m.Tube(Fibre, ring, _ => .014f, new(.8f), 6); }
        }
    }, 44) { Joined = float.PositiveInfinity };
    /// <summary>What each of them dived with: an iron for shells, a comb, a shell, a bell, a cord with lead, a ladle, a child's top.</summary>
    private static void Before(Maker m, Maker fine, int i, Vector3 at)
    {
        switch (i)
        {
            case 0: m.Timber(Looks.Iron, at + new Vector3(-.16f, .02f, 0), at + new Vector3(.17f, .02f, .03f), .045f, .014f, Vector3.UnitY); break;
            case 1: m.Box(Looks.Red, new(.17f, .016f, .05f), at + new Vector3(0, .02f, .03f), null, .006f); for (int k = 0; k < 13; k++) fine.Box(Looks.Red, new(.007f, .010f, .06f), at + new Vector3(-.078f + .013f * k, .02f, -.02f)); break;
            case 2: m.Turned(new("glaze", new Wear(.35f, .4f) { Uneven = .8f, Tint = new(.62f, .74f, .72f, .5f) }), at, [new(0, 0), new(.07f, .01f), new(.10f, .035f), new(.05f, .06f), new(0, .065f)], null, 12, Quaternion.CreateFromAxisAngle(Vector3.UnitX, .35f), .1f); break;
            case 3: m.Turned(Looks.Iron, at, [new(.06f, 0), new(.055f, .05f), new(.035f, .09f), new(0, .10f)], new(1.6f, 1.2f, .6f), 12); break;
            case 4: { var coil = new Vector3[49]; for (int k = 0; k <= 48; k++) { float a = k * .52f, r = .05f + .0015f * k; coil[k] = at + new Vector3(Cos(a) * r, .012f + .0006f * k, Sin(a) * r); } m.Tube(Fibre, coil, _ => .010f, null, 5); m.Stone(Looks.Dark, at + new Vector3(.14f, .03f, -.03f), new(.07f, .06f, .07f), 0, .4f, null, 8); break; }
            case 5: m.Turned(Tub, at + new Vector3(-.05f, .01f, 0), [new(0, .0f), new(.05f, .0f), new(.06f, .06f), new(.052f, .06f), new(.045f, .01f), new(0, .01f)], null, 12); m.Timber(Tub, at + new Vector3(0, .05f, 0), at + new Vector3(.22f, .09f, .02f), .018f, .014f, Vector3.UnitY); break;
            default: m.Turned(Looks.Red, at + new Vector3(0, .035f, 0), [new(0, -.045f), new(.006f, -.04f), new(.04f, -.005f), new(.04f, .008f), new(.008f, .014f), new(.006f, .05f), new(0, .052f)], null, 14, Quaternion.CreateFromAxisAngle(Vector3.UnitZ, 1.0f)); break;
        }
    }

    // ---------------------------------------------------------------- the light

    /// <summary>The day behind the hole below the water, in three steps, as a painter would lay it.</summary>
    private static readonly House Day = new("cave-day", (m, _, _) =>
    {
        void Pane(Vector4 color, float back, float wide, float low, float high) { var c = Cave.Hall + Opens * back; int n = 22; for (int i = 0; i < n; i++) { float a = i * Tau / n, b = (i + 1) * Tau / n; Vector3 P(float t) => c + Beside * (Cos(t) * wide * (1 + .12f * Sin(t * 3 + back))) + new Vector3(0, (low + high) / 2 + Sin(t) * (high - low) / 2, 0); var o = c + new Vector3(0, (low + high) / 2, 0); m.Quad(Planes, o, P(a), P(b), P(b), -Opens, color, default, default, default, default); } }
        Pane(Lit(.01f, .13f, .26f), 12.9f, 14, -10, 5); Pane(Lit(.010f, .13f, .22f), 12.6f, 7.5f, -7, .6f); Pane(Lit(.02f, .16f, .24f), 12.2f, 5.6f, -5.8f, -.2f); Pane(Lit(.05f, .20f, .26f), 11.9f, 4.4f, -5.2f, -.7f); Pane(Lit(.14f, .27f, .28f), 11.6f, 3.2f, -4.6f, -1.2f); Pane(Lit(.34f, .40f, .34f), 11.3f, 1.9f, -3.9f, -1.8f);
        // On the sand before it lies the same light, long and in tongues.
        void Tongues(Vector4 color, int own, int many, float open, float from, float to, float wide, float over) { for (int k = 0; k < many; k++) { float a = (k - (many - 1) / 2f) / many * open + .07f * (Dice(k + own, 20) - .5f), end = to + 3.4f * Dice(k + own, 21); var way = Vector3.Normalize(Opens * 1 + Beside * a); var side = Vector3.Normalize(Vector3.Cross(way, Vector3.UnitY)) * wide * (.7f + .6f * Dice(k + own, 22)); Vector3 G(float r, float s) => Cave.Hall + way * r + side * s + new Vector3(0, -Cave.Deep + .012f * r * r + over, 0); m.Quad(Planes, G(from, -1), G(from, 1), G(end, .35f), G(end, -.35f), Vector3.UnitY, color, default, default, default, default); } }
        Tongues(Lit(.004f, .055f, .085f), 0, 9, 3.4f, 9.6f, -8.5f, 2.2f, .30f); Tongues(Lit(.012f, .14f, .19f), 20, 8, 2.0f, 9.4f, -4.0f, 1.3f, .33f); Tongues(Lit(.04f, .24f, .29f), 40, 6, 1.1f, 9.2f, 1.0f, .8f, .36f); Tongues(Lit(.12f, .32f, .33f), 60, 5, .7f, 9.0f, 3.6f, .5f, .39f);
    }, 30) { Throws = false };
    /// <summary>The rock round the hole takes some of the light, so that it has no hard edge.</summary>
    private static readonly House Halo = new("cave-halo", (m, _, _) =>
    {
        const int across = 40, steps = 7; Vector3 P(int i, int j) { float a = i * Tau / across, e = .93f + 1.5f * j / steps + .10f * (Dice(i % across * 9 + j, 30) - .5f), y = Max(-Cave.Deep + .2f, -2.9f + 1.9f * e * Sin(a)); var o = Opens * 7.5f + Beside * (3.9f * e * Cos(a)); var foot = Reach(Vector3.Normalize(o)); return y <= 0 ? foot * .965f + new Vector3(0, y, 0) : Reach(Vector3.Normalize(o + new Vector3(0, y, 0))) * .965f; }
        Vector4 Dye(int j) { float k = 1 - j / (float)steps; return Lit(.06f * k * k, .24f * k * k, .27f * k * k); }
        for (int j = 0; j < steps; j++) for (int i = 0; i < across; i++) { Vector3 a = P(i, j), b = P(i + 1, j), c = P(i + 1, j + 1), d = P(i, j + 1); m.Quad(Net, a, b, c, d, -Opens, Dye(j), default, default, default, default); }
    }, 14) { Throws = false };
    /// <summary>What the water throws at the roof: a net of light that never lies still.</summary>
    private static readonly House Web = new("cave-web", (m, _, _) =>
    {
        const int across = 64, up = 14; Vector3 P(int i, int j) { float a = i * Tau / across, h = .10f + j / (float)up * (PI / 2 - .10f); return Reach(new(Cos(a) * Cos(h), Sin(h), Sin(a) * Cos(h))) * .985f; } Vector2 Uv(Vector3 p) => new(p.X + .45f * p.Y, p.Z - .8f * p.Y); Vector4 Dye(Vector3 p) => new(Vector3.One * Easing.Smooth(Math.Clamp((p.Y - .8f) / 2.4f, 0, 1)) * (.55f + .45f * Vector3.Dot(Vector3.Normalize(p with { Y = 0 } + new Vector3(.001f, 0, 0)), Opens)), 1);
        for (int j = 0; j < up; j++) for (int i = 0; i < across; i++) { Vector3 a = P(i, j), b = P(i + 1, j), c = P(i + 1, j + 1), d = P(i, j + 1); m.Quad(Net, a, b, c, d, -Vector3.Normalize(a), Dye((a + c) / 2), Uv(a), Uv(b), Uv(c), Uv(d)); }
    }, 12) { Throws = false };
    /// <summary>What one sees who looks back: the day as a low bright hole, sky above and sea below.</summary>
    private static readonly House Back = new("cave-back", (m, _, _) =>
    {
        void Band(Vector4 color, float low, float high) => m.Quad(Planes, new(-14, low, -6), new(14, low, -6), new(14, high, -6), new(-14, high, -6), Vector3.UnitZ, color, default, default, default, default);
        Band(Lit(3.2f, 3.0f, 2.5f), .35f, 9); Band(Lit(1.2f, 1.5f, 1.4f), -.15f, .35f); Band(Lit(.35f, .75f, .85f), -7, -.15f);
    }, 16) { Throws = false };

    // ---------------------------------------------------------------- from outside

    /// <summary>The slab over the hole. Its lower side is level, so that one can lie below it.</summary>
    private static Maker Lintel { get { var m = new Maker(); (Vector3, Vector3) P(float x, float y, float z, float a, float b, float c) => (new(x, y, z), new(a, b, c)); float low = Cave.Roof - .04f; Crag.Cut(m, Stone, [P(0, low, 0, 0, -1, 0), P(0, 2.6f, -1.9f, .06f, .10f, -1), P(-4.4f, 2, 0, -1, .55f, -.25f), P(4.9f, 1.6f, 0, 1, .9f, -.3f), P(-1.0f, 4.7f, 1, -.42f, 1, -.35f), P(2.4f, 4.1f, 1, .5f, 1, -.30f), P(0, 2, 6, 0, 0, 1), P(-3.0f, low, -1.6f, -.8f, -.7f, -.7f), P(3.4f, low, -1.6f, .8f, -.5f, -.8f)], .18f, (p, n, rim) => Ledges.Dyed(p, Ledges.Lit(n, rim) * 1.02f), Ledges.Lines(982)); return m; } }
    private static readonly House Front = new("cave-front", (m, fine, _) =>
    {
        void One(Vector3 foot, Vector3 size, float turn, float aside, float on, int own, float tone = .92f)
        {
            var lean = Quaternion.CreateFromAxisAngle(Vector3.UnitY, turn) * Quaternion.CreateFromAxisAngle(Vector3.UnitZ, aside) * Quaternion.CreateFromAxisAngle(Vector3.UnitX, on); float side = Dice(own, 41) < .5f ? -1 : 1; (Vector3, Vector3) P(Vector3 at, Vector3 n) => (foot + Vector3.Transform(at * size, lean), Vector3.Transform(n, lean));
            Crag.Cut(m, Stone, [.. Crag.Slab(foot, size, lean, own), P(new(side * .1f, 1, 0), new(side * .75f, 1, -.2f)), P(new(-side * .5f, .62f, -.2f), new(-side, .42f, -.55f)), P(new(side * .2f, .80f, -.5f), new(.2f * side, .55f, -1))], .16f, (p, n, rim) => Ledges.Dyed(p, Ledges.Lit(n, rim) * tone), Ledges.Lines(own));
        }
        // Two posts, and a slab that has slid down onto them. In front is where Z is small. Everything behind leans the way the coast leans.
        One(new(-4.2f, -6, 2.4f), new(4.0f, 9.2f, 7.4f), .10f, .16f, .10f, 980); One(new(4.4f, -6, 2.6f), new(4.2f, 8.0f, 7.0f), -.14f, .20f, .10f, 981); m.Join(Lintel, Matrix4x4.Identity);
        One(new(-8.2f, -6, 4.0f), new(5.6f, 12.4f, 7), .35f, .24f, .16f, 983, .84f); One(new(8.8f, -6, 4.4f), new(5.8f, 9.8f, 7), -.30f, .30f, .14f, 984, .88f); One(new(3.4f, 0, 6.4f), new(6.6f, 8.8f, 7), -.12f, .26f, .20f, 985, .86f); One(new(-2.6f, 0, 6.8f), new(6.2f, 11.4f, 7), .16f, .22f, .18f, 986, .94f); One(new(-7.6f, -6, -.6f), new(3.6f, 7.0f, 3.4f), .5f, .22f, .12f, 987, .8f); One(new(7.4f, -6, -.4f), new(4.0f, 6.6f, 3.6f), -.4f, .18f, .05f, 988, .8f); One(new(12.2f, -6, 2.0f), new(4.2f, 7.4f, 5), -.6f, .26f, .1f, 989, .86f);
        m.Quad(Night, new(-2.4f, -5, 1.05f), new(2.4f, -5, 1.05f), new(2.4f, 1.1f, 1.05f), new(-2.4f, 1.1f, 1.05f), -Vector3.UnitZ, Vector4.One, default, default, default, default);
        // Seven strips of white cloth on a cord above the hole, and the end of the rope that goes in.
        m.Cord(Fibre, .035f, new(-3.0f, 1.95f, -2.1f), new(-1.2f, 1.42f, -2.45f), new(.2f, 1.34f, -2.5f), new(1.5f, 1.45f, -2.45f), new(3.2f, 2.0f, -2.1f)); for (int i = 0; i < 7; i++) { float x = -1.95f + .66f * i, y = 1.42f + .06f * Abs(i - 3), l = .55f + .30f * Dice(i, 40); m.Sheet(White, (a, b) => new(x + (a - .5f) * .16f + .03f * Sin(b * 5 + i), y - b * l, -2.49f + .03f * Sin(b * 6 + i * 2)), 2, 5, -Vector3.UnitZ, (a, b) => new(a * .2f, b * .6f)); }
        for (int s = 0; s < 3; s++) { var path = new Vector3[13]; for (int i = 0; i <= 12; i++) { float a = i * 1.3f + s * Tau / 3; path[i] = new Vector3(0, Cave.Rope, -.9f + i * .165f) + new Vector3(Cos(a), Sin(a), 0) * .02f; } m.Tube(Fibre, path, _ => .024f, null, 6); }
    }, 16) { Plain = 110 };

    internal static IEnumerable<Action> Parts() { foreach (var house in (House[])[Front, Rock, Cloths, Day, Halo, Web, Back, .. Eighth, Cave.Ear, Cave.Hair, Cave.Body]) yield return () => { while (house.Ahead()) { } }; }
    public static void Outside(Canvas canvas) { if (Cave.Within(canvas.Eye) || Vector3.Distance(canvas.Eye, Cave.Mouth) > 420) return; Front.Draw(canvas, Cave.Place); }

    // ---------------------------------------------------------------- from inside

    internal static float Sun(ProjectGame w) { float h = w.Hour; return Easing.Smooth(Math.Clamp((h - 5) / 2.2f, 0, 1)) * (1 - Easing.Smooth(Math.Clamp((h - 16.8f) / 2.2f, 0, 1))); }
    private static Water? _water; private static WaterGeometry? _drawn; private static long _tick = -1;
    public static void Inside(Canvas canvas, ProjectGame w)
    {
        canvas.Scene.LiveLight = null; Shades.Indoors = false; canvas.Scene.LiveReflections.Clear(); canvas.Scene.LocalShadowSize = 512; canvas.Scene.Batches.Clear();
        float sun = Sun(w), t = canvas.Time, light = .05f + .95f * sun, sea = Tides.Level(w); Rock.Draw(canvas, Cave.Place); Cloths.Draw(canvas, Cave.Place); Eighth[w.Fact("cave.whole") == "" ? 0 : 1].Draw(canvas, Matrix4x4.CreateTranslation(_eighth) * Cave.Place); Day.Draw(canvas, Cave.Place, RenderPass.Color, light: light); Back.Draw(canvas, Cave.Place, RenderPass.Color, light: .02f + .98f * sun);
        Halo.Draw(canvas, Matrix4x4.CreateTranslation(Cave.Hall) * Cave.Place, RenderPass.Color, light: light); Web.Draw(canvas, Matrix4x4.CreateTranslation(Cave.Hall) * Cave.Place, RenderPass.Color, light: light);
        // Below the water stand the lamps that are the sun: one in the hole, and what the sand gives back.
        void Lamp(Vector3 at, Vector3 color, float range) => canvas.Lights.Add(LocalLight.Point(Vector3.Transform(at, Cave.Place), color * light, range) with { Falloff = 1.2f }); float moves = 1 + .07f * Sin(t * 1.3f) + .05f * Sin(t * 2.1f);
        Lamp(Cave.Hall + Opens * 6.0f + new Vector3(0, -1.5f, 0), new Vector3(.34f, 1, 1.0f) * 30 * moves, 30); Lamp(Cave.Hall + Opens * .5f + new Vector3(0, -2.2f, 0), new Vector3(.16f, .72f, .95f) * 16, 24); Lamp(Cave.Hall + new Vector3(1.5f, -1.6f, 3.6f), new Vector3(.14f, .60f, .85f) * 6, 14); Lamp(new(Cave.Middle(17), -1.3f, 18.0f), new Vector3(.16f, .72f, .82f) * 14, 18); Lamp(new(.1f, -1.2f, 10), new Vector3(.12f, .55f, .72f) * 5, 12); Lamp(Cave.Hall + new Vector3(-1, 4.2f, -2), new Vector3(.30f, .62f, .66f) * 7, 14); Lamp(new(0, -.2f, -.8f), new Vector3(1, .90f, .70f) * 12, 14);
        // One finger of the sky comes through the roof, and lies on the cloths.
        var crack = Cave.Shelf + new Vector3(-1.0f, 4.9f, -2.6f); canvas.Lights.Add(LocalLight.Spot(Vector3.Transform(crack, Cave.Place), Vector3.Lerp(new Vector3(.45f, .60f, 1) * .5f, new Vector3(1, .86f, .58f) * 160, sun), 13, Vector3.Normalize(Vector3.TransformNormal(Cave.Shelf + new Vector3(-.1f, .9f, .1f) - crack, Cave.Place)), .20f, .44f, true) with { Scatter = 1.2f }); Lamp(Cave.Shelf + new Vector3(.2f, 1.1f, -.9f), new Vector3(1, .82f, .55f) * 1.6f, 5);
        Lamp(Cave.Hall + new Vector3(0, 2.0f, -1.0f), new Vector3(.20f, .30f, .62f) * 9, 16); // What all the walls give back, or the far sides would be black.
        // The water.
        if (_water == null)
        {
            var corner = new Vector2(Cave.Mouth.X - 42, Cave.Mouth.Z - 24); _water = new(sea, new WaterWaves(new(-1, .2f), 3.4f, .010f), new WaterBed(corner, 50, (x, z) => { var q = Cave.In(new(x, Isle.Sea, z)); float way = q.Z is > -7 and < 20 ? Cave.Half + 1.6f - Abs(q.X - Cave.Middle(q.Z)) : -9, hall = 12.5f - Vector3.Distance(q with { Y = 0 }, Cave.Hall); return Max(way, hall) > 0 ? Isle.Sea - Cave.Deep : Isle.Sea + 4; }, 101)) { Ripples = new(128, .20f) { Fade = 1.5f, WaveSpeed = 1.3f } };
            _drawn = new(_water) { Sea = new(new(.42f, .055f, .040f), new(.002f, .030f, .036f), .02f, .4f, .6f, Painted: true), Distance = 60, Spray = false }; _drawn.Rivers = _drawn.Sea;
        }
        if (_tick < 0 || w.Tick < _tick || w.Tick > _tick + 8) _tick = w.Tick - 1; var boat = Mine.Of(w); for (; _tick < w.Tick; _tick++) { _water.Level = sea; boat.Wakes(_water.Ripples!); if (_tick % 170 == 0) _water.Ripples!.Splash(new(Cave.On(4, 0, 30).X, Cave.On(4, 0, 30).Z), .15f, .05f); _water.Step(); }
        boat.Draw(canvas, w); Cave.Shows(canvas, w, boat, _water); if (w.Dog.Mood != Hounds.Dogs.Away) Hounds.DogShape.Draw(canvas, w.Dog); Waters.Boats(canvas.Scene, _drawn!, canvas.Blend, water => boat.Pour(canvas, water)); canvas.Scene.SortTransparent(canvas.Eye);
    }
    /// <summary>There is no sun in here, no sky and no rain.</summary>
    public static void Dark(Canvas canvas, ProjectGame w)
    {
        var scene = canvas.Scene; scene.SunShadows = null; scene.Weather = null; scene.SunLight = default; if (scene.Environment is { } sky) scene.Environment = sky with { Intensity = .014f, Reflections = 1 };
        scene.Atmosphere = scene.Atmosphere is { } air ? air with { SunIntensity = default, Ambient = air.Ambient * .02f, Clouds = null, Mist = null } : null; scene.HdrExposure = 2.2f - 1.4f * Sun(w);
    }
}
