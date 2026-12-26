using System.Numerics;
using static System.MathF;
using static MantisProject.Great.ApeBones;
using static MantisProject.Great.Grain;
using S = MantisProject.Great.SatoriBones;
using T = MantisProject.Great.TenguBones;
using B = MantisProject.Great.NurseBones;

namespace MantisProject.Great;

/// <summary>
/// She who lies in the wall, without her head: neck, arms and legs of old skin that turns into wood toward the ends, the white cloth of the dead, closed the other way round as on nobody who lives, and the fine roots that are her hair.
/// Vertex color: x how much a place has been eaten and closed again, y how open to the light, z how far it is wood, or how high the brown stain stands, or how far along a root, w what it is: 1 skin, 2 cloth, 3 root, 4 the cord. Made ahead by Art/great/nurse.cs.
/// </summary>
internal static class NurseBody
{
    public const int Skin = 1, Cloth = 2, Root = 3, Cord = 4;
    private static Vector3 V(float x, float y, float z) => new(x, y, z);
    private static readonly Vector3 Down = -Vector3.UnitY;

    /// <param name="fine">1 up close, 2 across the hall and 4 far away.</param>
    public static Cast[] Build(float fine)
    {
        var body = Limbs(); var skin = new Flesh(); Bare(skin, body, fine); for (int s = 0; s < 2; s++) { Hand(skin, s, fine); Feet(skin, s, fine); }
        var cloth = new Flesh(); for (int l = 0; l < 2; l++) Robe(cloth, body, l, fine); Tied(cloth, fine); var hair = new Flesh(); Hair(hair, fine);
        var shade = new Flesh(); Bare(shade, body, 4); for (int s = 0; s < 2; s++) { Hand(shade, s, 4); Feet(shade, s, 4); } Robe(shade, body, 0, 3); Hair(shade, 5); return [skin.Part("skin").Less((int)(70000 / fine)), cloth.Part("cloth"), hair.Part("hair"), shade.Part("shade").Less(14000)];
    }
    private static int Few(float n, float fine, int least = 4) => Math.Max(least, (int)(n / fine));

