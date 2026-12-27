using System.Numerics;
using static System.MathF;
using static MantisProject.Great.ApeBones;
using static MantisProject.Great.Grain;
using S = MantisProject.Great.SatoriBones;
using B = MantisProject.Great.SaruBones;

namespace MantisProject.Great;

/// <summary>
/// What people have sewn for Sarugami over three hundred years. It wears all of it, one over the other: the youngest is on top, and what lies on the skin is only threads.
/// Color of a vertex: x which robe (tenths), y how open to the light, z how near the edge (1 at the edge), w what it is: 1 cloth, 2 rope, 3 paper. The coordinates are metres, down the cloth first.
/// </summary>
internal static class SaruRobe
{
    public const int Layers = 3;
    private static float Folds(float round, float t, int layer) => Sin(round * 8 + 1.8f * At(new Vector3(Cos(round) * 1.4f, t * .8f, Sin(round) * 1.4f + 3 + layer * .2f)));
    /// <summary>How much is missing at the hem of a robe, in metres of the body: large torn points, and here and there a deep one.</summary>
    private static float Torn(float round, int layer) { float k = round / Tau * 19 + layer * .37f, f = Abs(k - Floor(k) - .5f) * 2; return .045f * f * f * (.5f + At(new Vector3(Floor(k) * 1.7f, layer * 3.1f, 1))); }
    /// <summary>Lay a net flat: how far it is from one column to the next and from one row to the next, in metres of the finished god.</summary>
    private static void Flatten(Flesh flesh, int first, int columns, int rows)
    {
        int wide = columns + 1; Vector3 P(int r, int c) => flesh.Vertices[first + r * wide + c].Position; var x = new float[wide]; var y = new float[rows + 1]; for (int c = 1; c <= columns; c++) { float sum = 0; for (int r = 0; r <= rows; r++) sum += Vector3.Distance(P(r, c), P(r, c - 1)); x[c] = x[c - 1] + sum / (rows + 1); } for (int r = 1; r <= rows; r++) { float sum = 0; for (int c = 0; c <= columns; c++) sum += Vector3.Distance(P(r, c), P(r - 1, c)); y[r] = y[r - 1] + sum / wide; }
        for (int r = 0; r <= rows; r++) for (int c = 0; c <= columns; c++) { int i = first + r * wide + c; flesh.Vertices[i] = flesh.Vertices[i] with { UV = new Vector2(y[r], x[c]) * B.Size }; }
    }

    /// <summary>How an edge ends: across lie the threads, and downward one comes from whole cloth (0) to nothing (1). White, so that it changes no color.</summary>
    public static Mantis.Rendering.Atlas Threads()
    {
        const int wide = 1024, high = 256; var pixels = new byte[wide * high * 4]; Array.Fill(pixels, (byte)255); var random = new Random(41); float bundle = .7f; int left = 0;
        for (int x = 0; x < wide; x++)
        {
            if (left-- <= 0) { left = random.Next(3, 15); bundle = .50f + .42f * random.NextSingle(); } float end = Math.Clamp(bundle + .14f * (random.NextSingle() - .5f), 0, .97f); bool gap = random.Next(5) == 0;
            for (int y = 0; y < high; y++) { float t = (y + .5f) / high; bool there = t < .30f || t < end && !(gap && t > .42f); pixels[(y * wide + x) * 4 + 3] = (byte)(there ? 255 : 0); }
        }
        return new(wide, high, pixels);
    }

    /// <summary>Which chains hold a point of the hem and how much: round it from 0 to a whole turn, and down it from 0 to 1.</summary>
    private static Hold OnHem(float round, float t)
    {
        float at = round / Tau * B.HemChains - .5f; int a = (int)Floor(at); float f = Smooth(0, 1, at - a); int one = B.Hem + (a + B.HemChains) % B.HemChains * B.Pieces, two = B.Hem + (a + 1) % B.HemChains * B.Pieces; float d = Math.Clamp(t * 3 - .5f, 0, 2); int k = Math.Min(1, (int)d); float g = d - k;
        return new(one + k, (1 - f) * (1 - g), one + k + 1, (1 - f) * g, two + k, f * (1 - g), two + k + 1, f * g);
    }

