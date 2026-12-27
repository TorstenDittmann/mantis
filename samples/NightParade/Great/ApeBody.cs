using System.Numerics;
using Mantis.Rendering;
using static System.MathF;
using static MantisProject.Great.ApeBones;
using static MantisProject.Great.Grain;

namespace MantisProject.Great;

/// <summary>Skin, face, hands and feet of the giant ape as one skinned model, with its coat from <see cref="ApeCoat"/>.</summary>
internal static class ApeBody
{
    /// <summary>What a wound belongs to.</summary>
    public const int InHead = 0, InChest = 1, InBelly = 2, InArm = 3, InLeg = 5;

    /// <param name="fine">1 up close, 2 across a clearing and 4 far away.</param>
    public static Cast[] Build(float fine)
    {
        var parts = new List<Cast>(); int Few(int near, int middle, int far) => fine > 3 ? far : fine > 1.5f ? middle : near; var head = ApeClay.HeadClay(false); var body = ApeClay.BodyClay();
        // Deep under the mane nobody looks at skin.
        var face = head.Skin(.0062f * fine, p => p.Y > Head.Y - .36f + .30f * Math.Max(0, p.Z - Head.Z));
        var flesh = new Flesh(); flesh.Add(face, p => head.At(p, .020f).Hold, (p, n) =>
        {
            var q = p - Head; var mouth = Math.Clamp(Smooth(-.150f, -.160f, q.Y) * Smooth(.100f, .080f, Abs(q.X)) * Smooth(-.02f, -.05f, q.Z), 0, 1); var gum = ApeClay.LipShare(q); bool wet = Inside(q, n) || gum is > .22f and < 1.6f && Abs(q.X) < .11f && q.Z < -.10f && q.Y > -.19f;
            return new(ApeFace.Red(q), Light(head, p, n, .014f) * .6f + .4f * Light(head, p, n, .035f), ApeFace.Skin, wet ? -1 : ApeFace.Hairy(q));
        }, (p, n) => { var q = p - Head; return new(Atan2(q.X, -q.Z) * .20f, q.Y); });
        parts.Add(flesh.Part("face", ApeFace.Bend(face, "brow", "lift", "snarl", "grin", "pout")).Less(Few(15000, 5600, 1700)));
        var lip = new Flesh(); var shapes = ApeFace.Lip(lip); parts.Add(lip.Part("lip", shapes).Less(Few(2800, 1100, 460)));
        var rest = new Flesh(); ApeFace.Parts(rest); parts.Add(rest.Part("mouth").Less(Few(4200, 1900, 800)));

        // Hands and feet are bare. All the rest of the body is pelt.
        var limbs = new Flesh();
        for (int s = 0; s < 2; s++)
        {
            int side = s; var hand = ApeClay.HandClay(s); var foot = ApeClay.FootClay(s);
            limbs.Add(hand.Skin(.0085f * fine), p => hand.At(p, .012f).Hold, (p, n) => { var q = Side(p, side) - Wrist; float y = Vector3.Dot(q, Along); return new(-Smooth(.15f, .65f, Vector3.Dot(Side(n, side), Palm)) * Smooth(-.06f, .0f, y), Light(hand, p, n, .016f), ApeFace.Skin, Smooth(-.02f, -.10f, y)); }, (p, n) => { var q = Side(p, side) - Wrist; return new(Vector3.Dot(q, Across) + Vector3.Dot(q, Palm) * .6f, Vector3.Dot(q, Along)); });
            limbs.Add(foot.Skin(.0110f * fine), p => foot.At(p, .016f).Hold, (p, n) => new(0, Light(foot, p, n, .018f), ApeFace.Skin, Smooth(.10f, .16f, p.Y)), (p, n) => new(p.X, p.Z + p.Y));
            Claws(limbs, side);
        }
        var resting = new List<(Vector3, Vector3, Vector3, Hold, float)>(); var shade = new Flesh(); var coat = ApeCoat.Grow(head, body, fine, resting, shade); if (fine < 3) ApeFinds.Add(limbs, resting);
        parts.Add(limbs.Part("limbs").Less(Few(15000, 5600, 2000))); for (int i = 0; i < coat.Length; i++) parts.Add(coat[i].Part("coat" + i)); parts.Add(Shade(shade, head, body, fine));
        return [.. parts];
    }

