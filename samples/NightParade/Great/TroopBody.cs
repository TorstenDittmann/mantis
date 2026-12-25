using System.Numerics;
using Mantis.Rendering;
using static System.MathF;
using static MantisProject.Great.ApeBones;
using S = MantisProject.Great.SatoriBones;
using B = MantisProject.Great.SaruBones;

namespace MantisProject.Great;

/// <summary>One of the thirty monkeys of Sarugami: its head, small, on a body that is all coat. Made ahead by Art/great/saru.cs.</summary>
internal static class TroopBody
{
    /// <summary>How much smaller it is than it was built.</summary>
    public const float Size = .44f;
    public static readonly Physique Body = new() { Hips = S.Hips, Back = S.Back, Top = B.Top, Head = B.Head, Hinge = B.Body.Hinge, EyeAt = B.Body.EyeAt, EarAt = B.Body.EarAt, Open = S.Open, Shoulder = S.Shoulder, Elbow = S.Elbow, Wrist = S.Wrist, Hip = S.Hip, Knee = S.Knee, Ankle = S.Ankle, Fingers = S.Fingers };
    public static Matrix4x4 At(int i) => Matrix4x4.CreateFromQuaternion(Body.Bind[i].Turn) * Matrix4x4.CreateTranslation(Body.Bind[i].At);

    /// <param name="fine">1 beside you, 2 across the hall.</param>
    public static Cast[] Build(float fine)
    {
        var parts = new List<Cast>(); var head = SaruClay.HeadClay(); var body = SatoriClay.BodyClay(); body.Relief = null; body.Egg(S.Loin, new(0, 1.02f, .015f), new(.168f, .170f, .145f), .05f, -Vector3.UnitY).Egg(S.Chest, new(0, 1.22f, .02f), new(.165f, .150f, .125f), .05f, -Vector3.UnitY).Egg(S.Pelvis, new(0, .90f, .06f), new(.150f, .100f, .125f), .05f, -Vector3.UnitY); var skin = new Flesh();
        var face = head.Skin(.0045f * fine, p => p.Y > B.Head.Y - .195f && p.Z < B.Head.Z + .085f); skin.Add(face, p => SaruClay.Holds(head, p), (p, n) => { var q = SaruClay.In(p); return new(SaruFace.Red(q), .5f * ApeBody.Light(head, p, n, .010f) + .5f * ApeBody.Light(head, p, n, .025f), SaruFace.Skin, .85f * SaruFace.Hairy(q)); }, (p, n) => { var q = p - B.Head; return new Vector2(Atan2(q.X, -q.Z) * .115f, q.Y); });
        var rest = new Flesh(); SaruFace.Parts(rest, true); var limbs = new Flesh(); var trunk = body.Skin(.016f * fine); limbs.Add(trunk, p => body.At(p, .02f).Hold, (p, n) => new(.2f, .4f, 0, .95f), (p, n) => new(p.X + p.Z, p.Y));
        for (int s = 0; s < 2; s++) { var hand = SatoriClay.HandClay(s); var foot = SatoriClay.FootClay(s); limbs.Add(hand.Skin(.0070f * fine), p => hand.At(p, .0045f).Hold, (p, n) => new(.36f, .8f, 0, .1f), (p, n) => new(p.X + p.Z, p.Y)); limbs.Add(foot.Skin(.0100f * fine), p => foot.At(p, .006f).Hold, (p, n) => new(.36f, .8f, 0, .1f), (p, n) => new(p.X, p.Z)); }
        parts.Add(skin.Part("face", SaruFace.Bend(face)).Less((int)(4200 / fine))); parts.Add(rest.Part("mouth")); parts.Add(limbs.Part("limbs").Less((int)(5200 / fine))); parts.Add(SaruCoat.Grow(head, face, body, trunk, fine, true).Part("coat")); return [.. parts];
    }
}
