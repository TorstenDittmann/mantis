using System.Numerics;
using Mantis.Rendering;
using static System.MathF;
using static MantisProject.Great.ApeBones;
using static MantisProject.Great.Grain;
using S = MantisProject.Great.SatoriBones;
using B = MantisProject.Great.TenguBones;
using Face = MantisProject.Great.TenguFace;

namespace MantisProject.Great;

/// <summary>The abbot of the long wind as one skinned model without its wings: head, hands and feet, the habit, and the feathers that grow out of its collar. Made ahead by Art/great/tengu.cs.</summary>
internal static class TenguBody
{
    /// <param name="fine">1 up close, 2 across the yard and 4 far away.</param>
    public static Cast[] Build(float fine)
    {
        var parts = new List<Cast>(); int Few(int near, int middle, int far) => fine > 3 ? far : fine > 1.5f ? middle : near; var head = Face.HeadClay(); var body = BodyClay(); const float Metres = B.Size;
        var face = head.Skin(.0021f * fine, p => p.Y > B.Head.Y - .185f); var skin = new Flesh();
        skin.Add(face, p => Face.Holds(head, p), (p, n) => { var q = Face.In(p); float x = Abs(q.X), corner = Hill((new Vector3(x, q.Y, q.Z) - new Vector3(.030f, -.032f, -.042f)).Length(), .017f), eye = Hill((new Vector3(x, q.Y, q.Z) - new Vector3(.038f, .010f, -.058f)).Length(), .019f), neck = Smooth(-.045f, -.090f, q.Y); return new(Math.Clamp(.22f + .75f * corner + .45f * eye + .30f * neck + .25f * (Cloud(q * 22) - .5f), 0, 1), .6f * ApeBody.Light(head, p, n, .007f) + .4f * ApeBody.Light(head, p, n, .018f), Face.Skin, 0); }, (p, n) => { var q = p - B.Head; return new Vector2(Atan2(q.X, -q.Z) * .115f, q.Y) * Metres; });
        parts.Add(skin.Part("face", Face.Bend(face)).Less(Few(60000, 12000, 2400))); var rest = new Flesh(); Face.Parts(rest, fine); parts.Add(rest.Part("beak"));

        var trunk = body.Skin(.0110f * fine); var limbs = new Flesh(); for (int s = 0; s < 2; s++) { Hand(limbs, s, fine); Foot(limbs, s, fine); } parts.Add(limbs.Part("limbs").Less(Few(40000, 13000, 3600)));
        var robes = new Flesh(); TenguRobe.Sew(robes, body, fine); TenguRobe.Wind(robes, body, trunk); parts.Add(robes.Part("robe"));
        var plumes = new Flesh(); Face.Tufts(plumes, fine); Ruff(plumes, fine); parts.Add(plumes.Part("plume"));
        var shade = new Flesh(); var skull = head.Skin(.014f, p => p.Y > B.Head.Y - .18f); shade.Add(skull, p => head.At(p, .013f).Hold, (_, _) => default, (_, _) => default); Face.Parts(shade, 4); TenguRobe.Sew(shade, body, 2.4f); for (int s = 0; s < 2; s++) { Hand(shade, s, 3); Foot(shade, s, 3); } shade.Add(body.Skin(.022f), p => body.At(p, .02f).Hold, (_, _) => default, (_, _) => default); parts.Add(shade.Part("shade").Less(Few(20000, 12000, 4000))); return [.. parts];
    }

