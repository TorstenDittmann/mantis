using System.Numerics;
using Mantis.Rendering;
using MantisProject.Homes;
using static System.MathF;

namespace MantisProject.Folk;

/// <summary>
/// The one thing that somebody has in the hands when nothing else is asked of them. Works sets the back and both arms at a moment from 0 to 1 of a turn, and Rests only the left arm, which keeps the thing
/// while its owner looks up, talks or walks: the right hand is free then for whatever it says. Eyes is what they look at. All places are those of a body of a metre and a half, with +X to its left.
/// </summary>
internal sealed record Chore(float Lasts, Action<Stance, float> Works, Action<Stance> Rests, Func<float, Vector3> Eyes, Action<Canvas, Chore.Hands> Draws)
{
    /// <summary>What is needed to draw the thing: both palms, the body, its waist, where in the turn the work is, and how far it has been put down.</summary>
    internal readonly record struct Hands(Matrix4x4 Left, Matrix4x4 Right, Matrix4x4 Body, Matrix4x4 Waist, float Turn, float Rest);
    /// <summary>Work that cannot stop in the middle, such as a ball in the air.</summary>
    public bool Lands { get; init; }
}

/// <summary>Who does what at the place where one finds them.</summary>
internal static class Chores
{
    /// <summary>From how far away one is noticed, and how many seconds somebody waits then for a word.</summary>
    public const float Near = 4.4f, Waits = 5.5f;
    /// <summary>For pictures: nobody looks up from the work, however near the picture is taken.</summary>
    public static bool Alone;
    /// <summary>Whether Kichi has his ball again, see <see cref="Answers"/>.</summary>
    public enum Ball { None, Thrown, Held }
    public static Ball Plays;
    public static Chore? Of(string who) => who switch
    {
        "genzo" => Sights, "oyuki" => Sorts, "chiyo" or "yasu" => Wrings, "kichi" => Plays switch { Ball.Thrown => Tosses, Ball.Held => Keeps, _ => Draws }, "tadasuke" => Writes, "suma" => Winds, "otama" or "shichi" => Wipes, "jinbei" => Coils, "miller" => Sifts, "suzu" => Tosses, _ => null
    };
    /// <summary>Whether somebody who goes about the island has a mind for it. The bride of this year has not, nor has a girl who came back out of the water, and nobody works while the dead go by.</summary>
    public static bool May(ProjectGame w, string who) => Of(who) != null && w.Running is not Tale.Parade && !(who == "chiyo" && (Tale.Bride.Waits(w) || w.Hour is > 19.5f or < 5.5f)) && !(who == "suzu" && Yokai.MillHouse.Soaked(w, who));
    /// <summary>What they hold, made before anybody comes near.</summary>
    public static IEnumerable<Action> Ahead(string who)
    {
        House[] all = who switch { "genzo" => [Blade, Hammer], "oyuki" => [Basket, Cane, Fruit], "chiyo" or "yasu" => [Cloth], "kichi" => [Twig, Temari], "tadasuke" => [Book, Brush], "suma" => [Wool, Yarn], "otama" or "shichi" => [Cup, Rag], "jinbei" => [Coil, Line], "miller" => [Sieve], "suzu" => [Temari], _ => Postures.Held };
        foreach (var h in all) yield return () => { while (h.Ahead()) { } };
    }

