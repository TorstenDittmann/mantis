using System.Numerics;
using MantisProject.Homes;
using static System.MathF;

namespace MantisProject.Folk;

/// <summary>What the arms and the weight do when somebody only stands there.</summary>
internal enum Posture { Hangs, Akimbo, One, Behind, Low, Sleeved, Crossed, Chin, Elbow, Rubs, Collar, Belly, Aches, Nape, Staff, Bundle, Squats }

/// <summary>
/// Seventeen ways to stand about. Everybody has a few that suit their age and their work, and takes the first that nobody within ten metres has already.
/// It is only the picture: the game reads nothing of it.
/// </summary>
internal static class Postures
{
    /// <summary>Within this distance no two people stand in the same way.</summary>
    public const float Apart = 10;
    // Whoever is known by it never changes it.
    private static readonly Dictionary<string, Posture> Own = new() { ["genzo"] = Posture.Akimbo, ["gonta"] = Posture.Belly, ["chiyo"] = Posture.Low, ["oyuki"] = Posture.Aches };
    // What somebody would like best, before what others of their kind do.
    private static readonly Dictionary<string, Posture> Likes = new()
    {
        ["suma"] = Posture.Aches, ["otama"] = Posture.Akimbo, ["tadasuke"] = Posture.Low, ["sada"] = Posture.Chin, ["donen"] = Posture.Sleeved, ["rosen"] = Posture.Staff, ["eko"] = Posture.Sleeved, ["gyoku"] = Posture.Rubs, ["shoan"] = Posture.Behind, ["priest"] = Posture.Sleeved,
        ["kanbei"] = Posture.Crossed, ["muneji"] = Posture.One, ["toyo"] = Posture.Staff, ["kurobei"] = Posture.Staff, ["tome"] = Posture.Staff, ["genpachi"] = Posture.Staff, ["isa"] = Posture.Bundle, ["haru"] = Posture.Bundle, ["ine"] = Posture.Bundle, ["mosuke"] = Posture.Bundle, ["kinu"] = Posture.Collar, ["shichi"] = Posture.Nape, ["roku"] = Posture.Nape, ["mei"] = Posture.Squats, ["umi"] = Posture.Squats, ["kichi"] = Posture.Squats, ["masa"] = Posture.Belly, ["kuzuha"] = Posture.Sleeved, ["setsu"] = Posture.Low, ["yuki"] = Posture.Low, ["rintaro"] = Posture.Behind
    };
    private static readonly Dictionary<Figure, Posture[]> Suits = new()
    {
        [Figure.Broad] = [Posture.Crossed, Posture.One, Posture.Akimbo, Posture.Nape, Posture.Squats, Posture.Hangs, Posture.Behind], [Figure.Barrel] = [Posture.Belly, Posture.Behind, Posture.One, Posture.Akimbo, Posture.Squats, Posture.Sleeved, Posture.Nape],
        [Figure.Thin] = [Posture.Elbow, Posture.Rubs, Posture.Nape, Posture.Hangs, Posture.Squats, Posture.Sleeved, Posture.Chin], [Figure.Bent] = [Posture.Staff, Posture.Behind, Posture.Aches, Posture.Low, Posture.Rubs, Posture.Sleeved, Posture.Chin],
        [Figure.Slim] = [Posture.Low, Posture.Collar, Posture.Sleeved, Posture.Elbow, Posture.Bundle, Posture.Chin, Posture.Rubs], [Figure.Sturdy] = [Posture.One, Posture.Bundle, Posture.Akimbo, Posture.Chin, Posture.Low, Posture.Elbow, Posture.Aches],
        [Figure.Tall] = [Posture.Sleeved, Posture.Behind, Posture.Crossed, Posture.Chin, Posture.Staff, Posture.Low, Posture.Hangs], [Figure.Child] = [Posture.Squats, Posture.Behind, Posture.Collar, Posture.Nape, Posture.Hangs, Posture.One, Posture.Akimbo]
    };
    // What a contract has done to somebody shows in the arms as well, from further away than a face can be read.
    private static readonly Dictionary<Temper, Posture[]> Feels = new()
    {
        [Temper.Grieves] = [Posture.Low, Posture.Sleeved, Posture.Elbow], [Temper.Cold] = [Posture.Crossed, Posture.Behind, Posture.Sleeved], [Temper.Afraid] = [Posture.Collar, Posture.Rubs, Posture.Elbow]
    };
    private static readonly Posture[] Every = Enum.GetValues<Posture>();
    /// <summary>Whoever has a way of standing that is theirs alone.</summary>
    public static Posture? Always(string who) => Own.TryGetValue(who, out var p) ? p : null;