    private static Clay Limbs()
    {
        var c = new Clay();
        c.Rod(S.Pelvis, V(0, .880f, .045f), V(0, .965f, .048f), .086f, .076f, .05f, Down, 1.25f).Rod(S.Loin, V(0, .975f, .050f), V(0, 1.100f, .058f), .070f, .080f, .05f, Down, 1.2f).Egg(S.Chest, V(0, 1.190f, .036f), V(.114f, .130f, .084f), .04f, Down)
         .Rod(S.Chest, V(0, 1.265f, .040f), V(0, 1.310f, .024f), .060f, .052f, .04f, Down, 1.2f).Rod(S.Neck, B.Top + V(0, -.010f, .000f), Vector3.Lerp(B.Top, B.Head, .72f) + V(0, 0, .012f), .046f, .043f, .025f, Down)
         // The cords of the neck, and the pit between the collar bones.
         .Rod(S.Neck, V(.040f, 1.395f, .004f), V(.012f, 1.292f, -.036f), .0085f, .0075f, .012f, Down).Rod(S.Neck, V(-.040f, 1.395f, .004f), V(-.012f, 1.292f, -.036f), .0085f, .0075f, .012f, Down);
        for (int s = 0; s < 2; s++)
        {
            Vector3 M(Vector3 v) => Side(v, s); Vector3 a = M(B.Shoulder), b = M(B.Elbow), f = M(B.Wrist), h = M(B.Hip), k = M(B.Knee), n = M(B.Ankle); var along = Vector3.Normalize(f - b);
            c.Rod(S.Collar + s, M(V(.016f, 1.292f, -.032f)), M(V(.128f, 1.305f, .000f)), .0100f, .0110f, .018f, Down).Rod(S.Chest, M(V(.04f, 1.275f, .025f)), M(V(.128f, 1.284f, .014f)), .034f, .034f, .04f, Down).Egg(S.Arm + s, a, V(.041f, .043f, .041f), .03f, Down).Rod(S.Arm + s, a, b, .032f, .025f, .03f, Down).Egg(S.Fore + s, b, V(.0265f, .028f, .0275f), .02f, Down)
             .Rod(S.Fore + s, b, Vector3.Lerp(b, f, .45f), .0265f, .0245f, .02f, along).Rod(S.Fore + s, Vector3.Lerp(b, f, .45f), f, .0245f, .0185f, .02f, along).Rod(S.Thigh + s, h, k, .060f, .038f, .04f, Down).Egg(S.Shin + s, k, V(.037f, .038f, .040f), .03f, Down).Rod(S.Shin + s, k, n, .034f, .021f, .03f, Down).Egg(S.Shin + s, Vector3.Lerp(k, n, .28f) + V(0, 0, .018f), V(.031f, .075f, .030f), .03f, Down);
        }
        c.Relief = (p, d) =>
        {
            if (Abs(d) > .02f) return d; float skin = Smooth(.016f, .002f, Abs(d)); d += skin * .0013f * (Cloud(new Vector3(p.X * 46, p.Y * 13, p.Z * 46)) - .5f) * 2;
            foreach (var (_, at, way, wide) in B.Eaten) { var o = p - at; float up = Vector3.Dot(o, way); if (up < 0) continue; float r = (o - way * up).Length(); if (r > wide * 2.4f) continue; d += skin * (.0040f * Smooth(wide * 1.02f, wide * .55f, r) - .0030f * Hill(r - wide * 1.22f, wide * .30f)); }
            return d;
        };
        return c;
    }
    /// <summary>How much a point lies in a place where somebody has eaten, and how much on the ring round it.</summary>
    private static float Bite(Vector3 p) { float much = 0; foreach (var (_, at, way, wide) in B.Eaten) { var o = p - at; float up = Vector3.Dot(o, way); if (up < 0) continue; float r = (o - way * up).Length(); much = Max(much, Smooth(wide * 1.75f, wide * 1.15f, r)); } return much; }
    /// <summary>How far she has become wood here: nothing at the neck, all of it at the ends.</summary>
    private static float Wood(Vector3 p) { float x = Abs(p.X); if (x > .12f && p.Y < 1.27f) { var w = B.Wrist - B.Elbow; return Math.Clamp(.15f + .60f * Vector3.Dot(p with { X = x } - B.Elbow, w) / w.LengthSquared() + .5f * (Cloud(p * 18) - .5f), 0, 1); } return p.Y < .8f ? Math.Clamp(1.15f - 1.1f * p.Y / .5f + .5f * (Cloud(p * 18) - .5f), 0, 1) : .10f * Cloud(p * 18); }

    private static void Bare(Flesh f, Clay body, float fine) => f.Add(body.Skin(.0050f * fine, p => p.Y > 1.09f && Abs(p.X) < .108f && (p.Y < 1.29f || Abs(p.X) < .07f) && p.Z < .06f || p.Y > 1.31f || Abs(p.X) > .16f && p.Y < 1.02f || p.Y < .45f), p => body.At(p, .014f).Hold, (p, n) => new(Bite(p), ApeBody.Light(body, p, n, .010f), Wood(p), Skin),
        (p, n) => { float x = Abs(p.X); if (x > .12f && p.Y < 1.27f) { var o = p with { X = x } - B.Elbow; var along = Vector3.Normalize(B.Wrist - B.Elbow); var l = Vector3.Normalize(Vector3.Cross(along, Vector3.UnitZ)); return new Vector2(Atan2(Vector3.Dot(o, l), Vector3.Dot(o, Vector3.Cross(along, l))) * .026f, Vector3.Dot(o, along) + 1) * B.Size; } return p.Y < .5f ? new Vector2(Atan2(x - .1f, -p.Z) * .03f, p.Y) * B.Size : new Vector2(Atan2(p.X, -p.Z) * .05f, p.Y) * B.Size; });

