using System.Runtime.CompilerServices;
using System.Numerics;
using Mantis.Rendering;
using MantisProject.Homes;
using MantisProject.Island;
using static System.MathF;
using static MantisProject.Homes.Things;

namespace MantisProject.White;

/// <summary>
/// The doll bridge. Dolls sit on its rails, one for each child that was not born, and look at the water. The women of Tokowa bring them new clothes. The oldest sit at the north end and are grey,
/// and among them is one without dust. It looks at the water like the others, until one has crossed. After the hunt of the roots they float down the river.
/// X is east and Z is south, in metres from the middle of the bridge.
/// </summary>
internal static class Dolls
{
    private const float Half = 6.9f, Wide = 1.18f, Rail = .84f; private static float Dice(int k) => Maker.Dice(k, 1390);
    public static Vector3 Middle => Isle.Of("dolls").At;
    private static readonly Lazy<(float North, float South)> Ends = new(() => (Ground.Height(Middle.X, Middle.Z - Half), Ground.Height(Middle.X, Middle.Z + Half)));
    private static Vector3 Base => Middle with { Y = Ends.Value.North };
    /// <summary>How high its boards are over its north end. It is a little higher in the middle.</summary>
    private static float Deck(float z) { float s = z / Half; return (Ends.Value.South - Ends.Value.North) * (s + 1) / 2 + .05f + .60f * (1 - s * s); }
    private static float Bed(float x, float z) => Ground.Height(Middle.X + x, Middle.Z + z) - Base.Y;

    // ---------------------------------------------------------------- the bridge

    private static readonly House Bridge = new("dolls-bridge", (m, fine, _) =>
    {
        var wood = new Vector3(.80f, .74f, .66f); var dark = new Vector3(.58f, .54f, .50f); const int parts = 8;
        // Three beams that were bent as trees, on two pairs of legs in the water.
        foreach (float x in (float[])[-.92f, 0, .92f]) for (int i = 0; i < parts; i++) { float a = -Half - .3f + i * (Half * 2 + .6f) / parts, b = a + (Half * 2 + .6f) / parts; m.Timber(Looks.Damp, new(x, Deck(Math.Clamp(a, -Half, Half)) - .20f, a), new(x, Deck(Math.Clamp(b, -Half, Half)) - .20f, b), .19f, .26f, Vector3.UnitX, dark, .004f); }
        foreach (float z in (float[])[-2.75f, 2.75f])
        {
            float top = Deck(z) - .33f; m.Timber(Looks.Damp, new(-1.42f, top - .1f, z), new(1.42f, top - .1f, z), .22f, .20f, Vector3.UnitZ, dark, .005f); foreach (int s in (int[])[-1, 1]) m.Log(Looks.Damp, new(s * 1.16f, Bed(s * 1.16f, z) - .5f, z), new(s * .92f, top - .18f, z), .125f, .115f, default, dark * .9f, .04f, 10);
            float low = Math.Min(top - .8f, .5f * (top + Bed(0, z))); m.Timber(Looks.Damp, new(-1.30f, low, z + .02f), new(1.30f, low + .06f, z + .02f), .06f, .14f, Vector3.UnitZ, dark, .003f);
        }
        // The boards: hollow and pale in the middle, where everybody walks, and black at the edges.
        int n = m.Coarse ? 24 : 58; float each = Half * 2 / n; for (int i = 0; i < n; i++)
        {
            float z = -Half + (i + .5f) * each, off = .05f * (Dice(i) - .5f), y = Deck(z) - .035f + .006f * (Dice(i + 70) - .5f); var tone = wood * (.80f + .32f * Dice(i + 140)); float l = Wide + .13f + off; m.Timber(Looks.Damp, new(-l, y, z), new(l - 2 * off, y, z), each - .014f, .070f, Vector3.UnitZ, tone, .002f);
            if (!m.Coarse) m.Sheet(Looks.Damp, (u, v) => new((u - .5f) * 2 * (l - .02f), y + .0362f - .006f * Exp(-Pow((u - .5f) * 5.2f, 2)), z + (v - .5f) * (each - .02f)), 16, 1, Vector3.UnitY, (u, v) => new(u * 2.4f + i * .37f, v * each + i * .21f), (u, _) => new(Vector3.Lerp(tone * .82f, new(1.42f, 1.36f, 1.26f), .75f * Exp(-Pow((u - .5f) * 4.4f + .5f * (Dice(i + 210) - .5f), 2)) * (.7f + .3f * Dice(i + 240))), 1));
        }
        // The rails. A post at each fathom, larger ones with caps of bronze at the ends.
        foreach (int s in (int[])[-1, 1])
        {
            for (int i = 0; i <= 8; i++) { float z = -Half + .12f + i * (Half * 2 - .24f) / 8, y = Deck(z); bool end = i is 0 or 8; float w = end ? .17f : .11f; m.Timber(Looks.Damp, new(s * Wide, y - (end ? .5f : .28f), z), new(s * Wide, y + (end ? 1.02f : Rail - .02f), z), w, w, Vector3.UnitX, dark * 1.1f, .003f); if (end) m.Turned(Yard.Bronze, new(s * Wide, y + 1.02f, z), [new(.098f, 0), new(.100f, .05f), new(.080f, .065f), new(.062f, .085f), new(.092f, .13f), new(.086f, .175f), new(.045f, .215f), new(.010f, .245f), new(0, .247f)], new(.42f, .58f, .48f), 16); }
            for (int i = 0; i < parts; i++) { float a = -Half + .12f + i * (Half * 2 - .24f) / parts, b = a + (Half * 2 - .24f) / parts; m.Timber(Looks.Damp, new(s * Wide, Deck(a) + Rail, a), new(s * Wide, Deck(b) + Rail, b), .215f, .050f, Vector3.UnitX, wood * .9f, .002f); m.Timber(Looks.Damp, new(s * Wide, Deck(a) + .42f, a), new(s * Wide, Deck(b) + .42f, b), .045f, .085f, Vector3.UnitX, dark, .002f); }
        }
        if (m.Coarse) return; foreach (var d in Seats) { if (d.Age > .86f) continue; fine.Sheet(Looks.Rubbed, (u, v) => new Vector3(d.At.X, d.At.Y + .0016f, d.At.Z) + new Vector3(Sin(u * Tau) * (.070f + .012f * Dice((int)(u * 12) % 12 + d.Kind)), 0, Cos(u * Tau) * (.078f + .012f * Dice((int)(u * 12) % 12 + d.Kind))) * v, 12, 1, Vector3.UnitY, (u, v) => new(u * .1f, v * .1f), (_, v) => new(new Vector3(.74f, .72f, .70f) * (1.0f - .22f * v), 1)); }
    }, Half + 1) { Plain = 26 };

