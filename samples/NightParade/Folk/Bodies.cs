using System.Numerics;

namespace MantisProject.Folk;

/// <summary>What somebody looks like from far away, before one knows the face.</summary>
internal enum Figure { Broad, Barrel, Thin, Bent, Slim, Sturdy, Tall, Child }

/// <summary>Who is built how, and how each of them stands when nothing is asked of them. One knows somebody by it from the other end of the street.</summary>
internal static class Bodies
{
    private static readonly Dictionary<string, Figure> All = new (Figure Kind, string Names)[]
    {
        (Figure.Broad, "genzo kanbei eko roku jinbei muneji kyubei heita hayato"), (Figure.Barrel, "gonta tenzo tokuji masa umeno yahei washer"),
        (Figure.Thin, "miller shichi kasaji gyoku matahachi jiro mohei ferryman kume doan kyuzo"), (Figure.Bent, "oyuki toyo suma aged ofuku rosen genpachi fuki yohei tome sakubei"),
        (Figure.Slim, "chiyo sen kuzuha kinu setsu rintaro nurse nure yuki"), (Figure.Sturdy, "otama bloodless wife isa haru tazu suga sada ine mosuke"),
        (Figure.Tall, "tadasuke denzo sakon dokai priest shino donen isaku yasu drowned frozen kurobei"), (Figure.Child, "kichi suzu mei koyuki nami umi sango shoan warashi")
    }.SelectMany(k => k.Names.Split(' ').Select(n => (n, k.Kind))).ToDictionary(p => p.n, p => p.Kind);
    public static Figure? Of(string who) => All.TryGetValue(who, out var kind) ? kind : null;

    /// <summary>How slowly somebody of this kind goes from one foot to the other, in seconds, and how far.</summary>
    public static (float Sways, float Shift) Weight(Figure kind) => kind switch { Figure.Broad => (13, .5f), Figure.Barrel => (10, .5f), Figure.Thin => (5, .9f), Figure.Bent => (9, .5f), Figure.Slim => (12, .4f), Figure.Sturdy => (8, .8f), Figure.Tall => (15, .3f), _ => (3, 1.3f) };

    /// <summary>How somebody of this kind walks: how far the weight falls to the side with every step, how far the hips go down, how far the shoulders turn against them, and how the back is held.</summary>
    public static (float Roll, float Drop, float Turn, float Bow) Walk(Figure kind) => kind switch { Figure.Broad => (.055f, .012f, .10f, .03f), Figure.Barrel => (.085f, .006f, .05f, -.09f), Figure.Thin => (.012f, .004f, .05f, .08f), Figure.Bent => (.040f, .004f, .02f, .05f), Figure.Slim => (.030f, .002f, .06f, -.02f), Figure.Sturdy => (.060f, .008f, .08f, 0), Figure.Tall => (.010f, .006f, .03f, -.03f), _ => (.045f, .020f, .12f, -.04f) };

    /// <summary>The feet, the hips and the back of somebody who only stands there.</summary>
    public static void Stands(Figure kind, bool other, Stance s)
    {
        Vector3 left = s.At("foot.L"), right = s.At("foot.R"); float m = other ? -1 : 1; void Feet(float wide, float ahead, float outL, float outR)
        {
            // Whoever is the other one stands on the other foot.
            float back = MathF.Min(0, ahead), front = MathF.Max(0, ahead); s.Leg(true, left + new Vector3(wide, 0, other ? front : back), new(outL * .5f, 0, 1), new(outL, 0, 1)).Leg(false, right + new Vector3(-wide, 0, other ? back : front), new(-outR * .5f, 0, 1), new(-outR, 0, 1));
        }
        switch (kind)
        {
            case Figure.Broad: s.Hips(new(.028f * m, -.014f, 0), .08f * m, 0, .065f * m).Bend("spine", 0, -.03f, -.06f * m).Bend("chest", -.10f * m, -.06f, -.04f * m); Feet(.055f, .050f, .40f, .40f); break;
            case Figure.Barrel: s.Hips(new(0, -.008f, .046f), 0, -.12f).Bend("spine", 0, -.11f).Bend("chest", 0, .02f).Bend("neck", 0, .14f); Feet(.040f, 0, .60f, .60f); break;
            case Figure.Thin: s.Hips(new(.018f * m, -.006f, .020f), 0, -.05f, .04f * m).Bend("spine", 0, .10f, -.02f * m).Bend("chest", 0, .15f, -.05f * m).Bend("neck", 0, -.18f, .05f * m); Feet(-.020f, .020f, .05f, .15f); break;
            case Figure.Bent: s.Hips(new(.012f * m, 0, 0), 0, 0, .04f * m).Bend("chest", .06f * m, .05f, -.04f * m); Feet(.012f, .030f, .25f, .20f); break;
            case Figure.Slim: s.Hips(new(.048f * m, -.013f, 0), .34f * m, 0, .105f * m).Bend("spine", -.12f * m, 0, -.105f * m).Bend("chest", -.24f * m, 0, -.075f * m).Bend("neck", 0, 0, .06f * m); Feet(-.010f, -.045f, .15f, .10f); break;
            case Figure.Sturdy: s.Hips(new(.036f * m, -.012f, 0), -.06f * m, -.03f, .080f * m).Bend("spine", 0, -.02f, -.07f * m).Bend("chest", .06f * m, .02f, -.03f * m); Feet(.045f, .035f, .35f, .35f); break;
            case Figure.Tall: s.Bend("spine", 0, -.05f).Bend("chest", 0, -.06f).Bend("neck", 0, .08f); Feet(.010f, 0, .32f, .32f); break;
            default: s.Hips(new(.016f * m, -.004f, .026f), .10f * m, -.12f, .05f * m).Bend("spine", 0, -.06f, -.05f * m).Bend("chest", -.12f * m, .08f).Bend("neck", 0, .06f, .08f * m); Feet(.018f, .060f, -.22f, .35f); break;
        }
    }

