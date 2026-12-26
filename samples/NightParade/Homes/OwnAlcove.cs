using System.Numerics;
using Mantis.Rendering;
using static System.MathF;
using static MantisProject.Homes.Things;

namespace MantisProject.Homes;

/// <summary>
/// The alcove in the hut. From behind one sees that the house is deeper there than the room, and in the room are only four old boards. Whoever breaks them out finds what the teacher has shut away:
/// a shelf, and on the wall the clean place where a scroll hung for many years. Here stands one thing for each great hunt.
/// </summary>
internal static class OwnAlcove
{
    private const float Ken = Mountain.Hermit.Ken, X = Mountain.Hermit.X, Z = Mountain.Hermit.Z, F = Mountain.Hermit.F, Plate = Mountain.Hermit.Plate, Deep = .56f, Left = -X + .12f, Right = -X + Ken - .10f, Low = F + .44f, High = F + 1.74f;
    private static float Dice(int k) => Maker.Dice(k, 2530); private static float Smooth(float a, float b, float x) { x = Math.Clamp((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x); }
    public static Vector3 Middle => new((Left + Right) / 2, (Low + High) / 2, -Z); public const int Boards = 4;
    private static readonly Look Soot = new("clay", new Wear(.25f, 0) { Uneven = .7f, Relief = .8f, Tint = new(.70f, .64f, .58f, .9f) }), Plank = new("cedar", new Wear(.6f, .1f, .12f) { Uneven = 1, Relief = 1.3f, Tint = new(.40f, .34f, .29f, 1) }), Bare = new("hinoki", new Wear(.35f, .15f) { Uneven = .8f, Tint = new(.80f, .62f, .46f, 1) });

    /// <summary>The wall of the house at this place, half a step further out than the others, and the recess behind the boards. Drawn with the hut.</summary>
    public static void Outside(Maker m, Maker inside)
    {
        Mountain.Hermit.Clay(m, new Maker(), Farmhouse.Back(-X + Ken, -Z - Deep), F - .02f, Plate - .04f, true); foreach (float x in (float[])[-X, -X + Ken]) { m.Flat(Looks.Clay, new(x, F - .3f, -Z - Deep), new(0, 0, Deep), new(0, Plate - F + .28f, 0), new(x < -1.5f ? -1 : 1, 0, 0), new(.60f, .57f, .52f), 4, 8, .006f); m.Timber(Looks.Cedar, new(x, .1f, -Z - Deep), new(x, Plate + .02f, -Z - Deep), .11f, .11f, Vector3.UnitX, new(.52f, .47f, .42f), .006f, default, .010f); }
        float back = -Z - Deep + .05f, wide = Right - Left;
        // Forty years of smoke came through the gaps between the boards. Where the scroll hung the clay is as pale as on the first day.
        inside.Sheet(Soot, (u, v) => new(Left - .1f + u * (wide + .2f), Low - .05f + v * (High - Low + .2f), back + .004f * Maker.Wave(u * 7, v * 5, 2531)), 150, 110, Vector3.UnitZ, (u, v) => new(u * (wide + .2f), -v * (High - Low + .2f)), (u, v) =>
        {
            float x = Left - .1f + u * (wide + .2f), y = Low - .05f + v * (High - Low + .2f); float tone = .62f + .16f * Maker.Wave(x * 2.4f, y * 1.8f, 2532) - .20f * Smooth(High - .5f, High, y); for (int i = 1; i < Boards; i++) tone *= 1 - .34f * Exp(-Pow((x - (Left + wide * i / Boards)) / .035f, 2));
            float dx = Abs(x - Middle.X) - .165f, dy = Abs(y - (Low + .74f)) - .49f, d = Max(dx, dy) + .004f * Maker.Wave(x * 26, y * 26, 2533), rod = Max(Abs(x - Middle.X) - .205f, Abs(y - (Low + .245f)) - .014f); return new(Vector3.Lerp(new Vector3(1.04f, 1, .96f) * tone, new(1.62f, 1.55f, 1.42f), Smooth(.007f, -.007f, Min(d, rod))), 1);
        });
        foreach (int s in (int[])[-1, 1]) { float x = s < 0 ? Left - .06f : Right + .04f; inside.Flat(Soot, new(x, Low - .05f, back), new(0, 0, Deep), new(0, High - Low + .2f, 0), new(-s, 0, 0), new(.66f, .62f, .56f), 5, 8, .004f); }
        inside.Flat(Looks.Smoked, new(Left - .1f, High + .1f, back), new(wide + .2f, 0, 0), new(0, 0, Deep), -Vector3.UnitY, new(.5f));
        // The shelf is one thick board of zelkova. The wall over it and below it is that of the room.
        inside.Timber(Looks.Pillar, new(Left - .08f, Low - .036f, -Z - Deep / 2 + .04f), new(Right + .06f, Low - .036f, -Z - Deep / 2 + .04f), Deep - .02f, .072f, Vector3.UnitZ, new(.80f, .66f, .54f), .002f, default, .006f); inside.Timber(Looks.Smoked, new(-X, High + .05f, -Z), new(-X + Ken, High + .05f, -Z), .11f, .12f, Vector3.UnitY, null, .004f);
        foreach (var (y0, y1) in ((float, float)[])[(F, Low - .07f), (High + .10f, Plate - .04f)]) inside.Flat(Soot, new(-X, y0, -Z + .026f), new(Ken, 0, 0), new(0, y1 - y0, 0), Vector3.UnitZ, null, 14, 5, .005f, Mountain.Hermit.Smoked); foreach (var (x0, x1) in ((float, float)[])[(-X, Left), (Right, -X + Ken)]) inside.Flat(Soot, new(x0, Low - .08f, -Z + .026f), new(x1 - x0, 0, 0), new(0, High - Low + .2f, 0), Vector3.UnitZ, null, 2, 9, .003f, Mountain.Hermit.Smoked);
        inside.Timber(Looks.Smoked, new(-X + Ken - .02f, F, -Z + .045f), new(-X + Ken - .02f, Plate, -Z + .045f), .165f, .12f, Vector3.UnitX, null, .004f);
    }

    /// <summary>The boards with which it was shut, from left to right. Damp has eaten them from below, and somebody has once looked through the second one.</summary>
    public static readonly House[] Shut = [.. Enumerable.Range(0, Boards).Select(i => new House("own-board-" + i, (m, _, _) =>
    {
        float wide = (Right - Left + .08f) / Boards, x = Left - .04f + (i + .5f) * wide, foot = Low - .16f, top = High + .13f; float w = wide - .010f - .012f * Dice(i);
        m.Sheet(Plank, (u, v) => { float worn = .055f * Pow(Dice((int)(u * 22) + i * 40), 2) + .03f * Maker.Wave(u * 5 + i * 3, 1, 2534), y = float.Lerp(foot + worn, top, v), knot = i == 1 ? Exp(-(Pow((u - .62f) * w / .022f, 2) + Pow((y - Low - .72f) / .028f, 2))) : 0; return new(x + (u - .5f) * w + .010f * Sin(v * 2.4f + i), y, -Z + .052f + .012f * Maker.Wave(v * 1.4f + i, 2, 2535) + .010f * Cos((u - .5f) * 2.4f) - .05f * knot); }, 34, 70, Vector3.UnitZ, (u, v) => new(v * (top - foot), u * w), (u, v) => { float y = float.Lerp(foot, top, v), knot = i == 1 ? Exp(-(Pow((u - .62f) * w / .020f, 4) + Pow((y - Low - .72f) / .026f, 4))) : 0, wet = Smooth(.55f, 0, y - foot + .18f * Maker.Wave(u * 6 + i * 4, y * 3, 2536)); return new(Vector3.Lerp(new Vector3(1.5f, 1.4f, 1.28f), new(.62f, .56f, .48f), wet) * (.72f + .30f * Dice(i + 9)) * (1 - .93f * knot), 1); });
        foreach (float y in (float[])[Low + .05f, High + .05f]) foreach (int s in (int[])[-1, 1]) m.Turned(Looks.Iron, new(x + s * w * .32f, y, -Z + .064f), [new(.009f, 0), new(.008f, .005f), new(0, .007f)], new(.7f, .45f, .3f), 8, Quaternion.CreateFromAxisAngle(Vector3.UnitX, PI / 2)); for (int k = 0; k < 7; k++) { float q = x + (Dice(k + i * 20 + 60) - .5f) * w; m.Stalk(Plank, new(q, foot + .03f, -Z + .06f), new(q + .01f, foot - .05f * Dice(k + 70 + i * 20), -Z + .062f), .006f, new(.7f, .6f, .5f)); }
    }, 1) { Throws = false })];

    /// <summary>The post at its open side. Nobody would have built a house with it, and for this place one looks for years.</summary>
    private static void Crooked(Maker m, Vector3 a, Vector3 b, Vector3 bow) { m.Log(Bare, a, b, .048f, .040f, bow, new(1.15f, 1.02f, .86f), .16f, 16); var way = b - a; foreach (var (t, s) in ((float, float)[])[(.27f, 1), (.58f, -1), (.79f, .4f)]) { var side = Vector3.Normalize(Vector3.Cross(way, bow)); var p = a + way * t + bow * (4 * t * (1 - t)); m.Stone(Bare, p + side * (s * .036f), new(.055f, .065f, .05f), t * 9, .35f, new(.75f, .60f, .46f), 12); } }
    public static readonly House Post = new("own-post", (m, _, _) => { Crooked(m, new(Right - .02f, Low - .03f, -Z + .015f), new(Right - .06f, High + .02f, -Z + .015f), new(-.070f, 0, .018f)); m.Stone(Looks.Field, new(Right - .02f, Low - .03f, -Z + .015f), new(.14f, .03f, .12f), 1, .3f, null, 12); }, 1) { Throws = false },
        Found = new("own-post-lies", (m, _, _) => Crooked(m, new(0, 0, -.78f), new(.04f, .02f, .62f), new(.085f, .02f, 0)), 1);
    /// <summary>Before one has wiped the shelf.</summary>
    public static readonly House Dust = new("own-dust", (m, _, _) => { m.Sheet(Looks.Ash, (u, v) => new(Left - .02f + u * (Right - Left + .04f), Low + .0018f + .0015f * Maker.Wave(u * 30, v * 9, 2537), -Z - Deep + .08f + v * (Deep - .10f)), 60, 20, Vector3.UnitY, (u, v) => new(u * 1.6f, v * .5f), (u, v) => new(new Vector3(.80f, .74f, .66f) * (.55f + .16f * Maker.Wave(u * 13, v * 5, 2538)), 1)); for (int i = 0; i < 26; i++) { float x = Left + (Right - Left) * Dice(i + 100), z = -Z - .06f - (Deep - .2f) * Dice(i + 130); m.Stalk(Plank, new(x, Low + .006f, z), new(x + .05f * (Dice(i + 160) - .5f), Low + .008f, z + .05f * Dice(i + 190)), .006f, new(1.4f, 1.2f, 1)); } }, 1) { Throws = false };

    // ---------------------------------------------------------------- what stands in it

    private static Vector3 Spot(int i) => new(Left + .17f + i * .132f, Low, -Z - (i % 2 == 0 ? .20f : .36f));
    // A little larger than in a hand, so that one knows them from the hearth.
    private const float Large = 1.45f; public static readonly Vector3 Flame = new(Left + .12f, Low + .062f, -Z - .42f);
    /// <summary>A dish of oil with a wick, in the corner of the shelf. Somebody lights it when it gets dark.</summary>
    public static readonly House Dish = new("own-dish", (m, _, _) => { var p = Flame - new Vector3(0, .062f, 0); m.Turned(Looks.Jar, p, [new(0, .012f), new(.030f, .014f), new(.052f, .030f), new(.056f, .030f), new(.040f, .006f), new(.026f, 0), new(0, 0)], null, 26); m.Tube(Looks.Linen, [p + new Vector3(-.02f, .018f, 0), p + new Vector3(.03f, .024f, .01f), p + new Vector3(.052f, .036f, .015f)], _ => .003f, null, 6); }, .2f) { Throws = false }, Lick = new("own-lick", (m, _, _) => m.Turned(Looks.Ember, new(.052f, -.028f, .015f), [new(0, 0), new(.005f, .006f), new(.0062f, .014f), new(.003f, .028f), new(0, .038f)], new(5, 7, 6), 9), .1f) { Throws = false, Layers = 1 << 5 };
    private static House Thing(string id, Action<Maker> make) => new("own-" + id, (m, _, _) => make(m), .2f) { Throws = false };
    /// <summary>One for each hunt, in the order in which most people meet them.</summary>
    private static readonly (string Hunt, House Thing)[] Kept =
    [
        ("ape", Thing("bell", m =>
        {
            // The bell from the litter, on its red cord. It lies on its side, as something that one has carried in a fist.
            Put(m, new(0, .034f, 0), .5f, q => { q.Turned(Looks.Brass, default, [new(0, .036f), new(.012f, .034f), new(.024f, .024f), new(.030f, .004f), new(.031f, -.006f), new(.026f, -.022f), new(.012f, -.031f), new(0, -.032f)], null, 26); q.Box(Looks.Dark, new(.046f, .004f, .058f), new Vector3(0, -.026f, 0)); q.Tube(Looks.Dyed, [new(0, .036f, 0), new(.006f, .058f, .004f), new(0, .070f, .010f), new(-.007f, .057f, .006f), new(0, .037f, 0)], _ => .0032f, null, 7); foreach (int s in (int[])[-1, 1]) q.Tube(Looks.Dyed, [new(0, .040f, 0), new(s * .020f, .032f, .024f), new(s * .040f, -.020f, .040f), new(s * .052f, -.033f, .066f)], _ => .0028f, null, 6); }, .5f, .9f);
        })),
        ("mill", Thing("cup", m => { m.Turned(Looks.Celadon, default, [new(0, .012f), new(.022f, .013f), new(.044f, .024f), new(.050f, .032f), new(.053f, .033f), new(.054f, .029f), new(.046f, .012f), new(.026f, .004f), new(.022f, 0), new(0, 0)], null, 30); m.Sheet(Looks.Water, (u, v) => new(Cos(u * Tau) * v * .048f, .030f, Sin(u * Tau) * v * .048f), 28, 1, Vector3.UnitY, (u, v) => new(u, v)); m.Stone(Looks.Pebble, new(.075f, .010f, .03f), new(.034f, .022f, .028f), 1, .1f, null, 10); })),
        ("lantern", Thing("candle", m => { m.Turned(Looks.Sheet, new(0, 0, 0), [new(.013f, 0), new(.0135f, .040f), new(.015f, .046f), new(.009f, .047f), new(0, .044f)], new(1.5f, 1.3f, 1.0f), 16); m.Tube(Looks.Coal, [new(0, .043f, 0), new(.002f, .055f, .001f), new(.006f, .061f, .001f)], _ => .0014f, null, 5); m.Turned(Looks.Iron, default, [new(0, .004f), new(.040f, .004f), new(.043f, .008f), new(.045f, .007f), new(.043f, 0), new(0, 0)], null, 24); })),
        ("otama", Thing("pin", m => { m.Box(Looks.Hemp, new(.12f, .008f, .08f), new Vector3(0, .004f, 0), new(.8f, .74f, .68f), .003f); m.Tube(Looks.Black, [.. Enumerable.Range(0, 40).Select(i => { float a = i * Tau / 13; return new Vector3(Cos(a) * (.024f + .0002f * i), .011f + .0002f * i, Sin(a) * (.020f + .0002f * i)); })], _ => .0011f, new(.7f), 5); m.Lash(Looks.Dyed, new(.026f, .013f, 0), Vector3.UnitZ, .005f, .0014f, 4, false); })),
        ("bath", Thing("towel", m => { for (int i = 0; i < 3; i++) { int k = i; m.Sheet(Looks.Linen, (u, v) => { float a = v * Tau, c = Cos(a), s = Sin(a), d = Pow(Pow(Abs(c), 4) + Pow(Abs(s), 4), -.25f); return new((u - .5f) * .12f, .009f + k * .017f + .0085f * s * d + .002f * Maker.Wave(u * 6, v * 5 + k, 2540), .045f * c * d); }, 10, 22, Vector3.UnitY, (u, v) => new(u * .12f, v * .2f), (_, _) => new(.95f, .98f, 1.0f, 1), (u, v, n) => Vector3.Dot(n, new(0, Sin(v * Tau), Cos(v * Tau))) < 0 ? -n : n); } m.Timber(Looks.Dyed, new(-.03f, .053f, -.045f), new(-.03f, .053f, .045f), .008f, .001f, Vector3.UnitX); })),
        ("water", Thing("comb", m =>
        {
            // The comb of the woman who asked for cold water, with one long white hair in it.
            Put(m, new(0, .010f, 0), .35f, q => { float Back(float x) => .030f * Sqrt(Max(0, 1 - Pow(x / .056f, 2))) + .010f; q.Sheet(Looks.Comb, (u, v) => { float x = (u * 2 - 1) * .052f; return new(x, .0045f - .003f * Pow(v * 2 - 1, 2), -v * Back(x)); }, 30, 6, Vector3.UnitY, (u, v) => new(u * .1f, v * .04f), (_, _) => new(1.0f, .78f, .52f, 1)); q.Sheet(Looks.Comb, (u, v) => { float x = (u * 2 - 1) * .052f; return new(x, -.0045f, -v * Back(x)); }, 20, 2, -Vector3.UnitY, (u, v) => new(u * .1f, v * .04f)); for (int i = 0; i < 27; i++) q.Timber(Looks.Comb, new(-.050f + i * .00385f, 0, .001f), new(-.050f + i * .00385f, 0, .034f - .004f * Pow(Abs(i - 13) / 13f, 3)), .0021f, .006f, Vector3.UnitX, new(1.0f, .80f, .55f), .0001f); q.Tube(Looks.Sheet, [new(-.02f, .003f, .020f), new(.012f, .008f, .012f), new(.05f, -.006f, .035f), new(.10f, -.009f, .010f), new(.13f, -.009f, -.03f)], _ => .0006f, new(1.7f), 4); });
        })),
        ("satori", Thing("acorns", m => { for (int i = 0; i < 5; i++) { float s = .75f + .13f * i; Put(m, new(-.045f + i * .023f, .010f * s, .004f * (i % 2)), i, q => { q.Turned(Looks.Pillar, default, [new(0, -.014f), new(.004f, -.012f), new(.008f, -.003f), new(.0078f, .006f), new(0, .008f)], new(1.2f, .85f, .5f), 14); q.Turned(Looks.Cedar, default, [new(.0088f, .003f), new(.0095f, .006f), new(.007f, .011f), new(.0015f, .013f), new(.001f, .017f), new(0, .017f)], new(.7f, .6f, .45f), 14); }, PI / 2 - .1f, 0, s); } })),
        ("sarugami", Thing("tooth", m => { m.Tube(Looks.Clean, [new(-.045f, .010f, 0), new(-.015f, .014f, .012f), new(.018f, .012f, .016f), new(.052f, .006f, .004f)], t => .0105f * Sqrt(Max(.02f, 1 - t * t)), new(1.35f, 1.25f, 1.05f), 14, null, 0, true); m.Lash(Looks.Rope, new(-.034f, .012f, .004f), new(1, .1f, .3f), .011f, .0022f, 4, false); })),
        ("tengu", Thing("feather", m =>
        {
            // It was stuck upright into a clod of earth before the door.
            m.Stone(Looks.Loam, new(0, .012f, 0), new(.055f, .030f, .050f), 1, .6f, null, 14); Vector3 Quill(float t) => new(.030f * t * t, .015f + .20f * t, 0); m.Tube(Looks.Clean, [Quill(0), Quill(.3f), Quill(.6f), Quill(1)], t => .0019f - .0014f * t, null, 6);
            foreach (int s in (int[])[-1, 1]) for (int i = 0; i < 74; i++) { float t = .16f + .84f * i / 74f, l = .026f * Pow(Sin(PI * Pow(t, .8f)), .6f) * (s < 0 ? .7f : 1) + .003f; if (i is 40 or 41 && s > 0) continue; var p = Quill(t); m.Stalk(Looks.Dark, p, p + new Vector3(.012f * s * l / .026f, l * .75f, s * l), .0016f, new(1, 1, 1.3f), new(0, .001f, 0)); }
        })),
        // One of the nineteen bowls from the hall of roots, for whoever filled the grave there.
        ("roots", Thing("bowl", m => Bowl(m, Looks.Bowl, .042f, .036f, new(.72f, .60f, .48f)))),
        ("lord", Thing("guard", m => { m.Turned(Looks.Steel, new(0, .005f, 0), [new(.010f, -.003f), new(.036f, -.003f), new(.039f, 0), new(.036f, .003f), new(.010f, .003f), new(.010f, -.003f)], new(.5f, .52f, .55f), 36); for (int i = 0; i < 5; i++) { float a = i * Tau / 5; m.Turned(Looks.Dark, new(Cos(a) * .024f, .0083f, Sin(a) * .024f), [new(0, .0004f), new(.0055f, .0003f), new(.006f, 0)], null, 10); } })),
    ];
    private static readonly House Rolled = Thing("rolled", m => { m.Tube(Looks.Sheet, [new(0, .018f, -.055f), new(0, .018f, .055f)], _ => .0165f, new(.92f, .84f, .68f), 20, null, 0, true); m.Tube(Looks.Black, [new(0, .018f, -.070f), new(0, .018f, .070f)], _ => .007f, null, 12, null, 0, true); m.Lash(Looks.Brush, new(0, .018f, 0), Vector3.UnitZ, .017f, .0016f, 5, false); }),
        Gone = Thing("gone", m => m.Sheet(Looks.Dark, (u, v) => { float a = u * Tau, r = v * (.044f + .006f * Sin(a * 3)); return new(Cos(a) * r, .0010f, Sin(a) * r * .8f); }, 30, 2, Vector3.UnitY, (u, v) => new(u, v)));
    public static House[] Pieces => [.. Shut, Post, Found, Dust, Dish, Lick, Rolled, Gone, .. Kept.Select(k => k.Thing)];
    /// <summary>The next thing that lies before the door, or none: only from those one has let go in peace, and one in each night.</summary>
    public static string? Next(ProjectGame w) => Kept.Select(k => k.Hunt).FirstOrDefault(h => w.Fact("hunt." + h) == "settled" && (h != "roots" || w.Fact("roots.grave") == "closed") && w.Fact("own.has." + h) == "");
    public static void Lies(Canvas canvas, string hunt, Matrix4x4 at) => Kept.FirstOrDefault(k => k.Hunt == hunt).Thing?.Draw(canvas, Matrix4x4.CreateScale(Large) * at, RenderPass.Color);
    public static void Draw(Canvas canvas, ProjectGame w, Matrix4x4 here)
    {
        Dish.Draw(canvas, here, RenderPass.Color); if (w.Hour is > 17.4f or < 6) { float t = canvas.Time, f = 1 + .06f * Sin(t * 9.7f) + .04f * Sin(t * 21); Lick.Draw(canvas, Matrix4x4.CreateScale(1, f, 1) * Matrix4x4.CreateTranslation(Flame) * here, RenderPass.Color, true); canvas.Lights.Add(LocalLight.Point(Vector3.Transform(Flame + new Vector3(.05f, .06f, .05f), here), new Vector3(1, .62f, .28f) * (.085f * f), 3.4f) with { Scatter = .2f, Falloff = 1.4f }); }
        for (int i = 0; i < Kept.Length; i++) { var (hunt, thing) = Kept[i]; var at = Matrix4x4.CreateScale(Large) * Matrix4x4.CreateTranslation(Spot(i)) * here; switch (w.Fact("hunt." + hunt)) { case "settled": if (w.Fact("own.has." + hunt) != "") thing.Draw(canvas, at, RenderPass.Color); break; case "bound": Rolled.Draw(canvas, at, RenderPass.Color); break; case "killed": Gone.Draw(canvas, at, RenderPass.Color); break; } }
    }
}