    // ---------------------------------------------------------------- the dolls

    private readonly record struct Seat(Vector3 At, float Turn, float Lean, float Age, int Kind, bool Fresh);
    private static readonly Lazy<Seat[]> Rows = new(() =>
    {
        var all = new List<Seat>(); int k = 0; foreach (int s in (int[])[-1, 1]) for (float z = Half - .55f; z > -Half + .5f; z -= .40f + .16f * Dice(k + 200))
        {
            k++; float age = Math.Clamp((Half - z) / (Half * 2) * 1.08f + .10f * (Dice(k + 260) - .5f), 0, 1); if (s < 0 && Abs(z - Special.Z) < .52f) continue; if (age < .06f && s > 0) continue; all.Add(new(new(s * (Wide + .012f), Deck(z) + Rail + .025f, z), s * PI / 2 + .34f * (Dice(k + 320) - .5f), (.05f + .22f * age) * (Dice(k + 380) * 2 - 1), age, k, age > .35f && k % 4 == 1));
        }
        return [.. all];
    });
    private static Seat[] Seats => Rows.Value;
    /// <summary>Where the one without dust sits, among the oldest.</summary>
    private static readonly (float X, float Z) Special = (-(Wide + .012f), -4.35f);
    private static Vector3 Place => new(Special.X, Deck(Special.Z) + Rail + .025f, Special.Z);

