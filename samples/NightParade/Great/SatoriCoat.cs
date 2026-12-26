using System.Numerics;
using Mantis.Rendering;
using static System.MathF;
using static MantisProject.Great.ApeBones;
using static MantisProject.Great.Grain;
using B = MantisProject.Great.SatoriBones;

namespace MantisProject.Great;

/// <summary>A short white coat, worn thin where bones stand out, a ruff around the face, long brows and the few hairs of a beard.</summary>
internal static class SatoriCoat
{
    /// <summary>How thick the hair stands on the body: 1 on back and shoulders, less on breast and belly, little on elbows and knees.</summary>
    public static float Thick(Vector3 p)
    {
        float front = Smooth(.02f, -.05f, p.Z) * Smooth(.13f, .07f, Abs(p.X)) * Smooth(.86f, .96f, p.Y); var q = p with { X = Abs(p.X) }; float worn = Max(Smooth(.055f, .025f, Vector3.Distance(q, B.Elbow + new Vector3(0, 0, .02f))), Smooth(.060f, .028f, Vector3.Distance(q, B.Knee + new Vector3(0, 0, -.03f)))); return Math.Clamp((1 - .34f * front) * (1 - .75f * worn), 0, 1);
    }

    public static Flesh Grow(Clay head, Hide face, Clay body, Hide trunk, float fine)
    {
        var cards = new List<(Vector3[] Points, Vector3 Side, float Width, Vector4 Color, Hold Hold)>(); float few = fine > 3 ? .22f : fine > 1.5f ? .50f : 1, more = fine > 3 ? 5.0f : fine > 1.5f ? 3.2f : 1; int steps = fine > 1.5f ? 2 : 3;
        void Card(Vector3 p, Vector3 n, Vector3 lie, float lift, float length, float width, float tone, float dice, Hold hold, float fall, float open, int pieces = 0)
        {
            if (pieces == 0) pieces = steps; lie -= n * Vector3.Dot(lie, n); lie = lie.LengthSquared() < 1e-6f ? Vector3.Normalize(Vector3.Cross(n, Vector3.UnitX)) : Vector3.Normalize(lie);
            var cell = p * 34; var stray = new Vector3(At(cell) - .5f, At(cell + new Vector3(9, 0, 0)) - .5f, At(cell + new Vector3(0, 9, 0)) - .5f) * 1.1f + new Vector3(dice - .5f, dice * 7 % 1 - .5f, dice * 31 % 1 - .5f) * .6f;
            var points = new Vector3[pieces + 1]; var at = p - n * .002f; for (int k = 0; k <= pieces; k++) { points[k] = at; float t = k / (float)pieces; var way = lie * (1 - fall * t) + n * lift * (1 - .75f * t) + stray * (.20f + .35f * t) + new Vector3(0, -fall * t * 1.1f, 0); at += Vector3.Normalize(way) * length / pieces; }
            lock (cards) cards.Add((points, Vector3.Normalize(Vector3.Cross(lie, n)), width * more, new(.1f + .9f * Math.Clamp(tone, 0, 1), dice, 1.02f + .88f * Math.Clamp(open, 0, 1), 0), hold));
        }

        Backstage.ForEach(trunk.Scatter((int)(27000 * few)).ToArray(), spot =>
        {
            var (p, n, dice) = spot; float thick = Thick(p); if (p.Y < .125f || thick < dice * .95f || head.Distance(p) < .004f && p.Y > B.Top.Y + .07f || Vector3.Dot(Side(p, p.X < 0 ? 0 : 1) - B.Wrist, B.Along) > -.022f && Vector3.Distance(Side(p, p.X < 0 ? 0 : 1), B.Wrist) < .12f) return; var (hold, flow) = body.At(p, .014f);
            flow += new Vector3(At(p * 12) - .5f, .4f * (At(p * 12 + new Vector3(3, 8, 1)) - .5f), At(p * 12 + new Vector3(8, 2, 5)) - .5f) * 1.3f; float back = Smooth(1.05f, 1.30f, p.Y) * Smooth(-.03f, .07f, p.Z), length = (.042f + .034f * back + .012f * Smooth(.13f, .17f, Abs(p.X)) + .010f * Smooth(.8f, 1, p.Y) - .012f * Smooth(.35f, .15f, p.Y)) * (.55f + .9f * Smooth(.25f, .75f, Cloud(p * 11))) * (.65f + .7f * (dice * 13 % 1)) * (.45f + .55f * thick) * 1.50f;
            Card(p, n, flow, .42f, length, .0085f + .085f * length, (.80f - .28f * Smooth(.5f, .8f, Cloud(p * 8)) + .2f * (dice * 5 % 1)) * (.30f + .70f * Smooth(.16f, .52f, p.Y + .10f * (Cloud(p * 6 + new Vector3(4, 0, 0)) - .5f))), dice, hold, .22f, ApeBody.Light(body, p, n, .035f), 2);
        });
        // The ruff around the face, and short hair over the skull.
        foreach (var (p, n, dice) in face.Scatter((int)(13000 * few), 191))
        {
            var q = p - B.Head; float hairy = SatoriFace.Hairy(q), x = Abs(q.X), s = q.X < 0 ? -1 : 1; if (hairy < .15f + .7f * dice || (q - Side(B.EarAt + new Vector3(.004f, .006f, .002f), q.X < 0 ? 0 : 1)).Length() < .022f) continue; var hold = q.Y < -.05f && q.Z > .0f ? head.At(p, .012f).Hold : q.Y < -.040f && q.Z < 0 ? new Hold(B.Jaw, 1) : new Hold(B.Skull, .9f, B.Neck, .1f);
            float ruff = Hill(q.Z + .012f, .030f) * Smooth(.040f, .056f, x) * Smooth(.09f, .03f, q.Y), chin = Smooth(-.080f, -.095f, q.Y) * Smooth(-.01f, -.05f, q.Z), top = Smooth(.03f, .09f, q.Y); var flow = Vector3.Normalize(new Vector3(s * (.25f + 1.6f * ruff), .30f * top - .75f * (1 - top) - chin, 1.0f - .8f * chin));
            if ((new Vector2(q.Y - B.EarAt.Y - .012f, q.Z - .000f)).Length() < .046f && x > .045f && q.Z < .030f) ruff *= .15f; float length = (.016f + .012f * (1 - top) + .040f * ruff + .034f * chin) * (.6f + .8f * (dice * 13 % 1)); Card(p, n, flow, .45f + .5f * ruff, length, .0050f + .14f * length, .85f - .2f * Smooth(.5f, .8f, Cloud(q * 22)), dice, hold, .25f + .35f * chin, .85f);
        }
        if (fine > 3) return Mesh(cards);
        // Down on the cheeks and lips.
        foreach (var (p, n, dice) in face.Scatter((int)(fine > 1.5f ? 0 : 15000), 419))
        {
            var q = p - B.Head; float x = Abs(q.X); if (q.Z > .02f || SatoriFace.Hairy(q) > .9f || (new Vector2(x, q.Y) - new Vector2(.0315f, .009f)).Length() < .0165f || Abs(q.Y + .058f) < .006f && x < .032f || new Vector2(x, q.Y + .02f).Length() < .014f || dice > .10f + .8f * SatoriFace.Hairy(q) + .30f * Smooth(.02f, .05f, x)) continue;
            Card(p, n, new(q.X * 14, -.6f + 9 * Max(0, q.Y), .8f), .25f, .0045f + .010f * dice, .0014f + .0010f * dice, .75f, dice * 7 % 1, q.Y < -.058f ? new(B.Jaw, 1) : new(B.Skull, 1), .15f, 1, 1);
        }
        // Brows so long that they hang over the blind eyes, and a beard that one could count.
        for (int i = 0; i < 2 * (fine > 1.5f ? 26 : 60); i++)
        {
            float D(int k) { float v = At(new Vector3(i * 1.71f, k * 3.1f, 2.2f)) * 91.7f + i * .618034f; return v - Floor(v); } int s = i % 2; float t = D(1); var b = B.Head + Side(new Vector3(.008f + .043f * t, .0330f + .0050f * Sin(t * PI) - .0100f * Smooth(.7f, 1, t) + .0030f * (D(2) - .5f), -.200f), s); var p = head.Land(b, Vector3.UnitZ, .3f);
            Card(p, head.Normal(p), Side(new(.9f + .8f * t, .75f - 1.0f * t, -.2f), s), .8f, (.014f + .026f * D(3) * Smooth(.1f, .8f, t)) * 1.1f, .0032f, .95f, D(4), new(B.Skull, 1), .75f, 1, 4);
        }
        for (int i = 0; i < (fine > 1.5f ? 18 : 46); i++)
        {
            float D(int k) { float v = At(new Vector3(i * 1.31f, k * 2.7f, 7.7f)) * 83.3f + i * .618034f; return v - Floor(v); } var b = B.Head + SatoriClay.Dropped(new((D(1) - .5f) * .030f, -.0900f - .010f * D(2), -.200f)); var p = head.Land(b, Vector3.UnitZ, .3f); if (p.Z > B.Head.Z - .04f) continue;
            Card(p, head.Normal(p), new(0, -1, -.1f), .30f, .030f + .050f * D(3), .0045f, .95f, D(4), new(B.Jaw, 1), .55f, 1, 5);
        }
        return Mesh(cards);
    }

