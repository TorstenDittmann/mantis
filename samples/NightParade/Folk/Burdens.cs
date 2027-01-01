using System.Numerics;
using Mantis.Rendering;
using MantisProject.Homes;
using MantisProject.Island;
using static System.MathF;
using static MantisProject.Homes.Things;

namespace MantisProject.Folk;

/// <summary>What the people on the roads carry, and what shows at home that they are away. Loads are built round a body that stands, a metre and a half tall, with its face to +Z.</summary>
internal static partial class Travellers
{
    // Two bands over the shoulders, under the arms and back to the load.
    private static void Bands(Maker m, Look look, float top, float low, float back, float wide = .020f)
    {
        foreach (int s in (int[])[-1, 1])
        {
            Vector3[] way = [new(s * .080f, top, back), new(s * .094f, 1.258f, -.080f), new(s * .100f, 1.262f, -.010f), new(s * .104f, 1.205f, .086f), new(s * .108f, 1.110f, .140f), new(s * .140f, 1.010f, .120f), new(s * .178f, .960f, .010f), new(s * .150f, low, back)];
            var fine = Curve(way, 26); m.Sheet(look, (u, v) => { int i = Math.Clamp((int)(u * 25), 0, 24); float t = u * 25 - i; var at = Vector3.Lerp(fine[i], fine[i + 1], t); return at + new Vector3((v - .5f) * wide * 2, 0, 0) + new Vector3(0, 0, .004f); }, 26, 2, new(0, .4f, 1), (u, v) => new(u * 1.4f, v * .06f));
        }
    }
    private static Vector3[] Curve(Vector3[] p, int many)
    {
        var all = new Vector3[many]; for (int k = 0; k < many; k++) { float t = k / (many - 1f) * (p.Length - 1); int i = Math.Min((int)t, p.Length - 2); t -= i; Vector3 a = p[Math.Max(0, i - 1)], b = p[i], c = p[i + 1], d = p[Math.Min(p.Length - 1, i + 2)]; all[k] = .5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t * t * t); }
        return all;
    }
    private static void Frame(Maker m)
    {
        var wood = new Vector3(.86f, .78f, .66f); foreach (int s in (int[])[-1, 1]) { m.Log(Looks.Hinoki, new(s * .150f, .660f, -.165f), new(s * .105f, 1.46f, -.215f), .017f, .013f, new(0, 0, -.012f), wood, .05f, 8); m.Log(Looks.Hinoki, new(s * .146f, .735f, -.170f), new(s * .150f, .765f, -.500f), .015f, .011f, default, wood, .05f, 8); }
        foreach (float y in (float[])[.74f, .98f, 1.20f, 1.40f]) { float w = float.Lerp(.150f, .108f, (y - .66f) / .8f); m.Log(Looks.Hinoki, new(-w - .02f, y, -.18f - (y - .7f) * .06f), new(w + .02f, y, -.18f - (y - .7f) * .06f), .012f, .011f, default, wood * .9f, .04f, 7); }
        // Rope is wound between the poles where it lies on the back.
        for (int i = 0; i < 9; i++) { float y = 1.02f + i * .018f; m.Cord(Looks.Rope, .005f, new(-.135f, y, -.176f), new(0, y - .004f, -.158f), new(.135f, y, -.176f)); }
    }
    private static readonly House Salt = new("road-salt", (m, _, _) =>
    {
        Frame(m); Put(m, new(0, .765f, -.375f), 0, Bale, scale: .74f); Put(m, new(.008f, 1.090f, -.370f), .05f, Bale, scale: .70f); Bands(m, Looks.Hemp, 1.20f, .90f, -.175f, .023f);
        foreach (int s in (int[])[-1, 1]) m.Cord(Looks.Rope, .007f, new(s * .12f, 1.44f, -.215f), new(s * .12f, 1.435f, -.39f), new(s * .13f, 1.24f, -.555f), new(s * .13f, .92f, -.560f), new(s * .148f, .765f, -.49f));
    }, 1);
    private static readonly House More = new("road-salt-more", (m, _, _) => Put(m, new(0, 1.405f, -.360f), -.06f, Bale, scale: .62f), 1);
    private static readonly House Way = new("road-frame", (m, _, _) =>
    {
        // On the way back the sacks are empty and lie folded on the frame.
        Frame(m); Bands(m, Looks.Hemp, 1.20f, .90f, -.175f, .023f); for (int i = 0; i < 3; i++) m.Box(Looks.Mat, new(.40f - .02f * i, .030f, .25f), new Vector3(.01f * i, .785f + i * .031f, -.33f), new(.95f, .9f, .8f), .012f, .06f * i); m.Cord(Looks.Rope, .006f, new(-.10f, .77f, -.20f), new(-.10f, .885f, -.33f), new(-.10f, .77f, -.46f)); Put(m, new(.09f, .87f, -.30f), .3f, x => Bowl(x, Looks.Bowl, .055f, .05f));
    }, 1);
    private static readonly House Drawers = new("road-drawers", (m, _, _) =>
    {
        Put(m, new(0, .790f, -.315f), PI, x => Chest(x, .360f, .500f, .235f)); Bands(m, Looks.Indigo, 1.18f, .84f, -.185f, .024f);
        // A dyed cloth is tied round the upper half, a pincushion hangs at the side, and a bell warns the dogs.
        m.Sheet(Looks.Indigo, (u, v) => { float x = (u - .5f) * .40f, side = Max(0, Abs(x) - .185f); return new(Math.Clamp(x, -.188f, .188f), 1.297f - side * 4 + .004f * Sin(u * 21), -.196f - v * .245f); }, 24, 4, Vector3.UnitY, (u, v) => new(u * .5f, v * .3f));
        foreach (int s in (int[])[-1, 1]) m.Cord(Looks.Rope, .0045f, new(s * .10f, 1.30f, -.19f), new(s * .10f, 1.306f, -.32f), new(s * .10f, 1.29f, -.448f), new(s * .10f, .78f, -.448f), new(s * .10f, .785f, -.20f));
        m.Turned(Looks.Dyed, new(.215f, .965f, -.30f), [new(0, 0), new(.030f, .008f), new(.036f, .030f), new(.026f, .050f), new(0, .054f)], null, 16); m.Cord(Looks.Rope, .003f, new(.19f, 1.13f, -.30f), new(.214f, 1.018f, -.30f)); for (int i = 0; i < 7; i++) { float a = i * .9f; m.Tube(Looks.Steel, [new(.215f + .02f * Cos(a), .985f, -.30f + .02f * Sin(a)), new(.215f + .048f * Cos(a), .997f, -.30f + .048f * Sin(a))], _ => .0007f, null, 4); }
    }, 1);
    private static readonly House Post = new("road-post", (m, _, _) =>
    {
        // A pole on the right shoulder, with the black box behind and a bell in front of the hand.
        m.Bamboo(Looks.Bamboo, new(-.122f, 1.165f, .430f), new(-.135f, 1.362f, -.560f), .014f, null, 10); m.Box(Looks.Red, new(.225f, .270f, .170f), new Vector3(-.135f, 1.196f, -.500f), new(.10f, .08f, .08f), .010f); m.Box(Looks.Red, new(.237f, .040f, .182f), new Vector3(-.135f, 1.318f, -.500f), new(.12f, .09f, .09f), .010f);
        foreach (float y in (float[])[1.136f, 1.246f]) m.Box(Looks.Brass, new(.229f, .010f, .174f), new Vector3(-.135f, y, -.500f), new(.9f, .8f, .6f), .002f); m.Lash(Looks.Rope, new(-.134f, 1.349f, -.500f), new(0, .2f, -.98f), .017f, .005f, 6); m.Turned(Looks.Brass, new(-.122f, 1.100f, .410f), [new(0, .052f), new(.012f, .050f), new(.020f, .030f), new(.027f, .004f), new(.025f, 0), new(.018f, .026f), new(0, .044f)], null, 20); m.Cord(Looks.Rope, .003f, new(-.122f, 1.170f, .410f), new(-.122f, 1.150f, .410f));
        // A paper with a name of the office on the side of the box would say who may stop him: nobody.
        m.Box(Looks.Paper, new(.070f, .150f, .002f), new Vector3(-.135f, 1.20f, -.586f), new(1, .97f, .88f), .001f);
    }, 1);
    private static readonly House Cakes = new("road-cakes", (m, _, _) => { m.Box(Looks.Hinoki, new(.205f, .022f, .150f), new Vector3(0, .011f, 0), null, .003f); foreach (int s in (int[])[-1, 1]) { m.Turned(Looks.Sheet, new(s * .048f, .022f, 0), [new(0, .046f), new(.018f, .045f), new(.034f, .036f), new(.041f, .020f), new(.038f, .005f), new(.028f, 0)], new(1.0f, .98f, .93f), 22, null, .003f); } m.Sheet(Looks.Dyed, (u, v) => new((u - .5f) * .09f * (1 - Abs(v - .5f)) + .048f, .024f, (v - .5f) * .10f), 6, 6, Vector3.UnitY, (u, v) => new(u * .1f, v * .1f)); }, 1);
    private static readonly House Book = new("road-book", (m, _, _) => { m.Box(Looks.Paper, new(.170f, .040f, .235f), new Vector3(0, .022f, 0), new(.9f, .84f, .70f), .003f); foreach (int s in (int[])[0, 1]) m.Box(Looks.Indigo, new(.176f, .003f, .240f), new Vector3(0, .002f + s * .041f, 0), null, .001f); for (int i = 0; i < 4; i++) m.Cord(Looks.Rope, .0012f, new(-.074f, .046f, -.09f + i * .06f), new(-.090f, .046f, -.09f + i * .06f), new(-.090f, 0, -.09f + i * .06f)); m.Stalk(Looks.Straw, new(.02f, .026f, .10f), new(.05f, .032f, .19f), .004f, new(.42f, .72f, .22f)); }, 1);
    private static readonly House Branch = new("road-branch", (m, _, _) =>
    {
        m.Log(Looks.Damp, new(-.05f, .01f, -.12f), new(.08f, .20f, .34f), .009f, .004f, new(.02f, .03f, 0), new(.6f, .5f, .45f), .1f, 7); for (int i = 0; i < 44; i++)
        {
            float t = .30f + .70f * Maker.Dice(i, 950); var from = Vector3.Lerp(new(-.05f, .01f, -.12f), new(.08f, .20f, .34f), t); var at = from + new Vector3(Maker.Dice(i, 951) - .5f, Maker.Dice(i, 952) - .35f, Maker.Dice(i, 953) - .5f) * .20f; float turn = Maker.Dice(i, 954) * Tau, size = .028f + .014f * Maker.Dice(i, 955), tip = (Maker.Dice(i, 956) - .5f) * 1.2f; if (i % 3 == 0) m.Tube(Looks.Damp, [from, at], _ => .0014f, new(.7f, .4f, .35f), 4);
            // A maple leaf has seven points.
            var turned = Matrix4x4.CreateRotationZ(tip) * Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(at); m.Sheet(Looks.Dyed, (u, v) => { float a = u * Tau, point = .42f + .58f * Pow(Abs(Cos(a * 3.5f)), 1.6f), long_ = .55f + .45f * Pow(Max(0, Cos(a / 2)), 1.2f); return Vector3.Transform(new Vector3(Sin(a) * v * size * point * long_, .004f * v * v, Cos(a) * v * size * point * long_), turned); }, 28, 1, Vector3.UnitY, (u, v) => new(u * .05f, v * .05f), (u, v) => new(new Vector3(1.1f, .75f + .8f * Maker.Dice(i, 957), .6f) * (.8f + .4f * v), 1));
        }
    }, 1);

    // ---------------------------------------------------------------- at home

    /// <summary>The bowl of Tazu, upside down on the edge of the stove. The salt pans say where that is, with +Y up.</summary>
    internal static readonly House Upside = new("road-upside", (m, _, _) => m.Turned(Looks.Bowl, default, [new(.062f, 0), new(.063f, .004f), new(.055f, .030f), new(.034f, .050f), new(.026f, .052f), new(.026f, .060f), new(.021f, .060f), new(.020f, .053f), new(0, .052f)], null, 30), 1);
    /// <summary>The two cups of Doan and Ine at the whale shrine. One is less full than the other.</summary>
    internal static readonly House Cups = new("road-cups", (m, _, _) => { foreach (int s in (int[])[-1, 1]) { var at = new Vector3(s * .060f, 0, s * .012f); m.Turned(Looks.Celadon, at, [new(0, .008f), new(.018f, .006f), new(.020f, 0), new(.024f, .004f), new(.034f, .030f), new(.037f, .058f), new(.034f, .058f), new(.031f, .032f), new(.018f, .012f), new(0, .011f)], null, 28); float r = s < 0 ? .0335f : .0290f, y = s < 0 ? .049f : .026f; m.Sheet(Looks.Water, (u, v) => at + new Vector3(Cos(u * Tau) * r * v, y, Sin(u * Tau) * r * v), 24, 2, Vector3.UnitY, (u, v) => new(u, v)); } }, 1);

    /// <summary>Where the jacket hangs whose sleeve waits for Kinu, and where the furrow of Sakubei ends: beside the road on which they left.</summary>
    private static readonly Lazy<(Vector3 At, float Turn)> Line = new(() => Beside("kinu", 17, -3.6f)), Furrow = new(() => Beside("sakubei", -9, 6.2f));
    private static (Vector3, float) Beside(string id, float s, float side) { var g = Of(id); s = s < 0 ? g.Length + s : s; var way = g.Way(s); return (Ground.On(g.On(s) + Exact.Scale(Exact.Right(way), side)), Atan2(-way.Z * -side, way.X * -side)); }
    /// <summary>No tree and no bush stands where those two things are.</summary>
    public static bool Open(Vector3 p) => Exact.Far(p, Line.Value.At) < 2.4f || Exact.Far(p, Furrow.Value.At) < 4.2f;
    public static bool Bare(Vector3 p) => Exact.Far(p, Furrow.Value.At) < 2.7f;

    private static readonly House Jacket = new("road-jacket", (m, _, _) =>
    {
        // Two forked posts, a bamboo pole through both sleeves, and the jacket on it. The left sleeve is only pinned on.
        foreach (int e in (int[])[-1, 1]) { m.Log(Looks.Damp, new(e * .92f, -.3f, 0), new(e * .88f, 1.52f, 0), .032f, .024f, new(.01f, 0, .01f), null, .08f, 9); foreach (int s in (int[])[-1, 1]) m.Log(Looks.Damp, new(e * .88f, 1.50f, 0), new(e * .88f, 1.66f, s * .055f), .017f, .012f, default, null, .08f, 7); } m.Bamboo(Looks.Bamboo, new(-1.12f, 1.565f, 0), new(1.10f, 1.575f, 0), .015f);
        // Cotton that has been washed for thirty years: it falls in deep folds from the pole and is pale where they catch the light.
        void Cloth(float x0, float x1, float drop, int s, int k, float down = 0) => m.Sheet(Looks.Indigo, (u, v) =>
        {
            float x = float.Lerp(x0, x1, u), side = Abs(x) / .62f, falls = Pow(v, .7f), fold = .034f * Sin(x * 31 + k * 1.7f + 1.2f * Maker.Wave(x * 5, v * 1.5f, 988)) + .022f * Sin(x * 13 + k) + .020f * Maker.Wave(x * 9, v * 2.2f + k, 985);
            return new Vector3(x * (1 - .13f * v) + .012f * Sin(v * 7 + k), 1.592f - down * (1 + 2.2f * side) - v * drop * (1 + .05f * Maker.Wave(x * 6, k, 986)) - .045f * side * side - .018f * Sin(u * PI), s * (.016f + .040f * v) + fold * falls);
        }, 44, 22, new(0, 0, s), (u, v) => new(float.Lerp(x0, x1, u), v * drop), (u, v) => { float x = Abs(float.Lerp(x0, x1, u)); float worn = .5f + .5f * Maker.Wave(x * 14 + k, v * 9, 987); return new(Vector3.Lerp(new(.80f, .74f, .60f), new(1.35f, 1.20f, .92f), worn * .6f + .4f * (1 - v)) * (s > 0 && x < .07f ? .5f : 1), 1); });
        foreach (int s in (int[])[-1, 1]) foreach (int e in (int[])[-1, 1]) { Cloth(e * .30f, e * (s > 0 ? .012f : 0), .80f, s, e + 3); Cloth(e * (e > 0 ? .335f : .29f), e * .62f, .36f, s, e * 2 + 9, e > 0 ? .020f : 0); }
        // Eleven pins, all the same distance apart.
        for (int i = 0; i < 11; i++) { float y = 1.572f - i * .032f, z = .024f + .042f * i / 24f + .010f; m.Tube(Looks.Steel, [new(.285f, y, z), new(.312f, y + .003f, z + .010f), new(.340f, y - .001f, z + .002f)], _ => .0011f, new(1.5f, 1.5f, 1.5f), 5); m.Turned(Looks.Red, new(.283f, y - .003f, z), [new(0, 0), new(.0036f, .003f), new(0, .0065f)], null, 8); }
    }, 1.4f);
    private static readonly House Field = new("road-furrow", (m, fine, _) =>
    {
        // Four furrows, and the last one stops halfway. The hoe stands where it stopped. Along X, in the frame of the place, on the land as it is.
        var (at, turn) = Furrow.Value; var frame = Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(at); float Land(float x, float z) { var p = Vector3.Transform(new Vector3(x, 0, z), frame); return Ground.Height(p.X, p.Z) - at.Y; }
        const float end = .15f; m.Sheet(Looks.Loam, (u, v) =>
        {
            float x = (u - .5f) * 4.8f, z = (v - .5f) * 3.0f, row = (z + 1.5f) / .75f, k = Floor(row), in_ = row - k; float worked = k < 3 ? 1 : Math.Clamp((end - x) / .22f, 0, 1), rim = Math.Clamp(MathF.Min(2.4f - Abs(x), 1.5f - Abs(z)) / .22f, 0, 1);
            return new(x + .10f * Maker.Wave(z * 2, 1, 961) * (1 - rim), Land(x, z) - .02f + rim * (.140f + worked * (.070f * Sin(in_ * Tau) + .030f * Maker.Wave(x * 9, z * 9, 962)) + .012f * Maker.Wave(x * 4, z * 4, 963)), z + .10f * Maker.Wave(x * 2, 2, 964) * (1 - rim));
        }, m.Coarse ? 40 : 130, m.Coarse ? 34 : 100, Vector3.UnitY, (u, v) => new(u * 4.8f, v * 3.0f), (u, v) => new(Vector3.One * (.80f + .25f * Maker.Wave(u * 20, v * 14, 965)), 1));
        // What was turned today is dark and still in clods.
        for (int i = 0; i < (m.Coarse ? 0 : 70); i++) { float x = end - 2.2f * Maker.Dice(i, 966), z = 1.12f + .30f * (Maker.Dice(i, 967) - .5f), r = .022f + .035f * Maker.Dice(i, 968); m.Stone(Looks.Loam, new(x, Land(x, z) + .05f, z), new(r, r * .7f, r * 1.2f), Maker.Dice(i, 969) * Tau, .3f, new(.55f, .50f, .46f), 9); }
        Put(m, new(end + .20f, Land(end + .2f, 1.12f) + .04f, 1.12f), 1.4f, Hoe, .10f);
    }, 3) { Plain = 20 };
    public static IEnumerable<Handle> Missed(ProjectGame w)
    {
        if (Away(w, "kinu")) { var at = Vector3.Transform(new Vector3(.31f, 1.40f, .05f), Place(Line.Value)); if (Exact.Far(at, w.Hunter.Feet) < 4) yield return new("road.jacket", at, "Look at the sleeve", g => g.Tell(Words.Of("kinu.missed"), 300)) { Reach = 2.2f }; }
        if (Rests(w)) { var at = Vector3.Transform(new Vector3(.35f, 1.0f, 1.12f), Place(Furrow.Value)); if (Exact.Far(at, w.Hunter.Feet) < 4) yield return new("road.hoe", at, "Look at the hoe", g => g.Tell(Words.Of("sakubei.hoe"), 300)) { Reach = 2.4f }; }
    }
    private static Matrix4x4 Place((Vector3 At, float Turn) of) => Matrix4x4.CreateRotationY(of.Turn) * Matrix4x4.CreateTranslation(of.At);
    // From noon on he is away, until he comes home.
    private static bool Rests(ProjectGame w) => Day(w) && w.Hour > 11.9f && w.Hour < Of("sakubei").Arrives;

    // ---------------------------------------------------------------- the picture

    private static readonly HashSet<string> Asked = []; private static readonly Queue<Action> Parts = []; private static int _pictures;
    private static IEnumerable<Action> Made(string id)
    {
        House[] own = id switch { "tazu" => [Salt, Way, More], "jiro" => [Salt, Way], "kinu" => [Drawers], "matahachi" => [Post], "oyuki" => [Cakes, Book, Branch], _ => Loads(id) }; foreach (var h in own) yield return () => { while (h.Ahead()) { } }; if (id == "goatgirl") yield return () => Hounds.Pelts.Ahead(Hounds.Kin.Goat);
        foreach (var part in People.Ahead(id is "matahachi" or "oyuki" or "midwife" or "oilman" or "goatgirl" ? [(Body(id), Likeness.Kind.Out, false)] : [(id, Likeness.Kind.Out, false), (id, Likeness.Kind.Out, true)])) yield return part;
    }
    public static void Draw(Canvas canvas, ProjectGame w)
    {
        // A body takes a while to make. That happens as soon as its way leads close by, long before one sees it.
        foreach (var g in All) if (!Asked.Contains(g.Id) && Where(w, g.Id) is { } soon && Vector3.Distance(soon, canvas.Eye) < 340) { Asked.Add(g.Id); if (OperatingSystem.IsBrowser()) foreach (var part in Made(g.Id)) Parts.Enqueue(part); else { string id = g.Id; Backstage.Run(() => { foreach (var part in Made(id)) part(); }); } }
        if (Parts.Count > 0 && ++_pictures % 4 == 0) Parts.Dequeue()();
        /* Never more than four of them at once. Who is left out is the one furthest away. */ int drawn = 0; foreach (var a in Of(w).Walkers.Where(a => a.There).OrderBy(a => Vector3.DistanceSquared(a.Feet, canvas.Eye))) if (++drawn <= 4) One(canvas, w, a);
        if (Vector3.Distance(canvas.Eye, Line.Value.At) < 110 && Away(w, "kinu")) Jacket.Draw(canvas, Place(Line.Value));
        if (Vector3.Distance(canvas.Eye, Furrow.Value.At) < 160 && Day(w)) { Field.Draw(canvas, Place(Furrow.Value)); }
    }
    /// <summary>"show:road-tazu@12" walks on the spot, "-sits" has put the load down, "-back" is on the way home.</summary>
    public static void Shows()
    {
        foreach (var g in All) foreach (string how in (string[])["", "-back", "-sits"]) Show.Add("road-" + g.Id + how, c => { float t = c.Time; var a = new Walker(g) { There = true, Ahead = Vector3.UnitZ, Pace = how == "-sits" ? 0 : g.Pace, Back = how == "-back", Sits = how == "-sits" }; /* It goes three metres and begins again. */ float z = how == "-sits" ? 0 : t * g.Pace % 3 - 1.5f; a.S = t * g.Pace; a.Feet = a.Was = new(0, 0, z); One(c, null, a); });
    }
    /// <summary>On the road Oyuki is dressed for it.</summary>
    private static string Body(string id) => id == "oyuki" ? "wayfarer" : id;
    internal static void One(Canvas canvas, ProjectGame? w, Walker a)
    {
        string id = a.Way.Id; var feet = canvas.Between(a.Was, a.Feet); float off = Vector3.Distance(canvas.Eye, feet); if (off > 125) return; if (a.Way.Plain) { Plainly(canvas, w, a, feet, off); return; } bool passes = off < 7 && Vector3.Dot(canvas.Eye - feet, a.Ahead) > -.3f; bool speaks = w != null && a.Text != "" && w.VoiceTicks > 0 && w.Voice == a.Text; string? says = speaks ? a.Text : null; float since = w == null ? 0 : (w.Tick - a.Since) / 60f;
        Vector3? look = a.Looks || speaks || passes ? canvas.Eye : id == "sakubei" ? feet + a.Ahead * 30 + new Vector3(0, 3, 0) : id is "doan" or "ine" ? feet + a.Ahead * 2.2f + new Vector3(0, .1f, 0) : null; var does = a.Sits ? Work.None : id switch { "tazu" or "kinu" or "jiro" => Work.Straps, "matahachi" => Work.Shoulders, "ine" => Work.Beads, _ => Work.None }; bool sews = id == "kinu" && a.Beside > 0; Vector3 sleeve = default; if (sews) { does = Work.None; sleeve = canvas.Eye + Vector3.Normalize(Exact.Flat(feet - canvas.Eye)) * .24f - new Vector3(0, .42f, 0); look = sleeve; }
        bool holds = id == "oyuki"; float bow = id switch { "tazu" or "jiro" => .20f, "kinu" => .10f, "doan" => .05f, "matahachi" => .04f, _ => 0 }; if (a.Sits || a.Looks) bow *= .4f;
        People.Draw(canvas, new(Body(id), feet, a.Ahead, look, a.Sits, says, since, bow, Speed: a.Pace, Does: does, Holds: holds, Beat: id == "ine" ? a.S / 1.3f : null, Takes: sews ? sleeve : null, Took: sews ? Math.Clamp(a.Beside / 40f, 0, 1) * (.93f + .07f * Sin(a.Beside * .06f)) : 0, Nod: id == "doan" && a.Pace > .4f && !speaks ? .05f * Max(0, Sin(a.S * Tau / 1.3f)) : 0, Years: id == "sakubei" ? .7f : id == "ine" ? .35f : 0));
        if (!People.Has(Body(id))) return; var back = People.Back(Body(id)); bool full = !a.Back;
        switch (id)
        {
            case "tazu" when !a.Sits: (full ? Salt : Way).Draw(canvas, back, moves: true); if (full && w?.Fact("tazu.sack") is not (null or "")) More.Draw(canvas, back, moves: true); break;
            case "jiro" when !a.Sits: (full ? Salt : Way).Draw(canvas, back, moves: true); break;
            case "kinu" when !a.Sits: Drawers.Draw(canvas, back, moves: true); break;
            case "matahachi": Post.Draw(canvas, back, moves: true); break;
            case "oyuki": ((w?.Fact("oyuki.home") ?? "suma") switch { "headman" => Book, "den" => Branch, _ => Cakes }).Draw(canvas, Matrix4x4.CreateTranslation(0, -.004f, .030f) * People.Held(Body(id)), moves: true); break;
        }
        // Whoever sits has put the load down beside them.
        if (a.Sits && id is "tazu" or "jiro" or "kinu") { var side = Exact.Right(a.Ahead); (id == "kinu" ? Drawers : full ? Salt : Way).Draw(canvas, Matrix4x4.CreateTranslation(0, id == "kinu" ? -.79f : -.66f, .3f) * Matrix4x4.CreateRotationY(Atan2(a.Ahead.X, a.Ahead.Z) + .4f) * Matrix4x4.CreateTranslation(Ground.On(feet + side * .85f))); }
    }
}