    private static readonly House[] Sitting = [.. Enumerable.Range(0, 2).Select(side => new House("dolls-rail" + side, (m, _, _) => { foreach (var d in Seats) if (d.At.X > 0 == (side == 1) && d.Age <= .93f) One(m, d); }, Half + 1) { Plain = 15 })];
    /// <summary>Those that have sat there for forty years are part of the wood, and stay.</summary>
    private static readonly House Grown = new("dolls-grown", (m, _, _) => { foreach (var d in Seats) if (d.Age > .93f) One(m, d); }, Half + 1) { Plain = 15 };
    private static void One(Maker m, Seat d) => Put(m, d.At, d.Turn, q => { Doll.Make(q, d.Kind, d.Age, d.Fresh, false); if (d.Kind == Lost.Kind) Doll.Stump(q, d.Age); }, 0, d.Lean, Size(d));
    private static float Size(Seat d) => .92f + .22f * Dice(d.Kind + 440);

    // The heads are made apart, in three cuts of hair and four ages, because at night they turn.
    private static readonly House[] Heads = [.. Enumerable.Range(0, 12).Select(i => new House("dolls-heads" + i, (m, _, _) => { m.At = Matrix4x4.CreateTranslation(0, -Doll.Neck, 0) * m.At; Doll.Head(m, ((int[])[2, 3, 11])[i % 3], .10f + .28f * (i / 3)); }, .4f))];
    private static readonly House Washed = new("dolls-washed", (m, _, _) => { m.At = Matrix4x4.CreateTranslation(0, -Doll.Neck, 0) * m.At; Doll.Head(m, 2, .62f, true); }, .4f);
    private static Seat Nearest(int side, float z) => Seats.Where(d => d.At.X > 0 == (side > 0) && !d.Fresh).MinBy(d => Abs(d.At.Z - z));
    /// <summary>One had a face, and one has lost its head, which lies on the boards below it.</summary>
    private static readonly Lazy<Seat> Painted_ = new(() => Nearest(1, -1.6f)), Lost_ = new(() => Nearest(-1, -2.4f)); private static Seat Painted => Painted_.Value; private static Seat Lost => Lost_.Value;
    private static bool OnBoards(Seat d) => d.Kind == Lost.Kind;
    private static Vector3 Middle_(Seat d) => Base + (OnBoards(d) ? new Vector3(d.At.X * .80f, Deck(d.At.Z + .11f) + .042f, d.At.Z + .11f) : d.At + new Vector3(0, Doll.Neck + .036f, 0));

    /// <summary>
    /// By night they look at whoever comes. Nobody ever sees one of them move: a head turns only while the eyes of the hunter are somewhere else, and stays as it is when they come back. So those in front look to where one was, and those behind to where one is.
    /// </summary>
    private sealed class Night { public (float Yaw, float Up, bool Looks)[] At = []; }
    private static readonly ConditionalWeakTable<ProjectGame, Night> Nights = [];
    /// <summary>Another game begins or is opened: what this one remembers is not true there.</summary>
    internal static void Forget(ProjectGame w) => Nights.Remove(w);
    private static void Watch(ProjectGame w)
    {
        var night = Nights.GetValue(w, _ => new()); bool first = night.At.Length == 0; if (first) night.At = new (float, float, bool)[Seats.Length]; bool dark = w.Hour is > 19.2f or < 4.8f && !Gone(w); var eye = w.Hunter.Feet + new Vector3(0, 1.6f, 0); var sight = Exact.Unit(Exact.Flat(w.Hunter.Ahead));
        for (int i = 0; i < Seats.Length; i++)
        {
            var to = Middle_(Seats[i]) - eye; var flat = Exact.Flat(to); float far = Exact.Far(flat, default); if (!first && far < 45 && Vector3.Dot(sight, flat) > .22f * far) continue; if (!dark) { night.At[i] = default; continue; }
            night.At[i] = (MathF.Round(Atan2(-to.X, -to.Z), 3), Math.Clamp(Atan2(-to.Y, far), -.1f, .62f), true);
        }
    }
    private static void Faces(Canvas canvas, ProjectGame w, Matrix4x4 here, bool gone)
    {
        var night = Nights.TryGetValue(w, out var n) && n.At.Length > 0 ? n.At : null; var lists = new List<Instance>[Heads.Length + 1]; for (int i = 0; i < Seats.Length; i++)
        {
            var d = Seats[i]; if (gone && d.Age <= .93f) continue; var middle = Middle_(d); if (!canvas.Sees(middle, .3f, 140)) continue; var (yaw, up, looks) = night?[i] ?? default; bool face = d.Kind == Painted.Kind; Matrix4x4 at;
            if (OnBoards(d)) at = Matrix4x4.CreateTranslation(0, -.036f, 0) * (looks ? Matrix4x4.CreateRotationX(-up) * Matrix4x4.CreateRotationZ(.35f) * Matrix4x4.CreateRotationY(yaw) : Matrix4x4.CreateRotationX(-.5f) * Matrix4x4.CreateRotationZ(1.25f) * Matrix4x4.CreateRotationY(.8f)) * Matrix4x4.CreateTranslation(middle);
            else at = (looks ? Matrix4x4.CreateRotationX(-up) * Matrix4x4.CreateRotationY(yaw - d.Turn) : Matrix4x4.CreateRotationX(.06f + .34f * d.Age * Dice(d.Kind + 480)) * Matrix4x4.CreateRotationZ(.4f * d.Age * (Dice(d.Kind + 500) - .5f)) * Matrix4x4.CreateRotationY(face ? 1.25f : .5f * (Dice(d.Kind + 520) - .5f))) * Matrix4x4.CreateTranslation(0, Doll.Neck, 0) * Matrix4x4.CreateScale(Size(d)) * Matrix4x4.CreateRotationZ(d.Lean) * Matrix4x4.CreateRotationY(d.Turn) * Matrix4x4.CreateTranslation(d.At) * here;
            int which = face ? Heads.Length : Math.Clamp((int)(d.Age * 4), 0, 3) * 3 + d.Kind % 3; float tone = .82f + .3f * Dice(d.Kind + 540); (lists[which] ??= []).Add(new(at, new Vector4(tone, tone, tone, 1)));
        }
        for (int i = 0; i < lists.Length; i++) if (lists[i] != null) (i == Heads.Length ? Washed : Heads[i]).Many(canvas, [.. lists[i]], "rail", RenderPass.Both);
    }