    /// <summary>Four long locks of few thin hairs. They cling together at the root and part toward the ends, and between them one sees through.</summary>
    public static Atlas Locks()
    {
        const int kinds = 4, wide = 128, high = 512; var pixels = new byte[wide * kinds * high * 4]; var much = new float[wide * kinds * high]; var tone = new float[much.Length];
        for (int kind = 0; kind < kinds; kind++)
        {
            var random = new Random(kind * 47 + 11); float D() => random.NextSingle();
            for (int h = 0; h < 30; h++)
            {
                float root = .5f + (D() - .5f) * .62f, end = .5f + ((h % 3 - 1) * .24f) + (D() - .5f) * .30f, length = .45f + .55f * Sqrt(D()), wave = (D() - .5f) * .16f, phase = D() * Tau, dark = .45f + .55f * D(), thick = 1.5f + 1.5f * D();
                for (int y = 0; y < length * high; y++)
                {
                    float t = y / (length * high), x = (float.Lerp(root, end, t) + wave * Sin(t * 6 + phase) * t) * wide, r = thick * (1 - .72f * t * t);
                    for (int i = (int)(x - r - 1); i <= x + r + 1; i++) { if (i < 2 || i >= wide - 2) continue; float a = Math.Clamp(r - Abs(i + .5f - x) + .5f, 0, 1); int at = y * wide * kinds + kind * wide + i; if (a > much[at]) { much[at] = a; tone[at] = dark; } }
                }
            }
        }
        for (int i = 0; i < much.Length; i++) { pixels[i * 4] = pixels[i * 4 + 1] = pixels[i * 4 + 2] = (byte)(255 * (much[i] > 0 ? tone[i] : .7f)); pixels[i * 4 + 3] = (byte)(255 * much[i]); }
        return new(wide * kinds, high, pixels);
    }

