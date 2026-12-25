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
        var face = head.Skin(.0046f * fine, p => p.Y > Head.Y - .36f + .30f * Math.Max(0, p.Z - Head.Z));
        var flesh = new Flesh(); flesh.Add(face, p => head.At(p, .020f).Hold, (p, n) =>
        {
            var q = p - Head; var mouth = Math.Clamp(Smooth(-.150f, -.160f, q.Y) * Smooth(.100f, .080f, Abs(q.X)) * Smooth(-.02f, -.05f, q.Z), 0, 1); var gum = ApeClay.LipShare(q); bool wet = Inside(q, n) || gum is > .22f and < 1.6f && Abs(q.X) < .11f && q.Z < -.10f && q.Y > -.19f;
            return new(ApeFace.Red(q), Light(head, p, n, .014f) * .6f + .4f * Light(head, p, n, .035f), ApeFace.Skin, wet ? -1 : ApeFace.Hairy(q));
        }, (p, n) => { var q = p - Head; return new(Atan2(q.X, -q.Z) * .20f, q.Y); });
        parts.Add(flesh.Part("face", ApeFace.Bend(face, "brow", "lift", "snarl", "grin", "pout")).Less(Few(46000, 9000, 2400)));
        var lip = new Flesh(); var shapes = ApeFace.Lip(lip); parts.Add(lip.Part("lip", shapes).Less(Few(5400, 2000, 700)));
        var rest = new Flesh(); ApeFace.Parts(rest); parts.Add(rest.Part("mouth").Less(Few(9000, 3400, 1500)));

        var trunk = body.Skin(.021f * fine); var limbs = new Flesh();
        limbs.Add(trunk, p => body.At(p, .035f).Hold, (p, n) => { float bare = 1 - Smooth(.15f, .75f, ApeCoat.Bare(p)); return new(.85f * bare, .8f, ApeFace.Skin, 1 - bare); }, (p, n) => new(p.X + p.Z, p.Y));
        for (int s = 0; s < 2; s++)
        {
            int side = s; var hand = ApeClay.HandClay(s); var foot = ApeClay.FootClay(s);
            limbs.Add(hand.Skin(.0062f * fine), p => hand.At(p, .012f).Hold, (p, n) => { var q = Side(p, side) - Wrist; float y = Vector3.Dot(q, Along); return new(.10f, Light(hand, p, n, .012f), ApeFace.Skin, Smooth(-.02f, -.10f, y)); }, (p, n) => { var q = Side(p, side) - Wrist; return new(Vector3.Dot(q, Across) + Vector3.Dot(q, Palm) * .6f, Vector3.Dot(q, Along)); });
            limbs.Add(foot.Skin(.0078f * fine), p => foot.At(p, .016f).Hold, (p, n) => new(.06f, Light(foot, p, n, .014f), ApeFace.Skin, Smooth(.10f, .16f, p.Y)), (p, n) => new(p.X, p.Z + p.Y));
            Nails(limbs, side);
        }
        var resting = new List<(Vector3, Vector3, Vector3, Hold, float)>(); var coat = ApeCoat.Grow(head, face, body, trunk, fine, resting); if (fine < 3) ApeFinds.Add(limbs, resting);
        parts.Add(limbs.Part("limbs").Less(Few(50000, 14000, 4200))); for (int i = 0; i < coat.Length; i++) parts.Add(coat[i].Part("coat" + i)); parts.Add(Shade(head, body).Less(Few(7000, 5000, 2600)));
        return [.. parts];
    }

    /// <summary>
    /// What throws the shadow: the whole body as one closed skin, a third of the way out in the hair. The roots lie in its shade and the tips in the
    /// light, as in a real coat, and no strand is drawn a second time for any lamp.
    /// </summary>
    private static Cast Shade(Clay head, Clay body)
    {
        var flesh = new Flesh(); Vector4 none = default;
        void Put(Clay clay, Hide skin, float wide, Func<Vector3, float> thick) => flesh.Add(new Hide([.. skin.At.Select((p, i) => p + skin.Normal[i] * thick(p))], skin.Normal, skin.Faces), p => clay.At(p, wide).Hold, (_, _) => none, (_, _) => default);
        Put(body, body.Skin(.030f), .05f, p => ApeCoat.Bare(p) * (.035f + .07f * Smooth(1.60f, 1.80f, p.Y)) - .006f); Put(head, head.Skin(.016f, p => p.Y > Head.Y - .30f + .30f * Math.Max(0, p.Z - Head.Z)), .03f, p => .055f * ApeFace.Hairy(p - Head) * Smooth(-.12f, .05f, p.Z - Head.Z) - .006f);
        for (int s = 0; s < 2; s++) { var hand = ApeClay.HandClay(s); var foot = ApeClay.FootClay(s); Put(hand, hand.Skin(.014f), .012f, _ => -.004f); Put(foot, foot.Skin(.018f), .016f, _ => -.004f); }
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

    /// <summary>Thick dark nails on fingers and toes.</summary>
    private static void Nails(Flesh flesh, int side)
    {
        for (int f = 0; f < 5; f++)
        {
            var a = Fingers[f][1]; var b = Fingers[f][2]; Vector3 P(Vector3 v) => Side(OnHand(v.X, v.Y, v.Z), side); var way = Vector3.Normalize(b - a); var up = Vector3.Normalize(new Vector3(0, .25f, -1) - way * Vector3.Dot(new Vector3(0, .25f, -1), way)); if (f == 4) up = Vector3.Normalize(new Vector3(.55f, .1f, -.8f) - way * Vector3.Dot(new Vector3(.55f, .1f, -.8f), way)); var over = Vector3.Cross(way, up);
            float r = f == 4 ? .0195f : f == 3 ? .0170f : .0200f; int bone = f == 4 ? Thumb + side * 2 + 1 : Finger + side * 8 + f * 2 + 1; Nail((u, v) => P(b + way * (-.030f + .052f * v) + (over * Sin(u) * .92f + up * Cos(u) * (1.02f - .30f * v * v)) * r * (1 - .10f * v)), bone);
        }
        for (int t = 0; t < 5; t++)
        {
            float x = t == 4 ? -.112f : (.064f - t * .032f) * 1.07f, z = t == 4 ? -.235f : -.205f - t switch { 0 => .062f, 1 => .078f, 2 => .084f, _ => .080f }, r = t == 4 ? .021f : .0165f;
            Nail((u, v) => Side(new(Ankle.X + x + Sin(u) * r * .9f, .032f + Cos(u) * r * (1.12f - .35f * v * v), Ankle.Z + z + .004f - .034f * v), side), Toes + side);
        }
        void Nail(Func<float, float, Vector3> at, int bone) => flesh.Sheet(10, 6, false, (u, v) => at((u * 2 - 1) * 1.05f * (1 - .25f * v * v * v), v), (_, _) => new(bone, 1), (u, v) => new(v, 1, ApeFace.Horn, 0), new(.03f, .04f), side == 1);
    }
}