    private static readonly House Clean = new("dolls-clean", (m, _, _) => Doll.Make(m, 4, 0, false, false, 2), .4f), Face = new("dolls-head", (m, _, _) => { m.At = Matrix4x4.CreateTranslation(0, -Doll.Neck, 0) * m.At; Doll.Head(m, 3, 0); }, .4f), Coat = new("dolls-coat", (m, _, _) => Doll.Coat(m), .4f), Folded = new("dolls-folded", (m, _, _) => Doll.Folded(m), .4f);
    private static readonly House[] Afloat = [.. Enumerable.Range(0, 4).Select(i => new House("dolls-afloat" + i, (m, _, _) => { m.At = Matrix4x4.CreateRotationX(-PI / 2 + .12f) * Matrix4x4.CreateTranslation(0, -.018f, .12f) * m.At; Doll.Make(m, i * 3 + 2, .15f + .2f * i, i % 2 == 0); }, .6f) { Throws = false })];

    // ---------------------------------------------------------------- what stands at the south end

    private static readonly Vector2 Bench = new(2.25f, 8.7f), Post = new(-1.75f, 7.9f), North = new(1.75f, -7.9f); private const float High = .40f;
    private static readonly House Gifts = new("dolls-gifts", (m, fine, _) =>
    {
        foreach (int s in (int[])[-1, 1]) m.Stone(Looks.Granite, new(s * .48f, .14f, 0), new(.26f, .40f, .34f), s, .6f, null, 14); m.Timber(Looks.Damp, new(-.78f, High - .03f, 0), new(.78f, High - .03f, 0), .40f, .06f, Vector3.UnitZ, new(.9f, .84f, .76f), .003f); if (m.Coarse) return;
        // What has been brought and not yet given: small clothes in a basket, a pair of sandals as long as a thumb, thread.
        Put(m, new(-.40f, High, .01f), .3f, q => { Plain.Basket(q, .19f, .13f); for (int i = 0; i < 7; i++) q.Box(Looks.Hemp, new(.17f, .017f, .115f), new Vector3(.04f * (i % 2 * 2 - 1), .045f + i / 2 * .024f, .025f * (Dice(i + 500) - .5f)), Doll.Dye(i * 3 + 1), .006f, .4f * (Dice(i + 520) - .5f)); });
        for (int j = 0; j < 2; j++) Put(fine, new(.47f + j * .045f, High, .06f), PI / 2, q => { var one = new Maker(); Sandal(one, .075f); q.Take(one.Less(.5f)); }); fine.Turned(Looks.Clean, new(.62f, High, -.08f), [new(.022f, 0), new(.022f, .006f), new(.012f, .008f), new(.016f, .022f), new(.012f, .036f), new(.022f, .038f), new(.022f, .044f), new(0, .044f)], null, 12);
    }, 1.2f) { Plain = 14 };
    private static Vector3 On(Vector2 p, float up = 0) => Ground.On(Middle + new Vector3(p.X, 0, p.Y), up);
    private static readonly Matrix4x4 BenchTurn = Matrix4x4.CreateRotationY(-.22f);
    private static Matrix4x4 CoatLies => Matrix4x4.CreateRotationY(.15f) * Matrix4x4.CreateTranslation(.06f, High + .001f, .01f) * BenchTurn * Matrix4x4.CreateTranslation(On(Bench));
    private static readonly House Stand = new("dolls-post", (m, _, _) => { m.Log(Looks.Damp, new(0, -.4f, 0), new(0, 2.06f, 0), .055f, .048f, default, new(.7f, .64f, .58f), .03f, 9); m.Timber(Looks.Damp, new(-.08f, 1.98f, 0), new(.46f, 1.98f, 0), .05f, .045f, Vector3.UnitZ, new(.7f, .64f, .58f), .002f); m.Quad(Looks.Shingle, new(-.22f, 2.05f, -.20f), new(.62f, 2.05f, -.20f), new(.62f, 2.15f, 0), new(-.22f, 2.15f, 0), Vector3.UnitY, Vector4.One, default, new(.8f, 0), new(.8f, .2f), new(0, .2f)); m.Quad(Looks.Shingle, new(-.22f, 2.05f, .20f), new(.62f, 2.05f, .20f), new(.62f, 2.15f, 0), new(-.22f, 2.15f, 0), Vector3.UnitY, Vector4.One, default, new(.8f, 0), new(.8f, .2f), new(0, .2f)); }, 1.3f);
    private static readonly House Lit = new("dolls-lamp", (m, _, _) => Dress.Lantern(m, default, .12f, Looks.Lit, .20f), 1), Out = new("dolls-lamp-out", (m, _, _) => Dress.Lantern(m, default, .12f, Looks.Pane, .20f), 1);