    internal static Flesh Mesh(List<(Vector3[] Points, Vector3 Side, float Width, Vector4 Color, Hold Hold)> cards)
    {
        var flesh = new Flesh(); foreach (var (points, side0, width, color, hold) in cards.OrderBy(c => c.Color.Y).ThenBy(c => c.Points[0].X))
        {
            int first = flesh.Vertices.Count, n = points.Length - 1, kind = (int)(color.Y * 977) % 4; var side = side0; float left = kind / 4f + .004f, right = (kind + 1) / 4f - .004f; if (color.Y * 53 % 1 > .5f) (left, right) = (right, left);
            for (int k = 0; k <= n; k++)
            {
                var way = Vector3.Normalize(points[Math.Min(k + 1, n)] - points[Math.Max(k - 1, 0)]); side = Vector3.Normalize(side - way * Vector3.Dot(side, way)); var up = Vector3.Cross(side, way); float t = k / (float)n, half = width * .5f * (.45f + 1.3f * t - 1.05f * t * t);
                for (int c = -1; c <= 1; c += 2) flesh.Put(new(points[k] + side * c * half, Vector3.Normalize(up + side * c * .55f), color with { W = t }, new(float.Lerp(left, right, c * .5f + .5f), t)), hold); if (k == 0) continue; uint a = (uint)(first + (k - 1) * 2), b = a + 1, d = a + 2, e = a + 3; flesh.Indices.AddRange([a, b, e, a, e, d]);
            }
        }
        return flesh;
    }
}
