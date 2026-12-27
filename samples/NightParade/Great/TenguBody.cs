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
        var face = head.Skin(.0052f * fine, p => p.Y > B.Head.Y - .185f); var skin = new Flesh();
        skin.Add(face, p => Face.Holds(head, p), (p, n) => { var q = Face.In(p); float x = Abs(q.X), eye = 1 - (new Vector2(x - .0385f, q.Y - .012f) / new Vector2(.0300f, .0225f)).Length(), beak = 1 - (new Vector2(x, q.Y + .006f) / new Vector2(.041f, .040f)).Length(); return new(Smooth(-.05f, .15f, Max(eye, beak)) * Smooth(-.012f, -.030f, q.Z), ApeBody.Light(head, p, n, .018f), Face.Skin, 0); }, (p, n) => { var q = p - B.Head; return new Vector2(Atan2(q.X, -q.Z) * .115f, q.Y) * Metres; });
        parts.Add(skin.Part("face", Face.Bend(face)).Less(Few(9000, 3800, 1200))); var rest = new Flesh(); Face.Parts(rest, fine); parts.Add(rest.Part("beak"));

        var trunk = body.Skin(.0220f * fine); var limbs = new Flesh(); for (int s = 0; s < 2; s++) { Hand(limbs, s, fine); Foot(limbs, s, fine); } parts.Add(limbs.Part("limbs").Less(Few(9000, 4200, 1400)));
        var robes = new Flesh(); TenguRobe.Sew(robes, body, fine); TenguRobe.Wind(robes, body, trunk); parts.Add(robes.Part("robe"));
        // Half of his collar goes with the first loss, and the other half and the white tufts with the second.
        var plumes = new[] { new Flesh(), new Flesh() }; Face.Tufts(plumes[1], fine); Ruff(plumes, fine); parts.Add(plumes[0].Part(Toll.Part("plume", 0, 0))); parts.Add(plumes[1].Part(Toll.Part("plume", 0, 1)));
        var shade = new Flesh(); var skull = head.Skin(.014f, p => p.Y > B.Head.Y - .18f); shade.Add(skull, p => head.At(p, .013f).Hold, (_, _) => default, (_, _) => default); Face.Parts(shade, 4); TenguRobe.Sew(shade, body, 2.4f); for (int s = 0; s < 2; s++) { Hand(shade, s, 3); Foot(shade, s, 3); } shade.Add(body.Skin(.022f), p => body.At(p, .02f).Hold, (_, _) => default, (_, _) => default); parts.Add(shade.Part("shade").Less(Few(6000, 4000, 1800))); return [.. parts];
    }

    /// <summary>The colours of a feather that is made as a leaf: one of four kinds across, how open it lies, the way along it, and what it is with its age.</summary>
    public static Func<float, float, float, Vector4> Feather(float age, float open) => (more, x, t) => new(.5f + .45f * x, Math.Clamp(open * (.35f + .65f * Smooth(.05f, .5f, t)) + more, .05f, 1), t, 2 + age);

    /// <summary>Where a man has the collar of his coat he has three rows of broad black feathers. They stand out over the shoulders, so that he is broadest there.</summary>
    private static void Ruff(Flesh[] halves, float fine)
    {
        int rings = fine > 3 ? 3 : fine > 1.5f ? 4 : 6; float dice = .3f;
        foreach (var (count, y, wide, length, broad, lift, shift) in ((int, float, float, float, float, float, float)[])[(15, 1.300f, .128f, .230f, .105f, .30f, 0), (13, 1.345f, .100f, .205f, .096f, .45f, .5f), (11, 1.390f, .074f, .150f, .076f, .75f, 0)])
            for (int i = 0; i < count; i++)
            {
                dice = (dice + .618f) % 1; float a = (i + shift + .25f * (dice - .5f)) / count * Tau; var (sin, cos) = SinCos(a); float side = Abs(sin), front = Max(0, cos); var axis = Vector3.Lerp(B.Top, Vector3.Lerp(B.Top, B.Head, .45f), Smooth(1.30f, 1.40f, y)); var out_ = Vector3.Normalize(new Vector3(sin, 0, -cos)); float neckly = Smooth(1.32f, 1.39f, y);
                ApeCoat.Leaf(halves[sin > -.1f ? 0 : 1], rings, new(axis.X + sin * wide * 1.2f, y - .03f * front, axis.Z - cos * wide), Vector3.Normalize(out_ + new Vector3(0, .9f, 0)), Vector3.Normalize(out_ * (.45f + .75f * side) + new Vector3(0, -.75f, 0)), lift, .35f, (dice - .5f) * .5f, length * (.85f + .45f * side + .20f * dice), broad, dice, Feather(.05f + .80f * dice, 1), new(S.Chest, 1 - neckly, S.Neck, neckly), new(S.Chest, 1 - .5f * neckly, S.Neck, .5f * neckly));
            }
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
        int first = flesh.Vertices.Count; var hand = SatoriClay.HandClay(side); flesh.Add(hand.Skin(.0042f * fine), p => hand.At(p, .0045f).Hold, (p, n) => { var q = Side(p, side) - S.Wrist; float inner = Smooth(.000f, .006f, Vector3.Dot(q, S.Palm)); return new(.10f * inner, ApeBody.Light(hand, p, n, .0045f), Face.Skin, 0); }, (p, n) => { var q = Side(p, side) - S.Wrist; return new Vector2(Vector3.Dot(q, S.Across) + Vector3.Dot(q, S.Palm) * .6f, Vector3.Dot(q, S.Along) + 1) * (B.Grip * B.Size); });
        for (int f = 0; f < 5; f++)
        {
            var j = S.Fingers[f]; Vector3 P(Vector3 v) => Side(S.OnHand(v), side); var (a, b) = (j[^2], j[^1]); var way = Vector3.Normalize(b - a); var back = f == 4 ? new Vector3(.75f, .1f, -.65f) : new Vector3(0, .15f, -1); var up = Vector3.Normalize(back - way * Vector3.Dot(back, way)); var over = Vector3.Cross(way, up); float r = f == 4 ? .0080f : f == 3 ? .0062f : .0072f, more = .040f + .010f * At(new Vector3(f * 3.3f, side * 5.1f, 1));
            flesh.Sheet(Math.Max(4, (int)(10 / fine)), Math.Max(4, (int)(12 / fine)), false, (u, v) => { float k = (u * 2 - 1) * 1.2f * (1 - .75f * Pow(v, 3)); return P(b + way * (-.0115f + (.0115f + more) * v) - up * (.012f * v * v) + (over * Sin(k) + up * Cos(k)) * r * (1 - .30f * v)); }, (_, _) => new(S.Piece(side, f, j.Length - 2), 1), (u, v) => new(v, 1, Face.Claw, 0), new(.012f, .036f), side == 1);
        }
        for (int i = first; i < flesh.Vertices.Count; i++) flesh.Vertices[i] = flesh.Vertices[i] with { Position = Side(B.Wrist, side) + (flesh.Vertices[i].Position - Side(S.Wrist, side)) * B.Grip };
    }

    /// <summary>The foot of a crow, as large as that of a man: three toes in front and one behind, with claws that click on stone.</summary>
    private static void Foot(Flesh flesh, int side, float fine)
    {
        var c = new Clay(); Vector3 P(float x, float y, float z) => Side(new(B.Ankle.X + x, y, B.Ankle.Z + z), side); int shin = S.Shin + side, foot = S.Foot + side, toes = S.Toes + side; var down = -Vector3.UnitY; Vector3 knee = Side(B.Knee, side), high = Vector3.Lerp(knee, Side(B.Ankle, side), .20f);
        c.Rod(shin, high, P(0, .085f, -.002f), .0290f, .0215f, .010f, down).Egg(foot, P(0, .050f, .000f), new(.0290f, .0300f, .0310f), .012f, down); var ends = new List<(Vector3 At, Vector3 Way, int Bone)>();
        for (int t = 0; t < 4; t++)
        {
            float a = t switch { 0 => -.42f, 1 => .04f, 2 => .50f, _ => PI + .10f }, length = t switch { 0 => .140f, 1 => .180f, 2 => .144f, _ => .095f }; var (sin, cos) = SinCos(a); int joints = t == 3 ? 2 : 3; Vector3 At(float l, float y) => P(sin * l, y, -cos * l - .004f);
            for (int j = 0; j < joints; j++) { float l1 = length * j / joints + .010f, l2 = length * (j + 1) / joints + .010f, r = .0200f - .0030f * j; int bone = t < 3 && j > 0 ? toes : foot; c.Rod(bone, At(l1, j == 0 ? .034f : .0135f + .005f), At(l2, .0165f - .001f * j), r * .82f, r * .74f, .005f, down).Egg(bone, At(l2, .0125f), new(r * .98f, r * .90f, r * 1.15f), .005f, down); }
            ends.Add((At(length + .016f, .0165f), Side(new Vector3(sin, 0, -cos), side), t < 3 ? toes : foot));
        }
        c.Relief = (p, d) => Abs(d) > .01f ? d : Max(d + .0007f * (At(p * 90) - .5f), .001f - p.Y);
        flesh.Add(c.Skin(.0060f * fine), p => c.At(p, .006f).Hold, (p, n) => new(.4f, ApeBody.Light(c, p, n, .010f), Face.Scale, Smooth(-.2f, .5f, n.Y + (p.Y > .06f ? -Side(n, side).Z : 0))), (p, n) => { var q = p - P(0, 0, 0); float out_ = Sqrt(q.X * q.X + q.Z * q.Z); return new Vector2(Atan2(q.X, -q.Z) * .05f + 1, p.Y > .06f ? p.Y + .3f : out_) * B.Size; });
        foreach (var (at, way, bone) in ends) { var right = Vector3.Normalize(Vector3.Cross(way, Vector3.UnitY)); flesh.Sheet(Math.Max(5, (int)(10 / fine)), Math.Max(4, (int)(12 / fine)), true, (u, v) => { var (sin, cos) = SinCos(u * Tau); float r = .0125f * Pow(1 - v, .7f); return at + way * (.074f * v - .008f) + Vector3.UnitY * (.010f * v * (1 - v) * 4 * .6f - .0145f * v * v + sin * r) + right * (cos * r * .72f); }, (_, _) => new(bone, 1), (_, v) => new(v, .9f, Face.Claw, 0), new(.02f, .05f)); }
    }
}
