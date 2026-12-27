using System.Numerics;
using Mantis.Rendering;
using Clay = MantisProject.Hounds.Clay;
using MantisProject.Island;
using static System.MathF;
using static MantisProject.Homes.Things;

namespace MantisProject.Homes;

/// <summary>
/// The fox gates: the road along the rim runs under gates that people gave in thanks for a wish, the oldest first. Five small ones lead aside to a shrine over the valley.
/// Two foxes should sit there. One has a wet nose, and of the other there is only the base, with prints that lead away.
/// Points are metres east and south of the middle of the place.
/// </summary>
internal static class FoxGate
{
    private static readonly Vector3 Middle = Ground.On(Isle.Of("foxgate").At);
    private static float Dice(int k) => Maker.Dice(k, 640);
    /// <summary>A point on the land, seen from the middle of the place.</summary>
    private static Vector3 At(Vector2 p, float up = 0) => new(p.X, Ground.Height(Middle.X + p.X, Middle.Z + p.Y) - Middle.Y + up, p.Y);

    private static Look Paint(int color, float dirt, float edges, float moss) => new("lacquer", new Wear(dirt, edges, moss) { Uneven = .85f, Relief = .8f, Tint = new(Maker.Hex(color), .9f) });
    private static readonly Look Fresh = Paint(0xcc3a0e, .12f, .18f, 0), Used = Paint(0xb43c14, .38f, .62f, .08f), Old = Paint(0x8c4424, .60f, .95f, .22f), Bare = new("cedar", new Wear(.65f, .5f, .34f) { Uneven = 1, Tint = new(.70f, .60f, .54f, .8f) }), Pitch = Paint(0x1c1714, .4f, .5f, .10f),
        Body = new("granite", new Wear(.45f, .55f, .40f) { Uneven = .9f, Relief = .7f, Tint = new(.92f, .90f, .85f, .7f) }, .34f, true), Wet = new("granite", new Wear(.1f, 0, 0, 1) { Tint = new(.22f, .21f, .21f, 1) }, .5f, true), China = new("glaze", new Wear(.10f, .05f) { Tint = new(1.25f, 1.22f, 1.15f, .15f) });

    // ---------------------------------------------------------------- where all of it stands

    /// <summary>The road through the place: a point so many metres from the middle, and the way it goes there.</summary>
    private static (Vector2 At, Vector2 Way) Road(float far)
    {
        var bed = Bed.Value; int k = Nearest.Value; float s = far; int step = far < 0 ? -1 : 1; s = Abs(s); var p = bed[k];
        while (true) { int next = k + step; if (next < 0 || next >= bed.Count) break; float l = Vector2.Distance(bed[k], bed[next]); if (s <= l) { p = Vector2.Lerp(bed[k], bed[next], s / l); break; } s -= l; k = next; p = bed[k]; }
        int a = Math.Max(0, k - 1), b = Math.Min(bed.Count - 1, k + 1); return (p, Vector2.Normalize(bed[b] - bed[a]));
    }
    private static readonly Lazy<List<Vector2>> Bed = new(() => [.. Isle.Beds.MinBy(b => b.Min(p => Vector2.Distance(new(p.X, p.Z), new(Middle.X, Middle.Z))))!.Select(p => new Vector2(p.X - Middle.X, p.Z - Middle.Z))]);
    private static readonly Lazy<int> Nearest = new(() => Enumerable.Range(0, Bed.Value.Count).MinBy(i => Bed.Value[i].Length()));

    // The way aside, from the road to the rim.
    private static readonly Vector2 Fork = new(1.6f, 1.4f), Shrine = new(13.0f, -3.6f), Aside = Vector2.Normalize(Shrine - Fork), Across = new(-Aside.Y, Aside.X);
    private static Vector2 On(float along, float side) => Fork + Aside * along + Across * side;
    private static float Turn(Vector2 way) => Atan2(way.X, way.Y);
    private static readonly float Foxes = 8.75f;

    private readonly record struct Gate(Vector2 At, float Turn, float Wide, float High, float Age, int Seed);
    private static readonly Lazy<Gate[]> Gates = new(() =>
    {
        var all = new List<Gate>(); float[] far = [-14.2f, -12.0f, -10.1f, -8.3f, -6.7f, -5.2f, -3.8f, -2.4f, 5.2f, 6.7f, 8.4f, 10.2f, 12.2f];
        for (int i = 0; i < far.Length; i++) { var (p, way) = Road(far[i]); all.Add(new(p + new Vector2(-way.Y, way.X) * .12f * (Dice(i + 5) - .5f), Turn(way) + .07f * (Dice(i) - .5f), 3.35f + .25f * Dice(i + 20), 3.05f + .45f * Dice(i + 40), 1 - i / 12f, i)); }
        float[] near = [2.5f, 3.7f, 4.8f, 5.8f, 6.7f]; for (int i = 0; i < near.Length; i++) all.Add(new(On(near[i], .05f * (Dice(i + 60) - .5f)), Turn(Aside) + .06f * (Dice(i + 70) - .5f), 1.42f, 2.16f + .10f * Dice(i + 80), i == 4 ? 0 : .75f - .12f * i, 30 + i));
        return [.. all];
    });

