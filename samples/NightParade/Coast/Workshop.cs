using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Homes;
using static System.MathF;

namespace MantisProject.Coast;

/// <summary>
/// The workshop of the umbrella maker beside the road to the drowned temple. Its front stands open to the road, under a deep roof of boards that stones hold down.
/// Eighty hooks are under that roof, and one of them beside the door. Its numbers: Z to the road, X to the east, Y from the ground up.
/// </summary>
internal static class Workshop
{
    public const float Half = 4.7f, Back = -8.4f, Front = -4.2f, Porch = -1.15f, Floor = .42f, Beam = 2.42f, Wall = 1.5f, Hang = 2.22f, Long = .88f, Wide = .60f;
    private static readonly Vector3 Zero = Island.Isle.Of("umbrellas").At with { Y = Ground.Height(-430, 524) }; // the house stands on the upper end of a yard that falls to the road
    public static Vector3 On(float x, float y, float z) => Zero + new Vector3(x, y, z);
    public static float Low(float x, float z) => Ground.Height(Zero.X + x, Zero.Z + z) - Zero.Y;
    /// <summary>Where feet stand: on the floor of the workshop, or on the land.</summary>
    public static Vector3 Feet(float x, float z) => On(x, z is > Back and < Front && Abs(x) < Half ? Floor : Low(x, z), z);
    public static Matrix4x4 Place(Vector3 at, float turn = 0) => Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(On(at.X, at.Y, at.Z));

    public static readonly Vector3 Lamp = new(-2.9f, 1.95f, -4.9f), Kneels = new(-1.7f, Floor + .03f, -5.9f), Work = new(-1.7f, Floor, -5.05f), Door = new(3.05f, 1.3f, Front);
    public static readonly Vector3 Tub = new(.10f, .52f + Low(.10f, -.55f), -.55f), Mast = new(7.9f, Low(7.9f, -4.7f), -4.7f), Hub = new(2.5f, 8.7f, -5.0f);
    /// <summary>The hook beside the door.</summary>
    public static readonly Vector3 Hers = new(2.18f, 2.02f, Front + .10f);
    /// <summary>The hook on the other side of the door. Behind it the boards are still pale in the shape of an umbrella that hung there for years.</summary>
    public static readonly Vector3 Lost = new(4.22f, 2.02f, Front + .10f);
    private static float Dice(int k) => Maker.Dice(k, 1070);

    /// <summary>The first pole ends beside the door, and all three have a gap where one goes in.</summary>
    private static float Along(int i) { float x = -4.32f + i % 20 * (i < 20 ? .252f : .408f); return x < -1.85f ? x : x + .85f; }
    /// <summary>Where the umbrellas hang by the loop at their tops: sixty on three poles under the front of the roof, the others along the back. The last one is beside the door.</summary>
    public static readonly Vector3[] Hooks = [.. Enumerable.Range(0, 60).Select(i => new Vector3(Along(i) + .04f * (Dice(i) - .5f), Hang + .04f * Dice(i + 100), Front + .55f + i / 20 * 1.0f)), .. Enumerable.Range(0, 19).Select(i => new Vector3(-4.3f + i * .30f, Hang + .12f, Back + .42f)), Hers];

    // ---------------------------------------------------------------- what it is made of

    private static readonly Look Plank = new("cedar", new Wear(.7f, .5f, .22f, .5f) { Uneven = 1, Tint = new(.70f, .66f, .60f, 1) }), Post = new("cedar", new Wear(.6f, .5f, .15f, .4f) { Uneven = 1, Relief = 1.2f, Tint = new(.56f, .48f, .40f, 1) }), Inner = new("cedar", new Wear(.25f, .45f) { Uneven = .8f, Tint = new(.74f, .60f, .46f, 1) }), Weight = new("fieldstone", new Wear(.4f, .4f, .5f) { Uneven = 1, Tint = new(.85f, .85f, .82f, 1) }, .6f, true);
    /// <summary>Oiled paper. Each umbrella brings its own color.</summary>
    private static readonly Look Oiled = new("washi", new Wear(.42f, .30f) { Both = true, Uneven = .9f, Relief = 1.5f, Tint = new(1, .94f, .84f, .7f), Thin = new(.20f, .145f, .085f) });
    /// <summary>The same without the shine of the oil, so that from the side one sees the color and not the sky in it.</summary>
    private static readonly Look Dull = new("washi", new Wear(.42f, 0) { Both = true, Uneven = .9f, Relief = 1.5f, Tint = new(1, .94f, .84f, 1), Thin = new(.20f, .145f, .085f) });

    // ---------------------------------------------------------------- an umbrella

