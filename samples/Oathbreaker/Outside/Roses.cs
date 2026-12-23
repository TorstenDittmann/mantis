using System.Numerics;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// Climbing roses that died on the wall they hold: canes that wind upward and part, thorns, and flowers that dried where they opened.
/// </summary>
internal static class Roses
{
    /// <summary>Let a bush climb a wall from its <paramref name="foot"/>. <paramref name="free"/> tells how far a point may be from the foot along the wall and up.</summary>
    /// <param name="outward">Out of the wall.</param>
    /// <param name="free">Gets metres along the wall and up. The canes turn back where it says no.</param>
    public static void Climb(Masonry st, Vector3 foot, Vector3 outward, float tall, float wide, int canes, uint seed, Func<float, float, bool>? free = null, float bloom = 1)
    {
        var along = Vector3.Cross(Vector3.UnitY, outward); var dice = new Dice((int)seed, 61); uint number = seed;
        // Every cane is a walk upward that leans toward its own part of the wall.
        for (int k = 0; k < canes; k++) Grow(new Vector2(dice.Swing(.35f), -.05f), PI / 2 + ((k + .5f) / canes - .5f) * 2.0f, dice.Range(.026f, .042f), tall * dice.Range(.7f, 1.1f), 0, (k + .5f) / canes * 2 - 1);

        void Grow(Vector2 at, float way, float thick, float length, int depth, float lean)
        {
            const float step = .42f; int count = Math.Clamp((int)(length / step), 2, 48); var line = new List<Vector3>(); uint mine = ++number; float height = dice.Range(.03f, .10f), wind = dice.Range(0, 60); var spots = new List<(Vector2 At, float Way, float Left)>();
            for (int k = 0; k <= count; k++)
            {
                float t = k / (float)count, off = height + .05f * Relief.Noise(new(k * .6f, wind, 0), 71) + (depth == 0 && k < 2 ? .10f * (2 - k) : 0) + (k == count ? .10f : 0); line.Add(foot + along * at.X + new Vector3(0, at.Y, 0) + outward * Max(thick, off));
                if (depth < 3 && k > 1 && k < count && dice.Chance(depth == 0 ? .34f : .26f)) spots.Add((at, way, length * (1 - t)));
                // Up, toward its place, and never straight.
                float goal = Atan2(1, .35f * (lean * wide * Pow(Max(0, at.Y / tall), .6f) - at.X) / 1); way += Turn.Wrap(goal - way) * .16f + .42f * Relief.Noise(new(k * .45f, wind, 9), 72); var next = at + new Vector2(Cos(way), Sin(way)) * step * dice.Range(.8f, 1.15f);
                if (free != null && !free(next.X, next.Y) || Abs(next.X) > wide || next.Y < .05f) { way = Turn.Wrap(way + (next.X > 0 ? 1 : -1) * 1.3f); next = at + new Vector2(Cos(way), Sin(way)) * step * .7f; if (free != null && !free(next.X, next.Y) || next.Y < .05f) break; }
                at = next;
            }
            if (line.Count < 3) return; var points = line.ToArray(); float end = Max(.0035f, thick * .22f); var middle = points[points.Length / 2];
            // Long canes are cut in pieces, so that each lies in its own cell of the wall.
            const int piece = 9; for (int from = 0; from < points.Length - 1; from += piece)
            {
                int to = Math.Min(points.Length - 1, from + piece); if (points.Length - 1 - to < 3) to = points.Length - 1; var part = points[from..(to + 1)]; float r0 = float.Lerp(thick, end, from / (float)(points.Length - 1)), r1 = float.Lerp(thick, end, to / (float)(points.Length - 1)); uint s1 = mine * 131 + (uint)from;
                st.Work(part[part.Length / 2], (s, level) => { if (level == 2 && r0 < .008f) return; Timber.Round(s, level, part, r0, r1, s1, new Skin(1, .5f, .3f, .8f), .20f, .003f); if (level == 0) Thorns(s, part, r0, r1, (int)s1); }, StoneLook.Cane); if (to == points.Length - 1) break;
            }
            if (dice.Chance(.95f * bloom)) Flower(points[^1], Vector3.Normalize(outward + new Vector3(0, .2f, 0) + along * dice.Swing(.6f)), dice.Range(.055f, .090f), mine * 7 + 1);
            foreach (var (spot, turn, left) in spots) { float side = dice.Chance(.5f) ? 1 : -1; Grow(spot, turn + side * dice.Range(.5f, 1.05f), thick * dice.Range(.45f, .62f), Min(left, tall * .5f) * dice.Range(.25f, .75f), depth + 1, Math.Clamp(lean + side * .35f, -1, 1)); }
        }

        void Flower(Vector3 at, Vector3 way, float size, uint s1)
        {
            float tone = new Dice(s1).Next(); st.Work(at, (s, level) => { if (level < 2) Bloom(s, level, at, way, size, (int)s1, tone); }, StoneLook.Petal);
        }
    }