    /// <summary>Down the stream a cherry has fallen across the water. What the wind has taken from the bridge hangs in its branches.</summary>
    private const float Down = 15.5f;
    private static readonly House Snag = new("dolls-snag", (m, _, _) =>
    {
        var (at, ahead) = Brook.Run(Down); var side = new Vector3(ahead.Z, 0, -ahead.X); Vector3 Q(float x, float up, float along) => new Vector3(0, up, 0) + side * x + ahead * along; var bark = new Vector3(.50f, .44f, .42f);
        m.Log(Looks.Cedar, Q(-4.6f, 1.05f, -.5f), Q(3.0f, .05f, .7f), .20f, .11f, new(0, .10f, 0), bark, .08f, 12); (float X, float Y, float A, float L)[] arms = [(-1.4f, .62f, .5f, 1.5f), (-.2f, .50f, -.7f, 1.3f), (.9f, .34f, .6f, 1.6f), (1.8f, .22f, -.4f, 1.2f)]; int k = 0;
        foreach (var (x, y, a, l) in arms)
        {
            var from = Q(x, y, .1f); var to = Q(x + .5f * l, y + .42f * l, a * l); m.Log(Looks.Cedar, from, to, .055f, .018f, new(0, .08f, 0), bark, .06f, 7); for (int j = 0; j < 3; j++) { var b = Vector3.Lerp(from, to, .35f + .28f * j); m.Tube(Looks.Cedar, [b, b + side * (.16f - .1f * j) + new Vector3(0, .22f, 0) + ahead * (.18f * (j - 1))], t => .010f - .006f * t, bark, 4); }
            // A small sleeve, a sash, half a coat: washed until one only guesses the colour.
            for (int j = 0; j < 2; j++) { k++; var hook = Vector3.Lerp(from, to, .45f + .38f * j); var tone = Vector3.Lerp(Doll.Dye(k * 3), new(.62f, .60f, .56f), .42f); float w = k % 3 == 0 ? .035f : .16f + .08f * Dice(k + 600), h = k % 3 == 0 ? .60f : .32f + .12f * Dice(k + 620); var across = Vector3.Normalize(to - from); int own = k; m.Sheet(Looks.Hemp, (u, v) => hook + across * ((u - .5f) * w * 2 * (1 + .15f * v)) + new Vector3(0, .01f - v * h - .03f * Abs(u - .5f), 0) + ahead * (.05f * v * v + .012f * Sin(u * 9 + v * 7 + own)), 7, 7, -ahead, (u, v) => new(u * w * 2, v * h), (_, v) => new(tone * (1 - .35f * v), 1)); }
        }
    }, 5.5f) { Plain = 40 };