    private const int Ribs = 28;
    private static Vector3 Skin(float u, float v) { float a = u * Tau, r = Wide * v, sag = .014f * v * Abs(Sin(a * Ribs / 2)); return new(Cos(a) * (r - sag * .4f), Long - .20f * Pow(v, 1.12f) - sag, Sin(a) * (r - sag * .4f)); }
    /// <summary>Where the ribs lie under the paper it is darker, the oil has dried in blots, and the edge is worn by weather.</summary>
    private static float Used(float u, float v, float round) { float rib = Pow(Abs(Cos(PI * u * Ribs)), 10), blot = Maker.Wave(Cos(u * Tau) * v * round + 3, Sin(u * Tau) * v * round, 1410), small = Maker.Wave(Cos(u * Tau) * v * round * 3, Sin(u * Tau) * v * round * 3 + 5, 1411); return (.88f + .12f * v) * (1 - .34f * rib) * (1 - .30f * Easing.Smooth(Math.Clamp((blot - .1f) * 4, 0, 1))) * (1 + .16f * small) * (v > .93f ? .62f : 1); }
    private static void Sheets(Maker m, bool ring, Look? look = null) => m.Sheet(look ?? Oiled, (u, v) => Skin(u, .05f + .95f * v), Ribs * 4, ring ? 14 : 12, Vector3.UnitY, (u, v) => new(u * 3, v * .6f), (u, v) => new((ring && v is > .54f and < .78f ? new Vector3(1.65f, 1.55f, 1.35f) : Vector3.One) * Used(u, v, 2.2f), 1), (_, _, n) => n.Y < 0 ? -n : n);
    private static void Frame(Maker m)
    {
        for (int i = 0; i < Ribs; i++) { float u = i / (float)Ribs; m.Tube(Looks.Bamboo, [Skin(u, .06f) - new Vector3(0, .008f, 0), Skin(u, .99f) - new Vector3(0, .006f, 0)], _ => .0036f, null, 3); if (i % 2 == 0) m.Tube(Looks.Bamboo, [new(Cos(u * Tau) * .028f, Long - .30f, Sin(u * Tau) * .028f), Skin(u, .52f) - new Vector3(0, .012f, 0)], _ => .003f, null, 3); }
        Stick(m); m.Turned(Looks.Black, new(0, Long - .32f, 0), [new(.013f, 0), new(.032f, .004f), new(.032f, .028f), new(.013f, .032f)], null, 10);
    }
    private static void Stick(Maker m) { m.Tube(Looks.Bamboo, [new(0, 0, 0), new(0, Long - .02f, 0)], _ => .0125f, null, 8, null, 0, true); m.Turned(Looks.Black, new(0, Long - .035f, 0), [new(.040f, 0), new(.044f, .02f), new(.026f, .055f), new(.012f, .07f), new(0, .073f)], null, 10); m.Tube(Looks.Rope, [new(0, Long + .02f, 0), new(.014f, Long + .055f, 0), new(0, Long + .075f, 0), new(-.014f, Long + .055f, 0), new(0, Long + .02f, 0)], _ => .003f, null, 4); m.Turned(Looks.Rope, new(0, .10f, 0), [new(.013f, 0), new(.017f, .004f), new(.017f, .15f), new(.013f, .155f)], null, 8); }
    private static void Shut(Maker m, bool ring, Vector3? tint = null) => m.Sheet(Oiled, (u, v) => { float a = u * Tau, r = .014f + .034f * Pow(Sin(Min(1, v * .62f + .06f) * PI), .7f) + .010f * v, pleat = 1 + .20f * Cos(a * 12); return new(Cos(a) * r * pleat, Long - .03f - v * .64f, Sin(a) * r * pleat); }, 48, ring ? 9 : 5, Vector3.UnitX, (u, v) => new(u * .3f, v * .6f), (u, v) => new((ring && v is > .54f and < .78f ? new Vector3(1.65f, 1.55f, 1.35f) : tint ?? Vector3.One) * (.72f + .28f * Cos(u * Tau * 12)), 1), (u, _, n) => Vector3.Dot(n, new(Cos(u * Tau), 0, Sin(u * Tau))) < 0 ? -n : n);

    /// <summary>One shape for all that are open and one for all that are shut, without and with a ring, to be drawn many times at once.</summary>
    public static readonly House[] Open = [new("umbrella-open", (m, _, _) => { Sheets(m, false); }, 1), new("umbrella-open-ring", (m, _, _) => { Sheets(m, true); }, 1)], Closed = [new("umbrella-shut", (m, _, _) => { Shut(m, false); }, .6f), new("umbrella-shut-ring", (m, _, _) => { Shut(m, true); }, .6f)];
    /// <summary>What people hold over their heads in the towns, see <see cref="Rain"/>.</summary>
    public static readonly House[] Over = [new("umbrella-over", (m, _, _) => { Sheets(m, false, Dull); }, 1), new("umbrella-over-ring", (m, _, _) => { Sheets(m, true, Dull); }, 1)];
    public static readonly House Under = new("umbrella-frame", (m, _, _) => Frame(m), 1), Handle = new("umbrella-stick", (m, _, _) => Stick(m), .6f);

    /// <summary>Hers: darker paper, and a hole that somebody has closed with a round patch and small stitches, so well that one takes it for an eye. Now and then it is one.</summary>
    public static readonly House[] Mended = [.. new[] { false, true }.Select(sees => new House(sees ? "umbrella-eye-open" : "umbrella-eye", (m, _, _) =>
    {
        Shut(m, false, new(.30f, .15f, .085f)); Stick(m); var at = new Vector3(0, Long - .36f, .062f); Vector3 On(float x, float y) => at + new Vector3(x, y, .004f - (x * x + y * y * .3f) * 5.5f);
        m.Sheet(Looks.Pane, (u, v) => { float a = u * Tau, r = v * .036f; return On(Cos(a) * r, Sin(a) * r * 1.05f); }, 24, 5, Vector3.UnitZ, (u, v) => new(u * .1f, v * .1f), (_, v) => new(new Vector3(1.0f, .92f, .78f) * (.75f + .25f * v), 1)); for (int i = 0; i < 18; i++) { float a = i * Tau / 18; m.Tube(Looks.Thread, [On(Cos(a) * .031f, Sin(a) * .032f) + new Vector3(0, 0, .002f), On(Cos(a) * .042f, Sin(a) * .044f) + new Vector3(0, 0, .001f)], _ => .0011f, null, 4); }
        if (!sees) { m.Tube(Looks.Brush, [On(-.024f, -.002f) + new Vector3(0, 0, .002f), On(-.010f, -.010f) + new Vector3(0, 0, .003f), On(.010f, -.010f) + new Vector3(0, 0, .003f), On(.024f, -.002f) + new Vector3(0, 0, .002f)], t => .0018f - .0008f * Abs(t * 2 - 1), null, 5); return; }
        m.Sheet(Looks.Clean, (u, v) => { float a = u * Tau, r = v * .024f; return On(Cos(a) * r, Sin(a) * r * .72f) + new Vector3(0, 0, .002f); }, 20, 3, Vector3.UnitZ, (u, v) => new(u * .1f, v * .1f), (_, _) => new(1.5f, 1.45f, 1.35f, 1)); m.Sheet(Looks.Water, (u, v) => { float a = u * Tau, r = v * .0125f; return On(Cos(a) * r, Sin(a) * r) + new Vector3(0, 0, .0036f + .003f * (1 - v * v)); }, 18, 4, Vector3.UnitZ, (u, v) => new(u, v)); m.Tube(Looks.Brush, [.. Enumerable.Range(0, 13).Select(i => { float a = i * PI / 12; return On(Cos(a) * .026f, Sin(a) * .0195f) + new Vector3(0, 0, .003f); })], t => .0022f - .0012f * Abs(t * 2 - 1), null, 5);
    }, .6f))];