    /// <summary>How high the collar of a robe stands, all the way round.</summary>
    private static float Collar(float round, int l) { float a = Abs(round > PI ? round - Tau : round); return 1.400f - .012f * l * Smooth(.8f, 1.4f, a) + .010f * Smooth(1.6f, PI, a) - (.265f - .050f * l) * Smooth(1.05f, .0f, a) - .030f * Hill(a - 1.45f, .35f); }

    /// <summary>What lies on the skin: the oldest cloth of all, wound tightly round trunk, shoulders and legs. It moves with the skin itself, so nothing bare looks out where the wide robes open.</summary>
    public static void Wind(Flesh flesh, Clay body, Hide skin)
    {
        // How far inside the cloth a point is, in metres of the body.
        float Inside(Vector3 p)
        {
            float x = Abs(p.X), round = Atan2(p.X, .058f - p.Z), neck = Collar(round, 3) - .012f - p.Y; if (x > .15f) neck = Max(neck, x - .15f);
            var q = p with { X = x }; var w = B.Wrist - B.Elbow; float cuff = (.34f - Vector3.Dot(q - B.Elbow, w) / w.LengthSquared()) * w.Length(); if (p.Y > B.Belt && x < B.Shoulder.X) cuff = 1; float leg = x < .22f ? p.Y - .20f - .02f * Sin(p.Z * 40) : 1; return Min(Min(neck, cuff), leg);
        }
        int first = flesh.Vertices.Count; var at = skin.At.Select((p, i) => p + skin.Normal[i] * (.012f )).ToArray(); var there = skin.At.Select(Inside).ToArray();
        var faces = new List<uint>(); for (int i = 0; i < skin.Faces.Length; i += 3) if (there[skin.Faces[i]] > 0 && there[skin.Faces[i + 1]] > 0 && there[skin.Faces[i + 2]] > 0) faces.AddRange([skin.Faces[i], skin.Faces[i + 1], skin.Faces[i + 2]]);
        flesh.Add(new Hide(at, skin.Normal, [.. faces]), p => body.At(p, .018f).Hold, (p, n) => new(.25f, .60f, Smooth(.045f, .004f, Inside(p - n * .011f)), 1), (p, n) => new Vector2(p.Y, p.X + p.Z) * B.Size);
    }