    // ---------------------------------------------------------------- a gate

    private static void One(Maker m, Maker fine, Gate g)
    {
        var turn = Matrix4x4.CreateRotationY(g.Turn); var foot = At(g.At); float big = g.High / 2.7f, r = .098f * big, half = g.Wide / 2 + r, tilt = .030f * g.High, lean = (.02f + .05f * g.Age) * (Dice(g.Seed + 100) - .5f) * g.High;
        Vector3 P(float x, float y, float z = 0) => foot + Vector3.TransformNormal(new(x + lean * y / g.High * .6f, y, z + lean * y / g.High), turn);
        var side = Vector3.TransformNormal(Vector3.UnitX, turn); var ahead = Vector3.TransformNormal(Vector3.UnitZ, turn); var red = g.Age > .93f ? Bare : g.Age > .62f ? Old : g.Age > .12f ? Used : Fresh; float beam = g.High - .42f * big;
        foreach (int s in (int[])[-1, 1])
        {
            var stand = P(s * half, 0); stand = At(new(stand.X, stand.Z)); float low = stand.Y - foot.Y; var a = P(s * half, low - .3f); var b = P(s * (half - tilt), g.High + .045f * big);
            m.Log(red, a, b, r, r * .90f, default, null, .025f, 18);
            // The foot is painted black and stands on a stone, because the ground is what eats a gate.
            m.Log(g.Age > .93f ? Bare : Pitch, P(s * half, low - .1f), P(s * half * .9975f, low + .34f * big), r * 1.13f, r * 1.12f, default, null, .02f, 18); m.Slab(Looks.Granite, stand + new Vector3(0, .015f, 0), new(r * 3.6f, .20f, r * 3.6f), g.Turn + .2f * Dice(g.Seed + s + 120), new(.8f), 4, null, 24);
            // A wedge that somebody drives in again each spring.
            foreach (int k in (int[])[-1, 1]) m.Box(red, new(.05f, .045f, .07f), Matrix4x4.CreateRotationZ(-s * .16f) * turn * Matrix4x4.CreateTranslation(P(s * (half - tilt * beam / g.High) + k * (r + .026f), beam + .085f * big)), new(.85f), .004f);
            // Who gave it and when, on the side that one sees when one looks back.
            if (g.Age < .93f) { float u = .040f * big; var from = P(s * (half - tilt * .6f), 1.86f * big, 0) + ahead * (r * .955f + .0025f) + side * u * .5f; Brushed.Scrawl(fine, from, -side * u, new Vector3(0, -u * 1.05f, 0) + side * s * .0008f, g.Seed * 11 + s, 11, .13f); }
        }
        // The tie through both posts, the short post on it, and the two bent beams above.
        m.Timber(red, P(-half - .20f * big, beam), P(half + .20f * big, beam), .155f * big, .075f * big, Vector3.UnitY, null, .003f); m.Timber(red, P(0, beam + .07f * big), P(0, g.High - .02f), .13f * big, .085f * big, side, null, .003f);
        float over = half + .38f * big, up = .085f * big; var dip = new Vector3(0, -up * 1.15f, 0); m.Timber(red, P(-over + .05f, g.High + .035f * big + up), P(over - .05f, g.High + .035f * big + up), .115f * big, .135f * big, Vector3.UnitY, null, .0042f, dip); m.Timber(g.Age > .93f ? Bare : Pitch, P(-over, g.High + .135f * big + up), P(over, g.High + .135f * big + up), .085f * big, .215f * big, Vector3.UnitY, null, .0042f, dip, .012f);
        // Moss sits on the old beams, and needles that nobody sweeps down.
        if (g.Age > .4f) for (int k = 0; k < 9; k++) { float x = (Dice(g.Seed * 20 + k + 200) * 2 - 1) * over * .9f, t = x / over; fine.Stone(Moss, P(x, g.High + .178f * big + up * t * t * 1.05f, (Dice(k + g.Seed + 300) - .5f) * .12f), new(.10f + .10f * Dice(k + 310), .022f, .07f), g.Turn, .2f, new(.5f + .3f * Dice(k + 320)), 9); }
        // The first and the last wear a rope with white paper.
        if (g.Seed is 0 or 12 or 30)
        {
            float y = beam - .05f * big; var ways = Enumerable.Range(0, 17).Select(i => { float t = i / 16f * 2 - 1; return P(t * (half - r), y - .16f * big * (1 - t * t), r * .9f); }).ToArray(); m.Tube(Looks.Rope, ways, t => .020f * big * (.55f + .75f * Sin(PI * t)), null, 9, (t, q) => 1 + .14f * Sin(q * 3 + t * 70)); foreach (float t in (float[])[-.55f, 0, .55f]) Paper(fine, P(t * (half - r), y - .16f * big * (1 - t * t) - .015f, r * .9f), side, ahead, .055f * big);
        }
    }
    private static readonly Look Moss = new("fieldstone", new Wear(.3f, 0, 1) { Tint = new(.40f, .52f, .22f, .5f) }, .4f, true);
    /// <summary>White paper folded like lightning.</summary>
    private static void Paper(Maker m, Vector3 at, Vector3 side, Vector3 ahead, float wide)
    {
        for (int k = 0; k < 4; k++) { float x = (k % 2 - .5f) * wide * .62f; var a = at + side * (x - wide / 2) - Vector3.UnitY * (k * wide * 1.05f) + ahead * .004f * k; m.Flat(Looks.Sheet, a, side * wide, new Vector3(0, -wide * 1.25f, 0) + ahead * .012f * (k % 2 == 0 ? 1 : -1), ahead, new(1.08f, 1.05f, .98f), 2, 2, .002f); }
    }