    /// <summary>The red one of the road under the maples has two wooden sandals again, and they stand below its hook.</summary>
    public static readonly House Pair = new("umbrella-pair", (m, _, _) => { foreach (int s in (int[])[-1, 1]) Things.Put(m, new(Lost.X + s * .075f, Low(Lost.X, Front + .28f), Front + .28f), .12f * s, Island.Wayside.Geta); }, .4f);

    // ---------------------------------------------------------------- the workshop

    public static readonly House Built = new("umbrella-house", (m, fine, inside) => { Walls(m, fine); Roof(m, fine); Bench(inside, fine); if (!m.Coarse) m.Less(.7f); }, 7) { Plain = 45 };
    /// <summary>What he works on: an open umbrella on its side, half of it without paper.</summary>
    public static readonly House Begun = new("umbrella-begun", (m, _, _) => { m.Sheet(Oiled, (u, v) => Skin(u * .58f, .05f + .95f * v), 34, 6, Vector3.UnitY, (u, v) => new(u * 2, v * .6f), (_, _) => new(1.5f, 1.42f, 1.25f, 1), (_, _, n) => n.Y < 0 ? -n : n); Frame(m); }, 1);
    /// <summary>The paper of the door, bright from inside after dark.</summary>
    public static readonly House Pane = new("umbrella-door", (m, _, _) => { foreach (int s in (int[])[-1, 1]) m.Sheet(Looks.Lit, (u, v) => new(Door.X + s * .36f + (u - .5f) * .62f, Floor + .52f + v * 1.22f, Front + .004f), 6, 10, Vector3.UnitZ, (u, v) => new(u * .62f, v * 1.2f), (u, v) => new(Vector3.Lerp(new(.55f, .36f, .19f), new(1.4f, 1.0f, .62f), Exp(-Pow((v - .30f) * 1.8f, 2) - Pow(u - .5f + s * .3f, 2) * 2)), 1)); }, 3) { Layers = 1 << 5 };