    /// <param name="only">One of the robes, or -1 for all of them. The rope goes with the innermost one.</param>
    public static void Sew(Flesh flesh, Clay body, float fine, int only = -1)
    {
        int Few(int n) => Math.Max(4, (int)(n / fine));
        for (int layer = 0; layer < Layers; layer++)
        {
            if (only >= 0 && layer != only) continue; int l = layer; float tone = (l + .5f) / 10, inside = .020f * l;
            // ---- Above the belt: from the collar down. In front it crosses, the left side over the right one, and each robe shows a finger's breadth more of its collar.
            float Top(float round) => Collar(round, l);
            Vector3 Upper(float u, float v)
            {
                float round = u * Tau, top = Top(round), y = float.Lerp(top, B.Belt, v), h = (y - B.Belt) / (1.36f - B.Belt); var (sin, cos) = SinCos(round); float wide = float.Lerp(.166f, .232f, Smooth(0, .62f, h)) * (1 - .60f * Smooth(.74f, 1.12f, h)), deep = float.Lerp(.136f, .150f, Smooth(0, .5f, h)) * (1 - .32f * Smooth(.70f, 1.12f, h));
                float fold = .0045f * Folds(round, v, l) * (1 - .6f * h) + .010f * Hill(v - .90f, .14f) * (1 + .6f * Sin(round * 17)); float z = .058f - .050f * Smooth(.2f, 1, h); float cross = cos > 0 ? .006f * Sign(sin) * Smooth(.4f, .1f, Abs(sin)) : 0; return new(sin * (wide - inside + fold), y, z - cos * (deep - inside + fold + cross));
            }
            int upper = flesh.Sheet(Few(40), Few(11), true, Upper, (u, v) => { var p = Upper(u, v); return body.At(p, .035f).Hold; }, (u, v) => new(tone, .45f + .55f * Smooth(0, .06f, v) * Smooth(1, .85f, v), Smooth(.10f, .0f, v) * .55f, 1), new(1.15f, .42f), true); Flatten(flesh, upper, Few(40), Few(11));
            // ---- Below it: a long skirt. What is older hangs lower.
            float Length(float round) => .925f + .040f * l - Torn(round, l);
            Vector3 Lower(float u, float v)
            {
                float round = u * Tau, t = v * Length(round); var middle = new Vector3(0, B.Belt - t * B.HemPiece * 3, .058f); var o = B.Out(round, t); float r = 1 - inside * 2.2f + (.020f + .170f * v) * .62f * Folds(round, v, l); return middle + o * r;
            }
            int lower = flesh.Sheet(Few(96), Few(12), true, Lower, (u, v) => v < .06f ? new(S.Pelvis, 1 - v / .06f * .5f, OnHem(u * Tau, 0).A, .5f * v / .06f) : OnHem(u * Tau, v * Length(u * Tau)), (u, v) => new(tone, .55f + .45f * Smooth(-.5f, .6f, Folds(u * Tau, v, l)), Smooth(.90f, 1, v), 1), new(1.75f, .86f), true); Flatten(flesh, lower, Few(96), Few(12));
            // ---- Two sleeves that hang from the forearms like bags. Inside each lies the next, and it looks out by two fingers.
            for (int s = 0; s < 2; s++)
            {
                int side = s; float cuff = .64f + .055f * l, bag = .335f - .008f * l; Vector3 a = B.Shoulder, b = B.Elbow, w = B.Wrist; float one = Vector3.Distance(a, b), two = Vector3.Distance(b, w) * cuff, whole = one + two;
                (Vector3 At, float Fore) Axis(float v) { float d = v * whole; return d < one ? (Vector3.Lerp(a, b, d / one), 0) : (Vector3.Lerp(b, w, (d - one) / Vector3.Distance(b, w)), (d - one) / Vector3.Distance(b, w)); }
                // It begins behind the elbow, in one long bow: what hangs before it would stand out like a fin when the arm bends.
                float Deep(float v) => bag * 1.18f * Smooth(.56f, .90f, v) * (1 - .16f * Smooth(.90f, 1, v));
                float Rib(float hang, float deep, float v)
                {
                    float d = deep + .03f, from = Atan2(d, (v - one / whole) * whole + .02f), to = Atan2(d, (1 - v) * whole + .06f); return (.50f * Sin(from * 11 + side) + .30f * Sin(to * 13) * Smooth(.6f, .9f, v) + .28f * Sin(from * 23 + 2 * v)) * Smooth(.05f, .45f, hang) * Smooth(.20f, .50f, v);
                }
                (Vector3 P, float Down) Bag(float u, float v)
                {
                    var (at, _) = Axis(v); var (sin, cos) = SinCos(u * Tau); var along = Vector3.Normalize(v * whole < one ? b - a : w - b); var down = Vector3.Normalize(B.Hangs - along * Vector3.Dot(B.Hangs, along)); var off = Vector3.Cross(along, down); float r = float.Lerp(.104f, .070f, Smooth(0, .55f, v)) - inside * .75f; float hang = Max(0, cos), deep = Pow(hang, .55f) * Deep(v);
                    float fold = .010f * Sin(v * 17 + 3 * At(new Vector3(u * 3, v * 3, 1))) * Smooth(.1f, .4f, hang) + .009f * Sin(v * 31 + u * 9 + 4 * At(new Vector3(u * 2, v * 6, 1))) * Smooth(0, .1f, v) * Smooth(.75f, .45f, v) + .006f * Folds(u * Tau, v, l); // It is pulled at the elbow and at the wrist, and from there the folds run down into the bag like the ribs of a fan. Both sides lie in them.
                    fold += .040f * Rib(hang, deep, v);
                    float thin = 1 - .72f * Smooth(.15f, .8f, hang) * Smooth(.3f, .6f, v);
                    return (at + down * (cos * r + deep) + off * (sin * r * thin + fold), deep);
                }
                int bagged = flesh.Sheet(Few(28), Few(22), true, (u, v) => Side(Bag(u, v).P, side), (u, v) =>
                {
                    var (p, down) = Bag(u, v); var (_, fore) = Axis(v); float k = Math.Clamp(down / B.SleevePiece - .5f, 0, 2); int piece = Math.Min(1, (int)k); float g = k - piece, loose = Smooth(.010f, .060f, down) * Smooth(.56f, .64f, v), near = Smooth(B.ByElbow, B.ByCuff, fore); int first = B.Sleeve + side * 2 * B.Pieces, other = first + B.Pieces;
                    if (loose < .5f) { float arm = Smooth(.52f, .70f, v); return new(S.Arm + side, (1 - arm) * (1 - loose), S.Fore + side, arm * (1 - loose), first, loose * (1 - near), other, loose * near); }
                    return new(first + piece, (1 - near) * (1 - g), first + piece + 1, (1 - near) * g, other + piece, near * (1 - g), other + piece + 1, near * g);
                }, (u, v) => new(tone, (.40f + .60f * Smooth(1, .96f, v)) * (.66f + .34f * Smooth(-.55f, .45f, Rib(Max(0, Cos(u * Tau)), Bag(u, v).Down, v) * (Sin(u * Tau) >= 0 ? 1 : -1))), Max(Smooth(.90f, 1, v), 0), 1), new(.62f, whole), side == 1); Flatten(flesh, bagged, Few(28), Few(22));
            }
        }
        if (only is 0 or 1) return;
        // ---- A rope of straw round the belly instead of a belt, with a big knot in front, and paper in it.
        for (int k = 0; k < 3; k++)
        {
            int strand = k; flesh.Sheet(Few(72), Few(6), true, (u, v) =>
            {
                Vector3 On(float t) { float turn = strand * Tau / 3 + t * Tau * 7; var o = B.Out(t * Tau, 0) * 1.10f; var way = Vector3.Normalize(o); return new Vector3(0, B.Belt + .004f + .010f * Sin(t * Tau * 2 + 1), .058f) + o + way * (Cos(turn) * .028f) + new Vector3(0, Sin(turn) * .028f, 0); }
                var at = On(u); var next = Vector3.Normalize(On(u + .002f) - at); var x = Vector3.Normalize(Vector3.Cross(next, Vector3.UnitY)); var y = Vector3.Cross(x, next); var (sin, cos) = SinCos(v * Tau); return at + (x * cos + y * sin) * .034f;
            }, (_, _) => new(S.Pelvis, .55f, S.Loin, .45f), (u, v) => new(.1f, .75f, 0, 2), new(2.2f, .13f), true);
        }
        for (int i = 0; i < 6; i++)
        {
            float round = (i + .5f) / 6 * Tau + .2f; var from = new Vector3(0, B.Belt - .020f, .058f) + B.Out(round, 0) * 1.34f; var right = Vector3.Normalize(new Vector3(Cos(round), 0, Sin(round))); var out_ = Vector3.Normalize(B.Out(round, 0)); float half = .036f;
            // Paper that is cut and folded so that it falls in steps, as lightning does.
            for (int k = 0; k < 4; k++) { int step = k; float shift = (k % 2 - .5f) * .046f + (k - 1.5f) * .014f; flesh.Sheet(2, 3, false, (u, v) => from + right * (shift + (u * 2 - 1) * half) - Vector3.UnitY * (.060f * (step + v)) + out_ * (.004f * step + .006f * Sin(v * PI + step)), (_, v) => OnHem(round < 0 ? round + Tau : round % Tau, .06f + .070f * (step + v)), (_, _) => new(.1f, 1, 0, 3), new(.04f, .05f), true); }
        }
    }
}