    /// <summary>Black feathers from the nape over the shoulders and down to the breast, where a man has the collar of his coat.</summary>
    private static void Ruff(Flesh flesh, float fine)
    {
        var dice = new Random(5); float R(float a, float b) => a + (b - a) * dice.NextSingle(); int rows = fine > 3 ? 4 : 7, round = (int)(64 / Sqrt(fine)); var neck = new Vector3(0, 0, -.010f);
        for (int r = 0; r < rows; r++) for (int i = 0; i < round; i++)
        {
            float k = r / (rows - 1f), a = (i + .5f * (r & 1) + R(-.3f, .3f)) / round * Tau; var (sin, cos) = SinCos(a); float front = Smooth(-.2f, 1, cos), y = float.Lerp(1.385f + .030f * (1 - front), 1.300f - .030f * front, k); float wide = float.Lerp(.052f, .112f, Smooth(0, 1, k)); var axis = Vector3.Lerp(B.Top + new Vector3(0, 0, -.005f), Vector3.Lerp(B.Top, B.Head, .55f), Smooth(1.30f, 1.40f, y));
            var root = new Vector3(axis.X + sin * wide * 1.15f, y, axis.Z - cos * wide * .92f); var out_ = Vector3.Normalize(new Vector3(sin, 0, -cos)); var way = Vector3.Normalize(out_ * float.Lerp(.55f, .75f, k) + new Vector3(R(-.12f, .12f), -1, R(-.05f, .05f))); float neckly = Smooth(1.33f, 1.39f, y), loose = Smooth(.4f, 1, k);
            WingBody.Quill(flesh, root, way, Vector3.Normalize(out_ + new Vector3(0, .45f, 0)), Vector3.Cross(out_, Vector3.UnitY), R(.070f, .100f) * (1 + .55f * k), R(.034f, .046f), .5f, 0, .16f, .45f, fine > 1.5f ? 2 : 4, fine > 1.5f ? 3 : 6, _ => new(S.Chest, 1 - neckly, S.Neck, neckly), t => .35f + .65f * Smooth(.1f, .7f, t), 2, R(.02f, .80f), .0010f);
        }
        _ = neck;
    }

    private static Clay BodyClay()
    {
        var c = new Clay(); Vector3 V(float x, float y, float z) => new(x, y, z); var down = -Vector3.UnitY;
        c.Rod(S.Pelvis, V(0, .872f, .055f), V(0, .955f, .062f), .084f, .080f, .05f, down, 1.25f).Rod(S.Loin, V(0, .965f, .062f), V(0, 1.095f, .075f), .076f, .086f, .05f, down, 1.25f).Egg(S.Chest, V(0, 1.185f, .040f), V(.128f, .145f, .094f), .04f, down).Egg(S.Chest, V(0, 1.240f, .075f), V(.112f, .100f, .066f), .05f, down);
        for (int s = 0; s < 2; s++)
        {
            Vector3 M(Vector3 v) => Side(v, s); Vector3 a = M(B.Shoulder), b = M(B.Elbow), f = M(B.Wrist), h = M(B.Hip), k = M(B.Knee), n = M(B.Ankle); c.Rod(S.Chest, M(V(.04f, 1.290f, .025f)), M(V(.150f, 1.296f, .010f)), .036f, .038f, .04f, down).Egg(S.Arm + s, a, V(.045f, .047f, .045f), .03f, down).Rod(S.Arm + s, a, b, .037f, .028f, .03f, down).Rod(S.Fore + s, b, f, .030f, .022f, .02f, down).Rod(S.Thigh + s, h, k, .062f, .040f, .04f, down).Rod(S.Shin + s, k, Vector3.Lerp(k, n, .55f), .036f, .020f, .03f, down);
        }
        return c;
    }

    /// <summary>The hand of an old man with nails that nobody has cut.</summary>
    private static void Hand(Flesh flesh, int side, float fine)
    {
        int first = flesh.Vertices.Count; var hand = SatoriClay.HandClay(side); flesh.Add(hand.Skin(.0026f * fine), p => hand.At(p, .0045f).Hold, (p, n) => { var q = Side(p, side) - S.Wrist; float inner = Smooth(.000f, .006f, Vector3.Dot(q, S.Palm)); return new(.24f + .20f * inner + .25f * SatoriBody.Knuckle(q), ApeBody.Light(hand, p, n, .0045f), Face.Skin, 0); }, (p, n) => { var q = Side(p, side) - S.Wrist; return new Vector2(Vector3.Dot(q, S.Across) + Vector3.Dot(q, S.Palm) * .6f, Vector3.Dot(q, S.Along) + 1) * (B.Grip * B.Size); });
        for (int f = 0; f < 5; f++)
        {
            var j = S.Fingers[f]; Vector3 P(Vector3 v) => Side(S.OnHand(v), side); var (a, b) = (j[^2], j[^1]); var way = Vector3.Normalize(b - a); var back = f == 4 ? new Vector3(.75f, .1f, -.65f) : new Vector3(0, .15f, -1); var up = Vector3.Normalize(back - way * Vector3.Dot(back, way)); var over = Vector3.Cross(way, up); float r = f == 4 ? .0072f : f == 3 ? .0052f : .0062f, more = .024f + .008f * At(new Vector3(f * 3.3f, side * 5.1f, 1));
            flesh.Sheet(Math.Max(4, (int)(10 / fine)), Math.Max(4, (int)(12 / fine)), false, (u, v) => { float k = (u * 2 - 1) * 1.2f * (1 - .75f * Pow(v, 3)); return P(b + way * (-.0115f + (.0115f + more) * v) - up * (.012f * v * v) + (over * Sin(k) + up * Cos(k)) * r * (1 - .30f * v)); }, (_, _) => new(S.Piece(side, f, j.Length - 2), 1), (u, v) => new(v, 1, Face.Claw, 0), new(.012f, .036f), side == 1);
        }
        for (int i = first; i < flesh.Vertices.Count; i++) flesh.Vertices[i] = flesh.Vertices[i] with { Position = Side(B.Wrist, side) + (flesh.Vertices[i].Position - Side(S.Wrist, side)) * B.Grip };
    }