    // ---------------------------------------------------------------- the foxes

    /// <summary>A fox of stone as masons cut them: narrow, upright, with a tail like a flame. It looks along Z and holds something in its mouth.</summary>
    private static Clay Fox(bool jewel)
    {
        static Vector3 V(float x, float y, float z) => new(x, y, z); var c = new Clay();
        c.Rod(0, V(0, .15f, -.105f), V(0, .37f, .015f), .100f, .076f, .86f, .05f).Egg(0, V(0, .335f, .050f), V(.066f, .105f, .055f), .05f).Rod(0, V(0, .40f, .022f), V(0, .535f, .040f), .060f, .043f, .95f, .05f);
        foreach (int s in (int[])[-1, 1])
        {
            c.Egg(0, V(s * .074f, .125f, -.085f), V(.050f, .108f, .120f), .035f).Rod(0, V(s * .088f, .030f, -.050f), V(s * .086f, .024f, .062f), .030f, .021f, 1, .020f).Rod(0, V(s * .040f, .315f, .065f), V(s * .040f, .040f, .098f), .031f, .0185f, 1, .025f).Egg(0, V(s * .040f, .019f, .112f), V(.0235f, .019f, .034f), .012f);
            for (int t = 0; t < 2; t++) c.Cut(V(s * .040f + (t - .5f) * .015f, .030f, .150f), V(s * .040f + (t - .5f) * .015f, .012f, .128f), .0032f, .0032f, .003f);
            c.Egg(0, V(s * .036f, .566f, .066f), V(.030f, .029f, .040f), .022f).Rod(0, V(s * .036f, .598f, .036f), V(s * .056f, .700f, .022f), .0300f, .0050f, .85f, .012f).Cut(V(s * .038f, .622f, .066f), V(s * .054f, .678f, .042f), .0150f, .0034f, .006f);
            // Narrow eyes that run up toward the ears, and a mouth that nearly smiles.
            c.Cut(V(s * .0235f, .5790f, .1210f), V(s * .0560f, .5980f, .0840f), .0056f, .0034f, .003f).Rod(0, V(s * .0190f, .5925f, .1150f), V(s * .0560f, .6130f, .0760f), .0070f, .0044f, 1, .006f).Cut(V(s * .0110f, .5390f, .1960f), V(s * .0380f, .5500f, .1080f), .0040f, .0024f, .003f);
        }
        c.Egg(0, V(0, .583f, .048f), V(.057f, .047f, .060f), .030f).Rod(0, V(0, .566f, .090f), V(0, .5500f, .196f), .0360f, .0160f, .92f, .024f).Egg(0, V(0, .5595f, .2080f), V(.0100f, .0075f, .0080f), .005f);
        // The tail stands up behind the back and ends in a point like a flame.
        c.Rod(0, V(0, .050f, -.185f), V(0, .160f, -.240f), .026f, .050f, .85f, .03f).Rod(0, V(0, .160f, -.240f), V(0, .315f, -.238f), .050f, .058f, .80f, .03f).Rod(0, V(0, .315f, -.238f), V(0, .460f, -.190f), .057f, .038f, .74f, .03f).Rod(0, V(0, .460f, -.190f), V(0, .575f, -.178f), .037f, .016f, .74f, .02f).Rod(0, V(0, .575f, -.178f), V(0, .670f, -.212f), .0155f, .0030f, .8f, .014f);
        // Hairs as a mason cuts them: three shallow grooves on each side that run up from the root and lean together toward the tip.
        foreach (int s in (int[])[-1, 1]) for (int k = 0; k < 3; k++)
        {
            float a = .30f + .74f * k; Vector3 On(float y, float z, float r) => V(s * r * Sin(a), y, z - r * Cos(a)); var (p, q, o, e) = (On(.13f + .02f * k, -.234f, .058f), On(.25f + .01f * k, -.240f, .066f), On(.38f + .01f * k, -.216f, .056f), On(.55f, -.180f, .030f));
            c.Cut(p, q, .0060f, .0125f, .012f).Cut(q, o, .0125f, .0120f, .012f).Cut(o, e, .0120f, .0060f, .010f);
        }
        if (jewel) c.Egg(0, V(0, .5290f, .2060f), V(.0170f, .0170f, .0170f), .002f); else c.Rod(0, V(-.056f, .5330f, .1880f), V(.056f, .5330f, .1880f), .0105f, .0105f, 1, .002f); return c;
    }
    // Carving is slow, so each size of a fox is carved once.
    private static readonly Dictionary<(bool, float), Mesh> Carved = [];
    private static void Carve(Maker m, Look look, bool jewel, float cell, Matrix4x4 at) { Mesh? mesh; lock (Carved) if (!Carved.TryGetValue((jewel, cell), out mesh)) { var hide = Fox(jewel).Skin(cell); Carved[(jewel, cell)] = mesh = new Mesh([.. hide.At.Select((p, i) => new Vertex(p, hide.Normal[i], Vector4.One, default))], hide.Faces); } m.Add(look, mesh, at); }