    /// <summary>What throws the shadow: the whole body as one closed skin a little under the one that is drawn, and the large locks.</summary>
    private static Cast Shade(Flesh flesh, Clay head, Clay body, float fine)
    {
        float more = fine > 3 ? 1.7f : fine > 1.5f ? 1.25f : 1; Vector4 none = default; void Put(Clay clay, Hide skin, float wide, float thick) => flesh.Add(new Hide([.. skin.At.Select((p, i) => p + skin.Normal[i] * thick)], skin.Normal, skin.Faces), p => clay.At(p, wide).Hold, (_, _) => none, (_, _) => default);
        Put(body, body.Skin(.075f * more), .05f, -.022f); Put(head, head.Skin(.028f * more, p => p.Y > Head.Y - .30f + .30f * Math.Max(0, p.Z - Head.Z)), .03f, -.008f);
        for (int s = 0; s < 2; s++) { var hand = ApeClay.HandClay(s); var foot = ApeClay.FootClay(s); Put(hand, hand.Skin(.026f * more), .012f, -.004f); Put(foot, foot.Skin(.030f * more), .016f, -.004f); }
        return flesh.Part("shade");
    }

    /// <summary>How open a place is to the light, from what stands around it.</summary>
    public static float Light(Clay c, Vector3 p, Vector3 n, float wide) => Math.Clamp((c.Distance(p + n * wide) / wide - .15f) / .75f, 0, 1);

    /// <summary>The wet inside of the mouth.</summary>
    public static bool Inside(Vector3 q, Vector3 n)
    {
        // The hollow of the mouth: between the upper gums and the floor of the jaw.
        if (Abs(q.X) > .098f || q.Z > -.01f || q.Y > -.128f) return false; var back = Vector3.Transform(q + Head - Hinge, Quaternion.CreateFromAxisAngle(Vector3.UnitX, Open)) + Hinge - Head;
        return n.Y < -.2f && q.Y > -.17f && q.Z < -.05f || n.Y > .25f && back.Y > -.196f && back.Z > -.244f && Abs(q.X) < .085f || q.Z > -.10f && Abs(q.X) < .080f && n.Z < .3f && q.Y < -.13f && q.Y > -.26f;
    }

    /// <summary>Long black claws on fingers and toes, bent to the palm.</summary>
    private static void Claws(Flesh flesh, int side)
    {
        for (int f = 0; f < 5; f++)
        {
            var a = Fingers[f][1]; var b = Fingers[f][2]; Vector3 P(Vector3 v) => Side(OnHand(v.X, v.Y, v.Z), side); var way = Vector3.Normalize(b - a); var bend = f == 4 ? Vector3.Normalize(new(-.55f, .2f, .8f)) : new Vector3(0, -.25f, 1); float long_ = f == 4 ? .085f : .150f;
            Claw(v => P(b + way * (-.030f + long_ * v) + bend * (.062f * v * v) - bend * .006f), f == 4 ? .025f : f == 3 ? .022f : .0270f, f == 4 ? Thumb + side * 2 + 1 : Finger + side * 8 + f * 2 + 1);
        }
        for (int t = 0; t < 5; t++)
        {
            float x = t == 4 ? -.112f : (.064f - t * .032f) * 1.07f, z = t == 4 ? -.235f : -.205f - t switch { 0 => .062f, 1 => .078f, 2 => .084f, _ => .080f };
            Claw(v => Side(new(Ankle.X + x * (1 + .10f * v), .040f + .012f * v - .046f * v * v, Ankle.Z + z + .010f - .078f * v), side), t == 4 ? .021f : .018f, Toes + side);
        }
        void Claw(Func<float, Vector3> line, float r, int bone) => flesh.Sheet(6, 5, true, (u, v) =>
        {
            var p = line(v); var way = Vector3.Normalize(line(v + .02f) - line(v - .02f)); var x = Vector3.Normalize(Vector3.Cross(way, new Vector3(.2f, 1, .3f))); var y = Vector3.Cross(way, x); var (s, c) = SinCos(u * Tau); return p + (x * c + y * s) * (r * Pow(Max(0, 1 - v), .75f));
        }, (_, _) => new(bone, 1), (u, v) => new(v, 1, ApeFace.Horn, 0), new(.10f, .12f), false);
    }
}