    /// <summary>The first way that suits somebody and that nobody near has.</summary>
    /// <param name="things">Whether they may hold something or sit down on their heels for it.</param>
    public static Posture Choose(string who, bool things, IReadOnlyCollection<Posture> taken, Temper feels = Temper.Calm)
    {
        if (Always(who) is { } own) return own; if (Bodies.Of(who) is not { } kind) return Posture.Hangs; bool Free(Posture p) => !taken.Contains(p) && (things || p is not (Posture.Staff or Posture.Bundle or Posture.Squats));
        if (Feels.TryGetValue(feels, out var felt)) foreach (var p in felt) if (Free(p)) return p;
        if (Likes.TryGetValue(who, out var likes) && Free(likes)) return likes; var suits = Suits[kind]; int first = who.Sum(c => c) % suits.Length; for (int i = 0; i < suits.Length; i++) if (Free(suits[(first + i) % suits.Length])) return suits[(first + i) % suits.Length];
        foreach (var p in Every) if (Free(p) && p is not (Posture.Belly or Posture.Squats)) return p; return suits[first];
    }

    private static Vector3 V(float x, float y, float z) => new(x, y, z);
    /// <summary>The arms, and with some the back, over the way in which this kind of body stands.</summary>
    public static void Does(Posture p, Stance s)
    {
        switch (p)
        {
            case Posture.Akimbo: Hip(s, true); Hip(s, false); break;
            case Posture.One: Hip(s, true); break;
            case Posture.Behind: s.Bend("chest", 0, -.05f).Arm(true, V(.040f, .885f, -.150f), V(-.80f, -.15f, -.10f), V(.05f, 0, 1), .45f, V(1, -.4f, -.7f)).Arm(false, V(-.040f, .870f, -.170f), V(.80f, -.15f, -.10f), V(-.05f, 0, 1), .45f, V(-1, -.4f, -.7f)); break;
            case Posture.Low: s.Arm(true, V(.040f, .845f, .190f), V(-.70f, -.60f, .15f), V(-.05f, -.15f, -1), .40f).Arm(false, V(-.040f, .835f, .210f), V(.70f, -.60f, .15f), V(.05f, -.15f, -1), .40f); break;
            // Each hand is in the other sleeve, so one sees only cloth.
            case Posture.Sleeved: s.Arm(true, V(-.050f, .990f, .178f), V(-.93f, -.04f, -.36f), V(0, -.10f, -1), .55f).Arm(false, V(.050f, .990f, .194f), V(.93f, -.04f, -.36f), V(0, -.10f, -1), .55f); break;
            // The left hand is under the right arm, and the right one lies on the left.
            case Posture.Crossed: s.Arm(true, V(-.060f, 1.010f, .165f), V(-.88f, .30f, -.36f), V(.20f, 0, -1), .35f, V(1, -.9f, .1f)).Arm(false, V(.055f, 1.035f, .225f), V(.90f, .28f, -.34f), V(-.20f, 0, -1), .22f, V(-1, -.9f, .1f)); break;
            case Posture.Chin: s.Bend("neck", 0, .05f, -.06f).Arm(false, V(-.045f, .920f, .195f), V(.92f, -.15f, .15f), V(.05f, .30f, -1), .45f).Arm(true, V(.055f, 1.210f, .175f), V(-.30f, .90f, .10f), V(-.55f, .10f, -.85f), .50f, V(.6f, -1, .1f)); break;
            // One arm hangs, and the other hand holds its elbow.
            case Posture.Elbow: s.Arm(true, V(-.095f, .925f, .135f), V(-.90f, .15f, -.10f), V(.05f, -.10f, -1), .45f); break;
            case Posture.Rubs: s.Bend("chest", 0, .05f).Arm(true, V(.030f, 1.015f, .195f), V(-.80f, .30f, .15f), V(-.10f, -.40f, -1), .55f).Arm(false, V(-.030f, 1.000f, .220f), V(.80f, .30f, .15f), V(.10f, .20f, -1), .55f); break;
            case Posture.Collar: s.Arm(true, V(.060f, 1.135f, .150f), V(-.65f, .70f, .05f), V(.10f, -.05f, -1), .35f).Arm(false, V(-.020f, .935f, .190f), V(.95f, .05f, .10f), V(0, -.10f, -1), .40f); break;
            case Posture.Belly: s.Arm(true, V(.100f, .960f, .245f), V(-.88f, -.25f, .10f), V(-.10f, -.45f, -.90f), .35f, V(1, -.6f, -.4f)).Arm(false, V(-.100f, .950f, .255f), V(.88f, -.25f, .10f), V(.10f, -.45f, -.90f), .35f, V(-1, -.6f, -.4f)); break;
            case Posture.Aches: s.Bend("spine", 0, -.04f).Arm(true, V(.055f, .890f, -.140f), V(-.75f, .10f, -.15f), V(.05f, 0, 1), .40f, V(1, -.3f, -.6f)); break;
            // Somebody who does not know what to say has a hand at the back of the neck.
            case Posture.Nape: s.Bend("neck", 0, .10f, .12f).Arm(false, V(-.085f, 1.235f, .000f), V(.50f, .45f, -.70f), V(.60f, .10f, .55f), .30f, V(-1, -.75f, .55f)); break;
            // Both hands on the end of a stick, and some of the weight.
            case Posture.Staff: s.Bend("spine", 0, .07f).Bend("chest", 0, .05f).Bend("neck", 0, -.08f); Holds(p, s); s.Arm(false, Top + V(-.045f, .052f, -.050f), V(.62f, -.10f, .75f), V(.05f, -1, 0), .45f, V(-1, -.5f, -.3f)); break;
            case Posture.Bundle: s.Bend("spine", 0, -.05f, .03f); Holds(p, s); s.Arm(false, s.At("hand.L") + V(-.175f, .030f, -.010f), V(.70f, .10f, .55f), V(.55f, .80f, -.10f), .15f, V(-1, -.7f, -.4f)); break;
            case Posture.Squats: Squat(s); break;
        }
    }
    private static void Hip(Stance s, bool left) { float m = left ? 1 : -1; s.Arm(left, V(.172f * m, .895f, .055f), V(-.45f * m, -.40f, .75f), V(-.90f * m, -.05f, -.35f), .30f, V(m, -.4f, -.75f)); }
    private static void Squat(Stance s)
    {
        // Down between the knees, the heels on the ground, and the arms across them.
        Vector3 left = s.At("foot.L"), right = s.At("foot.R"); s.Hips(V(0, -.50f, -.115f), 0, .22f).Bend("spine", 0, .24f).Bend("chest", 0, .16f).Bend("neck", 0, -.36f).Leg(true, left + V(.035f, 0, .010f), V(.42f, .25f, 1), V(.40f, 0, 1)).Leg(false, right + V(-.035f, 0, -.020f), V(-.42f, .25f, 1), V(-.40f, 0, 1));
        Vector3 a = s.At("knee.L"), b = s.At("knee.R"), mid = (a + b) / 2; s.Arm(true, mid + V(.035f, .055f, .040f), V(-.85f, -.25f, .30f), V(0, -.9f, -.4f), .25f, V(1, .1f, 0)).Arm(false, mid + V(-.030f, .075f, .060f), V(.85f, -.30f, .30f), V(0, -.9f, -.4f), .25f, V(-1, .1f, 0));
    }

