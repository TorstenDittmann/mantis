using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>The body of a sledge dog, 62 centimetres high at the withers, as it stands. It looks north (-Z), and its left side is at -X.</summary>
internal static class HoundBody
{
    public const int Pelvis = 0, Loin = 1, Chest = 2, Neck = 3, Skull = 4, Jaw = 5, Ear = 6, Lid = 8, Tail = 10, TailCount = 5, Leg = 15, Bones = 31;
    /// <summary>The joints of the back, and how long its pieces are.</summary>
    public static readonly Vector3 Root = new(0, .585f, .37f), Middle = new(0, .575f, .10f), Heart = new(0, .56f, -.10f), Withers = new(0, .60f, -.32f), Nape = new(0, .765f, -.47f), Snout = new(0, .745f, -.75f), Hinge = new(0, .725f, -.535f), Chin = new(0, .71f, -.71f);
    /// <summary>The joints of the right legs: forelegs first. Hip or shoulder, knee or elbow, hock or wrist, paw, toes.</summary>
    public static readonly Vector3[][] Joints = [[new(.085f, .50f, -.265f), new(.098f, .345f, -.185f), new(.092f, .150f, -.215f), new(.092f, .042f, -.235f), new(.092f, .026f, -.300f)], [new(.075f, .53f, .27f), new(.100f, .345f, .185f), new(.092f, .175f, .355f), new(.092f, .042f, .315f), new(.092f, .026f, .250f)]];
    public static readonly Vector3 TailWay = Vector3.Normalize(new(0, .5f, .85f)); public const float TailPiece = .072f;
    public static readonly Vector3 EarAt = new(.050f, .838f, -.535f), EyeAt = new(.0372f, .798f, -.6152f);
    public static Vector3 Side(Vector3 v, int side) => side == 0 ? v with { X = -v.X } : v;

    /// <summary>A bone from one joint to the next, with the right side of the dog as its X.</summary>
    public static (Vector3 At, Quaternion Turn) Frame(Vector3 from, Vector3 to, Vector3 right)
    {
        var y = Vector3.Normalize(to - from); var x = right - y * Vector3.Dot(right, y); x = x.LengthSquared() < 1e-6f ? Vector3.UnitX : Vector3.Normalize(x); var z = Vector3.Cross(x, y); return (from, Quaternion.CreateFromRotationMatrix(new(x.X, x.Y, x.Z, 0, y.X, y.Y, y.Z, 0, z.X, z.Y, z.Z, 0, 0, 0, 0, 1)));
    }
    /// <summary>Where each bone is as the dog was built.</summary>
    public static readonly (Vector3 At, Quaternion Turn)[] Bind = Build();
    public static readonly Bone[] Rest = [.. Bind.Select((b, i) => new Bone($"d{i}", -1, b.At, b.Turn, Vector3.One))];
    private static (Vector3, Quaternion)[] Build()
    {
        var x = Vector3.UnitX; var b = new (Vector3, Quaternion)[Bones]; b[Pelvis] = Frame(Middle, Root, x); b[Loin] = Frame(Middle, Heart, x); b[Chest] = Frame(Heart, Withers, x); b[Neck] = Frame(Withers, Nape, x); b[Skull] = Frame(Nape, Snout, x); b[Jaw] = Frame(Hinge, Chin, x);
        for (int s = 0; s < 2; s++) { b[Ear + s] = (Side(EarAt, s), Quaternion.Identity); b[Lid + s] = (Side(EyeAt, s), Quaternion.Identity); }
        for (int k = 0; k < TailCount; k++) b[Tail + k] = Frame(Root + TailWay * TailPiece * k, Root + TailWay * TailPiece * (k + 1), x);
        for (int l = 0; l < 4; l++) for (int k = 0; k < 4; k++) b[Leg + l * 4 + k] = Frame(Side(Joints[l / 2][k], l % 2), Side(Joints[l / 2][k + 1], l % 2), x); return b;
    }

    // ---- Coats