    /// <summary>Long hands, brown and hard as twigs at their ends. They have broken off much, and given it.</summary>
    private static void Hand(Flesh flesh, int side, float fine)
    {
        int first = flesh.Vertices.Count; var hand = SatoriClay.HandClay(side); flesh.Add(hand.Skin(.0028f * fine), p => hand.At(p, .0045f).Hold, (p, n) => { var q = Side(p, side) - S.Wrist; float out_ = Vector3.Dot(q, S.Along); return new(0, ApeBody.Light(hand, p, n, .0045f), Math.Clamp(.62f + 2.2f * out_ + .35f * (Cloud(q * 30) - .5f), 0, 1), Skin); }, (p, n) => { var q = Side(p, side) - S.Wrist; return new Vector2(Vector3.Dot(q, S.Across) + Vector3.Dot(q, S.Palm) * .6f, Vector3.Dot(q, S.Along) + 1) * (B.Grip * B.Size); });
        // From each finger goes a thin root, as from a cutting that stands in water.
        for (int f = 0; f < 5; f++)
        {
            var j = S.Fingers[f]; Vector3 P(Vector3 v) => Side(S.OnHand(v), side); var (a, b) = (P(j[^2]), P(j[^1])); var way = Vector3.Normalize(b - a); int bone = S.Piece(side, f, j.Length - 2);
            for (int k = 0; k < (fine > 1.5f ? 1 : 3); k++) { float l = .040f + .050f * At(V(f * 3.3f, k * 5.1f, side)); int n = k; Strand(flesh, t => b + way * (l * t - .004f) + V(.012f * Sin(t * 5 + n * 2 + f), -.025f * t * t, .010f * Cos(t * 4 + n * 3)) * t, _ => new(bone, 1), .0032f, .0006f, Few(9, fine), 5, .8f); }
        }
        for (int i = first; i < flesh.Vertices.Count; i++) flesh.Vertices[i] = flesh.Vertices[i] with { Position = Side(B.Wrist, side) + (flesh.Vertices[i].Position - Side(S.Wrist, side)) * B.Grip };
    }

    /// <summary>She has no feet any more. The shin parts into roots that feel their way over the floor.</summary>
    private static void Feet(Flesh flesh, int side, float fine)
    {
        int shin = S.Shin + side, foot = S.Foot + side, toes = S.Toes + side; var from = Side(Vector3.Lerp(B.Knee, B.Ankle, .72f), side); var n = Side(B.Ankle, side); int many = fine > 3 ? 7 : fine > 1.5f ? 10 : 15;
        for (int i = 0; i < many; i++)
        {
            float D(int k) => At(V(i * 7.31f + k * 3.7f, side * 9.1f, k * 1.9f + .4f)); float a = (i + .7f * D(1)) / many * Tau, front = .5f - .5f * Cos(a), l = .12f + .17f * D(2) + .08f * front, thick = .0105f + .008f * D(3); var (sin, cos) = SinCos(a); var out_ = V(sin, 0, cos);
            var ring = out_ * .013f; float bend = 2.2f * (D(4) - .5f);
            Vector3 On(float t) { if (t < .35f) return Vector3.Lerp(from + ring, n + ring * 1.7f + V(0, -.018f, 0), t / .35f); float k = (t - .35f) / .65f; var (bs, bc) = SinCos(bend * k); var way = V(out_.X * bc - out_.Z * bs, 0, out_.X * bs + out_.Z * bc); return n + ring * 1.7f + way * (l * k) + V(0, float.Lerp(-.018f, -.079f, Smooth(0, .38f, k)) + .010f * Sin(k * 9 + i) * k * (1 - k) * 4, 0); }
            Strand(flesh, On, t => t < .30f ? new(shin, 1) : t < .55f ? new(foot, 1) : new(foot, 1 - Smooth(.55f, .8f, t) * (cos < -.3f ? .8f : 0), toes, Smooth(.55f, .8f, t) * (cos < -.3f ? .8f : 0)), thick, .0022f, Few(26, fine, 6), Few(8, Sqrt(fine), 4), .55f);
        }
    }

    /// <summary>A root from one end to the other, with knots in it.</summary>
    private static void Strand(Flesh flesh, Func<float, Vector3> on, Func<float, Hold> hold, float r0, float r1, int rows, int round, float dark, float light = 1)
    {
        flesh.Sheet(round, rows, true, (u, v) => { var at = on(v); var next = on(Min(1, v + .01f)) - on(Max(0, v - .01f)); next = next.LengthSquared() < 1e-12f ? Down : Vector3.Normalize(next); var x = Vector3.Normalize(Vector3.Cross(next, Abs(next.Y) > .9f ? Vector3.UnitX : Vector3.UnitY)); var y = Vector3.Cross(x, next); var (sin, cos) = SinCos(u * Tau); float r = float.Lerp(r0, r1, v) * (1 + .22f * Sin(v * 31 + r0 * 9000) * (1 - v)); return at + (x * cos + y * sin) * r; }, (_, v) => hold(v), (_, v) => new(dark, light, v, Root), new(.02f, .5f), true);
    }