    // ---------------------------------------------------------------- what happens

    private static bool Gone(ProjectGame w) => w.Fact("hunt.roots") != "";
    /// <summary>
    /// Whoever comes to the bridge comes from the north or from the south. Once they are across and some way off, it has turned its head to the road they came by. Nobody is told, and nobody sees it move.
    /// </summary>
    public static void Tick(ProjectGame w)
    {
        if (w.Tick % 6 != 0) return; var p = w.Hunter.Feet; float far = Exact.Far(p, Middle); if (far > 90) return; Watch(w); string side = p.Z < Middle.Z ? "n" : "s";
        if (w.Fact("dolls.from") == "") { if (far is < 40 and > Half + 1) w.Facts["dolls.from"] = side; return; }
        if (w.Fact("dolls.turned") == "" && side != w.Fact("dolls.from") && far > 24) w.Facts["dolls.turned"] = "1";
    }

    public static IEnumerable<Handle> Handles(ProjectGame w)
    {
        if (Exact.Far(w.Hunter.Feet, Middle) > 14 || Gone(w)) yield break; string coat = w.Fact("dolls.coat");
        if (coat == "") yield return new("dolls.take", CoatLies.Translation + new Vector3(0, .05f, 0), "Take the small coat", x => { x.Facts["dolls.coat"] = "hand"; x.Cue("cloth", CoatLies.Translation, .35f); }) { Reach = 2.4f };
        if (coat != "hand") yield break; var at = Base + Place;
        yield return new("dolls.wear", at + new Vector3(0, .20f, .16f), "Put the coat on it", x => { x.Facts["dolls.coat"] = "worn"; x.Cue("cloth", at, .35f); x.Tell("The sleeves are already warm.", 240); }) { Reach = 1.9f };
        yield return new("dolls.lay", at + new Vector3(0, .02f, -.36f), "Lay the coat beside it", x => { x.Facts["dolls.coat"] = "laid"; x.Cue("cloth", at, .30f); }) { Reach = 1.9f };
    }

    public static void Solids(Plan plan)
    {
        var none = new Vector4(1, 1, 1, 0); foreach (var b in Brook.Boulders) plan.Pillars.Add(b); const int n = 28; float each = Half * 2 / n; Vector3 At(float x, float up, float z) => Base + new Vector3(x, up, z);
        for (int i = 0; i < n; i++) { float z = -Half + (i + .5f) * each; plan.Box(At(0, Deck(z) - .30f, z), new(Wide * 2 + .2f, .30f, each + .01f), 0, none); } for (int i = 0; i < 7; i++) foreach (int s in (int[])[-1, 1]) { float z = -Half + (i + .5f) * Half * 2 / 7; plan.Box(At(s * (Wide + .02f), Deck(z) - .2f, z), new(.20f, 1.35f, Half * 2 / 7 + .02f), 0, none); }
        plan.Box(On(Bench, -.1f), new(1.6f, High + .1f, .42f), -.22f, none); plan.Post(On(Post, -.2f), .07f, 2.3f); plan.Post(On(North, -.2f), .07f, 2.3f); foreach (float z in (float[])[-2.75f, 2.75f]) foreach (int s in (int[])[-1, 1]) plan.Post(Ground.On(Middle + new Vector3(s * 1.05f, 0, z), -.2f), .13f, 1.6f);
    }

    // ---------------------------------------------------------------- drawing

    internal static House[] Pieces => [Bridge, .. Sitting, Grown, .. Heads, Washed, Clean, Face, Coat, Folded, .. Afloat, Gifts, Stand, Lit, Out, Snag];
    /// <summary>All of it is made while one is still on the road.</summary>
    public static IEnumerable<Action> Parts() { foreach (var p in Pieces) { var one = p; yield return () => { while (one.Ahead()) { } }; } }