    /// <summary>x: how much of the dark saddle lies here, for all dogs. y: Juno, 0 white, .5 rust, 1 nearly black.</summary>
    public static Vector2 Coat(Vector3 p)
    {
        float n = Grain.Cloud(p * 14, 3) - .5f, dark, juno = 0; bool head = p.Z < -.46f && p.Y > .66f, leg = p.Y < .42f, tail = p.Z > .40f && p.Y > .55f;
        if (head)
        {
            // A dark cap with a line down to the nose, and pale cheeks and brows.
            dark = Grain.Smooth(.785f, .815f, p.Y + n * .03f) * Grain.Smooth(-.66f, -.60f, p.Z); dark = Max(dark, (1 - Grain.Smooth(.008f, .020f, Abs(p.X))) * Grain.Smooth(.75f, .775f, p.Y) * .8f); var brow = Side(EyeAt, p.X > 0 ? 1 : 0) + new Vector3(0, .024f, .004f); dark *= Grain.Smooth(.012f, .022f, Vector3.Distance(p, brow));
            var eye = Side(EyeAt, 0) + new Vector3(-.004f, .004f, .012f); juno = Vector3.Distance(p, eye) + n * .03f < .046f ? 1 : 0; juno = Max(juno, p.X < -.022f ? p.Y + n * .03f > .838f ? 1 : 0 : .5f * Grain.Smooth(.850f, .862f, p.Y) * Grain.Smooth(.02f, .03f, p.X));
        }
        else if (tail) { float t = Vector3.Dot(p - Root, TailWay) / (TailPiece * TailCount); dark = Grain.Smooth(-.02f, .03f, Vector3.Dot(p - Root, new Vector3(0, .85f, -.5f)) + n * .04f) * (1 - Grain.Smooth(.75f, .9f, t)); juno = .5f * (1 - Grain.Smooth(.45f, .6f, t + n * .3f)); }
        else if (leg) dark = Grain.Smooth(.30f, .42f, p.Y + n * .12f) * .55f;
        else
        {
            dark = Grain.Smooth(.50f, .575f, p.Y + n * .10f - Max(0, -.30f - p.Z) * .65f);
            float saddle = 1 - Grain.Smooth(.125f, .150f, Vector3.Distance(p * new Vector3(1, 1, .72f), new(-.05f, .66f, .06f)) + n * .10f), rump = 1 - Grain.Smooth(.075f, .095f, Vector3.Distance(p, new(.09f, .60f, .33f)) + n * .08f); juno = .5f * Max(saddle, rump);
        }
        return new(Math.Clamp(dark, 0, 1), Math.Clamp(juno, 0, 1));
    }

    // ---- The clay