    internal static IEnumerable<Action> Parts() { foreach (var house in (House[])[Built, Yard, Vast, Begun, Pane, Paper, Pair, Under, Handle, .. Open, .. Closed, .. Mended]) yield return () => { while (house.Ahead()) { } }; }
    /// <summary>What lies about in the yard: bamboo of many lengths, stones to the door, and two posts with a line for the paper.</summary>
    public static readonly House Yard = new("umbrella-yard", (m, fine, _) =>
    {
        Vector3 At(float x, float y, float z) => new(x, Low(x, z) + y, z);
        // Whole canes lean at the west wall, and on two trestles lie the ones he splits next.
        for (int i = 0; i < 13; i++) { int k = 820 + i * 5; float z = -7.9f + i * .27f; var foot = At(-Half - .75f - .35f * Dice(k), 0, z + .2f * Dice(k + 1)); m.Bamboo(Looks.Bamboo, foot, new(-Half - .10f, 1.95f + .20f * Dice(k + 2), z + .5f * (Dice(k + 3) - .5f)), .022f + .016f * Dice(k + 4), Vector3.Lerp(new(.75f, 1.0f, .55f), new(1.1f, 1.0f, .8f), Dice(k + 2))); }
        foreach (float x in (float[])[-8.1f, -6.3f]) foreach (int s in (int[])[-1, 1]) { m.Log(Post, At(x, -.1f, 1.0f + s * .34f), At(x, .72f, 1.0f - s * .08f), .035f, .03f); } for (int i = 0; i < 7; i++) m.Bamboo(Looks.Bamboo, At(-8.9f - .3f * Dice(i + 860), 0, 1) with { Y = Low(-7.2f, 1) + .67f + .05f * (i % 2) + .03f * Dice(i + 870), Z = .80f + i * .066f }, At(-5.5f + .5f * Dice(i + 880), 0, 1) with { Y = Low(-7.2f, 1) + .68f + .05f * (i % 2), Z = .80f + i * .068f }, .030f, new Vector3(.8f, 1.0f, .6f) * (.85f + .3f * Dice(i + 890)));
        // Split bamboo and shavings beside the block.
        m.Log(Post, At(-5.3f, -.05f, 2.6f), At(-5.3f, .40f, 2.6f), .23f, .22f, default, null, .05f, 16); for (int i = 0; i < 46; i++) { int k = 900 + i * 4; float a = Dice(k) * Tau, r = .35f + .8f * Dice(k + 1), x = -5.3f + r * Cos(a), z = 2.6f + r * Sin(a), l = .08f + .26f * Dice(k + 2), b = Dice(k + 3) * Tau; fine.Tube(Looks.Bamboo, [At(x, .012f, z), At(x + l * .5f * Cos(b), .03f * Dice(k), z + l * .5f * Sin(b)), At(x + l * Cos(b), .010f, z + l * Sin(b))], _ => .006f, new(1.2f, 1.15f, .9f), 4); }
        for (int i = 0; i < 9; i++) { float z = -3.35f + i * 1.28f; m.Slab(Looks.Field, At(-1.4f + .25f * z / 2 + .22f * (Dice(i + 940) - .5f), .015f, z), new(.62f + .2f * Dice(i + 941), .09f, .46f + .12f * Dice(i + 942)), i + 20, Vector3.One * (.75f + .25f * Dice(i + 943)), 5, sides: 10); }
        foreach (float x in (float[])[6.1f, 9.3f]) { m.Log(Post, At(x, -.2f, .4f), At(x, 2.05f, .4f), .045f, .038f, default, null, .05f, 9); m.Bamboo(Looks.Cane, At(x, 1.9f, .4f), At(x, 1.9f, 1.5f) with { Y = Low(x, .4f) + 1.9f }, .018f); m.Log(Post, At(x, -.2f, 1.5f), At(x, 0, 1.5f) with { Y = Low(x, .4f) + 2.0f }, .045f, .038f, default, null, .05f, 9); }
        foreach (float z in (float[])[.4f, 1.5f]) m.Bamboo(Looks.Cane, new(5.8f, Low(7.7f, .4f) + 1.94f, z), new(9.6f, Low(7.7f, .4f) + 1.95f, z), .02f); Things.Put(m, At(5.35f, 0, -1.6f), .4f, q => Things.Tub(q, .22f, .36f, false, 0)); Things.Put(m, At(-6.3f, 0, -3.1f), 1.45f, q => Things.Firewood(q, 2.0f, .8f, .42f)); if (!m.Coarse) m.Less(.7f);
    }, 11) { Plain = 45 };
    /// <summary>The umbrella as wide as a room that leans over the whole workshop, so that one knows from the road what is made here. Persimmon has dyed it, some of its fields are mended with other paper, and one has torn.</summary>
    public static readonly House Vast = new("umbrella-vast", (m, fine, _) =>
    {
        const float wide = 6.1f, falls = 2.0f; const int ribs = 22; var axis = Vector3.Normalize(Hub - Mast); var side = Vector3.Normalize(Vector3.Cross(axis, Vector3.UnitZ)); var ahead = Vector3.Cross(side, axis); Vector3 Out(float a) => side * Cos(a) + ahead * Sin(a);
        // Between two ribs the paper hangs, and at the edge each field ends in a bow.
        Vector3 At(float u, float v) { float a = u * Tau, hangs = Abs(Sin(a * ribs / 2)), l = wide * v * (1 - .055f * hangs * v); return Hub + Out(a) * l - axis * (falls * Pow(v, 1.25f) + .26f * hangs * v * v); } const int torn = 15;
        Vector3 Dye(int f) => f is 3 or 9 or 10 or 18 ? new(.80f, .58f, .30f) : f == 13 ? new(.13f, .19f, .30f) : new Vector3(.60f, .185f, .060f) * (.82f + .36f * Dice(f + 1000));
        for (int f = 0; f < ribs; f++) { int own = f; var dye = Dye(f); float ends = f == torn ? .46f : 1; m.Sheet(Oiled, (u, v) => At((own + u * .9999f) / ribs, .03f + (ends - .03f) * v - (own == torn ? .10f * v * Abs(Sin(u * 9)) : 0)), m.Coarse ? 3 : 8, m.Coarse ? 4 : 14, axis, (u, v) => new(u * 1.7f, v * 6), (u, v) => { float on = .03f + (ends - .03f) * v; return new((on is > .60f and < .76f ? new Vector3(1.05f, .92f, .66f) : on > .955f ? new Vector3(.10f, .06f, .05f) : dye) * (.86f + .14f * Sin(PI * u)) * (.92f + .16f * Dice(own * 9 + (int)(v * 7) + 1040)), 1); }, (_, _, n) => Vector3.Dot(n, axis) < 0 ? -n : n); }
        // What is left of the torn field hangs down.
        fine.Sheet(Oiled, (u, v) => At((torn + .15f + .5f * u) / ribs, .46f) - Vector3.UnitY * (1.7f * v) + ahead * (.12f * Sin(v * 5 + u * 2)), 3, 8, side, (u, v) => new(u * .7f, v * 1.7f), (_, _) => new(Dye(torn), 1));
        var ring = Hub - axis * 3.3f; for (int i = 0; i < ribs; i++) { float u = i / (float)ribs; m.Tube(Looks.Bamboo, [At(u, .02f) - axis * .05f, At(u, .5f) - axis * .06f, At(u, 1.015f) - axis * .02f], t => .055f - .02f * t, new(.95f, .80f, .55f), m.Coarse ? 4 : 6, null, 0, true); m.Tube(Looks.Bamboo, [ring + Out(u * Tau) * .22f, At(u, .53f) - axis * .10f], _ => .036f, new(.80f, .62f, .40f), m.Coarse ? 3 : 5); }
        m.Turned(Looks.Black, ring - axis * .22f, [new(.20f, 0), new(.34f, .05f), new(.34f, .34f), new(.20f, .40f)], null, 16, Leans(axis)); m.Turned(Looks.Black, Hub - axis * .16f, [new(.46f, 0), new(.50f, .16f), new(.30f, .42f), new(.13f, .56f), new(.16f, .74f), new(.05f, .92f), new(0, .94f)], null, 16, Leans(axis));
        // Three canes as thick as a leg, bound together, and stones round their foot.
        for (int k = 0; k < 3; k++) { var off = Out(k * Tau / 3) * .12f; m.Bamboo(Looks.Bamboo, Mast - axis * .6f + off, Hub - axis * .1f + off * .7f, .125f, new Vector3(.95f, .88f, .60f) * (.85f + .12f * k)); } foreach (float t in (float[])[.09f, .22f, .37f, .52f]) for (int k = 0; k < 4; k++) m.Tube(Looks.Rope, [.. Enumerable.Range(0, 17).Select(i => Vector3.Lerp(Mast, Hub, t) + axis * (.075f * k) + Out(i * Tau / 16) * .275f)], _ => .042f, new(.95f, .85f, .62f), 6);
        for (int i = 0; i < 6; i++) { float a = i * Tau / 6 + .3f, x = Mast.X + .72f * Cos(a), z = Mast.Z + .72f * Sin(a), size = .62f + .4f * Dice(i + 1060); Crag.Cut(m, Ledges.Reef, Crag.Slab(new(x, Low(x, z) - .25f, z), new(size, size * .9f, size * .8f), Quaternion.CreateFromYawPitchRoll(a, .2f, .15f), 1070 + i), .05f, (_, n, rim) => new(Ledges.Lit(n, rim) * .9f, 1)); }
        // Ropes hold it against the wind.
        foreach (var (u, x, z) in ((float, float, float)[])[(.30f, 10.6f, 1.8f), (.86f, 9.6f, -9.4f)]) { var to = new Vector3(x, Low(x, z) + .25f, z); m.Tube(Looks.Rope, [Vector3.Lerp(Mast, Hub, .54f), Vector3.Lerp(Vector3.Lerp(Mast, Hub, .54f), to, .5f) - new Vector3(0, .18f, 0), to], _ => .028f, null, 6); m.Log(Post, to - new Vector3(0, .5f, 0), to + new Vector3(.12f, .28f, 0), .085f, .07f, default, null, .05f, 9); }
    }, 9) { Plain = 60 };
    private static Quaternion Leans(Vector3 axis) { var turn = Vector3.Cross(Vector3.UnitY, axis); return Quaternion.Normalize(new(turn, 1 + axis.Y)); }
    /// <summary>Paper that has been oiled hangs in the yard while it is dry.</summary>
    public static readonly House Paper = new("umbrella-paper", (m, _, _) => { float top = Low(7.7f, .4f) + 1.965f; for (int i = 0; i < 8; i++) { float x0 = 6.25f + i % 4 * .78f, z = i < 4 ? .4f : 1.5f, turn = .16f * (Dice(i + 960) - .5f); var tint = new[] { new Vector3(1.0f, .80f, .50f), new(.80f, .42f, .20f), new(.95f, .72f, .42f), new(.62f, .10f, .07f) }[(i * 3 + i / 4) % 4]; m.Sheet(Oiled, (u, v) => new(x0 + u * .68f, top - 1.32f * v, z + .03f + (.05f * Sin(u * 7 + i) + turn) * v * v + .02f * Sin(v * 9 + i * 2) * v), 14, 16, Vector3.UnitZ, (u, v) => new(u * .7f, v * 1.3f), (_, v) => new(tint * (.9f + .1f * v), 1)); m.Sheet(Oiled, (u, v) => new(x0 + u * .68f, top - .20f * v, z - .03f - .01f * v), 6, 2, -Vector3.UnitZ, (u, v) => new(u * .7f, v * .2f), (_, _) => new(tint, 1)); } }, 11);