    private const float Large = 1.22f, Stand = .62f;
    /// <summary>The base of one of them: two steps and a block, a wish cut into its front.</summary>
    private static void Base(Maker m, Maker fine, Vector2 p, float turn, bool empty)
    {
        var at = At(p); var place = Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(at); var keep = m.At; m.At = place * keep; var old = fine.At; fine.At = place * old;
        foreach (var (y, w, h, d, tone) in ((float, float, float, float, float)[])[(-.02f, .82f, .40f, 1.00f, .74f), (.37f, .56f, .42f, .74f, .88f), (.580f, .66f, .09f, .84f, .98f)]) m.Add(Looks.Granite, Solid.RoundedBox(new(w, h, d), .018f, 3).Mesh, Matrix4x4.CreateRotationZ(.006f) * Matrix4x4.CreateTranslation(0, y, 0), new(tone));
        Brushed.Write(fine, "千代", new(-.065f, .515f, .3755f), new(.13f, 0, 0), new(0, -.125f, 0), .10f, Cut);
        // Nobody has broken it off. Where it sat the stone is pale, and moss goes round four feet.
        if (empty) { m.Turned(Body, new(0, .6255f, -.06f), [new(0, .0015f), new(.125f, .0012f), new(.14f, 0)], new(1.35f, 1.32f, 1.25f), 24); for (int k = 0; k < 230; k++) { float a = k * 2.4f, r = .148f + .13f * Pow(Dice(k + 4000), 2.2f), s = .014f + .024f * Dice(k + 4400); fine.Stone(Moss, new(Cos(a) * r, .6255f, -.06f + Sin(a) * r * 1.3f), new(s * 1.3f, .007f + .10f * s, s), a, .5f, new(.45f + .7f * Dice(k + 4800)), 7); } foreach (int s in (int[])[-1, 1]) fine.Stone(Wet, new(s * .049f, .628f, .137f), new(.045f, .004f, .062f), 0, .1f, null, 10); }
        m.At = keep; fine.At = old;
    }
    private static readonly Look Cut = new("granite", new Wear(.6f, 0) { Tint = new(.16f, .15f, .13f, .5f) }, .5f);

    /// <summary>The bib that somebody has sewn, red, with two bands round the neck.</summary>
    private static void Bib(Maker m, float faded)
    {
        var red = Vector3.Lerp(new(1.3f, 1.2f, 1.1f), new(1.5f, 2.6f, 2.8f), faded);
        m.Sheet(Looks.Dyed, (u, v) => { float a = (u - .5f) * 3.0f, r = .0555f + .021f * v + .004f * Sin(a * 7) * v; return new(Sin(a) * r * 1.03f, .478f - v * (.112f - .032f * a * a) - .012f * Cos(a) * (1 - v), .036f + Cos(a) * r + .036f * v * Max(0, Cos(a))); }, 40, 16, Vector3.UnitZ, (u, v) => new(u * .3f, v * .16f), (_, v) => new(red * (1 - .25f * v), 1), (u, _, n) => { float a = (u - .5f) * 3.0f; return Vector3.Dot(n, new(Sin(a), .2f, Cos(a))) < 0 ? -n : n; });
        m.Tube(Looks.Dyed, [.. Enumerable.Range(0, 25).Select(i => { float a = i * Tau / 24; return new Vector3(Sin(a) * .0560f, .479f - .010f * Cos(a), .035f + Cos(a) * .0565f); })], _ => .0050f, red, 7);
    }
    private static Matrix4x4 Seat(int s, bool back) => Matrix4x4.CreateScale(Large) * Matrix4x4.CreateRotationY(Turn(-Aside) - s * .30f + (back ? PI : 0)) * Matrix4x4.CreateTranslation(At(On(Foxes, s * 1.18f), Stand + .004f));
    private static readonly House Left = new("fox-left", (m, fine, _) => { Carve(m, Body, true, m.Coarse ? .024f : .0095f, Matrix4x4.Identity); if (m.Coarse) return; Bib(fine, .1f); fine.Stone(Wet, new(0, .5600f, .2092f), new(.0195f, .0145f, .0160f), 0, 0, null, 14); }, 1) { Plain = 16 }, Right = new("fox-right", (m, fine, _) => { Carve(m, Body, false, m.Coarse ? .024f : .0095f, Matrix4x4.Identity); if (!m.Coarse) Bib(fine, .8f); }, 1) { Plain = 16 };

    // ---------------------------------------------------------------- the small shrine

