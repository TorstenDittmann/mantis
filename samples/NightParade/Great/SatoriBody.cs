using System.Numerics;
using Mantis.Rendering;
using static System.MathF;
using static MantisProject.Great.ApeBones;
using static MantisProject.Great.Grain;
using B = MantisProject.Great.SatoriBones;
using Face = MantisProject.Great.SatoriFace;

namespace MantisProject.Great;

/// <summary>Skin and coat of Satori as one skinned model, made ahead by Art/great/bake.cs.</summary>
internal static class SatoriBody
{
    /// <param name="fine">1 up close, 2 across a clearing and 4 far away.</param>
    public static Cast[] Build(float fine)
    {
        var parts = new List<Cast>(); int Few(int near, int middle, int far) => fine > 3 ? far : fine > 1.5f ? middle : near; var head = SatoriClay.HeadClay(); var body = SatoriClay.BodyClay();
        var face = head.Skin(.0030f * fine, p => p.Y > B.Head.Y - .150f); var skin = new Flesh();
        skin.Add(face, p => SatoriClay.Holds(head, p), (p, n) =>
        {
            var q = p - B.Head; bool wet = Inside(q, n); var shut = q.Y < -.066f ? SatoriClay.Shut(q) : q; float lips = Smooth(.013f, .005f, Abs(shut.Y + .057f)) * Smooth(.034f, .028f, Abs(q.X)) * (shut.Z < -.0520f - .0440f * Sqrt(Max(0, 1 - q.X * q.X / (.0305f * .0305f))) ? 1 : 0); return new(Face.Red(shut), Max(.66f * lips, ApeBody.Light(head, p, n, .0055f) * .6f + .4f * ApeBody.Light(head, p, n, .014f)), Face.Skin, wet ? -1 : .85f * Face.Hairy(q));
        }, (p, n) => { var q = p - B.Head; return new(Atan2(q.X, -q.Z) * .085f, q.Y); });
        parts.Add(skin.Part("face", Face.Bend(face)).Less(Few(13000, 4200, 1200))); var rest = new Flesh(); Face.Parts(rest); parts.Add(rest.Part("mouth").Less(Few(5200, 2200, 800)));

        var trunk = body.Skin(.0150f * fine); var limbs = new Flesh();
        limbs.Add(trunk, p => body.At(p, .014f).Hold, (p, n) => new(-1 + .4f * Max(Smooth(.13f, .02f, (new Vector3(Abs(p.X), p.Y, p.Z) - B.Wrist).Length()), Smooth(.20f, .06f, p.Y)), .35f + .65f * ApeBody.Light(body, p, n, .035f), Face.Skin, SatoriCoat.Thick(p)), (p, n) => new(p.X + p.Z, p.Y));
        for (int s = 0; s < 2; s++)
        {
            int side = s; var hand = SatoriClay.HandClay(s); var foot = SatoriClay.FootClay(s);
            limbs.Add(hand.Skin(.0040f * fine), p => hand.At(p, .0045f).Hold, (p, n) => { var q = Side(p, side) - B.Wrist; float y = Vector3.Dot(q, B.Along); return new(float.Lerp(-.6f + .3f * Knuckle(q), -1.6f, Smooth(.20f, .60f, Vector3.Dot(Side(n, side), B.Palm)) * Smooth(-.02f, .01f, y)), ApeBody.Light(hand, p, n, .0045f), Face.Skin, 0); }, (p, n) => { var q = Side(p, side) - B.Wrist; return new(Vector3.Dot(q, B.Across) + Vector3.Dot(q, B.Palm) * .6f, Vector3.Dot(q, B.Along) + 1); });
            limbs.Add(foot.Skin(.0056f * fine), p => foot.At(p, .006f).Hold, (p, n) => new(-.6f, ApeBody.Light(foot, p, n, .006f), Face.Skin, 0), (p, n) => new(p.X + 2, p.Z + p.Y)); Nails(limbs, side);
        }
        parts.Add(limbs.Part("limbs").Less(Few(13000, 5200, 1700))); var shade = new Flesh(); parts.Add(SatoriCoat.Grow(head, body, fine, shade).Part("coat")); parts.Add(Shade(shade, head, body).Less(Few(6000, 4000, 2000))); return [.. parts];
    }