    public static void Solids(Plan plan)
    {
        Blown.Solids(plan); Carps.Solids(plan);
        void Box(float x, float z, float wide, float deep, float low, float high) => plan.Box(On(x, low, z), new(wide, high - low, deep), 0, default);
        Box(0, (Back + Front) / 2, 2 * Half, Front - Back, -.6f, Floor); Box(-1.4f, Front + .32f, 1.5f, .42f, -.5f, .21f); Box(0, Back, 2 * Half, .16f, 0, 3); foreach (int s in (int[])[-1, 1]) Box(s * Half, (Back + Front) / 2, .16f, Front - Back, 0, 3); Box((Wall + Half) / 2, Front, Half - Wall, .14f, 0, 3); Box(Wall, (Back + Front) / 2, .14f, Front - Back, 0, 3);
        for (int i = 0; i < 4; i++) plan.Post(On(-Half + .1f + i * (2 * Half - .2f) / 3, -.5f, Porch), .10f, 3); Box(Tub.X, Tub.Z, .62f, .62f, -.6f, .3f); plan.Post(On(Mast.X, Mast.Y, Mast.Z), .24f, 3); foreach (float x in (float[])[6.1f, 9.3f]) foreach (float z in (float[])[.4f, 1.5f]) plan.Post(On(x, Low(x, z), z), .06f, 2); Box(-7.2f, 1, 2.6f, .6f, -.4f, .5f); plan.Post(On(-5.3f, Low(-5.3f, 2.6f), 2.6f), .24f, .4f); Box(-6.3f, -3.1f, .7f, 1.7f, 0, .9f); Box(Work.X, Work.Z, 1.0f, .8f, 0, Floor + .7f); Box(-4.2f, -6.2f, .8f, 2.6f, 0, Floor + .6f);
    }

