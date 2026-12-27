using System.Numerics;
using static System.MathF;
using static MantisProject.Great.ApeBones;
using static MantisProject.Great.Grain;
using S = MantisProject.Great.SatoriBones;
using B = MantisProject.Great.TenguBones;

namespace MantisProject.Great;

/// <summary>The habit of the abbot: the brown of the other monks, patched for longer than any of them has lived, a pale one below, and a sash of old gold over the left shoulder. It is cut as the robes of Sarugami are, and its colors mean the same, see <see cref="SaruRobe"/>.</summary>
internal static class TenguRobe
{
    public const int Layers = 3;
    private static readonly int[] Cloths = [5, 4, 3];
    private static float Folds(float round, float t, int layer) => Sin(round * 6 + 2.6f * At(new Vector3(Cos(round) * 1.6f, t * 1.1f, Sin(round) * 1.6f + 3))) * .75f + Sin(round * 11 + 2.5f * At(new Vector3(Cos(round) * 2, t * 2, Sin(round) * 2 + 7 + layer * .10f))) * .25f;
    /// <summary>Lay a net flat: how far it is from one column to the next and from one row to the next, in metres of the finished god. Moths have been at it here and there, most of all in what is old.</summary>
    private static void Flatten(Flesh flesh, int first, int columns, int rows, int layer)
    {
        int wide = columns + 1; Vector3 P(int r, int c) => flesh.Vertices[first + r * wide + c].Position; var x = new float[wide]; var y = new float[rows + 1]; for (int c = 1; c <= columns; c++) { float sum = 0; for (int r = 0; r <= rows; r++) sum += Vector3.Distance(P(r, c), P(r, c - 1)); x[c] = x[c - 1] + sum / (rows + 1); } for (int r = 1; r <= rows; r++) { float sum = 0; for (int c = 0; c <= columns; c++) sum += Vector3.Distance(P(r, c), P(r - 1, c)); y[r] = y[r - 1] + sum / wide; }
        for (int r = 0; r <= rows; r++) for (int c = 0; c <= columns; c++) { int i = first + r * wide + c; var v = flesh.Vertices[i]; var p = v.Position; float moth = Smooth(.70f - .05f * layer, .84f - .05f * layer, Cloud(new Vector3(MathF.Abs(p.X) * .6f + p.X, p.Y, p.Z) * 7 + new Vector3(layer * 5.3f, 0, 2))); flesh.Vertices[i] = v with { UV = new Vector2(x[c], y[r]) * B.Size, Color = v.Color with { Z = Max(v.Color.Z, moth) } }; }
    }

    /// <summary>Which chains hold a point of the hem and how much: round it from 0 to a whole turn, and down it from 0 to 1.</summary>
    private static Hold OnHem(float round, float t)
    {
        float at = round / Tau * B.HemChains - .5f; int a = (int)Floor(at); float f = Smooth(0, 1, at - a); int one = B.Hem + (a + B.HemChains) % B.HemChains * B.Pieces, two = B.Hem + (a + 1) % B.HemChains * B.Pieces; float d = Math.Clamp(t * 3 - .5f, 0, 2); int k = Math.Min(1, (int)d); float g = d - k;
        return new(one + k, (1 - f) * (1 - g), one + k + 1, (1 - f) * g, two + k, f * (1 - g), two + k + 1, f * g);
    }

    /// <summary>How high the collar of a robe stands, all the way round.</summary>
    private static float Collar(float round, int l) { float a = Abs(round > PI ? round - Tau : round); return 1.352f - .012f * l * Smooth(.8f, 1.4f, a) + .010f * Smooth(1.6f, PI, a) - (.265f - .030f * l) * Smooth(1.05f, .0f, a) - .030f * Hill(a - 1.45f, .35f); }