    // ---------------------------------------------------------------- a stick and a bundle, which stay in the left arm whatever the other hand says

    private static readonly Vector3 Top = V(.060f, .900f, .290f);
    private static void Holds(Posture p, Stance s) { if (p == Posture.Staff) s.Hold(true, Top, V(.02f, .99f, -.06f), V(-.45f, -.05f, .88f), 1, V(.9f, -.9f, -.6f)); else s.Arm(true, V(.080f, .860f, .260f), V(-.80f, .05f, .45f), V(-.10f, .95f, -.20f), .15f, V(1, -.8f, -.3f)); }
    private static readonly House Stick = new("stands-stick", (m, _, _) => m.Log(Looks.Hinoki, default, V(0, 0, 1), .017f, .014f, V(.014f, .006f, 0), V(.40f, .30f, .24f), .10f, 7), 1), Load = new("stands-bundle", (m, _, _) =>
    {
        // Something square in a cloth, whose corners are tied on top.
        m.Turned(Looks.Hemp, V(0, -.085f, 0), [new(0, 0), new(.125f, .002f), new(.140f, .020f), new(.136f, .110f), new(.105f, .140f), new(.030f, .168f), new(0, .170f)], V(.34f, .24f, .46f), 4, Quaternion.CreateFromAxisAngle(Vector3.UnitY, PI / 4));
        foreach (int k in (int[])[-1, 1]) m.Tube(Looks.Hemp, [V(0, .075f, 0), V(k * .040f, .125f, .010f), V(k * .085f, .118f, .016f), V(k * .118f, .070f, .014f)], t => .026f * (1 - .60f * t), V(.44f, .32f, .58f), 6, null, 5);
    }, 1);
    public static House[] Held => [Stick, Load];
    /// <summary>What is held, in the form of a work that is always resting.</summary>
    public static Chore? Thing(Posture p) => p switch { Posture.Staff => Leaned, Posture.Bundle => Carried, _ => null };
    private static readonly Chore Leaned = new(9, (s, _) => Holds(Posture.Staff, s), s => Holds(Posture.Staff, s), _ => V(0, .2f, 1), (c, h) =>
    {
        float k = new Vector3(h.Body.M21, h.Body.M22, h.Body.M23).Length(); var hand = h.Left.Translation; var up = Vector3.Normalize(hand - Vector3.Transform(V(.055f, 0, .345f), h.Body)); var foot = hand - up * ((hand.Y - h.Body.M42) / MathF.Max(.5f, up.Y)); Vector3 z = hand + up * (.055f * k) - foot, n = Vector3.Normalize(z), x = Vector3.Normalize(Vector3.Cross(Vector3.UnitX, n)), y = Vector3.Cross(n, x);
        Stick.Draw(c, Matrix4x4.CreateScale(k, k, 1) * new Matrix4x4(x.X, x.Y, x.Z, 0, y.X, y.Y, y.Z, 0, z.X, z.Y, z.Z, 0, foot.X, foot.Y, foot.Z, 1), moves: true);
    }), Carried = new(9, (s, _) => Holds(Posture.Bundle, s), s => Holds(Posture.Bundle, s), _ => V(0, .2f, 1), (c, h) =>
    {
        float k = new Vector3(h.Body.M21, h.Body.M22, h.Body.M23).Length(); Load.Draw(c, Matrix4x4.CreateScale(k) * Matrix4x4.CreateRotationY(Atan2(h.Body.M31, h.Body.M33) + .12f) * Matrix4x4.CreateTranslation(h.Left.Translation + Vector3.TransformNormal(V(-.085f, .095f, .025f), h.Body)), moves: true);
    });
}
