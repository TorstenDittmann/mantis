using System.Numerics;
using static System.MathF;
using static MantisProject.Great.ApeBones;
using static MantisProject.Great.Grain;
using S = MantisProject.Great.SatoriBones;
using B = MantisProject.Great.SaruBones;

namespace MantisProject.Great;

/// <summary>The coat of Sarugami where one sees it: grey-brown on forearms, shins and nape, and round the red face a wreath of long white hair that goes over into a beard.</summary>
internal static class SaruCoat
{
    public static Flesh Grow(Clay head, Hide face, Clay body, Hide trunk, float fine, bool all = false)
    {
        var cards = new List<(Vector3[] Points, Vector3 Side, float Width, Vector4 Color, Hold Hold)>(); float few = all ? .34f / Pow(fine, 1.35f) : fine > 3 ? .20f : fine > 1.5f ? .48f : 1, more = all ? fine < 1.5f ? 1.6f : 3.0f : fine > 3 ? 3.4f : fine > 1.5f ? 1.9f : 1;
        void Card(Vector3 p, Vector3 n, Vector3 lie, float lift, float length, float width, float tone, float dice, Hold hold, float fall, float open, int pieces)
        {
            if (all) pieces = 1 + (fine < 1.5f ? 1 : 0); else if (fine > 1.5f) pieces = Math.Max(2, pieces - 2); lie -= n * Vector3.Dot(lie, n); lie = lie.LengthSquared() < 1e-6f ? Vector3.Normalize(Vector3.Cross(n, Vector3.UnitX)) : Vector3.Normalize(lie);
            var cell = p * 22; var stray = new Vector3(At(cell) - .5f, At(cell + new Vector3(9, 0, 0)) - .5f, At(cell + new Vector3(0, 9, 0)) - .5f) * 1.2f + new Vector3(dice - .5f, dice * 7 % 1 - .5f, dice * 31 % 1 - .5f) * .5f;
            var points = new Vector3[pieces + 1]; var at = p - n * .003f; for (int k = 0; k <= pieces; k++) { points[k] = at; float t = k / (float)pieces; var way = lie * (1 - fall * t) + n * lift * (1 - .75f * t) + stray * (.18f + .35f * t) + new Vector3(0, -fall * t * 1.2f, 0); at += Vector3.Normalize(way) * length / pieces; }
            lock (cards) cards.Add((points, Vector3.Normalize(Vector3.Cross(lie, n)), width * more, new(.1f + .9f * Math.Clamp(tone, 0, 1), dice, .02f + .88f * Math.Clamp(open, 0, 1), 0), hold));
        }

        Backstage.ForEach(trunk.Scatter((int)((all ? 30000 : 52000) * few)).ToArray(), spot =>
        {
            var (p, n, dice) = spot; var q = Side(p, p.X < 0 ? 0 : 1); float fore = Vector3.Dot(q - B.Elbow, S.Along) / B.Body.LowerArm; bool arm = q.X > .30f && fore is > .50f and < 1.02f, shin = p.Y < .30f && q.X < .25f && p.Y > .12f, breast = p.Y > 1.10f && p.Z < 0 && q.X < .10f; if (all) arm = shin = breast = false; else if (!arm && !shin && !breast) return;
            var (hold, flow) = body.At(p, .018f); float length = (arm ? .062f + .020f * Smooth(.95f, .6f, fore) : shin ? .055f : all ? .085f : .050f) * (.6f + .7f * (dice * 13 % 1)), tone = .20f + .16f * (Cloud(p * 9) - .5f) + .10f * (dice * 5 % 1) + (arm ? -.10f * Smooth(.75f, 1, fore) : breast ? .25f : all ? .06f - .10f * Smooth(.0f, -.06f, p.Z) : 0); Card(p, n, flow, .36f, length, .006f + .065f * length, tone, dice, hold, .20f, ApeBody.Light(body, p, n, .035f), 3);
        });
        foreach (var (p, n, dice) in face.Scatter((int)(30000 * few), 191))
        {
            var q = SaruClay.In(p); float hairy = SaruFace.Hairy(q), x = Abs(q.X), s = q.X < 0 ? -1 : 1; if (hairy < .15f + .7f * dice) continue; if ((new Vector3(x, q.Y, q.Z) - B.Body.EarAt / B.Broad).Length() < .020f) continue;
            // From the brow the hair goes straight back, from the cheeks it stands out like the rays of the sun in old paintings, and from the chin it falls.
            float ray = Hill(q.Z + .022f, .034f) * Smooth(.040f, .058f, x) * Smooth(.075f, .02f, q.Y), chin = Smooth(-.075f, -.105f, q.Y) * Smooth(.0f, -.05f, q.Z), top = Smooth(.02f, .07f, q.Y), brow = Smooth(.062f, .044f, q.Y) * Smooth(-.02f, -.05f, q.Z) * top; var flow = Vector3.Normalize(new Vector3(s * (.20f + 2.0f * ray), .55f * top - .55f * (1 - top) - 1.5f * chin, 1.0f - 1.1f * chin));
            var hold = q.Y < -.05f && q.Z > 0 ? head.At(p, .016f).Hold : chin > .5f ? new Hold(S.Jaw, 1) : new Hold(S.Skull, .9f, S.Neck, .1f); float length = (.036f + .070f * ray * (all ? .55f : 1) + .085f * chin * (all ? .3f : 1) + .012f * brow) * (.6f + .7f * (dice * 13 % 1)) * B.Broad;
            Card(p, n, flow, .40f + .55f * ray + .2f * brow, length, .0060f + .105f * length, .52f + .40f * Max(ray, chin) + .15f * brow - .30f * top * (1 - brow) + .12f * (dice * 5 % 1), dice, hold, .20f + .45f * chin + .15f * ray, .9f, chin > .3f ? 5 : 4);
        }
        if (all) return SatoriCoat.Mesh(cards);
        // The beard: long, thin and nearly white, and somebody has combed it.
        if (fine < 3) for (int i = 0; i < (fine > 1.5f ? 70 : 200); i++)
        {
            float D(int k) { float v = At(new Vector3(i * 1.31f, k * 2.7f, 7.7f)) * 83.3f + i * .618034f; return v - Floor(v); } var from = SaruClay.Out(SaruClay.Dropped(new((D(1) - .5f) * .055f, -.0980f - .012f * D(2), -.200f))); var p = head.Land(from, Vector3.UnitZ, .4f); if (p.Z > B.Head.Z - .03f) continue;
            Card(p, head.Normal(p), new(.2f * (D(1) - .5f), -1, -.1f), .22f, .10f + .13f * D(3) * (1 - 1.2f * Abs(D(1) - .5f)), .013f, .92f, D(4), new(S.Jaw, 1), .60f, .95f, 6);
        }
        return SatoriCoat.Mesh(cards);
    }
}