    private static readonly Vector3 Back = Vector3.Normalize(new(0, -.35f, 1)), Down = new(0, -1, .15f);
    private static Sculpt Clay()
    {
        var c = new Sculpt(); const float s = .07f;
        c.Add(Chest, new(0, .49f, -.245f), new(0, .505f, -.03f), .128f, .134f, .88f, s, Back).Add(Loin, new(0, .515f, -.03f), new(0, .535f, .13f), .130f, .112f, .90f, s, Back).Add(Pelvis, new(0, .545f, .13f), new(0, .550f, .30f), .112f, .100f, 1.0f, s, Back)
         .Add(Chest, new(0, .585f, -.25f), new(0, .60f, -.10f), .062f, .055f, 1, s, Back).Add(Loin, new(0, .60f, -.10f), new(0, .605f, .12f), .055f, .055f, 1, s, Back).Add(Pelvis, new(0, .60f, .12f), new(0, .585f, .32f), .055f, .050f, 1, s, Back)
         .Add(Neck, new(0, .585f, -.285f), new(0, .735f, -.445f), .116f, .088f, 1.0f, s, Vector3.Normalize(new(0, -.6f, .6f)));
        c.Add(Skull, new(0, .795f, -.525f), new(0, .795f, -.565f), .070f, .062f, .95f, .04f, new(0, .2f, 1)).Add(Skull, new(0, .764f, -.60f), new(0, .7535f, -.713f), .047f, .0355f, .88f, .035f, new(0, .1f, 1));
        for (int e = 0; e < 2; e++)
        {
            Vector3 S(float x, float y, float z) => Side(new(x, y, z), e); c.Add(Skull, S(.038f, .765f, -.545f), S(.030f, .765f, -.585f), .046f, .036f, 1, .035f, Vector3.Normalize(S(.35f, -.35f, 1))).Add(Skull, S(.022f, .818f, -.600f), S(.030f, .816f, -.585f), .015f, .016f, 1, .03f, new(0, .3f, 1));
            for (int l = 0; l < 2; l++)
            {
                var j = Joints[l]; int bone = Leg + (l * 2 + e) * 4; Vector3 J(int k) => Side(j[k], e);
                if (l == 0) c.Add(bone, J(0), J(1), .078f, .050f, .78f, .06f, Down).Add(bone + 1, J(1), J(2), .044f, .029f, .95f, .025f, Down); else c.Add(bone, J(0) + new Vector3(0, -.02f, .01f), J(1), .090f, .046f, .66f, .06f, Down).Add(bone + 1, J(1), J(2), .050f, .025f, .9f, .03f, Down);
                c.Add(bone + 2, J(2), J(3), .029f, .028f, 1, .02f, Down); for (int t = -1; t <= 1; t += 2) c.Add(bone + 3, J(3) + new Vector3(t * .008f, -.012f, 0), J(4) + new Vector3(t * .011f, -.002f, .010f), .029f, .023f, .78f, .009f, new(0, -.2f, -1));
            }
        }
        for (int k = 0; k < TailCount; k++) c.Add(Tail + k, Root + TailWay * TailPiece * k, Root + TailWay * TailPiece * (k + 1), .026f - k * .003f, .023f - k * .003f, 1, .02f, TailWay); return c;
    }
    private static Sculpt Chops() => new Sculpt().Add(Jaw, new(0, .722f, -.55f), new(0, .7125f, -.702f), .032f, .0225f, .86f, .02f, new(0, -.2f, 1));

    private static float Fur(Vector3 p, Vector3 n)
    {
        if (p.Z < -.46f && p.Y > .66f) return .007f + .040f * Grain.Smooth(-.57f, -.49f, p.Z) * (1 - .6f * Grain.Smooth(.80f, .83f, p.Y)) + .004f * Grain.Smooth(-.68f, -.60f, p.Z); if (p.Z > .40f && p.Y > .55f) return .080f;
        float leg = Grain.Smooth(.24f, .44f, p.Y), breeches = Grain.Smooth(.28f, .36f, p.Z) * Grain.Smooth(.28f, .40f, p.Y) * .025f, ruff = Grain.Smooth(-.24f, -.36f, p.Z) * .024f, belly = Grain.Smooth(-.3f, -.9f, n.Y) * .012f * leg; return float.Lerp(.014f, .044f, leg) + breeches + ruff + belly;
    }