    /// <summary>What the arms do meanwhile. There are two or three ways for each kind, and nothing means that they hang.</summary>
    public static Action<Stance>? Arms(Figure kind, int way) => (kind, way % 3) switch
    {
        (Figure.Broad, 0) => Akimbo(.90f), (Figure.Broad, 1) => Crossed, (Figure.Broad, _) => One(true, .90f),
        (Figure.Barrel, 0) => s => s.Arm(true, new(.100f, .985f, .245f), new(-.88f, -.25f, .10f), new(-.10f, -.45f, -.90f), .35f, new(1, -.6f, -.4f)).Arm(false, new(-.100f, .975f, .255f), new(.88f, -.25f, .10f), new(.10f, -.45f, -.90f), .35f, new(-1, -.6f, -.4f)),
        (Figure.Barrel, 1) => Akimbo(.30f), (Figure.Barrel, _) => Behind,
        (Figure.Thin, 0) => s => s.Arm(true, new(-.080f, .985f, .165f), new(-.90f, .15f, .10f), new(.05f, -.10f, -1), .45f), // the left hand holds the right elbow
        (Figure.Thin, 1) => s => s.Arm(true, new(.030f, 1.060f, .190f), new(-.80f, .30f, .15f), new(-.10f, -.40f, -1), .55f).Arm(false, new(-.030f, 1.045f, .215f), new(.80f, .30f, .15f), new(.10f, .20f, -1), .55f), // the hands rub each other
        (Figure.Thin, _) => null,
        (Figure.Bent, 0) => Behind, (Figure.Bent, 1) => s => s.Arm(true, new(.050f, .925f, -.150f), new(-.75f, .10f, -.15f), new(.05f, 0, 1), .30f, new(1, -.2f, -.7f)), (Figure.Bent, _) => Low,
        (Figure.Slim, 0) => s => s.Arm(true, new(.045f, .915f, .200f), new(-.92f, -.25f, .15f), new(-.05f, -.25f, -1), .45f).Arm(false, new(-.045f, .905f, .215f), new(.92f, -.25f, .15f), new(.05f, -.25f, -1), .45f),
        (Figure.Slim, 1) => s => s.Arm(true, new(.060f, 1.180f, .150f), new(-.65f, .70f, .05f), new(.10f, -.05f, -1), .35f).Arm(false, new(-.020f, .960f, .200f), new(.95f, .05f, .10f), new(0, -.10f, -1), .40f), // a hand at the collar
        (Figure.Slim, _) => Low,
        (Figure.Sturdy, 0) => Akimbo(.25f), (Figure.Sturdy, 1) => One(false, .25f), (Figure.Sturdy, _) => Low,
        (Figure.Tall, 0) => Sleeved, (Figure.Tall, 1) => Behind, (Figure.Tall, _) => Crossed,
        (_, 0) => Behind, (_, 1) => s => s.Arm(true, new(.105f, .900f, .150f), new(-.10f, -.90f, .30f), new(-.50f, 0, -1), .60f), _ => null
    };
    private static Action<Stance> Akimbo(float closed) => s => { One(true, closed)(s); One(false, closed)(s); };
    private static Action<Stance> One(bool left, float closed) => s => { float m = left ? 1 : -1; s.Arm(left, new(.180f * m, .925f, .060f), new(-.45f * m, -.40f, .75f), new(-.90f * m, -.05f, -.35f), closed, new(1 * m, -.12f, -.50f)); };
    private static void Behind(Stance s) => s.Arm(true, new(.040f, .915f, -.155f), new(-.80f, -.15f, -.10f), new(.05f, 0, 1), .45f, new(1, -.4f, -.7f)).Arm(false, new(-.040f, .900f, -.175f), new(.80f, -.15f, -.10f), new(-.05f, 0, 1), .45f, new(-1, -.4f, -.7f));
    private static void Low(Stance s) => s.Arm(true, new(.040f, .860f, .195f), new(-.70f, -.60f, .15f), new(-.05f, -.15f, -1), .40f).Arm(false, new(-.040f, .850f, .215f), new(.70f, -.60f, .15f), new(.05f, -.15f, -1), .40f);
    private static void Crossed(Stance s) => s.Arm(true, new(-.045f, 1.100f, .205f), new(-.95f, .15f, -.10f), new(0, -.10f, -1), .50f, new(1, -.7f, .1f)).Arm(false, new(.045f, 1.075f, .235f), new(.95f, .15f, -.10f), new(0, -.10f, -1), .50f, new(-1, -.7f, .1f));
    private static void Sleeved(Stance s) => s.Arm(true, new(.030f, .985f, .195f), new(-.95f, .05f, .10f), new(0, -.10f, -1), .55f).Arm(false, new(-.030f, .975f, .215f), new(.95f, .05f, .10f), new(0, -.10f, -1), .55f);
}
