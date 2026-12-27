using System.Numerics;

namespace MantisProject.Folk;

internal sealed partial class Likeness
{
    /// <summary>
    /// The colour of a village is in the cloth of its people: rust, ochre and indigo in Momiji, sea green and faded red in Amagaura, white and dark plum in Yunomori, leaf green at the mill, lilac and moss in Tokowa.
    /// Whoever has something to ask of a hunter wears one colour that nobody beside them has, so that one finds them again from the other end of the street. How rough the cloth is and what is woven into it stays as it was.
    /// </summary>
    private static (string Who, Vector3 Tone, Vector3 Other, Vector3 Belt)[] Dyes =>
    [
        // Momiji. The smith is the bluest thing in it, Otama the warmest, and the headman has the only gold belt.
        ("genzo", new(.026f, .058f, .165f), new(.05f, .09f, .20f), new(.30f, .12f, .030f)), ("otama", new(.350f, .105f, .030f), new(.235f, .050f, .018f), new(.030f, .055f, .150f)), ("bloodless", new(.350f, .105f, .030f), new(.235f, .050f, .018f), new(.030f, .055f, .150f)),
        ("tadasuke", new(.024f, .026f, .060f), new(.052f, .056f, .120f), new(.360f, .190f, .050f)), ("suma", new(.200f, .105f, .040f), new(.440f, .300f, .140f), new(0.068f, 0.030f, 0.061f)), ("jinbei", new(.225f, .070f, .030f), new(.400f, .200f, .090f), new(.040f, .060f, .130f)),
        ("kichi", new(.300f, .145f, .040f), new(.130f, .055f, .024f), new(.030f, .060f, .170f)), ("gonta", new(.190f, .070f, .032f), new(.085f, .036f, .024f), new(.340f, .200f, .050f)), ("sada", new(.028f, .050f, .135f), new(.340f, .320f, .300f), new(.300f, .080f, .030f)),
        ("wife", new(.290f, .155f, .060f), new(.420f, .280f, .130f), new(.180f, .050f, .026f)), ("shichi", new(.350f, .190f, .045f), new(.190f, .085f, .025f), new(0.061f, 0.071f, 0.035f)), ("mei", new(.300f, .070f, .028f), new(.480f, .310f, .160f), new(.040f, .070f, .170f)), ("tokuji", new(.240f, .100f, .035f), new(.380f, .220f, .090f), new(.035f, .055f, .120f)),
        ("yohei", new(.034f, .050f, .125f), new(.110f, .130f, .200f), new(.380f, .200f, .045f)),
        // The mill.
        ("miller", new(0.123f, 0.176f, 0.058f), new(0.263f, 0.303f, 0.151f), new(.300f, .180f, .050f)), ("suzu", new(0.165f, 0.237f, 0.079f), new(.520f, .500f, .300f), new(.420f, .170f, .030f)),
        // Amagaura. Isa speaks for the village, and Genpachi has the net.
        ("isa", new(.020f, .175f, .140f), new(.110f, .290f, .245f), new(.420f, .115f, .060f)), ("genpachi", new(.340f, .095f, .065f), new(.460f, .230f, .180f), new(.050f, .170f, .150f)), ("nami", new(.110f, .310f, .270f), new(.420f, .480f, .400f), new(.300f, .090f, .065f)), ("haru", new(.290f, .100f, .085f), new(.430f, .250f, .210f), new(.045f, .150f, .135f)),
        ("heita", new(.055f, .160f, .140f), new(.170f, .280f, .240f), new(.260f, .080f, .055f)), ("tome", new(.150f, .085f, .080f), new(.300f, .210f, .190f), new(.050f, .140f, .120f)), ("sango", new(.050f, .200f, .185f), new(.260f, .380f, .330f), new(.340f, .180f, .070f)), ("umi", new(.330f, .110f, .080f), new(.480f, .330f, .270f), new(.045f, .180f, .160f)),
        ("ferryman", new(.060f, .130f, .115f), new(.170f, .230f, .200f), new(.260f, .085f, .050f)), ("masa", new(.040f, .165f, .150f), new(.180f, .310f, .280f), new(.250f, .090f, .060f)), ("suga", new(.130f, .195f, .175f), new(.270f, .340f, .310f), new(.250f, .090f, .060f)), ("kasaji", new(0.095f, 0.157f, 0.105f), new(.230f, .320f, .200f), new(.360f, .190f, .055f)), ("priest", new(.47f, .455f, .42f), new(.52f, .51f, .48f), new(.055f, .210f, .190f)),
        // Yunomori.
        ("isaku", new(0.089f, 0.029f, 0.061f), new(0.173f, 0.090f, 0.130f), new(.450f, .420f, .370f)), ("yasu", new(0.060f, 0.026f, 0.050f), new(0.138f, 0.079f, 0.119f), new(.430f, .400f, .350f)), ("shino", new(.480f, .440f, .420f), new(0.149f, 0.053f, 0.109f), new(0.101f, 0.029f, 0.071f)), ("koyuki", new(0.191f, 0.058f, 0.089f), new(.460f, .290f, .310f), new(.420f, .400f, .360f)), ("toyo", new(.42f, .39f, .35f), new(0.112f, 0.053f, 0.092f), new(0.094f, 0.035f, 0.071f)),
        // Tokowa.
        ("sen", new(0.194f, 0.125f, 0.240f), new(.420f, .320f, .460f), new(.340f, .280f, .110f)), ("aged", new(0.194f, 0.125f, 0.240f), new(.420f, .320f, .460f), new(.340f, .280f, .110f)), ("umeno", new(0.136f, 0.159f, 0.073f), new(0.286f, 0.299f, 0.180f), new(0.205f, 0.093f, 0.126f)), ("kume", new(.140f, .115f, .210f), new(.290f, .260f, .380f), new(.200f, .190f, .070f)), ("denzo", new(0.066f, 0.072f, 0.042f), new(0.156f, 0.163f, 0.103f), new(0.153f, 0.107f, 0.193f)), ("kyubei", new(.230f, .200f, .070f), new(.110f, .095f, .035f), new(0.105f, 0.078f, 0.158f)),
        // On the road, where everybody comes from somewhere else.
        ("tazu", new(.026f, .080f, .250f), new(.150f, .230f, .400f), new(.420f, .180f, .045f)), ("kinu", new(0.160f, 0.045f, 0.078f), new(.440f, .290f, .200f), new(.040f, .080f, .170f)), ("matahachi", new(.430f, .360f, .220f), new(.050f, .095f, .230f), new(.035f, .070f, .200f)), ("sakubei", new(.190f, .165f, .050f), new(.330f, .290f, .120f), new(.045f, .080f, .160f)), ("yahei", new(.180f, .080f, .032f), new(.330f, .200f, .090f), new(.030f, .070f, .130f)), ("rintaro", new(.040f, .140f, .120f), new(.230f, .320f, .250f), new(.330f, .200f, .060f)), ("setsu", new(0.091f, 0.045f, 0.124f), new(0.221f, 0.155f, 0.274f), new(.340f, .130f, .060f)), ("muneji", new(.030f, .046f, .110f), new(.080f, .100f, .190f), new(.300f, .120f, .035f))
    ];
    private static Dictionary<string, Outfit> Dyed(Dictionary<string, Outfit> all)
    {
        foreach (var (who, tone, other, belt) in Dyes) if (all.TryGetValue(who, out var was)) all[who] = was with { Tone = new(tone, was.Tone.W), Other = new(other, was.Other.W), Belt = new(belt, was.Belt.W) }; return all;
    }
}