    internal static float Knuckle(Vector3 q)
    {
        float most = 0; for (int f = 0; f < 5; f++) for (int k = 0; k < B.Fingers[f].Length; k++) { var j = B.Fingers[f][k]; most = Max(most, Hill((q - B.Across * j.X - B.Along * j.Y - B.Palm * j.Z).Length(), .012f)); } return most;
    }

    /// <summary>The wet inside of the mouth.</summary>
    private static bool Inside(Vector3 q, Vector3 n)
    {
        var shut = q.Y < -.066f ? SatoriClay.Shut(q) : q; float line = -.0560f - .0440f * Sqrt(Max(0, 1 - q.X * q.X / (.0305f * .0305f))); if (shut.Z < line + .0040f || shut.Y < -.064f && q.Z < -.066f) return false;
        if (Abs(q.X) > .0295f || q.Z > -.012f || q.Y is > -.050f or < -.088f || q.Z < -.1010f) return false; var hollow = q - new Vector3(0, -.0615f, -.0640f); return Vector3.Dot(n, hollow) < 0 && (new Vector3(hollow.X / .031f, hollow.Y / .016f, hollow.Z / .036f)).Length() < 1.12f;
    }

    /// <summary>What throws the shadow: the whole body as one closed skin, a little out in the hair.</summary>
    private static Cast Shade(Flesh flesh, Clay head, Clay body)
    {
        void Put(Clay clay, float cell, float wide, float thick, Func<Vector3, bool>? keep = null) { var skin = clay.Skin(cell, keep); flesh.Add(new Hide([.. skin.At.Select((p, i) => p + skin.Normal[i] * thick)], skin.Normal, skin.Faces), p => clay.At(p, wide).Hold, (_, _) => default, (_, _) => default); }
        Put(body, .014f, .016f, .006f); Put(head, .008f, .010f, .001f, p => p.Y > B.Head.Y - .13f); for (int s = 0; s < 2; s++) { Put(SatoriClay.HandClay(s), .0055f, .005f, -.001f); Put(SatoriClay.FootClay(s), .008f, .006f, -.001f); } return flesh.Part("shade");
    }

    /// <summary>Long nails, yellow and ridged, that nobody has cut.</summary>
    internal static void Nails(Flesh flesh, int side)
    {
        for (int f = 0; f < 5; f++)
        {
            var j = B.Fingers[f]; Vector3 P(Vector3 v) => Side(B.OnHand(v), side); var (a, b) = (j[^2], j[^1]); var way = Vector3.Normalize(b - a); var back = f == 4 ? new Vector3(.75f, .1f, -.65f) : new Vector3(0, .15f, -1); var up = Vector3.Normalize(back - way * Vector3.Dot(back, way)); var over = Vector3.Cross(way, up); float r = f == 4 ? .0070f : f == 3 ? .0050f : .0060f, more = .006f + .004f * At(new Vector3(f * 3.3f, side * 5.1f, 1));
            flesh.Sheet(10, 8, false, (u, v) => { float k = (u * 2 - 1) * 1.15f * (1 - .30f * v * v * v); return P(b + way * (-.0115f + (.0115f + more) * v) + (over * Sin(k) + up * (Cos(k) * (1.04f - .55f * v * v * v))) * r * (1 - .18f * v)); }, (_, _) => new(B.Piece(side, f, j.Length - 2), 1), (u, v) => new(v, 1, Face.Horn, 0), new(.012f, .018f), side == 1);
        }
        for (int t = 0; t < 5; t++)
        {
            float x = t == 4 ? -.0432f : (.036f - t * .0165f) * 1.07f, z = t == 4 ? -.165f : -.125f - t switch { 0 => .030f, 1 => .038f, 2 => .044f, _ => .048f }, r = t == 4 ? .0088f : .0068f;
            flesh.Sheet(10, 6, false, (u, v) => { float k = (u * 2 - 1) * 1.1f; return Side(new(B.Ankle.X + x + Sin(k) * r * .92f, .0150f + Cos(k) * r * (1.10f - .45f * v * v), B.Ankle.Z + z - .001f - .0165f * v), side); }, (_, _) => new(B.Toes + side, 1), (u, v) => new(v, 1, Face.Horn, 0), new(.012f, .018f), side == 1);
        }
    }
}