    private static void Walls(Maker m, Maker fine)
    {
        // Upright boards of many widths, with narrow ones over the gaps.
        void Boards(Vector3 a, Vector3 b, Vector3 out_, float low, float high, int seed)
        {
            float far = Vector3.Distance(a, b); var on = (b - a) / far; int k = seed; for (float s = 0; s < far - .02f; k++) { float w = Min(.24f + .20f * Dice(k), far - s); var p = a + on * (s + w / 2) + out_ * .008f * Dice(k + 7); m.Timber(Plank, p with { Y = low - .03f * Dice(k + 9) }, p with { Y = high }, w - .006f, .026f, on, new Vector3(1.05f, 1, .93f) * (.65f + .5f * Dice(k + 11)), .003f, default, .005f); s += w; if (s < far - .05f) { var q = a + on * s + out_ * .022f; m.Timber(Plank, q with { Y = low }, q with { Y = high }, .045f, .016f, on, Vector3.One * (.6f + .4f * Dice(k + 13)), .002f, default, .004f); } }
            foreach (float y in (float[])[low + .35f, high - .30f]) m.Timber(Post, a with { Y = y } - out_ * .035f, b with { Y = y } - out_ * .035f, .07f, .035f, Vector3.UnitY);
        }
        Boards(new(-Half, 0, Back), new(Half, 0, Back), -Vector3.UnitZ, -.25f, Beam, 0); Boards(new(-Half, 0, Front), new(-Half, 0, Back), -Vector3.UnitX, -.25f, Beam, 200); Boards(new(Half, 0, Back), new(Half, 0, Front), Vector3.UnitX, -.25f, Beam, 400); Boards(new(Wall, 0, Front), new(2.40f, 0, Front), Vector3.UnitZ, -.12f, Beam, 600); Boards(new(3.80f, 0, Front), new(Half, 0, Front), Vector3.UnitZ, -.12f, Beam, 700);
        m.Sheet(Inner, (u, v) => { float w = v < .06f ? .010f : v > .80f ? .012f : .040f + .012f * Sin((v - .06f) / .74f * PI); return new(Lost.X + (u * 2 - 1) * w, Lost.Y - .02f - v * Long, Front + .046f); }, 4, 24, Vector3.UnitZ, (u, v) => new(u * .1f, v * .9f), (_, v) => new(new Vector3(1.75f, 1.62f, 1.40f) * (.92f + .08f * v), 1));
        m.Timber(Post, new(2.40f, .16f, Front), new(3.80f, .16f, Front), .50f, .05f, Vector3.UnitY, new(.85f, .8f, .75f)); m.Slab(Looks.Field, new(Door.X, .02f, Front + .36f), new(.95f, .20f, .40f), 7, new(.85f, .85f, .82f), 5, sides: 10);
        // The door slides: a board below, paper in a lattice above.
        foreach (int s in (int[])[-1, 1]) { float x = Door.X + s * .36f, z = Front + s * .02f; m.Box(Inner, new(.70f, .46f, .024f), new Vector3(x, Floor + .27f, z), new(.8f, .7f, .6f), .003f); foreach (int e in (int[])[-1, 1]) m.Timber(Looks.Smoked, new(x + e * .33f, Floor + .03f, z), new(x + e * .33f, Floor + 1.80f, z), .036f, .03f, Vector3.UnitX, null, .001f); foreach (float y in (float[])[.03f, .50f, .82f, 1.14f, 1.46f, 1.78f]) m.Timber(Looks.Smoked, new(x - .34f, Floor + y, z + .003f), new(x + .34f, Floor + y, z + .003f), y is < .6f or > 1.7f ? .036f : .012f, .026f, Vector3.UnitY, null, .001f); foreach (float e in (float[])[-.11f, .11f]) m.Timber(Looks.Smoked, new(x + e, Floor + .5f, z + .003f), new(x + e, Floor + 1.78f, z + .003f), .012f, .022f, Vector3.UnitX, null, .001f); }
        m.Timber(Post, new(2.36f, Floor + 1.86f, Front), new(3.86f, Floor + 1.86f, Front), .10f, .10f, Vector3.UnitY); foreach (float x in (float[])[2.40f, 3.80f, Wall]) m.Timber(Post, new(x, -.2f, Front), new(x, Beam, Front), .10f, .10f, Vector3.UnitX); Boards(new(2.36f, 0, Front), new(3.86f, 0, Front), Vector3.UnitZ, Floor + 1.90f, Beam, 760);
        foreach (int f in (int[])[-1, 1]) m.Flat(Looks.Clay, new(Wall + f * .03f, Floor, Back), new(0, 0, Front - Back), new(0, Beam - Floor, 0), new(f, 0, 0), null, 8, 6, .01f, p => new(Vector3.One * (.80f + .12f * Maker.Wave(p.Z * 2, p.Y * 2, 1071)), 1));
        // Posts and beams, the floor and its step.
        foreach (float z in (float[])[Back, Front, Porch]) for (int i = 0; i < 4; i++) { float x = -Half + .1f + i * (2 * Half - .2f) / 3; if (z == Front && i == 3) continue; bool front = z == Porch; if (front) m.Slab(Looks.Field, new(x, Low(x, z) + .02f, z), new(.36f, .20f, .34f), i, new(.8f, .8f, .78f), 4, sides: 10); m.Timber(Post, new(x, front ? Low(x, z) + .10f : -.2f, z), new(x, Beam + (front ? -.16f : 0), z), .135f, .135f, Vector3.UnitX, null, .006f, default, .02f); }
        foreach (float z in (float[])[Back, Front, Porch]) m.Log(Post, new(-Half - .5f, Beam + (z == Porch ? -.08f : .08f), z), new(Half + .5f, Beam + (z == Porch ? -.08f : .08f), z), .095f, .085f, new(0, .02f, 0), null, .05f, 12); for (int i = 0; i < 4; i++) { float x = -Half + .1f + i * (2 * Half - .2f) / 3; m.Log(Post, new(x, Beam + .20f, Back - .3f), new(x, Beam + .02f, Porch + .25f), .085f, .075f, new(0, .05f, 0), null, .06f, 11); }
        for (float z = Back + .1f; z < Front - .02f; z += .205f) { int k = (int)(z * 50) + 900; m.Timber(Inner, new(-Half + .05f, Floor - .02f, z + .1f), new(Wall - .02f, Floor - .02f, z + .1f), .20f, .035f, Vector3.UnitZ, Vector3.One * (.75f + .35f * Dice(k)), .002f, default, .004f); } m.Timber(Post, new(-Half, Floor - .10f, Front + .02f), new(Wall, Floor - .10f, Front + .02f), .16f, .05f, Vector3.UnitY); m.Slab(Looks.Granite, new(-1.4f, .02f, Front + .32f), new(1.45f, .38f, .40f), 0, new(.85f, .83f, .80f), 5, p => .02f * Exp(-p.X * p.X * 6), sides: 12);
        // Three poles under the front of the roof and one at the back, with a peg for each of them. The one beside the door is of iron.
        for (int row = 0; row < 3; row++) { float z = Hooks[row * 20].Z; m.Bamboo(Looks.Bamboo, new(-4.45f, Hang + .13f, z), new(row == 0 ? 1.44f : 4.45f, Hang + .14f, z), .026f); foreach (float x in row == 0 ? [-3.0f, 0] : (float[])[-3.0f, 0, 3.0f]) fine.Cord(Looks.Rope, .006f, new Vector3(x, Hang + .13f, z), new Vector3(x, Beam + .10f, z)); }
        m.Bamboo(Looks.Bamboo, new(-4.6f, Hang + .25f, Back + .42f), new(1.4f, Hang + .25f, Back + .42f), .026f); if (!m.Coarse) for (int i = 0; i < 79; i++) { var h = Hooks[i]; fine.Tube(Looks.Smoked, [h + new Vector3(0, .13f, 0), h + new Vector3(.004f, .06f, 0), h + new Vector3(0, .035f, .012f), h + new Vector3(0, .045f, .030f)], _ => .0042f, null, 4); }
        foreach (var h in (Vector3[])[Hers, Lost]) fine.Tube(Looks.Iron, [h + new Vector3(0, .05f, -.09f), h + new Vector3(0, .055f, .01f), h + new Vector3(0, .040f, .035f), h + new Vector3(0, .062f, .055f)], _ => .006f, null, 6);
    }