    public static void Draw(Canvas canvas, ProjectGame w)
    {
        float far = Vector3.Distance(canvas.Eye, Middle); if (far > 330) return; bool gone = Gone(w); float t = canvas.Time, hour = w.Hour, glow = Homestead.Glow(canvas); var here = Matrix4x4.CreateTranslation(Base);
        Bridge.Draw(canvas, here); if (!gone) foreach (var side in Sitting) side.Draw(canvas, here); Grown.Draw(canvas, here); if (far < 150) Faces(canvas, w, here, gone); var (at, _) = Brook.Run(Down); Snag.Draw(canvas, Matrix4x4.CreateTranslation(at)); if (far > 90) return;
        var bench = BenchTurn * Matrix4x4.CreateTranslation(On(Bench)); Gifts.Draw(canvas, bench); string coat = w.Fact("dolls.coat"); if (coat == "") Folded.Draw(canvas, CoatLies);
        if (coat == "laid") Folded.Draw(canvas, Matrix4x4.CreateRotationY(PI / 2 + .08f) * Matrix4x4.CreateTranslation(Place + new Vector3(.01f, 0, -.30f)) * here);
        if (!gone)
        {
            // It leans a little to the water, as all of them do. The head has its own mind.
            var sits = Matrix4x4.CreateRotationY(-PI / 2 + .06f) * Matrix4x4.CreateTranslation(Place) * here; Clean.Draw(canvas, sits); bool turned = w.Fact("dolls.turned") == "1"; float look = !turned ? 0 : w.Fact("dolls.from") == "s" ? 1.42f : -1.42f; Face.Draw(canvas, Matrix4x4.CreateRotationX(.10f) * Matrix4x4.CreateRotationY(look) * Matrix4x4.CreateTranslation(0, Doll.Neck, 0) * sits); if (coat == "worn") Coat.Draw(canvas, sits);
        }
        else Float(canvas, t);
        bool lit = hour is > 17.8f or < 5.8f; foreach (int i in (int[])[0, 1])
        {
            var post = i == 0 ? Post : North; float way = i == 0 ? 1 : -1; var hook = On(post, 1.93f) + new Vector3(.36f * way, 0, 0); Stand.Draw(canvas, Matrix4x4.CreateRotationY(i * PI) * Matrix4x4.CreateTranslation(On(post)), copy: i); (lit ? Lit : Out).Draw(canvas, Matrix4x4.CreateRotationZ(.05f * Sin(t * 1.2f + i)) * Matrix4x4.CreateTranslation(hook), RenderPass.Color, true, i, lit ? glow * .5f : 1);
            if (lit) canvas.Lights.Add(LocalLight.Point(hook, new Vector3(1, .57f, .25f) * .75f * Math.Clamp(glow * 1.6f, .3f, 1) * (1 + .04f * Sin(t * 8.7f + i) + .03f * Sin(t * 20)), 12, i == 0) with { Scatter = .22f, Falloff = 1.2f });
        }
    }

    /// <summary>They come from under the bridge one after the other, on their backs, and turn slowly.</summary>
    private static void Float(Canvas canvas, float t)
    {
        const float from = -34, to = 78, pace = .52f, all = 22; for (int kind = 0; kind < Afloat.Length; kind++)
        {
            var list = new List<Instance>(); for (int i = kind; i < all; i += Afloat.Length) { float d = from + (t * pace + i * (to - from) / all + 2.2f * Dice(i + 700)) % (to - from); var (p, ahead) = Brook.Run(d); var side = new Vector3(ahead.Z, 0, -ahead.X); float x = 1.1f * Sin(d * .11f + i * 2.4f) + .5f * (Dice(i + 730) - .5f); var q = p + side * x + new Vector3(0, .010f * Sin(t * 1.7f + i), 0); if (!canvas.Sees(q, .6f, 70)) continue; list.Add(new(Matrix4x4.CreateRotationZ(.10f * Sin(t * .9f + i)) * Matrix4x4.CreateRotationY(i * 1.9f + t * .13f * (i % 2 * 2 - 1)) * Matrix4x4.CreateTranslation(q), Vector4.One)); }
            Afloat[kind].Many(canvas, [.. list], "all");
        }
    }
}
