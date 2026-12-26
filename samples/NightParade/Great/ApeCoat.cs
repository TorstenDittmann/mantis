using System.Numerics;
using Mantis.Rendering;
using static System.MathF;
using static MantisProject.Great.ApeBones;
using static MantisProject.Great.Grain;

namespace MantisProject.Great;

/// <summary>
/// The coat of the giant ape: tufts of hair on bent cards, charcoal on the body and long and white as straw in the snow around head and shoulders,
/// so that from behind it looks like somebody in a rain cape. A tuft holds on to the bones where it grows, and the mane swings on locks of its own.
/// </summary>
internal static class ApeCoat
{
    private const int Kinds = 4;

    /// <summary>Four tufts side by side, with their roots at the top. Red varies the hairs, alpha cuts them out.</summary>
    public static Atlas Tufts()
    {
        const int Wide = 256, High = 1024; var pixels = new byte[Wide * Kinds * High * 4]; var much = new float[Wide * Kinds * High]; var tone = new float[much.Length];
        for (int kind = 0; kind < Kinds; kind++)
        {
            var random = new Random(kind * 31 + 5); int hairs = 84;
            for (int h = 0; h < hairs; h++)
            {
                // Hairs gather in two or three points, and some leave the tuft.
                float root = (h + random.NextSingle()) / hairs * .92f + .04f, point = (random.Next(3) + .5f) / 3 * .62f + .19f + (random.NextSingle() - .5f) * .10f, end = float.Lerp(root, point, .55f + .35f * random.NextSingle()), length = .42f + .58f * Sqrt(random.NextSingle()), wave = (random.NextSingle() - .5f) * .10f, phase = random.NextSingle() * Tau, dark = .35f + .65f * random.NextSingle(), thick = 1.35f + 1.35f * random.NextSingle();
                for (int y = 0; y < length * High; y++)
                {
                    float t = y / (length * High), x = (float.Lerp(root, end, t * t * (1.6f - .6f * t)) + wave * Sin(t * 5 + phase) * t) * Wide, r = thick * (1 - .80f * t * t) + .12f;
                    for (int i = (int)(x - r - 1); i <= x + r + 1; i++) { if (i < 1 || i >= Wide - 1) continue; float a = Math.Clamp(r - Abs(i + .5f - x) + .5f, 0, 1); int at = y * Wide * Kinds + kind * Wide + i; if (a > much[at]) { much[at] = a; tone[at] = dark * (.80f + .20f * Sqrt(Max(0, 1 - (i + .5f - x) * (i + .5f - x) / (r * r)))); } }
                }
            }
        }
        for (int i = 0; i < much.Length; i++) { pixels[i * 4] = pixels[i * 4 + 1] = pixels[i * 4 + 2] = (byte)(255 * (much[i] > 0 ? tone[i] : .55f)); pixels[i * 4 + 3] = (byte)(255 * much[i]); }
        return new(Wide * Kinds, High, pixels);
    }

    /// <summary>Bare skin on the breast, as an hourglass: 0 is bare and 1 is all hair.</summary>
    public static float Bare(Vector3 p)
    {
        if (p.Z > -.18f || p.Y < 1.30f) return 1; float x = Abs(p.X) + .05f * (At(p * 9) - .5f), y = p.Y - 1.60f; return Smooth(.135f, .205f, x + .55f * Max(0, -y - .06f) + .9f * Max(0, y - .13f));
    }

    /// <summary>Hair at the face stays with the skull or the jaw. Only what grows at the back follows the neck.</summary>
    private static Hold OnFace(Vector3 q, Hold hold) => q.Z > .05f ? hold : hold.Of(Jaw) > .4f ? new(Jaw, 1) : new(Skull, 1);

    /// <summary>Whether a place looks into the open mouth, where no hair grows.</summary>
    private static bool Hollow(Clay head, Vector3 p, Vector3 n)
    {
        var q = p - Head; if (Abs(q.X) > .115f || q.Z > .06f || q.Y is > -.10f or < -.30f) return false; for (int i = 1; i <= 7; i++) if (head.Distance(p + n * (.012f + .016f * i)) < 0) return true; return false;
    }

