using System.Numerics;
using Mantis.Rendering;
using static System.MathF;
using static MantisProject.Great.ApeBones;
using static MantisProject.Great.Grain;
using S = MantisProject.Great.SatoriBones;
using B = MantisProject.Great.SaruBones;
using Face = MantisProject.Great.SaruFace;

namespace MantisProject.Great;

/// <summary>Sarugami as one skinned model: skin, coat and robes, made ahead by Art/great/saru.cs. Its hands and feet are those of Satori, grown.</summary>
internal static class SaruBody
{
    private const float Foot = 1.15f;
    /// <param name="fine">1 up close, 2 across a clearing and 4 far away.</param>
    public static Cast[] Build(float fine)
    {
        var parts = new List<Cast>(); int Few(int near, int middle, int far) => fine > 3 ? far : fine > 1.5f ? middle : near; var head = SaruClay.HeadClay(); var body = SaruClay.BodyClay(); const float Metres = B.Size;
        var face = head.Skin(.0040f * fine, p => p.Y > B.Head.Y - .195f && p.Z < B.Head.Z + .085f); var skin = new Flesh();
        skin.Add(face, p => SaruClay.Holds(head, p), (p, n) =>
        {
            var q = SaruClay.In(p); bool wet = Inside(q, n); var shut = q.Y < -.075f ? SaruClay.Shut(q) : q; float x = Abs(q.X), lips = Smooth(.010f, .004f, Abs(shut.Y + .0655f + 3.8f * q.X * q.X)) * Smooth(.043f, .034f, x) * Smooth(-.06f, -.075f, shut.Z);
            return new(Face.Red(shut), Max(.45f * lips, ApeBody.Light(head, p, n, .0070f) * .6f + .4f * ApeBody.Light(head, p, n, .018f)), Face.Skin, wet ? -1 : .85f * Face.Hairy(q));
        }, (p, n) => { var q = p - B.Head; return new Vector2(Atan2(q.X, -q.Z) * .115f, q.Y) * Metres; });
        parts.Add(skin.Part("face", Face.Bend(face)).Less(Few(16000, 5200, 1400))); var rest = new Flesh(); Face.Parts(rest, wide: true); parts.Add(rest.Part("mouth").Less(Few(5200, 2200, 800)));

        var trunk = body.Skin(.0220f * fine); var limbs = new Flesh();
        limbs.Add(trunk, p => body.At(p, .018f).Hold, (p, n) => new(.25f, .35f + .65f * ApeBody.Light(body, p, n, .035f), Face.Skin, .95f), (p, n) => new Vector2(p.X + p.Z, p.Y) * Metres);
        for (int s = 0; s < 2; s++) { Hand(limbs, s, fine); Leg(limbs, s, fine); }
        parts.Add(limbs.Part("limbs").Less(Few(13000, 5200, 1700)));
        // The youngest robe goes first, then the one below it.
        for (int layer = 0; layer < SaruRobe.Layers; layer++) { var robe = new Flesh(); SaruRobe.Sew(robe, body, fine, layer); if (layer == 2) SaruRobe.Wind(robe, body, trunk); parts.Add(robe.Part(layer == 2 ? "robe" : Toll.Part("robe", 0, layer))); } var shade = new Flesh(); parts.Add(SaruCoat.Grow(head, body, fine, shade).Part("coat"));
        void Put(Clay clay, float cell, float wide, float thick, Func<Vector3, bool>? keep = null) { var hide = clay.Skin(cell, keep); shade.Add(new Hide([.. hide.At.Select((p, i) => p + hide.Normal[i] * thick)], hide.Normal, hide.Faces), p => clay.At(p, wide).Hold, (_, _) => default, (_, _) => default); }
        Put(head, .012f, .013f, .012f, p => p.Y > B.Head.Y - .19f); SaruRobe.Sew(shade, body, 2.4f); for (int s = 0; s < 2; s++) { Hand(shade, s, 3); Leg(shade, s, 3); } Put(body, .020f, .02f, .002f); parts.Add(shade.Part("shade").Less(Few(9000, 7000, 3500))); return [.. parts];
    }

    /// <summary>The hand of Satori, one and a half times as long, on the longer arm.</summary>
    private static void Hand(Flesh flesh, int side, float fine)
    {
        int first = flesh.Vertices.Count; var hand = SatoriClay.HandClay(side); var skin = hand.Skin(.0042f * fine);
        flesh.Add(skin, p => hand.At(p, .0045f).Hold, (p, n) => { var q = Side(p, side) - S.Wrist; float y = Vector3.Dot(q, S.Along), inner = Smooth(.000f, .006f, Vector3.Dot(q, S.Palm)); return new(.34f + .14f * inner + .16f * SatoriBody.Knuckle(q), ApeBody.Light(hand, p, n, .0045f), Face.Skin, .0f); }, (p, n) => { var q = Side(p, side) - S.Wrist; return new Vector2(Vector3.Dot(q, S.Across) + Vector3.Dot(q, S.Palm) * .6f, Vector3.Dot(q, S.Along) + 1) * (B.Grip * B.Size); });
        SatoriBody.Nails(flesh, side); Grow(flesh, first, Side(S.Wrist, side), Side(B.Wrist, side), B.Grip);
    }
    private static void Leg(Flesh flesh, int side, float fine)
    {
        var foot = SatoriClay.FootClay(side); int first = flesh.Vertices.Count; flesh.Add(foot.Skin(.0065f * fine), p => foot.At(p, .006f).Hold, (p, n) => new(.36f, ApeBody.Light(foot, p, n, .006f), Face.Skin, 0), (p, n) => new Vector2(p.X + 2, p.Z + p.Y) * (Foot * B.Size));
        var pivot = Side(S.Ankle with { Y = 0 }, side); Grow(flesh, first, pivot, pivot, Foot);
    }
    private static void Grow(Flesh flesh, int first, Vector3 from, Vector3 to, float by) { for (int i = first; i < flesh.Vertices.Count; i++) flesh.Vertices[i] = flesh.Vertices[i] with { Position = to + (flesh.Vertices[i].Position - from) * by }; }

    /// <summary>The wet inside of the mouth.</summary>
    private static bool Inside(Vector3 q, Vector3 n)
    {
        var shut = q.Y < -.075f ? SaruClay.Shut(q) : q; float line = -.0530f - .0640f * Sqrt(Max(0, 1 - q.X * q.X / (.0400f * .0400f))); if (shut.Z < line + .0045f || Abs(q.X) > .0390f || q.Z > -.012f || q.Y is > -.058f or < -.105f) return false;
        var hollow = q - new Vector3(0, -.0710f, -.0680f); return Vector3.Dot(n, hollow) < 0 && (new Vector3(hollow.X / .041f, hollow.Y / .020f, hollow.Z / .050f)).Length() < 1.14f;
    }
}