    private static void Hut(Maker m, Maker fine)
    {
        var at = Matrix4x4.CreateRotationY(Turn(-Aside)) * Matrix4x4.CreateTranslation(At(Shrine)); var keep = m.At; m.At = at * keep; var old = fine.At; fine.At = at * old;
        // Field stones carry it over the edge, and a flat one is the step.
        for (int k = 0; k < 26; k++) { float x = (k % 9 - 4) * .20f, z = k < 9 ? .52f : k < 18 ? -.52f : (k - 21.5f) * .20f, s = .24f + .10f * Dice(k + 500); if (k >= 18) x = k % 2 == 0 ? -.82f : .82f; m.Slab(Looks.Field, new(x, .10f + .02f * Dice(k), z), new(s * 1.1f, .44f + .1f * Dice(k + 520), s), Dice(k + 540), new(.65f + .3f * Dice(k + 560)), 3.4f, null, 22); } m.Slab(Looks.Granite, new(0, .30f, 0), new(1.70f, .16f, 1.12f), 0, new(.85f), 9); m.Slab(Looks.Granite, new(0, .07f, .92f), new(.92f, .22f, .42f), .03f, new(.80f), 5, p => .07f * Exp(-p.X * p.X * 5));
        const float b = .38f, w = .40f, d = .27f, low = b + .20f, high = b + .86f;
        // Red posts, a floor with a rail, two small doors that have not been opened for a long time.
        foreach (int s in (int[])[-1, 1]) { foreach (float z in (float[])[-d, d]) m.Timber(Used, new(s * w, b, z), new(s * w, high, z), .062f, .062f, null, null, .001f); m.Timber(Used, new(s * (w + .13f), b, d + .22f), new(s * (w + .13f), low + .05f, d + .22f), .045f, .045f, null, null, .001f); m.Timber(Used, new(s * (w - .03f), b, d + .34f), new(s * (w - .03f), high - .04f, d + .34f), .055f, .055f, null, null, .001f); m.Timber(Bare, new(s * w, low, -d), new(s * w, high - .03f, -d + 2 * d), .001f + .012f, .012f, null, new(1.1f), .0005f); m.Flat(Bare, new(s * (w - .01f), low, -d), new(0, 0, 2 * d), new(0, high - low, 0), new(s, 0, 0), new(1.05f, .95f, .85f), 4, 4, .002f); }
        for (int k = 0; k < 5; k++) m.Timber(Bare, new(-w - .20f, low - .012f, -d - .02f + k * .165f), new(w + .20f, low - .012f, -d - .02f + k * .165f), .160f, .022f, Vector3.UnitZ, new Vector3(1.05f, .95f, .85f) * (.8f + .3f * Dice(k + 580)), .001f); foreach (float y in (float[])[low - .05f, high - .02f]) foreach (float z in (float[])[-d, d]) m.Timber(Used, new(-w - .05f, y, z), new(w + .05f, y, z), .06f, .05f, Vector3.UnitY, null, .001f); m.Timber(Used, new(-w - .10f, high - .07f, d + .34f), new(w + .10f, high - .07f, d + .34f), .065f, .05f, Vector3.UnitY, null, .001f); m.Flat(Bare, new(-w, low, -d - .01f), new(2 * w, 0, 0), new(0, high - low, 0), -Vector3.UnitZ, new(1.0f, .9f, .8f), 5, 4, .002f);
        foreach (int s in (int[])[-1, 1]) { m.Timber(Bare, new(s * .185f, low + .02f, d - .008f), new(s * .185f, high - .05f, d - .008f), .345f, .016f, Vector3.UnitX, new(1.15f, 1.0f, .85f), .001f); for (int k = 0; k < 6; k++) m.Timber(Used, new(s * .185f - .13f + k * .052f, low + .26f, d + .004f), new(s * .185f - .13f + k * .052f, high - .09f, d + .004f), .011f, .010f, null, null, .0002f); m.Timber(Used, new(s * .185f - .165f, low + .25f, d + .006f), new(s * .185f + .165f, low + .25f, d + .006f), .022f, .012f, Vector3.UnitY, null, .0002f); m.Turned(Looks.Brass, new(s * .035f, low + .17f, d + .006f), [new(0, .006f), new(.010f, .005f), new(.013f, 0)], new(.5f, .55f, .45f), 12, Quaternion.CreateFromAxisAngle(Vector3.UnitX, PI / 2)); }
        // A roof of bark that comes far down in front, bent like a wave.
        float Roof(float t) => t < 0 ? high + .34f - .50f * -t - .02f * t * t : high + .34f - .56f * t + .16f * t * t; const float eave = .74f;
        for (int layer = 0; layer < 5; layer++) { int k = layer; float shrink = .012f * layer, drop = .017f * layer; m.Sheet(Looks.Shingle, (u, v) => { float x = (u * 2 - 1) * (w + .30f - shrink), t = float.Lerp(-.52f + shrink, eave - shrink, v); return new(x, Roof(t) - drop + .035f * Pow(Abs(u * 2 - 1), 3), t - .02f); }, 16, 26, Vector3.UnitY, (u, v) => new(v * 1.3f + k * .3f, u * 1.4f), (u, v) => new(Vector3.One * (.72f + .16f * Maker.Wave(u * 9 + k * 5, v * 11, 641)), 1)); m.Sheet(Looks.Shingle, (u, v) => { float x = (u * 2 - 1) * (w + .30f - shrink); return new(x, Roof(eave - shrink) - drop - v * .019f + .035f * Pow(Abs(u * 2 - 1), 3), eave - shrink - .02f); }, 16, 1, Vector3.UnitZ, (u, v) => new(u * 1.4f, v * .02f), (_, _) => new(.5f, .46f, .42f, 1)); }
        m.Sheet(Looks.Sootboard, (u, v) => { float x = (u * 2 - 1) * (w + .28f), t = float.Lerp(-.50f, eave - .06f, v); return new(x, Roof(t) - .088f + .035f * Pow(Abs(u * 2 - 1), 3), t - .02f); }, 12, 20, -Vector3.UnitY, (u, v) => new(v * 1.3f, u * 1.4f), (_, _) => new(.8f, .72f, .62f, 1)); foreach (int s in (int[])[-1, 1]) m.Sheet(Bare, (u, v) => { float t = float.Lerp(-.53f, eave + .01f, u); return new(s * (w + .305f), Roof(t) + .040f - v * .115f, t - .02f); }, 26, 2, new(s, 0, 0), (u, v) => new(u * 1.3f, v * .11f), (_, _) => Vector4.One); m.Log(Bare, new(-w - .36f, high + .385f, -.02f), new(w + .36f, high + .385f, -.02f), .050f, .050f, default, null, .02f, 14); foreach (float x in (float[])[-.34f, 0, .34f]) m.Log(Bare, new(x, high + .435f, -.16f), new(x, high + .435f, .12f), .030f, .030f, default, new(.85f), .02f, 12);
        // Rope, paper, a bell with a cord that many hands have pulled, and what people bring to foxes.
        var line = Enumerable.Range(0, 15).Select(i => { float t = i / 14f * 2 - 1; return new Vector3(t * (w + .02f), high - .12f - .055f * (1 - t * t), d + .385f); }).ToArray(); m.Tube(Looks.Rope, line, t => .022f * (.5f + .8f * Sin(PI * t)), null, 9, (t, q) => 1 + .14f * Sin(q * 3 + t * 40)); foreach (float t in (float[])[-.6f, -.2f, .2f, .6f]) Paper(fine, new(t * w, high - .145f - .055f * (1 - t * t), d + .388f), Vector3.UnitX, Vector3.UnitZ, .036f);
        fine.Timber(Bare, new(-.24f, b + .10f, d + .30f), new(.24f, b + .10f, d + .30f), .19f, .018f, Vector3.UnitZ, new(1.3f, 1.15f, .95f), .001f); foreach (int s in (int[])[-1, 1]) { fine.Timber(Bare, new(s * .19f, b, d + .30f), new(s * .19f, b + .09f, d + .30f), .15f, .016f, Vector3.UnitZ, new(1.2f, 1.05f, .9f), .001f); fine.Turned(China, new(s * .17f, b + .109f, d + .33f), [new(.012f, 0), new(.020f, .002f), new(.026f, .020f), new(.0245f, .021f), new(.017f, .005f), new(0, .004f)], null, 20); } fine.Turned(China, new(0, b + .109f, d + .29f), [new(.020f, 0), new(.022f, .004f), new(.075f, .014f), new(.074f, .016f), new(.018f, .008f), new(0, .008f)], null, 26);
        for (int k = 0; k < 3; k++) fine.Slab(Fried, new(-.028f + .028f * k, b + .130f + .012f * k, d + .29f + .008f * (k % 2)), new(.062f, .018f, .046f), .5f * k, null, 6, null, 16);
        // Small ones of china, one for each wish that was heard. One of them looks the other way.
        for (int k = 0; k < 11; k++) { float x = (k % 2 == 0 ? -1 : 1) * (.40f + .055f * (k / 2) * 1.45f), z = d + .06f + .11f * (k % 3) + .03f * Dice(k + 600); int own = k; Put(fine, new(x, b, z), own == 7 ? PI : .5f * (Dice(k + 620) - .5f), q => Carve(q, China, true, q.Coarse ? .06f : .030f, Matrix4x4.CreateScale(.21f + .07f * Dice(own + 640)))); }
        m.At = keep; fine.At = old;
    }
    private static readonly Look Fried = new("clay", new Wear(.2f, .3f) { Uneven = .6f, Tint = new(1.25f, .86f, .42f, .6f) }, .12f);