    /// <summary>The foot of a crow, as large as that of a man: three toes in front and one behind, with claws that click on stone.</summary>
    private static void Foot(Flesh flesh, int side, float fine)
    {
        var c = new Clay(); Vector3 P(float x, float y, float z) => Side(new(B.Ankle.X + x, y, B.Ankle.Z + z), side); int shin = S.Shin + side, foot = S.Foot + side, toes = S.Toes + side; var down = -Vector3.UnitY; Vector3 knee = Side(B.Knee, side), high = Vector3.Lerp(knee, Side(B.Ankle, side), .20f);
        c.Rod(shin, high, P(0, .085f, -.002f), .0205f, .0150f, .010f, down).Egg(foot, P(0, .050f, .000f), new(.0205f, .0260f, .0230f), .012f, down); var ends = new List<(Vector3 At, Vector3 Way, int Bone)>();
        for (int t = 0; t < 4; t++)
        {
            float a = t switch { 0 => -.42f, 1 => .04f, 2 => .50f, _ => PI + .10f }, length = t switch { 0 => .118f, 1 => .150f, 2 => .122f, _ => .072f }; var (sin, cos) = SinCos(a); int joints = t == 3 ? 2 : 3; Vector3 At(float l, float y) => P(sin * l, y, -cos * l - .004f);
            for (int j = 0; j < joints; j++) { float l1 = length * j / joints + .010f, l2 = length * (j + 1) / joints + .010f, r = .0140f - .0020f * j; int bone = t < 3 && j > 0 ? toes : foot; c.Rod(bone, At(l1, j == 0 ? .034f : .0135f + .005f), At(l2, .0165f - .001f * j), r * .82f, r * .74f, .005f, down).Egg(bone, At(l2, .0125f), new(r * .98f, r * .90f, r * 1.15f), .005f, down); }
            ends.Add((At(length + .016f, .0165f), Side(new Vector3(sin, 0, -cos), side), t < 3 ? toes : foot));
        }
        c.Relief = (p, d) => Abs(d) > .01f ? d : Max(d + .0007f * (At(p * 90) - .5f), .001f - p.Y);
        flesh.Add(c.Skin(.0034f * fine), p => c.At(p, .006f).Hold, (p, n) => new(.4f, ApeBody.Light(c, p, n, .006f), Face.Scale, Smooth(-.2f, .5f, n.Y + (p.Y > .06f ? -Side(n, side).Z : 0))), (p, n) => { var q = p - P(0, 0, 0); float out_ = Sqrt(q.X * q.X + q.Z * q.Z); return new Vector2(Atan2(q.X, -q.Z) * .05f + 1, p.Y > .06f ? p.Y + .3f : out_) * B.Size; });
        foreach (var (at, way, bone) in ends) { var right = Vector3.Normalize(Vector3.Cross(way, Vector3.UnitY)); flesh.Sheet(Math.Max(5, (int)(10 / fine)), Math.Max(4, (int)(12 / fine)), true, (u, v) => { var (sin, cos) = SinCos(u * Tau); float r = .0082f * Pow(1 - v, .7f); return at + way * (.044f * v - .006f) + Vector3.UnitY * (.010f * v * (1 - v) * 4 * .6f - .0145f * v * v + sin * r) + right * (cos * r * .72f); }, (_, _) => new(bone, 1), (_, v) => new(v, .9f, Face.Claw, 0), new(.02f, .05f)); }
    }
}