    private static void Thorns(Shape s, Vector3[] line, float r0, float r1, int seed)
    {
        var dice = new Dice(seed, 9); var c = new Skin(1, .5f, .7f, .3f).Color;
        for (int i = 0; i + 1 < line.Length; i++) for (int k = 0; k < 4; k++)
        {
            float t = dice.Next(), r = float.Lerp(r0, r1, (i + t) / (line.Length - 1)); var d = Vector3.Normalize(line[i + 1] - line[i]); var o = Vector3.Normalize(Vector3.Cross(d, new Vector3(dice.Swing(1), dice.Swing(1), dice.Swing(1) + .01f))); var at = Vector3.Lerp(line[i], line[i + 1], t) + o * r * .7f; float tall = .010f + r * .5f, wide = tall * .32f; var side = Vector3.Cross(d, o);
            Vector3 tip = at + o * tall - d * tall * .45f, a = at + d * wide * 1.5f, b = at - d * wide * .8f + side * wide * .5f, e = at - d * wide * .8f - side * wide * .5f; Tri(a, b, tip); Tri(b, e, tip); Tri(e, a, tip);
            void Tri(Vector3 p, Vector3 q, Vector3 w) { var n = Vector3.Normalize(Vector3.Cross(q - p, w - p)); if (Vector3.Dot(n, (p + q + w) / 3 - (a + b + e + tip) / 4) < 0) { (q, w) = (w, q); n = -n; } s.Triangle(s.Add(p, n, c), s.Add(q, n, c), s.Add(w, n, c)); }
        }
    }

    // A rose that hangs its head: petals in three rings, curled and shrunken, over a few dry sepals.
    private static void Bloom(Shape s, int level, Vector3 at, Vector3 way, float size, int seed, float tone)
    {
        var dice = new Dice(seed, 4); var down = Vector3.Normalize(way + new Vector3(0, -.75f, 0)); var x = Vector3.Normalize(Vector3.Cross(down, Vector3.UnitY)); var y = Vector3.Cross(x, down); int rings = level == 0 ? 4 : 2;
        for (int ring = 0; ring < rings; ring++) for (int k = 0; k < 3 + ring; k++)
        {
            float a = (k + .5f * ring) * Tau / (3 + ring) + dice.Swing(.3f), open = .16f + .26f * ring + dice.Swing(.07f), tall = size * (1.0f - .07f * ring), broad = size * (.55f + .13f * ring), curl = dice.Range(.15f, .55f) * (ring > 1 ? 1 : .3f), r = size * (.05f + .10f * ring); if (ring == 3 && dice.Chance(.35f)) continue; int part = k * 5 + ring * 31;
            Vector3 Stand(float u, float v)
            {
                float b = a + (u - .5f) * broad / (r + size * .28f) * Sin(PI * Min(1, v * .75f + .2f)), lean = open * Pow(v, 1.3f) + curl * Pow(Max(0, v - .62f) / .38f, 2) * .5f, far = r + tall * lean, high = tall * (v - .28f * curl * Pow(Max(0, v - .6f) / .4f, 2)); high += size * .05f * Relief.Noise(new(u * 4, v * 4, part), seed & 255);
                return at + (x * Cos(b) + y * Sin(b)) * far + down * high;
            }
            Tatters.Sheet(s, level, 4, 4, Stand, (_, _) => false, new(broad, tall), seed + part, .0015f, .55f + .12f * ring);
        }
    }

    /// <summary>Petals that the wind has laid on the snow.</summary>
    public static void Fallen(Masonry st, Vector3 at, float around, int count, uint seed, Func<float, float, float> ground)
    {
        var dice = new Dice((int)seed, 12); for (int k = 0; k < count; k++)
        {
            float a = dice.Range(0, Tau), r = around * Sqrt(dice.Next()); var p = at + new Vector3(Sin(a) * r, 0, Cos(a) * r); p.Y = ground(p.X, p.Z) + .006f; float size = dice.Range(.022f, .036f), turn = dice.Range(0, Tau), cup = dice.Range(.1f, .5f); uint s1 = seed + (uint)k;
            st.Work(p, (s, level) => { if (level < 2) Tatters.Sheet(s, 1, 4, 4, (u, v) => { float x = (u - .5f) * size * (.6f + .8f * Sin(PI * Min(1, v * .8f + .15f))), z = (v - .5f) * size * 1.2f; return p + new Vector3(x * Cos(turn) + z * Sin(turn), cup * (x * x + z * z) * 22, z * Cos(turn) - x * Sin(turn)); }, (_, _) => false, new(size), (int)s1, .0012f); }, StoneLook.Petal);
        }
    }
}
