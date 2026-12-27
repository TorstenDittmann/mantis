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
}