    private static float BodyLength(Vector3 p, int part)
    {
        if (part >= ApeBody.InLeg) return float.Lerp(.070f, .130f, Smooth(.20f, .85f, p.Y)) + .03f * Smooth(.05f, .2f, p.Z) * Smooth(.5f, .9f, p.Y);
        if (part >= ApeBody.InArm) { float elbow = Smooth(.62f, 1.25f, p.Y) * Smooth(1.62f, 1.30f, p.Y); return .100f + .12f * elbow + .045f * Smooth(1.55f, 1.8f, p.Y); }
        return .120f + .055f * Smooth(1.3f, 1.8f, p.Y) * Smooth(-.1f, .1f, p.Z) + .04f * Smooth(1.45f, 1.2f, p.Y) * Smooth(0, -.2f, p.Z);
    }

    /// <summary>How far elbows, knees and the seat are worn from leaning on them.</summary>
    private static float Rubbed(Vector3 p)
    {
        var q = p with { X = Abs(p.X) }; return Math.Clamp(Smooth(.17f, .07f, Vector3.Distance(q, Elbow + new Vector3(.04f, 0, .07f))) + Smooth(.16f, .06f, Vector3.Distance(q, Knee + new Vector3(0, .02f, -.09f))), 0, 1);
    }

    /// <summary>0 charcoal, 1 white. It has gone grey over the back, as old males do.</summary>
    private static float BodyTone(Vector3 p, Vector3 n)
    {
        float saddle = Smooth(1.05f, 1.35f, p.Y) * Smooth(1.95f, 1.6f, p.Y) * Smooth(-.02f, .16f, p.Z) * Smooth(.42f, .26f, Abs(p.X)); return Math.Clamp(.01f + .30f * saddle + .10f * (Cloud(p * 5) - .5f), 0, 1);
    }

    /// <param name="resting">Takes places on top of the mane where a leaf stays, with the way out of the hair.</param>
    public const int Regions = 7;