    /// <summary>Five courses of split boards on each side, held down by poles and by stones that have grown moss.</summary>
    private static void Roof(Maker m, Maker fine)
    {
        const float over = .75f; float ridge = -5.6f, top = 4.15f; foreach (int s in (int[])[-1, 1])
        {
            float eave = s > 0 ? Porch + .75f : Back - .85f, low = s > 0 ? Beam - .06f : Beam + .18f; Vector3 At(float x, float t) => new(x, float.Lerp(low, top, t) - .05f * Sin(t * PI), float.Lerp(eave, ridge, t)); var up = Vector3.Normalize(At(0, 1) - At(0, 0)); var out_ = Vector3.Normalize(Vector3.Cross(up, Vector3.UnitX) * -s); if (out_.Y < 0) out_ = -out_; int courses = s > 0 ? 7 : 5;
            for (int c = 0; c < courses; c++)
            {
                float t0 = c / (float)courses - .012f, t1 = (c + 1.22f) / courses; int k = c * 100 + (s + 1) * 1000; for (float x = -Half - over; x < Half + over - .03f; k++) { float w = Min(.25f + .22f * Dice(k), Half + over - x); m.Timber(Plank, At(x + w / 2, t0 - .012f * Dice(k + 3)) + out_ * (.030f + .012f * Dice(k + 5)), At(x + w / 2, Min(1.0f, t1)) + out_ * .010f, w - .008f, .018f, Vector3.UnitX, new Vector3(1.02f, 1, .95f) * (.55f + .60f * Dice(k + 7)), .003f, default, .004f); x += w; }
                float tb = (c + .42f) / courses; m.Bamboo(Looks.Cane, At(-Half - over, tb) + out_ * .062f, At(Half + over, tb) + out_ * .060f, .022f, new(1.3f, 1.25f, 1.15f)); for (int i = 0; i < 6; i++) { int q = c * 20 + i + (s + 1) * 200 + 5000; if (Dice(q) < .16f) continue; float x = -Half - .3f + i * 2.03f + .5f * (Dice(q + 1) - .5f), r = .27f + .15f * Dice(q + 2); m.Stone(Weight, At(x, tb + .02f) + out_ * (.05f + r * .32f), new(r * 1.25f, r * .75f, r), Dice(q + 3) * 6, .5f, Vector3.One * (.6f + .45f * Dice(q + 4)), m.Coarse ? 6 : 8); }
            }
            // From below: rafters and the undersides of the boards.
            for (int i = 0; i <= 12; i++) { float x = -Half - .5f + i * (2 * Half + 1) / 12; m.Log(Post, At(x, .01f) - out_ * .045f, At(x, .99f) - out_ * .045f, .042f, .036f, default, new(.8f, .74f, .68f), .05f, 7); } m.Sheet(Looks.Smoked, (u, v) => At(float.Lerp(-Half - over, Half + over, u), v) - out_ * .004f, 30, 8, -out_, (u, v) => new(v * 4, u * 10), (u, v) => new(Vector3.One * (.45f + .2f * Maker.Wave(u * 60, v, 1072)), 1));
        }
        m.Log(Post, new(-Half - over - .1f, top + .03f, ridge), new(Half + over + .1f, top + .03f, ridge), .085f, .075f, new(0, -.04f, 0), new(1.2f, 1.15f, 1.05f), .06f, 11); foreach (int s in (int[])[-1, 1]) m.Timber(Plank, new(-Half - over, top + .045f, ridge + s * .12f), new(Half + over, top + .045f, ridge + s * .12f), .26f, .022f, new Vector3(0, -.5f, s), new(.8f, .78f, .74f));
        foreach (int s in (int[])[-1, 1]) m.Sheet(Plank, (u, v) => { float z = float.Lerp(Back, Front, u), high = z < ridge ? float.Lerp(Beam + .1f, top - .08f, (z - Back) / (ridge - Back)) : float.Lerp(top - .08f, Beam + .75f, (z - ridge) / (Front - ridge)); return new(s * (Half - .01f), float.Lerp(Beam - .03f, high, v), z); }, 24, 4, new(s, 0, 0), (u, v) => new(v * 1.5f, u * 4), (u, _) => new(Vector3.One * (.55f + .3f * Maker.Wave(u * 24, 1, 1073)), 1));
    }