    /// <summary>Flat stones from the road to the shrine, with moss between them.</summary>
    private static void Path(Maker m, Maker fine)
    {
        for (int k = 0; k < 19; k++) { float along = .8f + k * .575f, side = .16f * Sin(k * 2.1f) + .10f * (Dice(k + 700) - .5f); if (along > 11.0f) break; var p = At(On(along, side), -.022f); m.Slab(Looks.Granite, p, new(.58f + .22f * Dice(k + 720), .11f, .44f + .10f * Dice(k + 740)), Turn(Across) + .5f * (Dice(k + 760) - .5f), new(.62f + .25f * Dice(k + 780)), 3.6f, q => .10f * Exp(-q.X * q.X * 4 - q.Z * q.Z * 4)); }
        for (int k = 0; k < 90; k++) { float along = .5f + 10.5f * Dice(k + 800), side = (Dice(k + 900) - .5f) * 1.5f; if (Abs(side) < .34f) continue; float s = .10f + .16f * Dice(k + 1000); fine.Stone(Moss, At(On(along, side), -.004f), new(s * 1.5f, .026f, s), k, .7f, new(.40f + .5f * Dice(k + 1100)), 12); }
    }
    /// <summary>A fox sets its hind foot into the print of the forefoot, so they lie on one string. They end at the rim.</summary>
    private static readonly Lazy<Hounds.Marks> Prints = new(() => Trodden(Steps())), Home = new(() => Trodden(Return()));
    private static Hounds.Marks Trodden(IEnumerable<(Vector2 At, Vector2 Way, bool Left, float Size)> steps)
    {
        var all = new Hounds.Marks(); foreach (var (at, way, left, size) in steps) all.Add(Hounds.Mark.Paw, Ground.On(new(Middle.X + at.X, 0, Middle.Z + at.Y)), new(way.X, 0, way.Y), left, 1, 2.1f * size);
        return all;
    }
    /// <summary>Four toes with claws and a heel, pressed deep into dark earth. They lie in the prints.</summary>
    private static readonly House Toes = new("fox-toes", (m, _, _) => Press(m, Steps()), 5), HomeToes = new("fox-toes-home", (m, _, _) => Press(m, Return()), 5);
    private static void Press(Maker m, IEnumerable<(Vector2 At, Vector2 Way, bool Left, float Size)> steps)
    {
        foreach (var (at, way, left, size) in steps)
        {
            var right = new Vector2(-way.Y, way.X); float turn = Turn(way);
            void Pad(float x, float y, float wide, float deep) { var p = at + (right * x * (left ? -1 : 1) + way * y) * size; m.Add(Pressed, Hollow.Value, Matrix4x4.CreateScale(wide * size, 1, deep * size) * Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(At(p, .011f))); }
            Pad(0, -.034f, .040f, .029f); foreach (int s in (int[])[-1, 1]) { Pad(s * .017f, .042f, .0150f, .0235f); Pad(s * .044f, .012f, .0140f, .0220f); Pad(s * .018f, .076f, .0034f, .0085f); Pad(s * .050f, .043f, .0032f, .0080f); }
        }
    }
    private static readonly Lazy<Mesh> Hollow = new(() => Solid.Turned([new(1, 0), new(.72f, .0006f), new(0, .0008f)], 16, 40, false).Mesh);
    private static readonly Look Pressed = new("loam", new Wear(.3f, 0) { Tint = new(.42f, .33f, .27f, .3f) }, .3f);
    private static IEnumerable<(Vector2 At, Vector2 Way, bool Left, float Size)> Steps()
    {
        var p = On(Foxes, 1.18f) + Across * .62f; var way = Vector2.Normalize(Aside * .80f + Across * .60f); var right = new Vector2(-way.Y, way.X); for (int k = 0; k < 17; k++) yield return (p + way * k * .31f + right * (.045f * (k % 2 * 2 - 1) + .16f * Sin(k * .30f)), way, k % 2 == 0, 1);
    }
    /// <summary>The same way back up from the rim, and beside it somebody much smaller, who runs a little to and fro and needs two steps for one.</summary>
    private static IEnumerable<(Vector2 At, Vector2 Way, bool Left, float Size)> Return()
    {
        foreach (var (at, way, left, _) in Steps()) yield return (at, -way, !left, 1);
        var p = On(Foxes, 1.18f) + Across * .62f; var o = Vector2.Normalize(Aside * .80f + Across * .60f); var side = new Vector2(-o.Y, o.X);
        Vector2 Small(float t) => p + o * t + side * (.36f + .16f * Sin(t * .97f) + .10f * Sin(t * 2.3f + 1));
        for (int k = 0; k < 33; k++) { float t = k * .155f; var way = Vector2.Normalize(Small(t - .05f) - Small(t + .05f)); yield return (Small(t) + new Vector2(-way.Y, way.X) * .022f * (k % 2 * 2 - 1), way, k % 2 == 0, .5f); }
    }