    private static Vector3 V(float x, float y, float z) => new(x, y, z);
    private static float Ease(float a, float b, float x) { x = Math.Clamp((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x); }
    /// <summary>Goes to 1 between a and b, and back to 0 between c and d.</summary>
    private static float Up(float a, float b, float c, float d, float x) => Ease(a, b, x) * (1 - Ease(c, d, x));
    private static Vector3 Mix(Vector3 a, Vector3 b, float t) => Vector3.Lerp(a, b, t);

    /// <summary>The weight on one leg: the hip goes out over it, the shoulders tilt the other way, and the free foot stands a little ahead and to the side.</summary>
    internal static Stance Leans(this Stance s, bool left, float bow, float turn = 0)
    {
        Vector3 l = s.At("foot.L"), r = s.At("foot.R"); float m = left ? 1 : -1; s.Hips(new(.050f * m, -.016f, 0), .10f * m, 0, .085f * m).Bend("spine", turn * .4f, bow * .5f, -.075f * m).Bend("chest", turn * .6f, bow * .5f, -.045f * m);
        return s.Leg(true, l + (left ? default : V(.045f, 0, .070f)), new(.12f, 0, 1), new(left ? .12f : .40f, 0, 1)).Leg(false, r + (left ? V(-.045f, 0, .070f) : default), new(-.12f, 0, 1), new(left ? -.40f : -.12f, 0, 1));
    }
    private static Matrix4x4 Between(Vector3 a, Vector3 b, Vector3 side)
    {
        // From one point to another, with +Z along it and as long as it is.
        var z = b - a; var n = Vector3.Normalize(z); var x = Vector3.Normalize(Vector3.Cross(side, n)); var y = Vector3.Cross(n, x); return new(x.X, x.Y, x.Z, 0, y.X, y.Y, y.Z, 0, z.X, z.Y, z.Z, 0, a.X, a.Y, a.Z, 1);
    }
    private static float Tall(in Matrix4x4 body) => new Vector3(body.M21, body.M22, body.M23).Length();
    private static Matrix4x4 Thick(in Matrix4x4 body) => Matrix4x4.CreateScale(Tall(body), Tall(body), 1);
    private static Vector3 To(in Matrix4x4 at, float x, float y, float z) => Vector3.Transform(new Vector3(x, y, z), at);

    // ---------------------------------------------------------------- the smith: along the edge with one eye, then the thumb over it

    private static readonly House Blade = new("chore-blade", (m, _, _) =>
    {
        // A blade that has no handle yet. The hand holds it by its tang.
        var path = Enumerable.Range(0, 9).Select(i => V(0, -.034f * Pow(i / 8f, 2), .055f + .60f * i / 8f)).ToArray(); m.Tube(Looks.Hemp, path, t => .027f * (t > .86f ? MathF.Max(.05f, (1 - t) / .14f) : 1), V(.40f, .50f, .66f), 6, (_, a) => .24f + .76f * Abs(Sin(a)), 7);
        m.Tube(Looks.Iron, [V(0, 0, -.085f), V(0, 0, .06f)], _ => .012f, null, 6, null, 9, true);
    }, 1), Hammer = new("chore-hammer", (m, _, _) => { m.Log(Looks.Hinoki, V(0, -.20f, 0), V(0, .13f, 0), .015f, .013f, default, V(.92f, .74f, .52f), .04f, 8); m.Box(Looks.Iron, V(.050f, .050f, .135f), V(0, .13f, .012f), null, .010f); }, 1);
    private static readonly Chore Sights = new(8.5f, (s, t) =>
    {
        float aims = Up(.02f, .14f, .46f, .58f, t), thumb = Sin(Ease(.60f, .94f, t) * PI * 3) * .10f; s.Leans(true, .10f + .06f * (1 - aims), -.16f * aims).Bend("neck", 0, .04f, .12f * aims);
        var at = Mix(V(.115f, .960f, .275f), V(.010f, 1.345f, .345f), aims); var tip = Vector3.Normalize(Mix(V(-.93f, .20f, .30f), V(-.10f, -.10f, .98f), aims)); s.Hold(true, at, tip, Mix(V(-.10f, -.40f, .90f), V(-.70f, .70f, .05f), aims));
        var on = at + tip * (.27f + (thumb + .05f) * (1 - aims)); s.Arm(false, Mix(on + V(-.050f, -.045f, -.055f), on + V(-.075f, -.050f, -.030f), aims), Mix(V(.55f, .35f, .75f), V(.80f, .20f, .50f), aims), V(.1f, .92f, .25f), .25f, new(-1, -.7f, -.2f));
    }, s => s.Hold(true, V(.215f, .800f, .110f), V(.06f, .55f, .83f), V(-.10f, -.82f, .55f), 1, new(.8f, -1, -.5f)), t => Mix(V(-.18f, .97f, .36f), V(-.05f, 1.28f, 1.1f), Up(.02f, .14f, .46f, .58f, t)), (c, h) =>
    {
        Blade.Draw(c, h.Left, moves: true); Hammer.Draw(c, Matrix4x4.CreateRotationZ(.30f) * Matrix4x4.CreateTranslation(-.168f, .905f, .050f) * h.Waist, moves: true);
    });

    // ---------------------------------------------------------------- Oyuki: the basket on her arm, and the hand of that arm on her stick

    private static readonly House Basket = new("chore-basket", (m, _, _) =>
    {
        m.Turned(Looks.Straw, V(0, -.30f, 0), [new(0, .012f), new(.085f, 0), new(.112f, .050f), new(.130f, .135f), new(.136f, .140f), new(.126f, .142f), new(.108f, .060f), new(0, .050f)], V(1.15f, .92f, .60f), 14);
        m.Tube(Looks.Bamboo, [.. Enumerable.Range(0, 9).Select(i => i / 8f * PI).Select(a => V(0, -.165f + .165f * Sin(a), -.128f * Cos(a)))], _ => .0075f, V(.95f, .72f, .45f), 5, null, 3); for (int i = 0; i < 9; i++) { float a = i * 2.4f, r = .026f * Sqrt(i); Persimmon(m, V(r * Sin(a), -.170f + (i < 3 ? .012f : 0), r * Cos(a)), .027f); }
    }, 1), Cane = new("chore-cane", (m, _, _) => m.Log(Looks.Hinoki, default, V(0, 0, 1), .017f, .014f, V(.012f, .006f, 0), V(.72f, .52f, .34f), .10f, 8), 1), Fruit = new("chore-fruit", (m, _, _) => Persimmon(m, V(0, -.027f, 0), .030f), 1);
    private static void Persimmon(Maker m, Vector3 at, float r) { m.Turned(Looks.Fruit, at, [new(0, -r * .7f), new(r * .7f, -r * .6f), new(r, 0), new(r * .72f, r * .60f), new(0, r * .62f)], V(1, .40f, .08f), 10); m.Turned(Looks.Leafy, at + V(0, r * .62f, 0), [new(0, .004f), new(r * .55f, .001f)], null, 4); }
    private static readonly Vector3 Top = new(.150f, .925f, .285f);
    private static Stance Stick(Stance s) => s.Hold(true, Top, V(.02f, .99f, -.06f), V(-.45f, -.05f, .88f), 1, new(.9f, -.9f, -.6f));
    private static readonly Chore Sorts = new(5.5f, (s, t) =>
    {
        float up = Up(.22f, .42f, .74f, .92f, t); s.Leans(true, .10f - .07f * up, .12f); Stick(s); s.Hold(false, Mix(V(.075f, .800f, .235f), V(-.030f, 1.060f, .265f), up) + V(0, .05f * Sin(PI * Ease(.22f, .42f, t)), 0), Mix(V(.55f, .10f, .80f), V(.35f, .75f, .55f), up), Mix(V(.55f, -.80f, .20f), V(.60f, .10f, .78f), up), .60f + .3f * up);
    }, s => Stick(s), t => Mix(V(.14f, .74f, .24f), V(-.02f, 1.08f, .30f), Up(.22f, .42f, .74f, .92f, t)), (c, h) =>
    {
        // The basket hangs from the arm a little behind the wrist, and always straight down.
        var hand = To(h.Left, 0, 0, 0); var arm = Vector3.Lerp(hand, To(h.Body, .20f, .955f, .080f), .62f); float k = Tall(h.Body), yaw = Atan2(h.Body.M31, h.Body.M33); Basket.Draw(c, Matrix4x4.CreateScale(k) * Matrix4x4.CreateRotationY(yaw) * Matrix4x4.CreateTranslation(arm + new Vector3(0, .018f * k, 0)), moves: true);
        var up = Vector3.Normalize(hand - To(h.Body, .165f, 0, .330f)); Cane.Draw(c, Thick(h.Body) * Between(hand - up * (hand.Y - h.Body.M42) / MathF.Max(.5f, up.Y), hand + up * (.055f * k), Vector3.UnitX), moves: true); if (h.Rest < .5f && h.Turn is > .12f and < .86f) Fruit.Draw(c, Matrix4x4.CreateTranslation(0, .006f, .030f) * h.Right, moves: true);
    });

    // ---------------------------------------------------------------- wet cloth, twisted between two fists

    private static readonly House Cloth = new("chore-cloth", (m, _, _) =>
    {
        // As long as the distance between the hands. What looks out of the fists on both sides hangs down.
        float Rope(float t, float a) => 1 + .28f * Cos(2 * (a - t * 9)); m.Tube(Looks.Hemp, [.. Enumerable.Range(0, 13).Select(i => V(0, -.020f * Sin(PI * i / 12f), i / 12f))], t => .028f + .014f * Sin(PI * t), V(.62f, .74f, .86f), 9, Rope, 11);
    }, 1), Tail = new("chore-tail", (m, _, _) => m.Sheet(Looks.Hemp, (u, v) => { float w = .022f + .065f * v; return V((u - .5f) * 2 * w, -.21f * v, .020f * Sin(u * 11) * v); }, 7, 3, Vector3.UnitZ, (u, v) => new(u * .12f, v * .17f), (_, v) => new(V(.62f, .74f, .86f) * (1 - .25f * v), 1)), 1);
    private static readonly Chore Wrings = new(4.2f, (s, t) =>
    {
        float turn = Up(.05f, .38f, .62f, .92f, t); s.Leans(false, .20f, .10f * turn).Bend("neck", 0, .05f); foreach (bool left in (bool[])[true, false]) { float m = left ? 1 : -1; s.Hold(left, V(m * (.150f - .030f * turn), .925f + (left ? .025f : -.015f) * turn, .325f), V(-m, .10f * m * turn, .05f), Mix(V(0, .05f, 1), V(0, m * .80f, .60f), turn), 1, new(m, -.35f, -.3f)); }
    }, s => s.Hold(true, V(.185f, .900f, .245f), V(-.35f, .10f, .93f), V(-.45f, -.70f, .30f), 1, new(.9f, -1, -.5f)), t => V(0, .90f, .34f), (c, h) =>
    {
        float k = Tall(h.Body), yaw = Atan2(h.Body.M31, h.Body.M33); Vector3 a = h.Left.Translation, b = Vector3.Lerp(h.Right.Translation, a + new Vector3(0, -.34f * k, 0), Ease(0, 1, h.Rest)); Cloth.Draw(c, Thick(h.Body) * Between(a, b, Vector3.Normalize(new Vector3(h.Body.M31, .01f, h.Body.M33))), moves: true);
        foreach (var p in (Vector3[])[a, b]) Tail.Draw(c, Matrix4x4.CreateScale(k) * Matrix4x4.CreateRotationY(yaw + (p == a ? 1.2f : -1.2f) * (1 - h.Rest)) * Matrix4x4.CreateTranslation(p + new Vector3(0, .012f, 0)), moves: true, copy: p == a ? 0 : 1);
        // The water runs while it is twisted.
        if (h.Rest > .3f || h.Turn is < .16f or > .74f) return; var drops = new List<Instance>(); for (int i = 0; i < 14; i++) { float age = (h.Turn * 9 + Mantis.Core.SeededNoise.At(i, 61)) % 1 * .42f, x = .25f + .5f * Mantis.Core.SeededNoise.At(i, 62); var p = Vector3.Lerp(a, b, x) + new Vector3(0, -.03f - 4.9f * age * age, 0); if (p.Y < h.Body.M42 + .01f) continue; drops.Add(new(Matrix4x4.CreateScale(.0035f, .0035f + .03f * age, .0035f) * Matrix4x4.CreateTranslation(p), Vector4.One)); }
        Works.Drops(c, drops);
    });

    // ---------------------------------------------------------------- Kichi: something with many legs, on the ground

    private static readonly House Twig = new("chore-twig", (m, _, _) => { m.Log(Looks.Hinoki, default, V(0, 0, 1), .009f, .013f, V(.020f, .010f, 0), V(.60f, .42f, .28f), .14f, 7); m.Log(Looks.Hinoki, V(.012f, .004f, .62f), V(.055f, .020f, .74f), .007f, .004f, default, V(.60f, .42f, .28f), .1f, 5); }, 1);
    private static Vector3 Point(float t) => V(.07f + .17f * Sin(t * Tau) + .05f * Sin(t * Tau * 5), .004f + .05f * Up(.90f, .94f, .96f, .995f, t), .50f + .09f * Cos(t * Tau) + .05f * Cos(t * Tau * 5));
    private static readonly Chore Draws = new(6.5f, (s, t) =>
    {
        var p = Point(t); Vector3 l = s.At("foot.L"), r = s.At("foot.R"); s.Hips(V(-.02f, -.110f, -.085f), 0, .30f).Bend("spine", 0, .30f).Bend("chest", .08f, .24f).Bend("neck", 0, -.12f).Leg(true, l + V(.03f, 0, .05f), new(.25f, 0, 1), new(.3f, 0, 1)).Leg(false, r + V(-.03f, 0, -.05f), new(-.25f, 0, 1), new(-.3f, 0, 1));
        var at = V(.09f + .30f * p.X, .690f, .355f + .18f * (p.Z - .5f)); s.Hold(true, at, at - p, V(-.45f, -.25f, .85f), 1, new(1, -.4f, -.4f)); s.Arm(false, V(-.105f, .560f, .165f), V(.10f, -.75f, .62f), V(.05f, -.60f, -.78f), .15f, new(-1, .1f, -.2f));
    }, s => s.Hold(true, V(.235f, .830f, .200f), V(.05f, .98f, -.15f), V(-.35f, -.10f, .90f), 1, new(.8f, -1, -.5f)), Point, (c, h) =>
    {
        var hand = h.Left.Translation; float k = Tall(h.Body); var foot = Vector3.Lerp(To(h.Body, Point(h.Turn).X, Point(h.Turn).Y, Point(h.Turn).Z), To(h.Body, .27f, .01f, .30f), Ease(0, 1, h.Rest)); var up = Vector3.Normalize(hand - foot); Twig.Draw(c, Thick(h.Body) * Between(foot, foot + up * (MathF.Max(Vector3.Distance(foot, hand) + .09f * k, .86f * k)), Vector3.UnitX), moves: true);
    });

    // ---------------------------------------------------------------- the headman and his book

    private static readonly House Book = new("chore-book", (m, _, _) =>
    {
        // Open, with the fold along Z and the pages up. The thumb lies on its lower edge.
        foreach (int s in (int[])[-1, 1]) { m.Box(Looks.Indigo, V(.118f, .005f, .190f), Matrix4x4.CreateRotationZ(s * .16f) * Matrix4x4.CreateTranslation(s * .060f, .006f, 0), null, .002f); m.Box(Looks.Paper, V(.110f, .012f, .180f), Matrix4x4.CreateRotationZ(s * .16f) * Matrix4x4.CreateTranslation(s * .057f, .015f, 0), V(1, .94f, .80f), .003f); for (int i = 0; i < 5; i++) if (s > 0 || i < 3) m.Box(Looks.Black, V(.007f, .0015f, i % 2 == 0 ? .135f : .105f), Matrix4x4.CreateTranslation(0, .0072f, 0) * Matrix4x4.CreateRotationZ(s * .16f) * Matrix4x4.CreateTranslation(s * .057f - .036f + i * .018f, .0145f, i % 2 * -.012f), null, .0005f); }
    }, 1), Brush = new("chore-brush", (m, _, _) => { m.Tube(Looks.Bamboo, [V(0, 0, -.045f), V(0, 0, .150f)], _ => .0065f, V(.9f, .7f, .45f), 6, null, 5, true); m.Tube(Looks.Black, [V(0, 0, -.045f), V(0, 0, -.060f), V(0, 0, -.092f)], t => .0085f * (1 - t * .95f), null, 6, null, 6); }, 1);
    private static readonly Chore Writes = new(7.5f, (s, t) =>
    {
        float line = t * 4 % 1, thinks = Up(.80f, .85f, .94f, .99f, t); s.Leans(false, .05f - .05f * thinks); s.Hold(true, V(.115f, 1.015f, .265f), V(.35f, .30f, .89f), V(-.88f, .05f, .35f), .5f, new(.8f, -1, -.3f));
        s.Hold(false, Mix(V(-.005f - .018f * Floor(t * 4), 1.135f, .355f - .085f * line), V(-.110f, 1.170f, .240f), thinks), V(-.22f, .93f, -.10f), V(.55f, -.10f, .80f), .92f, new(-1, -.7f, -.3f));
    }, s => s.Hold(true, V(.130f, .965f, .225f), V(-.10f, .55f, .80f), V(-.95f, .05f, .20f), .5f, new(.8f, -1, -.4f)), t => V(.03f, 1.04f, .30f), (c, h) =>
    {
        // The left hand carries it from below, so it lies on the palm: the fingers go across it.
        Book.Draw(c, Matrix4x4.CreateRotationZ(PI) * Matrix4x4.CreateTranslation(-.035f, -.022f, .010f) * h.Left, moves: true); Brush.Draw(c, h.Right, moves: true);
    });

    // ---------------------------------------------------------------- Suma winds yarn

    private static readonly House Wool = new("chore-ball", (m, _, _) => { for (int i = 0; i < 5; i++) { var q = Quaternion.CreateFromYawPitchRoll(i * 1.9f, i * 1.1f, i * .7f); m.Turned(Looks.Hemp, default, [new(0, -.046f), new(.030f, -.036f), new(.047f, 0), new(.030f, .036f), new(0, .046f)], V(.30f + .05f * (i % 2), .16f, .42f + .05f * (i % 3)), 10, q); } }, 1), Yarn = new("chore-yarn", (m, _, _) => m.Tube(Looks.Hemp, [default, V(0, 0, 1)], _ => .0022f, V(.36f, .19f, .48f), 3, null, 4), 1);
    private static readonly Chore Winds = new(1.5f, (s, t) =>
    {
        float a = t * Tau; s.Leans(false, .10f, .03f * Sin(a)); s.Hold(true, V(.070f, .985f, .285f), V(.20f, .75f, .60f), V(-.70f, .10f, .68f), .35f); s.Hold(false, V(-.030f + .045f * Sin(a), 1.035f + .050f * Cos(a), .315f), V(.62f, .55f, .50f), V(.62f, -.25f, .70f), .9f, new(-1, -.8f, -.3f));
    }, s => s.Hold(true, V(.110f, .930f, .230f), V(.05f, .60f, .75f), V(-.85f, .05f, .40f), .35f), _ => V(.03f, 1.0f, .30f), (c, h) =>
    {
        var ball = To(h.Left, 0, -.040f, .022f); Wool.Draw(c, Matrix4x4.CreateRotationX(h.Turn * Tau) * Matrix4x4.CreateTranslation(0, -.040f, .022f) * h.Left, moves: true); if (h.Rest < .6f) Yarn.Draw(c, Between(ball, To(h.Right, .01f, 0, .025f), Vector3.UnitY), moves: true);
        // The rest of it comes out of the sleeve.
        Yarn.Draw(c, Between(h.Rest < .6f ? h.Right.Translation : ball, To(h.Body, -.13f * (1 - h.Rest), .80f, .16f), Vector3.UnitX), moves: true, copy: 1);
    });

    // ---------------------------------------------------------------- a cup, and a cloth that goes round in it

    private static readonly House Cup = new("chore-cup", (m, _, _) => m.Turned(Looks.Celadon, V(0, -.045f, 0), [new(0, .008f), new(.024f, .006f), new(.027f, 0), new(.031f, .005f), new(.044f, .040f), new(.047f, .085f), new(.042f, .085f), new(.038f, .040f), new(0, .014f)], null, 14), 1), Rag = new("chore-rag", (m, _, _) => { for (int k = 0; k < 2; k++) { float turn = k * 1.7f; m.Sheet(Looks.Hemp, (u, v) => { float a = turn + (u - .5f) * 2.2f, r = .025f + .085f * v; return V(Sin(a) * r * .7f, .02f - .13f * v * v, Cos(a) * r * .5f + .014f * Sin(u * 13) * v); }, 7, 4, Vector3.UnitZ, (u, v) => new(u * .12f, v * .12f), (_, _) => new(.92f, .84f, .66f, 1)); } }, 1);
    private static readonly Chore Wipes = new(6, (s, t) =>
    {
        // Three times round, and then it is held up against the light.
        float looks = Up(.62f, .72f, .88f, .98f, t), a = t * Tau * 5; s.Leans(true, .07f - .10f * looks, .05f * Sin(a) * (1 - looks)); s.Hold(true, Mix(V(.080f, .985f, .270f), V(.110f, 1.270f, .310f), looks), Mix(V(-.10f, .96f, .20f), V(-.05f, .97f, -.20f), looks), Mix(V(-.70f, 0, .70f), V(-.55f, .10f, .80f), looks), .45f);
        s.Hold(false, Mix(V(-.010f + .022f * Sin(a), 1.040f, .305f + .022f * Cos(a)), V(-.130f, .950f, .240f), looks), Mix(V(.20f, .60f, -.70f), V(.30f, .80f, .50f), looks), V(.80f, -.55f, .20f), .8f, new(-1, -.5f, -.3f));
    }, s => s.Hold(true, V(.120f, .930f, .245f), V(-.05f, .98f, .10f), V(-.75f, 0, .60f), .45f), t => Mix(V(.03f, 1.0f, .30f), V(.09f, 1.32f, .36f), Up(.62f, .72f, .88f, .98f, t)), (c, h) =>
    {
        // On its side of the fingers, with the open end to the thumb.
        Cup.Draw(c, Matrix4x4.CreateRotationX(PI / 2) * Matrix4x4.CreateTranslation(0, -.030f, 0) * h.Left, moves: true); float k = Tall(h.Body); Rag.Draw(c, Matrix4x4.CreateScale(k) * Matrix4x4.CreateRotationY(Atan2(h.Body.M31, h.Body.M33)) * Matrix4x4.CreateTranslation(To(h.Right, 0, -.012f, 0)), moves: true);
    });

    // ---------------------------------------------------------------- Jinbei and the ropes of the litter

    private static readonly House Coil = new("chore-coil", (m, _, _) => { for (int k = 0; k < 4; k++) { float r = .135f + .030f * k, x = (k - 1.5f) * .020f; m.Tube(Looks.Rope, [.. Enumerable.Range(0, 17).Select(i => i / 16f * Tau).Select(a => V(x + .008f * Sin(a * 2 + k), -r * 1.20f + r * 1.20f * Cos(a) + .012f, r * .72f * Sin(a)))], _ => .0125f, V(2.5f, 1.65f, 1.05f), 6, null, 20 + k); } }, 1), Line = new("chore-line", (m, _, _) => m.Tube(Looks.Rope, [.. Enumerable.Range(0, 7).Select(i => V(0, .05f * Sin(PI * i / 6f), i / 6f))], _ => .0125f, V(2.5f, 1.65f, 1.05f), 6, null, 30), 1);
    private static readonly Chore Coils = new(2.6f, (s, t) =>
    {
        float up = Up(.10f, .58f, .72f, .98f, t); s.Leans(true, .22f - .19f * up, -.20f * (1 - up)); s.Hold(true, V(.170f, 1.010f, .275f), V(-.96f, .10f, .20f), V(.10f, .45f, .88f), .95f, new(1, -.8f, -.3f)); s.Hold(false, Mix(V(-.210f, .700f, .300f), V(.040f, 1.055f, .300f), up) + V(-.09f, 0, .06f) * Sin(PI * up), Mix(V(.25f, .85f, -.10f), V(.80f, .50f, .20f), up), V(.35f, -.15f, .92f), 1, new(-1, -.6f, -.4f));
    }, s => s.Hold(true, V(.205f, .930f, .215f), V(-.50f, .05f, .86f), V(.10f, -.20f, .90f), .95f, new(1, -1, -.4f)), t => Mix(V(-.22f, .40f, .40f), V(.08f, .98f, .30f), Up(.10f, .58f, .72f, .98f, t)), (c, h) =>
    {
        float k = Tall(h.Body); Coil.Draw(c, Matrix4x4.CreateScale(k) * Matrix4x4.CreateRotationY(Atan2(h.Body.M31, h.Body.M33) + 1.05f) * Matrix4x4.CreateTranslation(h.Left.Translation), moves: true); var from = Vector3.Lerp(h.Right.Translation, h.Left.Translation, Ease(.3f, .9f, h.Rest)); var ground = To(h.Body, -.30f, .012f, .42f); Line.Draw(c, Thick(h.Body) * Between(from, ground, Vector3.UnitY), moves: true);
        if (h.Rest < .5f) Line.Draw(c, Thick(h.Body) * Matrix4x4.CreateScale(1, -1.6f, 1) * Between(h.Left.Translation, h.Right.Translation, Vector3.UnitY), moves: true, copy: 1); Line.Draw(c, Matrix4x4.CreateScale(k, 1, 1) * Between(ground, To(h.Body, -.75f, .012f, .75f), Vector3.UnitX), moves: true, copy: 2);
    });

    // ---------------------------------------------------------------- the miller and his sieve

    private static readonly House Sieve = new("chore-sieve", (m, _, _) => { m.Turned(Looks.Hinoki, V(0, -.035f, 0), [new(.158f, 0), new(.170f, 0), new(.170f, .070f), new(.158f, .070f), new(.158f, 0)], V(1.1f, 1.0f, .85f), 20, null, 0, true); m.Turned(Looks.Paper, V(0, -.012f, 0), [new(0, .016f), new(.06f, .012f), new(.158f, 0)], V(1, .97f, .90f), 20); }, 1);
    private static readonly Chore Sifts = new(1.1f, (s, t) =>
    {
        float a = t * Tau, x = .030f * Sin(a), z = .012f * Cos(a); s.Leans(false, .14f, .07f * Sin(a)).Bend("neck", 0, .05f); s.Hold(true, V(.170f + x, .955f, .330f + z), V(0, .10f, 1), V(-1, 0, .10f), .7f, new(1, -.7f, -.2f)); s.Hold(false, V(-.170f + x, .955f, .330f + z), V(0, .10f, 1), V(1, 0, .10f), .7f, new(-1, -.7f, -.2f));
    }, s => s.Hold(true, V(.255f, .820f, .060f), V(0, .05f, 1), V(-.10f, -1, 0), .7f, new(.9f, -1, -.4f)), _ => V(0, .95f, .36f), (c, h) =>
    {
        Sieve.Draw(c, Matrix4x4.CreateRotationZ(PI) * Matrix4x4.CreateTranslation(.170f, .004f, 0) * h.Left, moves: true); if (h.Rest > .3f) return; var falls = new List<Instance>(); var mid = To(h.Left, .170f, .05f, 0);
        for (int i = 0; i < 26; i++) { float age = (h.Turn * 2 + Mantis.Core.SeededNoise.At(i, 71)) % 1 * .45f, a = i * 2.4f, r = .13f * Sqrt(i / 26f); var p = mid + new Vector3(r * Sin(a), -4.9f * age * age, r * Cos(a)); if (p.Y < h.Body.M42 + .01f) continue; falls.Add(new(Matrix4x4.CreateScale(.004f, .004f + .02f * age, .004f) * Matrix4x4.CreateTranslation(p), new(1.6f, 1.45f, 1.25f, 1))); } Works.Drops(c, falls);
    });

    // ---------------------------------------------------------------- Suzu and her ball

    private static readonly House Temari = new("chore-temari", (m, _, _) => { m.Turned(Looks.Fruit, default, [new(0, -.060f), new(.030f, -.052f), new(.052f, -.030f), new(.060f, 0), new(.052f, .030f), new(.030f, .052f), new(0, .060f)], V(.05f, .42f, .46f), 14); for (int k = 0; k < 3; k++) { var q = Quaternion.CreateFromYawPitchRoll(k * PI / 3, PI / 2, 0); m.Turned(Looks.Fruit, default, [new(.0590f, -.009f), new(.0615f, -.008f), new(.0615f, .008f), new(.0590f, .009f)], V(.98f, .68f, .14f), 18, q, 0, true); } }, 1);
    private const float Throws = .16f;
    private static readonly Chore Tosses = new(1.05f, (s, t) =>
    {
        float push = Exp(-Pow((t - .12f) / .10f, 2)), gives = Exp(-Pow((t - .97f) / .05f, 2)) + Exp(-Pow((t + .03f) / .05f, 2)); s.Leans(false, .02f - .05f * push).Bend("neck", 0, -.10f * (1 - gives)); s.Arm(true, V(.105f, .975f + .070f * push - .030f * gives, .205f), V(-.35f, .10f, .93f), V(-.05f, 1, 0), .15f); s.Arm(false, V(-.115f, .950f + .02f * push, .195f), V(.35f, .10f, .93f), V(.05f, 1, 0), .15f);
    }, s => s.Arm(true, V(.140f, .950f, .190f), V(-.45f, .10f, .88f), V(-.05f, 1, 0), .30f), t => V(.03f, 1.05f + 2.2f * Math.Clamp((t - Throws) / (1 - Throws), 0, 1) * (1 - Math.Clamp((t - Throws) / (1 - Throws), 0, 1)), .32f), (c, h) =>
    {
        float air = Math.Clamp((h.Turn - Throws) / (1 - Throws), 0, 1); var p = To(h.Left, 0, -.075f, 0) + new Vector3(0, 2.1f * air * (1 - air), 0) * (1 - Ease(0, .1f, h.Rest)); Temari.Draw(c, Matrix4x4.CreateScale(Tall(h.Body)) * Matrix4x4.CreateFromYawPitchRoll(.4f, air * 7, .3f) * Matrix4x4.CreateTranslation(p), moves: true);
    }) { Lands = true };
    /// <summary>The same ball, and nobody throws it: it lies in both hands, and is turned a little now and then.</summary>
    private static readonly Chore Keeps = new(9, (s, t) => { s.Leans(false, .05f).Bend("neck", 0, .16f); s.Arm(true, V(.080f, .930f, .200f), V(-.55f, .10f, .85f), V(-.35f, .9f, 0), .25f); s.Arm(false, V(-.090f, .930f, .200f), V(.55f, .10f, .85f), V(.35f, .9f, 0), .25f); }, Tosses.Rests, _ => V(0, .95f, .24f), (c, h) => Tosses.Draws(c, h with { Turn = 0, Rest = 1 }));
}