    /// <param name="hairs">How many tufts of fur, and how wide they are in metres.</param>
    public static IEnumerable<SkinnedModel?> Build(ShaderMaterial skin, ShaderMaterial fur, float cell, int hairs, float width)
    {
        var sip = new Sip(); (Vector3[] At, Vector3[] Normal, uint[] Faces) hide = default, chin = default;
        static Matrix4x4 At(int i) => Matrix4x4.CreateFromQuaternion(Bind[i].Turn) * Matrix4x4.CreateTranslation(Bind[i].At); var clay = Clay(); var chops = Chops(); foreach (var _ in clay.Skin(cell, sip, s => hide = s)) yield return null; foreach (var _ in chops.Skin(cell * .6f, sip, s => chin = s)) yield return null; if (hairs == 0) for (int i = 0; i < hide.At!.Length; i++) hide.At[i] += hide.Normal![i] * Fur(hide.At[i], hide.Normal[i]) * (hide.At[i].Z > .40f && hide.At[i].Y > .52f ? .12f : .32f); var body = new ElderFlesh(); var coat = new ElderFlesh();
        // z of the color is what it is: 0 skin under fur, 1 nose and pads, 2 eye, 3 tongue, 4 teeth. x below 0 is the inside of the mouth, w at 0 the dark rim of an eye.
        foreach (var _ in body.Clay(clay, hide, (p, n) => { bool nose = Tip(p) < 1.15f, pad = p.Y < .012f, gum = p.Z < -.575f && p.Y < .74f && n.Y < -.35f && Abs(p.X) < .036f; var c = Coat(p); return new(gum ? -1 : c.X, c.Y, nose || pad ? 1 : 0, Grain.Smooth(.0165f, .0205f, Rim(p))); }, null, sip)) yield return null;
        body.Clay(chops, chin, (p, n) => { return new(p.Z < -.56f && n.Y > .45f ? -1 : 0, 0, 0, 1); });
        for (int s = 0; s < 2; s++)
        {
            int side = s; Vector3 S(Vector3 v) => Side(v, side); if (hairs == 0) { body.Sheet(4, 3, false, (u, v) => Leaf(side, u, v, 0), (_, _) => new(Ear + side, 1), (_, _, _) => new(1, side == 0 ? 1 : .5f, 0, 1), new(.05f, .09f), side == 0); body.Sheet(4, 3, false, (u, v) => Leaf(side, u, v, 1), (_, _) => new(Ear + side, 1), (_, _, _) => new(.25f, .1f, 0, .55f), new(.05f, .09f), side == 1); continue; }
            Eyeball(S(EyeAt), .0134f);
            // One nose with two holes in it.
            if (side == 0) body.Sheet(24, 16, true, (u, v) => { var (s2, c2) = SinCos(-u * Tau); var (b, a) = SinCos(v * PI); float x = c2 * b, y = s2 * b; x = MathF.CopySign(Pow(Abs(x), .82f), x); y = MathF.CopySign(Pow(Abs(y), .88f), y); return new Vector3(x * .0190f * (1 + .24f * y), .7625f + y * .0135f, -.7375f + a * .0098f - .0020f * (1 - x * x) + .0022f * Exp(-x * x * 90) * b); }, (_, _) => new(Skull, 1), (u, v, p) => new(p.X / .0185f * .5f + .5f, (p.Y - .7625f) / .0135f * .5f + .5f, 1, 2), new(.03f, .03f), true);
            // The lower lid does not move.
            var low = Quaternion.CreateFromAxisAngle(Vector3.UnitX, -.50f); body.Sheet(12, 6, false, (u, v) => { var (sin, cos) = SinCos(PI * (u * 1.10f - .05f)); var (up, flat) = SinCos(v * PI * .5f); return S(EyeAt) + Vector3.Transform(new Vector3(cos * flat * (side == 0 ? 1 : -1), -up, -sin * flat), low) * .0148f; }, (_, _) => new(Skull, 1), (u, v, p) => new(Coat(S(EyeAt) with { Y = EyeAt.Y + .012f }).X, side == 0 ? 1 : 0, 0, Grain.Smooth(.2f, .5f, v)), new(.03f, .02f), side == 0);
            // A lid is the upper half of a shell around the eye. It turns down to shut it.
            body.Sheet(12, 6, false, (u, v) => { var (sin, cos) = SinCos(PI * (u * 1.10f - .05f)); var (up, flat) = SinCos(v * PI * .5f); return S(EyeAt) + new Vector3(cos * flat * (side == 0 ? 1 : -1), up, -sin * flat) * .0151f; }, (_, _) => new(Lid + side, 1), (u, v, p) => new(Coat(S(EyeAt) with { Y = EyeAt.Y + .012f }).X, side == 0 ? 1 : 0, 0, .8f * Grain.Smooth(.15f, .5f, v)), new(.03f, .02f), side == 1);
            // The ear: a cupped leaf with a back and an inside.
            for (int f = 0; f < 2; f++) { int face = f; body.Sheet(10, 10, false, (u, v) => Leaf(side, u, v, face), (_, _) => new(Ear + side, 1), (u, v, p) => new(face == 0 ? 1 : .25f, face == 0 ? side == 0 ? 1 : .5f : .1f, 0, face == 0 ? 1 : .55f), new(.05f, .09f), (side == 0) == (face == 0)); }
            for (int t = 0; t < 5; t++) { float z = -.722f + t * .018f, x = .019f + t * .0022f, big = t == 1 ? .016f : .006f; Tooth(S(new(x - .004f, .737f, z)), -big, Skull); Tooth(S(new(x - .0095f, .714f, z + .010f)), big * .8f, Jaw); }
        }
        if (hairs > 0) body.Sheet(10, 10, true, (u, v) => { var (s, c) = SinCos(u * Tau); float w = Sin(Math.Min(1, v * 1.02f + .04f) * PI * .93f); return new(c * .0135f * (.35f + .65f * w), .7265f + s * .0035f * w + .004f * Sin(v * PI), -.56f - v * .135f); }, (_, _) => new(Jaw, 1), (_, _, _) => new(0, 0, 3, 1.3f), new(.03f, .13f), true);
        if (hairs == 0) { yield return new([body.Part("body", skin, At)], Rest, []); yield break; }
        // From some steps away nobody sees that a tuft is bent, so it gets half as many triangles.
        var tufts = new List<(Vector3[], float, Vector4, ElderFlesh.Hold)>(hairs);
        IEnumerable<bool> Grow(Sculpt from, (Vector3[], Vector3[], uint[]) on, int count, bool shorts = false, bool face = false, bool under = false)
        {
            foreach (var (p, n, dice) in Sculpt.Scatter(on, count))
            {
                if (sip.Full) yield return true;
                if (face && (p.Z > -.49f || p.Y < .68f && !under || Fur(p, n) > .030f)) continue; if (shorts && Fur(p, n) > .022f || p.Y < .016f || Tip(p) < 1.08f || p.Z < -.56f && p.Y < .742f && (under ? n.Y > .30f : Abs(n.Y) > .35f)) continue; if (Rim(p) < (face ? .0165f : .0172f)) continue; var (hold, flow) = from.At(p); var lie = flow - n * Vector3.Dot(flow, n); lie = lie.LengthSquared() < 1e-6f ? Vector3.UnitZ : Vector3.Normalize(lie);
                var stray = new Vector3(Grain.At(p * 60) - .5f, Grain.At(p * 60 + new Vector3(9, 0, 0)) - .5f, Grain.At(p * 60 + new Vector3(0, 9, 0)) - .5f) * 1.1f + new Vector3(dice - .5f, dice * 7 % 1 - .5f, dice * 31 % 1 - .5f) * .5f; float length = Math.Min(Fur(p, n), under ? .012f : 1) * (.75f + .5f * (dice * 13 % 1)), lift = face ? .46f : p.Z > .40f && p.Y > .55f ? .75f : length < .022f ? .62f : .48f; var c = Coat(p);
                var one = Vector3.Normalize(lie + n * lift + stray * .35f); var two = Vector3.Normalize(lie + n * (length < .022f ? .22f : .16f) + stray * .5f); var a = face ? p - n * .0005f : p - n * .002f; var b = a + one * length * .5f; tufts.Add((hairs > 10000 ? [a, b, b + two * length * .5f] : [a, b + two * length * .5f], width * (face ? .42f : length < .022f ? .62f : 1), new(c.X, c.Y, length < .022f ? dice + 2 : dice, 0), hold));
            }
        }
        foreach (var _ in Grow(clay, hide, hairs)) yield return null; foreach (var _ in Grow(clay, hide, hairs * 2, true)) yield return null; foreach (var _ in Grow(chops, chin, hairs / 5, under: true)) yield return null; if (hairs > 20000) foreach (var _ in Grow(clay, hide, hairs * 9, true, true)) yield return null;
        for (int s = 0; s < 2; s++) for (int i = 0; i < hairs / 14; i++)
        {
            float u = (i * .7548777f) % 1, v = (i * .5698403f) % 1, dice = (i * .381966f + v * 7) % 1; int inside = i % 3 == 0 ? 1 : 0; var p = Leaf(s, u, v * .97f, inside); var up = Vector3.Normalize(Leaf(s, u * .8f + .1f, Math.Min(1, v + .12f), inside) - Leaf(s, u, v, inside) + new Vector3(0, .004f, 0));
            var out_ = new Vector3((u - .5f) * .6f, 0, inside == 1 ? -.55f : .45f); var one = Vector3.Normalize(up + out_ + new Vector3(dice - .5f, 0, dice * 9 % 1 - .5f) * .5f); float length = .008f + .008f * dice + (inside == 1 && v < .4f ? .010f : 0); var bend = p + one * length * .5f; var tip = bend + Vector3.Normalize(up + out_ * .2f) * length * .5f; tufts.Add((hairs > 10000 ? [p, bend, tip] : [p, tip], width * .55f, new(inside == 1 ? .15f : 1, inside == 1 ? 0 : s == 0 ? 1 : .5f, dice, 0), new(Ear + s, 1)));
        }
        for (int i = 0; i < tufts.Count; i += 2000) { coat.Hairs(tufts.Skip(i).Take(2000)); if (sip.Full) yield return null; }
        var one_ = body.Part("body", skin, At); yield return null; var two_ = coat.Part("fur", fur, At); yield return null; yield return new([one_, two_], Rest, []);

        // The color of an eye is where a point lies as one looks into it: x towards the outer corner, y up.
        void Eyeball(Vector3 at, float r) => body.Sheet(24, 18, true, (u, v) => { var (s, c) = SinCos(-u * Tau); var (b, a) = SinCos(v * PI); return at + new Vector3(c * b, s * b, a) * r; }, (_, _) => new(Skull, 1), (u, v, p) => { var d = (p - at) / r; return new(Vector3.Dot(d, Corner(at.X)) * .5f + .5f, d.Y * .5f + .5f, 2, at.X < 0 ? 0 : 1); }, new(.03f, .03f), true);
        void Tooth(Vector3 at, float high, int bone) => body.Sheet(5, 2, true, (u, v) => { var (s, c) = SinCos(-u * Tau); float r = .0034f * (1 - v); return at + new Vector3(c * r, v * high, s * r); }, (_, _) => new(bone, 1), (_, _, _) => new(0, 0, 4, 1), new(.01f, .01f), high < 0);
    }
    /// <summary>The way from the inner to the outer corner of an eye. It runs outwards and back, because the eyes stand at an angle.</summary>
    private static Vector3 Corner(float x) => new(x > 0 ? .80f : -.80f, 0, .60f);
    /// <summary>How far a point is from the middle of the nearer eye, measured so that a line around it is an almond that rises to its outer corner.</summary>
    private static float Rim(Vector3 p)
    {
        var way = Corner(p.X); var d = p - Side(EyeAt, p.X > 0 ? 1 : 0); float along = Vector3.Dot(d, way), rise = d.Y - .26f * along; var deep = d - way * along; deep.Y = 0;
        return Sqrt(along * along * .72f + rise * rise * 1.45f + deep.LengthSquared());
    }
    /// <summary>Below 1 on the nose.</summary>
    private static float Tip(Vector3 p) => new Vector3(p.X / .021f, (p.Y - .762f) / .0155f, (p.Z + .744f) / .015f).Length();
    private static Vector3 Leaf(int side, float u, float v, int inside)
    {
        float x = u * 2 - 1, half = .034f * Pow(1 - v, .75f) * (1 + .25f * v), cup = (1 - x * x) * .014f * (1 - v * .7f) - (inside == 1 ? .003f * (1 - x * x) : 0); return Side(EarAt + new Vector3(x * half + v * .008f, -.012f + v * .074f, cup + v * .006f), side);
    }
}