    // ---------------------------------------------------------------- the place

    private static readonly Lazy<House[]> Built = new(() => [.. Gates.Value.Chunk(6).Select((some, i) => new House("fox-gates-" + i, (m, fine, _) => { foreach (var g in some) One(m, fine, g); }, 18) { Plain = 45 }), new("fox-shrine", (m, fine, _) => { Hut(m, fine); Base(m, fine, On(Foxes, -1.18f), Turn(-Aside) + .30f, false); Base(m, fine, On(Foxes, 1.18f), Turn(-Aside) - .30f, true); }, 14) { Plain = 40 }, new("fox-path", (m, fine, _) => Path(m, fine), 14) { Plain = 40 }]);
    public static bool Tended(Vector3 p)
    {
        var q = new Vector2(p.X - Middle.X, p.Z - Middle.Z); if (Abs(q.X) > 24 || Abs(q.Y) > 24) return false; var o = q - Fork; float along = Vector2.Dot(o, Aside), side = Vector2.Dot(o, Across); if (along is > -.5f and < 13 && Abs(side) < (along > 7.6f ? 2.5f : 1.6f)) return true;
        // Nothing tall hides the prints that lead away, and later back.
        var trail = Vector2.Normalize(Aside * .80f + Across * .60f); var t = q - On(Foxes, 1.18f) - Across * .62f; float down = Vector2.Dot(t, trail), off = Vector2.Dot(t, new(-trail.Y, trail.X)); if (down is > -.4f and < 5.6f && off is > -.5f and < 1.1f) return true;
        foreach (var g in Gates.Value) { var (s, c) = SinCos(g.Turn); foreach (int k in (int[])[-1, 1]) if (Vector2.Distance(q, g.At + new Vector2(c, -s) * k * (g.Wide / 2 + .1f)) < .5f) return true; } return false;
    }
    /// <summary>The statue comes back when the white vixen has gone home, and nobody has seen how. Where she was killed there is no print of a fox any more.</summary>
    private static bool Back(ProjectGame w) => w.Fact("fox.end") == "settled";