    /// <summary>What lies on the skin: the oldest cloth of all, wound tightly round trunk, shoulders and legs. It moves with the skin itself, so nothing bare looks out where the wide robes open.</summary>
    public static void Wind(Flesh flesh, Clay body, Hide skin)
    {
        // How far inside the cloth a point is, in metres of the body.
        float Inside(Vector3 p)
        {
            float x = Abs(p.X), round = Atan2(p.X, .058f - p.Z), neck = Collar(round, 2) - .012f - p.Y; if (x > .13f) neck = Max(neck, x - .13f);
            var q = p with { X = x }; var w = B.Wrist - B.Elbow; float cuff = (.62f - Vector3.Dot(q - B.Elbow, w) / w.LengthSquared()) * w.Length(); if (p.Y > B.Belt && x < B.Shoulder.X) cuff = 1; float leg = x < .22f ? p.Y - .235f - .02f * Sin(p.Z * 40) : 1; return Min(Min(neck, cuff), leg);
        }
        int first = flesh.Vertices.Count; var at = skin.At.Select((p, i) => p + skin.Normal[i] * (.012f + .0007f * Sin(p.Y * 120 + p.X * 35 + 7 * At(p * 7)) + .003f * At(p * 23))).ToArray(); var there = skin.At.Select(Inside).ToArray();
        var faces = new List<uint>(); for (int i = 0; i < skin.Faces.Length; i += 3) if (there[skin.Faces[i]] > 0 && there[skin.Faces[i + 1]] > 0 && there[skin.Faces[i + 2]] > 0) faces.AddRange([skin.Faces[i], skin.Faces[i + 1], skin.Faces[i + 2]]);
        flesh.Add(new Hide(at, skin.Normal, [.. faces]), p => body.At(p, .018f).Hold, (p, n) => new(.55f, .60f + .05f * Sin(p.Y * 120 + p.X * 35 + 7 * At(p * 7)), Smooth(.045f, .004f, Inside(p - n * .011f)), 1), (p, n) => new Vector2(p.X + p.Z, p.Y) * B.Size);
    }