    private static Hold OnHem(float round, float t)
    {
        round -= Floor(round / Tau) * Tau; float at = round / Tau * T.HemChains - .5f; int a = (int)Floor(at); float f = Smooth(0, 1, at - a); int one = T.Hem + (a + T.HemChains) % T.HemChains * T.Pieces, two = T.Hem + (a + 1) % T.HemChains * T.Pieces; float d = Math.Clamp(t * 3 - .5f, 0, 2); int k = Math.Min(1, (int)d); float g = d - k;
        return new(one + k, (1 - f) * (1 - g), one + k + 1, (1 - f) * g, two + k, f * (1 - g), two + k + 1, f * g);
    }

    /// <summary>Fine roots instead of hair. They come from under the white that is left on her head, fall over her shoulders and down her back to the knees, and some lie over her breast.</summary>
    private static void Hair(Flesh flesh, float fine)
    {
        int many = fine > 4 ? 26 : fine > 3 ? 46 : fine > 1.5f ? 100 : 210; var skull = B.Head + V(0, .035f, .022f);
        for (int i = 0; i < many; i++)
        {
            float D(int k) => At(V(i * 5.17f + k * 11.3f, k * 7.7f + .3f, i * .31f)); float side = i % 2 == 0 ? 1 : -1, turn = float.Lerp(.95f, PI, Sqrt(((i / 2) * .61803f) % 1)); var (sin, cos) = SinCos(turn); var out_ = V(side * sin, 0, -cos); bool before = turn < 1.35f && i % 5 < 3;
            float high = -.030f + .085f * D(1) * Smooth(1.0f, 2.2f, turn), l = (before ? .34f + .26f * D(2) : .48f + .62f * D(2)) * (turn > 2.1f ? 1.12f : 1), wide = .55f + .9f * D(3); var root = skull + out_ * V(.068f, 0, .082f).Length() * .70f + V(0, high, 0); float wave = 6 + 5 * D(4), slip = Tau * D(5);
            Vector3 On(float t)
            {
                float d = t * l; var p = root + out_ * (.020f * Smooth(0, .06f, d)) + V(0, -d, 0); float y = p.Y; // it lies on shoulders and back
                float lie = Smooth(1.40f, 1.26f, y), belly = Smooth(1.2f, .95f, y); float rx = float.Lerp(.090f, .158f, lie) * (1 - .10f * belly), rz = (out_.Z > 0 ? float.Lerp(.090f, .132f, lie) : float.Lerp(.070f, .148f, lie)) + .055f * Smooth(.95f, .3f, y); float a = Atan2(out_.X, out_.Z) * (1 - .28f * lie * (out_.Z > 0 ? 1 : 0)) + .10f * (D(6) - .5f) * t; if (before) a = side * float.Lerp(2.0f, 2.62f, lie);
                var (s, c) = SinCos(a); var on = V(s * rx, y, .036f + c * rz); p = Vector3.Lerp(p, on, Smooth(0, .11f, d)); p += V(Sin(d * wave * 4 + slip), 0, Cos(d * wave * 3.1f + slip)) * (.0055f * wide * Smooth(.03f, .3f, d)) + V(Sin(d * 34 + slip), 0, Cos(d * 41 + slip)) * .0022f; p.Y = Max(p.Y, .06f); return p;
            }
            Hold Holds(float t) { var p = On(t); float k = Smooth(1.43f, 1.30f, p.Y), low = Smooth(1.16f, 1.00f, p.Y), hem = Smooth(.99f, .90f, p.Y); if (hem >= .5f) return OnHem(Atan2(p.X, .045f - p.Z), Math.Clamp((B.Belt - p.Y) / (3 * B.HemPiece), 0, 1)); return low > 0 ? new(S.Chest, (1 - low), S.Loin, low * .6f, S.Pelvis, low * .4f) : new(S.Skull, 1 - k, S.Chest, k); }
            float r = (.0011f + .0021f * D(7) * D(7) + (i % 11 == 0 ? .0026f : 0)) * (fine > 3 ? 2.0f : fine > 1.5f ? 1.35f : 1); Strand(flesh, On, Holds, r, r * .25f, Few(46 * l / .8f, Sqrt(fine), 10), fine > 1.5f ? 3 : 5, .25f + .6f * D(8), .55f + .45f * D(9));
        }
    }