    public static Flesh[] Grow(Clay head, Hide face, Clay body, Hide trunk, float fine, List<(Vector3 At, Vector3 Out, Vector3 Way, Hold Hold, float Dice)> resting)
    {
        var regions = Enumerable.Range(0, Regions).Select(_ => new Flesh()).ToArray(); var cards = new List<(Vector3[] Points, Vector3 Side, float Width, Vector4 Color, Hold Root, Hold Tip, int Kind, bool Flat)>();
        float keep = 1 / (fine * fine), thick = fine > 3 ? .15f : fine > 1.5f ? .42f : 1, more = fine > 3 ? 2.6f : fine > 1.5f ? 1.75f : 1; // Fewer hairs are wider, and the pale mane, which one knows it by, keeps more of its own.
        int steps = fine > 3 ? 2 : fine > 1.5f ? 3 : 5;

        void Card(Vector3 p, Vector3 n, Vector3 lie, float lift, float length, float width, float tone, int part, float dice, Hold root, Hold tip, float fall, int pieces, float open, (Vector3 At, Vector3 Way)? tied = null, bool flat = true)
        {
            lie -= n * Vector3.Dot(lie, n); lie = lie.LengthSquared() < 1e-6f ? Vector3.Normalize(Vector3.Cross(n, Vector3.UnitX)) : Vector3.Normalize(lie);
            // Neighbours lean the same way, which gathers the hair into locks.
            var cell = p * 13; var stray = new Vector3(At(cell) - .5f, At(cell + new Vector3(9, 0, 0)) - .5f, At(cell + new Vector3(0, 9, 0)) - .5f) * 1.3f + new Vector3(dice - .5f, dice * 7 % 1 - .5f, dice * 31 % 1 - .5f) * .55f;
            var points = new Vector3[pieces + 1]; var at = p - n * .006f; var side = Vector3.Normalize(Vector3.Cross(lie, n));
            for (int k = 0; k <= pieces; k++) { points[k] = at; float t = k / (float)pieces; var way = lie * (1 - fall * t) + n * lift * (1 - .75f * t) + stray * (.22f + .35f * t) + new Vector3(0, -fall * t * 1.1f, 0); at += Vector3.Normalize(way) * length / pieces; }
            // A cord gathers the hair that comes near it.
            if (tied is { } cord) for (int k = 1; k <= pieces; k++) { var d = points[k] - cord.At; float along = Vector3.Dot(d, cord.Way); var off = d - cord.Way * along; float r = off.Length(), pull = Smooth(.17f, .09f, r) * (Hill(along, .085f) + .35f * Smooth(0, .1f, along) * Smooth(.3f, .1f, along)); points[k] -= off * Math.Min(1, pull) * (1 - Math.Min(1, .024f / Max(r, .001f))); }
            lock (cards) cards.Add((points, side, width * more, new(.1f + .9f * Math.Clamp(tone, 0, 1), dice, part + .02f + .88f * Math.Clamp(open, 0, 1), 0), root, tip, (int)(dice * 977) % Kinds, flat));
        }

        // ---- The body
        int count = (int)(22500 * keep); var spots = trunk.Scatter(count).ToArray();
        Backstage.ForEach(spots, spot =>
        {
            var (p, n, dice) = spot; var (hold, flow) = body.At(p, .035f); int part = hold.A is >= Arm and < Thigh ? ApeBody.InArm + hold.A % 2 : hold.A is >= Thigh and < Thumb ? ApeBody.InLeg + hold.A % 2 : p.Y > 1.42f ? ApeBody.InChest : ApeBody.InBelly;
            flow += new Vector3(At(p * 5) - .5f, .4f * (At(p * 5 + new Vector3(3, 8, 1)) - .5f), At(p * 5 + new Vector3(8, 2, 5)) - .5f) * 1.5f;
            // The bone with the largest share decides.
            float best = hold.a; foreach (var (b, w) in ((int, float)[])[(hold.B, hold.b), (hold.C, hold.c), (hold.D, hold.d)]) if (w > best) { best = w; part = b is >= Arm and < Thigh ? ApeBody.InArm + b % 2 : b is >= Thigh and < Thumb ? ApeBody.InLeg + b % 2 : p.Y > 1.42f ? ApeBody.InChest : ApeBody.InBelly; }
            if (p.Y < .19f || Bare(p) < dice * .9f + .05f) return; if (part >= ApeBody.InArm && part < ApeBody.InLeg && Vector3.Dot(Side(p, p.X < 0 ? 0 : 1) - Wrist, Along) > .01f) return;
            float rub = Rubbed(p); if (rub > .25f + .8f * (dice * 29 % 1)) return; float length = BodyLength(p, part) * (.50f + 1.0f * Smooth(.25f, .75f, Cloud(p * 4.2f))) * (1 - .55f * rub) * (.60f + .75f * (dice * 13 % 1)) * (.45f + .55f * Smooth(.2f, 1, Bare(p))); Card(p, n, flow, .46f, length, .029f + .215f * length, BodyTone(p, n), part, dice, hold, hold, .25f, Math.Max(2, steps - 2), ApeBody.Light(body, p, n, .10f));
        });

        // ---- Short hair on the skull, the brow tufts and the beard
        foreach (var (p, n, dice) in face.Scatter((int)(9000 * thick), 191))
        {
            var q = p - Head; float hairy = ApeFace.Hairy(q); if (hairy < .25f + .5f * dice || q.Y < -.20f && q.Z < -.05f && n.Y > .1f || ApeBody.Inside(q, n) || Hollow(head, p, n)) continue; float x = Abs(q.X); var hold = OnFace(q, head.At(p, .02f).Hold); float s = q.X < 0 ? -1 : 1;
            float crown = Smooth(.02f, .12f, q.Y), chin = Smooth(-.20f, -.24f, q.Y) * Smooth(.02f, -.08f, q.Z);
            var flow = Vector3.Normalize(new Vector3(s * (.25f + .9f * (1 - crown)), .35f * crown - .55f * (1 - crown) - 1.2f * chin, 1 - .8f * chin)); float edge = Smooth(.3f, 1, hairy), length = float.Lerp(.030f, .085f + .06f * (1 - crown) + .10f * chin, edge) * (.75f + .5f * (dice * 13 % 1));
            Card(p, n, flow, .55f, length, .016f + .13f * length, .55f + .38f * edge + .2f * (At(p * 12) - .5f), ApeBody.InHead, dice, hold, hold, .30f + .3f * chin, Math.Max(2, steps - 2), .8f);
        }

        // ---- Down on the skin itself, shorter and thinner the further it grows into the face
        foreach (var (p, n, dice) in face.Scatter((int)(fine > 1.5f ? 0 : 22000), 419))
        {
            var q = p - Head; if (q.Z > .03f || ApeBody.Inside(q, n) || Hollow(head, p, n)) continue; float x = Abs(q.X), far = ApeFace.Down(q); if (far < .06f + .94f * dice || far > .985f && ApeFace.Hairy(q) > .8f) continue;
            // It lies away from the nose, and down along the cheeks.
            float s = q.X < 0 ? -1 : 1; var flow = Vector3.Normalize(new Vector3(s * (.35f + 2.2f * x), Smooth(.05f, .12f, q.Y) - 1.1f * Smooth(.04f, -.08f, q.Y), .75f)); float length = float.Lerp(.007f, .046f, far * far) * (.7f + .6f * (dice * 13 % 1)); var hold = head.At(p, .02f).Hold;
            Card(p + n * .004f, n, flow, .30f, length, .0050f + .17f * length, float.Lerp(.05f, .72f, Smooth(.35f, .95f, far)) + .16f * (At(p * 30) - .5f), ApeBody.InHead, dice * 7 % 1, OnFace(q, hold), OnFace(q, hold), .12f, 1, .95f);
        }

        // ---- The mane: from behind the cheeks over the crown, and from neck and shoulders down
        var mane = new List<(Vector3 P, Vector3 N, float Dice, bool OnHead)>();
        foreach (var (p, n, dice) in face.Scatter((int)(7600 * thick), 733)) { var q = p - Head; if (ApeBody.Inside(q, n) || Hollow(head, p, n)) continue; float ring = Smooth(-.070f, -.010f, q.Z + .09f * Smooth(.05f, .16f, q.Y)) * (.45f + .55f * Smooth(.16f, .02f, q.Z)); if (q.Y > -.17f && ring > dice) mane.Add((p, n, dice, true)); }
        foreach (var (p, n, dice) in trunk.Scatter((int)(21000 * thick), 377))
        {
            // A cape over neck and shoulders, longer behind.
            float edge = 1.69f - .11f * Smooth(.0f, .2f, p.Z) + .30f * Smooth(.26f, .52f, Abs(p.X)) + .16f * Smooth(-.12f, -.34f, p.Z) + .05f * (At(p * 8) - .5f); if (p.Y < edge || Abs(p.X) > .52f || head.Distance(p) < .01f || p.Y > Head.Y - .24f && p.Z < Head.Z + .06f) continue; mane.Add((p, n, dice, false));
        }
        foreach (var (p, n, dice, onHead) in mane)
        {
            var from = p - Top; float a = Atan2(p.X, p.Z - Top.Z - .02f), back = Smooth(2.4f, .6f, Abs(a)); var way = new Vector3(Sin(a) * .75f, -1, Cos(a) * .75f); float s = p.X < 0 ? -1 : 1;
            if (onHead) { var q = p - Head; float up = Smooth(-.02f, .15f, q.Y); way = Vector3.Normalize(new Vector3(q.X * 3.2f, .30f * up - .62f * (1 - up), 1.35f)); }
            float length = (onHead ? float.Lerp(.24f, .34f, dice * 17 % 1) : float.Lerp(.30f, .56f, back)) * (.70f + .45f * (dice * 13 % 1)); var root = onHead ? OnFace(p - Head, head.At(p, .03f).Hold) : body.At(p, .05f).Hold;
            // The two nearest locks carry the tip.
            float place = Math.Clamp(a / 2.55f, -1, 1) * ((ManeChains - 1) / 2f) + (ManeChains - 1) / 2f; int l = Math.Min((int)place, ManeChains - 2); float mix = place - l; var tip = onHead ? new Hold(Skull, .82f - .30f * Smooth(.02f, .12f, p.Z - Head.Z), Chest, .18f + .10f * Smooth(.02f, .12f, p.Z - Head.Z), Mane + l * 2, .20f * Smooth(.02f, .12f, p.Z - Head.Z) * (1 - mix), Mane + l * 2 + 2, .20f * Smooth(.02f, .12f, p.Z - Head.Z) * mix) : new Hold(Mane + l * 2 + 1, 1 - mix, Mane + l * 2 + 3, mix);
            float shoulder = onHead ? 0 : Smooth(.20f, .36f, Abs(p.X)); Card(p, n, way, onHead ? .60f : .42f - .30f * shoulder, length, .040f + .055f * length, .80f - .30f * Smooth(.45f, .75f, Cloud(p * 6)) + .15f * (dice * 5 % 1) - (onHead ? 0 : .10f), onHead ? ApeBody.InHead : ApeBody.InChest, dice, root, tip, onHead ? .55f : .45f + .45f * shoulder, Math.Min(steps, 4), .45f + .55f * Cloud(p * 11), onHead ? null : ApeFinds.Tied(mix < .5f ? l : l + 1), fine > 1.5f || dice * 41 % 1 < .5f);
        }

        // The furthest cards of the mane are the ones that catch leaves.
        foreach (var c in cards.Where(c => c.Points.Length > Math.Min(steps, 4) && c.Color.Y * 613 % 1 < .02f).OrderByDescending(c => c.Color.Y * 331 % 1).Take(46)) { int k = c.Points.Length * 3 / 5; var way = Vector3.Normalize(c.Points[k] - c.Points[k - 1]); var up = Vector3.Normalize(Vector3.Cross(c.Side, way)); resting.Add((c.Points[k] + up * .012f, up, way, Mix(c.Root, c.Tip, .5f), c.Color.Y)); }

        // ---- One mesh of all cards. The long ones of the mane are bent across, so that they never vanish edge on.
        foreach (var (points, side0, width, color, root, tip, kind, flat) in cards.OrderBy(c => c.Color.Y))
        {
            var flesh = regions[(int)color.Z]; int first = flesh.Vertices.Count, n = points.Length - 1; var side = side0; float left = kind / (float)Kinds + .004f, right = (kind + 1) / (float)Kinds - .004f; if (color.Y * 53 % 1 > .5f) (left, right) = (right, left);
            for (int k = 0; k <= n; k++)
            {
                var way = Vector3.Normalize(points[Math.Min(k + 1, n)] - points[Math.Max(k - 1, 0)]); side = Vector3.Normalize(side - way * Vector3.Dot(side, way)); var up = Vector3.Cross(side, way); float t = k / (float)n, half = width * .5f * (.34f + 1.5f * t - 1.05f * t * t); var hold = Mix(root, tip, Smooth(.12f, .85f, t));
                for (int c = -1; c <= 1; c += flat ? 2 : 1) flesh.Put(new(points[k] + side * c * half - up * (c * c * half * .38f), Vector3.Normalize(up + side * c * .55f), color with { W = t }, new(float.Lerp(left, right, c * .5f + .5f), t)), hold);
                if (k == 0) continue; int across = flat ? 2 : 3; for (int c = 0; c < across - 1; c++) { uint a = (uint)(first + (k - 1) * across + c), b = a + 1, d = a + (uint)across, e = d + 1; flesh.Indices.AddRange([a, b, e, a, e, d]); }
            }
        }
        return regions;
    }

    private static Hold Mix(in Hold a, in Hold b, float t)
    {
        if (t <= 0 || a == b) return a; Span<(int Bone, float W)> all = [(a.A, a.a * (1 - t)), (a.B, a.b * (1 - t)), (a.C, a.c * (1 - t)), (a.D, a.d * (1 - t)), (b.A, b.a * t), (b.B, b.b * t), (b.C, b.c * t), (b.D, b.d * t)];
        for (int i = 0; i < 8; i++) for (int j = i + 1; j < 8; j++) if (all[j].Bone == all[i].Bone) { all[i].W += all[j].W; all[j] = (-1, 0); }
        all.Sort((x, y) => y.W.CompareTo(x.W)); return new(all[0].Bone, all[0].W, all[1].Bone, all[1].W, all[2].Bone, all[2].W, all[3].Bone, all[3].W);
    }
}