    public static void Sew(Flesh flesh, Clay body, float fine)
    {
        int Few(int n) => Math.Max(4, (int)(n / (1.7f * fine)));
        for (int layer = 0; layer < Layers; layer++)
        {
            int l = layer; float tone = (Cloths[l] + .5f) / 10, inside = .0125f * l;
            // ---- Above the belt: from the collar down. In front it crosses, the left side over the right one, and each robe shows a finger's breadth more of its collar.
            float Top(float round) => Collar(round, l);
            Vector3 Upper(float u, float v)
            {
                float round = u * Tau, top = Top(round), y = float.Lerp(top, B.Belt, v), h = (y - B.Belt) / (1.315f - B.Belt); var (sin, cos) = SinCos(round); float wide = float.Lerp(.138f, .200f, Smooth(0, .62f, h)) * (1 - .60f * Smooth(.74f, 1.12f, h)), deep = float.Lerp(.119f, .134f, Smooth(0, .5f, h)) * (1 - .32f * Smooth(.70f, 1.12f, h));
                float fold = .0045f * Folds(round, v, l) * (1 - .6f * h) + .010f * Hill(v - .90f, .14f) * (1 + .6f * Sin(round * 17)); float z = .058f - .050f * Smooth(.2f, 1, h); float cross = cos > 0 ? .006f * Sign(sin) * Smooth(.4f, .1f, Abs(sin)) : 0; return new(sin * (wide - inside + fold), y, z - cos * (deep - inside + fold + cross));
            }
            int upper = flesh.Sheet(Few(72), Few(26), true, Upper, (u, v) => { var p = Upper(u, v); return body.At(p, .035f).Hold; }, (u, v) => new(tone, .45f + .55f * Smooth(0, .06f, v) * Smooth(1, .85f, v), Smooth(.10f, .0f, v) * .55f, 1), new(1.15f, .42f), true); Flatten(flesh, upper, Few(72), Few(26), l);
            // ---- Below it: a long skirt. What is older hangs lower.
            // It ends in long rags, no two of them alike.
            float Length(float round) { float n = round * 11 / Tau + .37f * l, at = n - Floor(n); return .735f + .012f * l + .115f * (1 - Abs(at * 2 - 1)) * (.35f + .65f * At(new Vector3(Floor(n) * 3.7f, l * 5.1f, 2)) * 1.4f); }
            Vector3 Lower(float u, float v)
            {
                float round = u * Tau, t = v * Length(round); var middle = new Vector3(0, B.Belt - t * B.HemPiece * 3, .058f); var o = B.Out(round, t); float r = 1 - inside * 2.2f + (.020f + .170f * v) * .62f * Folds(round, v, l); return middle + o * r;
            }
            int lower = flesh.Sheet(Few(120), Few(30), true, Lower, (u, v) => v < .06f ? new(S.Pelvis, 1 - v / .06f * .5f, OnHem(u * Tau, 0).A, .5f * v / .06f) : OnHem(u * Tau, v * Length(u * Tau)), (u, v) => new(tone, .55f + .45f * Smooth(-.5f, .6f, Folds(u * Tau, v, l)), Smooth(.90f, 1, v), 1), new(1.75f, .86f), true); Flatten(flesh, lower, Few(120), Few(30), l);
            // ---- Two sleeves that hang from the forearms like bags. Inside each lies the next, and it looks out by two fingers.
            for (int s = 0; s < 2; s++)
            {
                int side = s; float cuff = .86f + .035f * l, bag = .250f - .006f * l; Vector3 a = B.Shoulder + new Vector3(-.050f, .010f, .004f), b = B.Elbow, w = B.Wrist; float one = Vector3.Distance(a, b), two = Vector3.Distance(b, w) * cuff, whole = one + two, e = one / whole;
                (Vector3 At, float Fore) Axis(float v) { float d = v * whole; return d < one ? (Vector3.Lerp(a, b, d / one), 0) : (Vector3.Lerp(b, w, (d - one) / Vector3.Distance(b, w)), (d - one) / Vector3.Distance(b, w)); }
                // As on Sarugami: the bag begins behind the elbow, and its folds run together at the elbow and at the wrist.
                float Deep(float v) => bag * 1.12f * Smooth(e - .05f, e + .30f, v) * (1 - .12f * Smooth(.90f, 1, v));
                float Rib(float hang, float deep, float v)
                {
                    float d = deep + .03f, from = Atan2(d, (v - e) * whole + .02f), to = Atan2(d, (1 - v) * whole + .06f); return (.50f * Sin(from * 11 + side + 1) + .30f * Sin(to * 13) * Smooth(.6f, .9f, v) + .28f * Sin(from * 23 + 2 * v)) * Smooth(.05f, .45f, hang) * Smooth(e - .1f, e + .06f, v);
                }
                (Vector3 P, float Down) Bag(float u, float v)
                {
                    var (at, _) = Axis(v); var (sin, cos) = SinCos(u * Tau); var along = Vector3.Normalize(v * whole < one ? b - a : w - b); var down = Vector3.Normalize(B.Hangs - along * Vector3.Dot(B.Hangs, along)); var off = Vector3.Cross(along, down); float r = float.Lerp(.097f, .060f, Smooth(0, .85f, v)) - inside * .75f; float hang = Max(0, cos), deep = Pow(hang, .55f) * Deep(v);
                    float fold = .010f * Sin(v * 17 + 3 * At(new Vector3(u * 3, v * 3, 1))) * Smooth(.1f, .4f, hang) + .009f * Sin(v * 31 + u * 9 + 4 * At(new Vector3(u * 2, v * 6, 1))) * Smooth(0, .1f, v) * Smooth(.75f, .45f, v) + .006f * Folds(u * Tau, v, l); fold += .032f * Rib(hang, deep, v); float thin = 1 - .72f * Smooth(.15f, .8f, hang) * Smooth(.3f, .6f, v);
                    return (at + down * (cos * r + deep) + off * (sin * r * thin + fold), deep);
                }
                int bagged = flesh.Sheet(Few(56), Few(48), true, (u, v) => Side(Bag(u, v).P, side), (u, v) =>
                {
                    var (p, down) = Bag(u, v); var (_, fore) = Axis(v); float k = Math.Clamp(down / B.SleevePiece - .5f, 0, 2); int piece = Math.Min(1, (int)k); float g = k - piece, loose = Smooth(.010f, .060f, down) * Smooth(e - .05f, e + .03f, v), near = Smooth(B.ByElbow, B.ByCuff, fore); int first = B.Sleeve + side * 2 * B.Pieces, other = first + B.Pieces;
                    if (loose < .5f) { float arm = Smooth(e - .09f, e + .09f, v); return new(S.Arm + side, (1 - arm) * (1 - loose), S.Fore + side, arm * (1 - loose), first, loose * (1 - near), other, loose * near); }
                    return new(first + piece, (1 - near) * (1 - g), first + piece + 1, (1 - near) * g, other + piece, near * (1 - g), other + piece + 1, near * g);
                }, (u, v) => new(tone, (.40f + .60f * Smooth(1, .96f, v)) * (.66f + .34f * Smooth(-.55f, .45f, Rib(Max(0, Cos(u * Tau)), Bag(u, v).Down, v) * (Sin(u * Tau) >= 0 ? 1 : -1))), Max(Smooth(.955f, 1, v), 0), 1), new(.62f, whole), side == 1); Flatten(flesh, bagged, Few(56), Few(48), l);
            }
        }
        // ---- A red cord twice round the belly, and its two ends in front.
        for (int k = 0; k < 2; k++)
        {
            int turn = k; flesh.Sheet(Few(90), Few(8), true, (u, v) =>
            {
                Vector3 On(float t) => new Vector3(0, B.Belt + (turn - .5f) * .021f + .010f * Sin(t * Tau + 1 + turn), .058f) + B.Out(t * Tau, 0) * 1.09f;
                var at = On(u); var next = Vector3.Normalize(On(u + .002f) - at); var x = Vector3.Normalize(Vector3.Cross(next, Vector3.UnitY)); var y = Vector3.Cross(x, next); var (sin, cos) = SinCos(v * Tau); return at + (x * cos + y * sin) * (.0105f + .0012f * Sin(u * Tau * 46 + v * Tau));
            }, (_, _) => new(S.Pelvis, .55f, S.Loin, .45f), (u, v) => new(.65f, .85f, 0, 2), new(1.6f, .07f), true);
            float round = Tau - .16f + .10f * k, end = .52f + .13f * k; Vector3 Down(float t) { float d = t * end; var o = B.Out(round, d); return new Vector3(0, B.Belt - d, .058f) + o * (1.16f + .05f * Sin(d * 14 + turn)) + new Vector3(.012f * Sin(d * 11 + 2 * turn), 0, 0); }
            flesh.Sheet(Few(8), Few(40), true, (u, v) => { var (sin, cos) = SinCos(u * Tau); float r = v < .86f ? .0095f + .0012f * Sin(v * 190 + u * Tau) : .0095f + .016f * Smooth(.86f, .90f, v) * (1 - .3f * Smooth(.95f, 1, v)); return Down(v) + new Vector3(cos, 0, sin) * r; }, (u, v) => OnHem(round % Tau, v * end), (_, v) => new(.65f, .9f, 0, 2), new(.06f, end), true);
        }
        // ---- The sash, from the left shoulder to the right hip and up again behind.
        Vector3[] path = [new(-.098f, 1.372f, .020f), new(-.066f, 1.255f, -.142f), new(.030f, 1.100f, -.132f), new(.126f, 1.000f, -.070f), new(.166f, .965f, .060f), new(.108f, 1.040f, .178f), new(.010f, 1.180f, .200f), new(-.070f, 1.310f, .150f)];
        Vector3 Loop(float t) { t = t - Floor(t); float f = t * path.Length; int i = (int)f % path.Length; f -= Floor(f); Vector3 a = path[(i + path.Length - 1) % path.Length], b = path[i], c = path[(i + 1) % path.Length], d = path[(i + 2) % path.Length]; return .5f * (2 * b + (c - a) * f + (2 * a - 5 * b + 4 * c - d) * (f * f) + (3 * b - a - 3 * c + d) * (f * f * f)); }
        Vector3 Sash(float u, float v) { var at = Loop(u); var along = Vector3.Normalize(Loop(u + .004f) - Loop(u - .004f)); var middle = new Vector3(-.01f, at.Y, .045f); var out_ = at - middle + (at.Y > 1.30f ? new Vector3(0, .15f, 0) : default); out_ = Vector3.Normalize(out_ - along * Vector3.Dot(out_, along)); var across = Vector3.Cross(along, out_); float w = v * 2 - 1; return at + across * (w * .066f) + out_ * (.010f - .020f * w * w + .006f * Sin(w * 7 + 3 * At(new Vector3(u * 9, 0, 3))) + .004f * Sin(w * 15 + u * 20)); }
        int sash = flesh.Sheet(Few(110), Few(12), true, Sash, (u, v) => body.At(Sash(u, v), .035f).Hold, (u, v) => new(.35f, .55f + .45f * Smooth(0, .15f, Min(v, 1 - v)), Smooth(.06f, 0, Min(v, 1 - v)) * .5f, 1), new(1.2f, .13f)); Flatten(flesh, sash, Few(110), Few(12), 2);
    }
}