    /// <summary>How high the collar stands, all the way round. It stands off the neck behind.</summary>
    private static float Collar(float round, int l) { float a = Abs(round > PI ? round - Tau : round); return 1.334f - .010f * l + .012f * Smooth(1.6f, PI, a) - (.215f - .030f * l) * Smooth(1.0f, .0f, a) - .026f * Hill(a - 1.45f, .35f); }
    private static float Folds(float round, float t, int layer) => Sin(round * 8 + 2.6f * At(V(Cos(round) * 1.6f, t * 1.1f, Sin(round) * 1.6f + 3))) * .6f + Sin(round * 15 + 2.5f * At(V(Cos(round) * 2, t * 2, Sin(round) * 2 + 7 + layer * .1f))) * .4f;
    /// <summary>How brown the cloth is at a height: the sap has risen in it as water rises in paper.</summary>
    private static float Stain(Vector3 p) => Math.Clamp(Smooth(.62f, .16f, p.Y + .16f * (Cloud(V(p.X * 5, p.Y * 2, p.Z * 5)) - .5f) * 2) + .0f, 0, 1);

    private static void Robe(Flesh flesh, Clay body, int l, float fine)
    {
        float inside = .0105f * l; Vector4 Paint(Vector3 p, float open, float edge) => new(edge, open, Stain(p), Cloth);
        // ---- Above the belt. The right side lies over the left one, as on nobody who lives.
        Vector3 Upper(float u, float v)
        {
            float round = u * Tau, top = Collar(round, l), y = float.Lerp(top, B.Belt - .02f, v), h = (y - B.Belt) / (1.300f - B.Belt); var (sin, cos) = SinCos(round); float wide = float.Lerp(.120f, .182f, Smooth(0, .66f, h)) * (1 - .60f * Smooth(.76f, 1.12f, h)), deep = float.Lerp(.104f, .122f, Smooth(0, .5f, h)) * (1 - .34f * Smooth(.72f, 1.12f, h));
            float fold = .0042f * Folds(round, v, l) * (1 - .5f * h) + .008f * Hill(v - .90f, .13f) * (1 + .6f * Sin(round * 15)); float z = .045f - .040f * Smooth(.2f, 1, h), cross = cos > 0 ? -.006f * Sign(sin) * Smooth(.4f, .1f, Abs(sin)) : 0; return V(sin * (wide - inside + fold), y, z - cos * (deep - inside + fold + cross));
        }
        flesh.Sheet(Few(80, fine, 14), Few(28, fine, 6), true, Upper, (u, v) => body.At(Upper(u, v), .035f).Hold, (u, v) => Paint(Upper(u, v), .45f + .55f * Smooth(0, .06f, v), Smooth(.05f, 0, v)), new(1.15f, .62f), true);
        // ---- The collar: a band folded double, that crosses on the breast and goes down into the sash.
        if (l == 0 || fine < 2) for (int s = 0; s < 2; s++)
        {
            float side = s == 0 ? -1 : 1; bool over = s == 1; Vector3 Edge(float t) { float round = side * float.Lerp(PI, .02f, Smooth(0, .86f, t) * .97f + .03f * t), y = t < .62f ? Collar(round < 0 ? round + Tau : round, l) + .004f : float.Lerp(Collar(side * .02f < 0 ? Tau - .02f : .02f, l), B.Belt + .01f, (t - .62f) / .38f); float x = t < .62f ? 0 : -side * .050f * (t - .62f) / .38f; float u = (round < 0 ? round + Tau : round) / Tau, v = Math.Clamp((Collar(u * Tau, l) - y) / (Collar(u * Tau, l) - B.Belt + .02f), 0, 1); return Upper(u, v) with { Y = y } + V(x, 0, over ? -.006f : -.002f) * (t > .4f ? 1 : t / .4f); }
            flesh.Sheet(Few(44, fine, 10), Few(6, fine, 3), false, (u, v) => { var at = Edge(u); var way = Vector3.Normalize(Edge(Min(1, u + .012f)) - Edge(Max(0, u - .012f))); var from = V(0, at.Y, .035f); var out_ = Vector3.Normalize(at - from + V(0, .02f, 0)); var across = Vector3.Normalize(Vector3.Cross(way, out_)) * side; float w = (v - .5f) * 2; return at - across * ((w + .55f) * .021f) + out_ * (.0085f - .0060f * w * w); }, (u, v) => body.At(Edge(u), .035f).Hold, (u, v) => Paint(Edge(u), .8f, Smooth(.12f, 0, Min(v, 1 - v))), new(.75f, .05f), s == 0);
        }
        // ---- Below the belt: narrow at the knees and wide where it lies on the ground.
        float Long() => .985f - .030f * l; Vector3 Lower(float u, float v)
        {
            float round = u * Tau, t = v * Long(); var middle = V(0, B.Belt - t * B.HemPiece * 3, .045f); float r = 1.02f - inside * 2.4f + (.016f + .125f * v * v) * Folds(round, v, l) + .10f * Smooth(.80f, 1, v); var p = middle + B.Out(round, t) * r; p.Y = Max(p.Y, .014f + .012f * At(p * 9)); return p;
        }
        flesh.Sheet(Few(132, fine, 20), Few(38, fine, 8), true, Lower, (u, v) => v < .05f ? new(S.Pelvis, 1 - v / .05f * .5f, OnHem(u * Tau, 0).A, .5f * v / .05f) : OnHem(u * Tau, v * Long()), (u, v) => Paint(Lower(u, v), .50f + .50f * Smooth(-.5f, .6f, Folds(u * Tau, v, l)), Smooth(.93f, 1, v)), new(1.6f, 1.25f), true);
        // ---- Two wide sleeves that end in the middle of the forearm.
        for (int s = 0; s < 2; s++)
        {
            int side = s; float cuff = .38f - .03f * l; Vector3 a = B.Shoulder + V(-.050f, .008f, .002f), b = B.Elbow, w = B.Wrist; float one = Vector3.Distance(a, b), two = Vector3.Distance(b, w) * cuff, whole = one + two, e = one / whole;
            (Vector3 At, float Fore) Axis(float v) { float d = v * whole; return d < one ? (Vector3.Lerp(a, b, d / one), 0) : (Vector3.Lerp(b, w, (d - one) / Vector3.Distance(b, w)), (d - one) / Vector3.Distance(b, w)); }
            float Deep(float v) => (.215f + .035f * Sin(v * 21 + 2) * Smooth(e, 1, v) - .012f * l) * Smooth(e - .20f, e + .10f, v);
            (Vector3 P, float Down, float Hang) Bag(float u, float v)
            {
                var (at, _) = Axis(v); var (sin, cos) = SinCos(u * Tau); var along = Vector3.Normalize(Vector3.Lerp(b - a, w - b, Smooth(e - .12f, e + .12f, v))); var down = Vector3.Normalize(B.Hangs - along * Vector3.Dot(B.Hangs, along)); var off = Vector3.Cross(along, down); float r = float.Lerp(.074f, .056f, Smooth(0, .8f, v)) - inside * .7f, hang = Max(0, cos), deep = Pow(hang, .5f) * Deep(v);
                float fold = .009f * Sin(v * 15 + 3 * At(V(u * 3, v * 3, 1))) * Smooth(.1f, .5f, hang) + .005f * Folds(u * Tau, v, l) + .012f * Sin(v * 26 + deep * 14) * Smooth(.02f, .12f, deep); float thin = (1 - .42f * Smooth(.15f, .8f, hang) * Smooth(.2f, .6f, v)) * (1 - .30f * l); return (at + down * (cos * r + deep) + off * (sin * r * thin + fold * (sin >= 0 ? 1 : .7f)), deep, hang);
            }
            flesh.Sheet(Few(56, fine, 10), Few(44, fine, 8), true, (u, v) => Side(Bag(u, v).P, side), (u, v) =>
            {
                var (p, down, _) = Bag(u, v); var (_, fore) = Axis(v); float k = Math.Clamp(down / B.SleevePiece - .5f, 0, 2); int piece = Math.Min(1, (int)k); float g = k - piece, loose = Smooth(.012f, .080f, down), near = Math.Clamp(Smooth(-.05f, B.ByCuff, v < e ? (v - e) * whole / .335f : fore), 0, 1); int first = T.Sleeve + side * 2 * T.Pieces, other = first + T.Pieces;
                if (loose < .5f) { float arm = Smooth(e - .09f, e + .09f, v), body_ = Smooth(.16f, .0f, v); return body_ > .3f ? new(S.Chest, body_, S.Arm + side, 1 - body_) : new(S.Arm + side, (1 - arm) * (1 - loose), S.Fore + side, arm * (1 - loose), first, loose * (1 - near), other, loose * near); }
                return new(first + piece, (1 - near) * (1 - g), first + piece + 1, (1 - near) * g, other + piece, near * (1 - g), other + piece + 1, near * g);
            }, (u, v) => { var (p, _, hang) = Bag(u, v); return Paint(p with { Y = p.Y + .1f }, (.40f + .60f * Smooth(1, .96f, v)) * (.75f + .25f * Smooth(.8f, .2f, hang)), Smooth(.965f, 1, v)); }, new(.75f, whole * 1.25f), side == 1);
        }
    }