    /// <summary>Where he works: rolls of paper, bundles of ribs, pots of paste and oil, and a brush for each.</summary>
    private static void Bench(Maker m, Maker fine)
    {
        for (int i = 0; i < 9; i++) { float x = -4.35f + i % 3 * .15f, y = Floor + .10f + i / 3 * .13f; m.Tube(Looks.Sheet, [new(x + .06f * (i / 3 % 2), y, -7.5f), new(x + .06f * (i / 3 % 2), y, -6.65f)], _ => .062f, new Vector3(.86f, .80f, .68f) * (.8f + .3f * Dice(i + 800)), 14, null, 0, true); }
        for (int b = 0; b < 4; b++) { float x = -4.35f + .22f * (b % 2), z = -5.9f + .5f * (b / 2); for (int i = 0; i < 22; i++) { float a = i * 2.4f, r = .008f * Sqrt(i); m.Tube(Looks.Bamboo, [new(x + r * Cos(a) * 2.2f, Floor + .01f, z + r * Sin(a) * 2.2f), new(x + r * Cos(a) * 1.8f + .05f, Floor + .66f + .02f * Dice(i), z + r * Sin(a) * 1.8f)], _ => .0042f, new(1.1f, 1.05f, .9f), 4); } fine.Lash(Looks.Rope, new(x + .025f, Floor + .36f, z), Vector3.UnitY, .062f, .005f, 4); }
        void Pot(float x, float z, float r, Look what, Vector3 tint) { m.Turned(Looks.Jar, new(x, Floor, z), [new(0, 0), new(r * .8f, 0), new(r, r * .6f), new(r * .95f, r * 1.1f), new(r * .85f, r * 1.1f), new(r * .85f, r * .7f), new(0, r * .7f)], null, 18); m.Sheet(what, (u, v) => new(x + Cos(u * Tau) * v * r * .86f, Floor + r * .78f, z + Sin(u * Tau) * v * r * .86f), 16, 1, Vector3.UnitY, (u, v) => new(u * .1f, v * .1f), (_, _) => new(tint, 1)); fine.Tube(Looks.Bamboo, [new(x + r * .3f, Floor + r * .8f, z), new(x + r * 1.5f, Floor + r * 1.9f, z + .03f)], _ => .006f, null, 6, null, 0, true); }
        Pot(-.75f, -5.15f, .10f, Looks.Clean, new(1.3f, 1.25f, 1.1f)); Pot(-.62f, -5.50f, .08f, Looks.Water, Vector3.One); Pot(-.95f, -5.62f, .07f, Looks.Dyed, new(.7f, .5f, .4f)); Things.Put(m, Kneels - new Vector3(0, .02f, 0), .2f, Things.Seat); Things.Put(m, new(.75f, Floor, -7.4f), .3f, q => Things.Chest(q, .75f, .55f, .42f)); Things.Put(fine, new(.70f, Floor + .57f, -7.35f), .1f, q => Things.Bowl(q, Looks.Bowl, .06f, .05f));
        // The tub for a dry day, with a ladle, and a second one that nobody has used for a long time, hung over a nail.
        Things.Put(m, new(Tub.X, Low(Tub.X, Tub.Z) - .01f, Tub.Z), .4f, q => Things.Tub(q, .27f, .46f, false, .80f)); Things.Put(fine, new(Tub.X + .04f, Tub.Y - .03f, Tub.Z), .9f, Things.Ladle); Things.Put(fine, new(1.92f, 1.62f, Front + .055f), 0, q => { q.At = Matrix4x4.CreateRotationZ(-PI / 2) * q.At; Things.Ladle(q); });
        foreach (int s in (int[])[-1, 1]) Things.Put(fine, new(-1.62f, .225f, Front + .32f + s * .07f), PI / 2 + .1f * s, q => Things.Sandal(q, .245f));
        // His lamp.
        var at = Lamp; fine.Cord(Looks.Rope, .004f, at + new Vector3(0, .15f, 0), at with { Y = Beam + .15f }); foreach (float y in (float[])[-.165f, .155f]) foreach (int s in (int[])[-1, 1]) { fine.Timber(Looks.Smoked, at + new Vector3(-.115f, y, s * .105f), at + new Vector3(.115f, y, s * .105f), .016f, .016f, Vector3.UnitY, null, .001f); fine.Timber(Looks.Smoked, at + new Vector3(s * .105f, y, -.115f), at + new Vector3(s * .105f, y, .115f), .016f, .016f, Vector3.UnitY, null, .001f); }
    }
}