    public static void Solids(Plan plan)
    {
        var clear = new Vector4(1, 1, 1, 0); foreach (var g in Gates.Value) { var (s, c) = SinCos(g.Turn); foreach (int k in (int[])[-1, 1]) plan.Post(Middle + At(g.At + new Vector2(c, -s) * k * (g.Wide / 2 + .098f * g.High / 2.7f)), .15f * g.High / 2.7f, g.High); }
        foreach (int s in (int[])[-1, 1]) plan.Box(Middle + At(On(Foxes, s * 1.18f)), new(.7f, 1.4f, .86f), Turn(-Aside), clear); plan.Box(Middle + At(Shrine), new(1.75f, 1.9f, 1.25f), Turn(-Aside), clear);
        var nose = Middle + Vector3.Transform(new(0, .56f, .21f), Seat(-1, false)); plan.Handles.Add(new("fox.nose", nose, "Touch the nose", g => { g.Facts["fox.nose"] = "1"; g.Tell("Stone, cold and rough. The nose is wet.", 240); g.Cue("sniff", nose, .35f); }) { Reach = 1.9f, When = g => g.Fact("fox.nose") == "" });
        var top = Middle + At(On(Foxes, 1.18f), .72f); plan.Handles.Add(new("fox.base", top, "Look at the empty base", g => { g.Facts["fox.base"] = "1"; g.Tell("No crack and no rubble. Moss has grown round four feet.", 260); g.Cue("stone", top, .15f); }) { Reach = 2.0f, When = g => g.Fact("fox.base") == "" && !Back(g) });
        var last = Gates.Value[^1]; var post = Middle + At(last.At + new Vector2(Cos(last.Turn), -Sin(last.Turn)) * (last.Wide / 2 + .09f), 1.35f); plan.Handles.Add(new("fox.gate", post, "Read the newest gate", g => { g.Facts["fox.gate"] = "1"; g.Tell("“In thanks. They have called up her son, and not mine.” The paint is hardly dry.", 330); }) { Reach = 2.0f, When = g => g.Fact("fox.gate") == "" });
    }

    public static void Draw(Canvas canvas, ProjectGame w)
    {
        float far = Vector3.Distance(canvas.Eye, Middle); if (far > 300) return; var at = Matrix4x4.CreateTranslation(Middle); // One part for each picture, from far away, so that nobody feels it.
        if (far > 70 && (Built.Value.Any(h => h.Beside()) || Left.Beside() || Right.Beside())) return;
        foreach (var h in Built.Value) h.Draw(canvas, at);
        if (far < 60 && w.Fact("fox.end") != "killed") { bool back = Back(w); (back ? Home : Prints).Value.Draw(canvas); if (far < 32) (back ? HomeToes : Toes).Draw(canvas, at, RenderPass.Color); } if (far < 90) { Left.Draw(canvas, Seat(-1, false) * at); if (Back(w)) Right.Draw(canvas, Seat(1, true) * at); }
        // At night flames without lamps stand in the small gates, and each goes out when somebody is five steps away.
        if (w.Hour is > 5 and < 19.2f || far > 140) return; float glow = Math.Clamp(Homestead.Glow(canvas) * 1.6f, .15f, 1);
        for (int i = 0; i < 4; i++)
        {
            float t = canvas.Time * .7f + i * 2.3f; var p = Middle + At(On(3.1f + i * 1.12f, .30f * Sin(t * .6f)), 1.05f + .10f * Sin(t)); float near = Vector3.Distance(canvas.Eye, p), on = Math.Clamp((near - 5.5f) / 2, 0, 1); if (on <= 0) continue; float beat = on * (1 + .12f * Sin(t * 9) * Sin(t * 3.7f));
            canvas.Glow(Matrix4x4.CreateScale(.026f * beat, .080f * beat, .026f * beat) * Matrix4x4.CreateTranslation(p)); canvas.Lights.Add(LocalLight.Point(p, new Vector3(1, .60f, .28f) * .85f * glow * beat, 5.5f) with { Scatter = .4f, Falloff = 1.5f });
        }
    }
}