    /// <summary>A plain white sash, tied in front, where the living tie it behind.</summary>
    private static void Tied(Flesh flesh, float fine)
    {
        flesh.Sheet(Few(80, fine, 14), Few(12, fine, 4), true, (u, v) => { float round = u * Tau, w = v * 2 - 1; var o = B.Out(round, 0); return V(0, B.Belt + .012f + w * .040f + .004f * Sin(round * 2), .045f) + o * (1.055f - .05f * w * w) + Vector3.Normalize(o) * (.0028f * Sin(w * 9 + round * 3) + .002f * Sin(round * 21)); }, (_, _) => new(S.Pelvis, .55f, S.Loin, .45f), (u, v) => new(Smooth(.10f, 0, Min(v, 1 - v)), .85f, .02f, Cord), new(.8f, .09f), true);
        var knot = V(0, B.Belt + .010f, .045f) + B.Out(0, 0) * 1.12f; for (int k = 0; k < 2; k++) { int s = k == 0 ? -1 : 1; Strap(t => knot + V(s * .062f * Sin(t * PI), .024f * Sin(t * Tau) - .012f * Sin(t * PI), -.020f * Sin(t * PI)), .020f, _ => new(S.Pelvis, 1)); float l = .30f + .07f * k; Strap(t => knot + V(s * (.012f + .035f * t), -l * t, -.012f - .045f * t + .008f * Sin(t * 9)), .021f, t => OnHem(s * .12f, t * l / (3 * B.HemPiece))); }
        flesh.Sheet(Few(16, fine), Few(10, fine), true, (u, v) => { var (sin, cos) = SinCos(u * Tau); float r = Sin(Math.Clamp(v, .02f, .98f) * PI); return knot + V(cos * r * .019f, sin * r * .023f, -.010f + (v - .5f) * .030f); }, (_, _) => new(S.Pelvis, 1), (_, _) => new(0, .8f, 0, Cord), new(.1f, .05f));
        void Strap(Func<float, Vector3> on, float wide, Func<float, Hold> hold) => flesh.Sheet(Few(6, fine, 2), Few(20, fine, 5), false, (u, v) => { var at = on(v); var way = Vector3.Normalize(on(Min(1, v + .02f)) - on(Max(0, v - .02f))); var x = Vector3.Normalize(Vector3.Cross(way, Vector3.UnitZ)); float w = u * 2 - 1; return at + x * (w * wide) + V(0, 0, .004f * w * w); }, (_, v) => hold(v), (u, v) => new(Max(Smooth(.12f, 0, Min(u, 1 - u)), Smooth(.95f, 1, v)), .85f, .05f, Cord), new(.045f, .35f));
    }
}
