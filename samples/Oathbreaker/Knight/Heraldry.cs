using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// The knight's shield: oxblood leather with the silver raven of Radu's house, which its bearer has scraped off again.
/// One picture carries color and roughness, the other slopes in RG, bare metal in B and bare wood in A.
/// </summary>
internal static class Heraldry
{
    public const float Wide = .56f, Tall = .74f, Top = .315f;
    // The raven displayed, on a field one unit wide, as polygons of its left half with X mirrored.
    private static readonly Vector2[][] Half =
    [
        // Breast and tail.
        [new(0, .30f), new(.035f, .30f), new(.060f, .36f), new(.070f, .45f), new(.055f, .56f), new(.035f, .63f), new(.075f, .76f), new(.050f, .77f), new(.030f, .70f), new(.028f, .80f), new(0, .83f)],
        // Wing: an arm that rises and five long feathers.
        [new(.045f, .33f), new(.13f, .26f), new(.20f, .16f), new(.255f, .10f), new(.27f, .13f), new(.285f, .22f), new(.36f, .17f), new(.345f, .27f), new(.375f, .31f), new(.325f, .36f), new(.34f, .43f), new(.285f, .43f), new(.28f, .51f), new(.225f, .475f), new(.205f, .56f), new(.165f, .49f), new(.13f, .56f), new(.105f, .47f), new(.06f, .47f)],
        // Leg and claws.
        [new(.040f, .58f), new(.075f, .61f), new(.120f, .66f), new(.165f, .655f), new(.135f, .685f), new(.155f, .72f), new(.115f, .70f), new(.100f, .74f), new(.090f, .69f), new(.045f, .64f)],
    ];
    // The head looks to one side, so it is drawn whole.
    private static readonly Vector2[] Head = [new(-.030f, .32f), new(-.032f, .25f), new(-.015f, .205f), new(.015f, .190f), new(.045f, .200f), new(.062f, .218f), new(.125f, .240f), new(.120f, .250f), new(.066f, .252f), new(.110f, .275f), new(.060f, .270f), new(.036f, .32f)];

    /// <summary>How far a point lies from the outline of the raven of Radu's house, negative inside. The field is one unit wide and its Y runs down.</summary>
    public static float Raven(Vector2 p)
    {
        if (p.X is < -.05f or > 1.05f || p.Y is < 0 or > .95f) return .2f;
        float bird = float.MaxValue; var m = p with { X = Abs(p.X - .5f) }; foreach (var part in Half) bird = Min(bird, Distance(part, m)); return Min(bird, Distance(Head, p with { X = p.X - .5f }));
    }

    public static (Atlas Paint, Atlas Shape) Bake(int wide, bool whole = false)
    {
        int tall = (int)(wide * Tall / Wide); var random = new Random(1476); float unit = wide / 1024f;
        var broad = Grain.Fractal(1024, 5, 5, random); var fine = Grain.Fractal(1024, 40, 4, random); var fibre = Grain.Fractal(1024, 24, 5, random);
        float Noise(float[] n, float x, float y) => n[((int)y & 1023) * 1024 + ((int)x & 1023)];
        var scrape = new float[wide * tall]; var cut = new float[wide * tall];
        void Stroke(float[] into, Vector2 a, Vector2 b, float width, float deep, float bow = 0)
        {
            int steps = (int)(Vector2.Distance(a, b) * 1.3f) + 2; var side = Vector2.Normalize(new(a.Y - b.Y, b.X - a.X));
            for (int k = 0; k <= steps; k++)
            {
                float t = k / (float)steps; var c = Vector2.Lerp(a, b, t) + side * (bow * Sin(PI * t)); float r = width * Pow(Sin(PI * Math.Clamp(t * .96f + .02f, 0, 1)), .5f); int n = (int)r + 1;
                for (int v = -n; v <= n; v++) for (int u = -n; u <= n; u++)
                {
                    int x = (int)c.X + u, y = (int)c.Y + v; if ((uint)x >= wide || (uint)y >= tall) continue; float w = deep * Math.Clamp(1.15f - Sqrt(u * u + v * v) / Max(r, .5f), 0, 1); int i = y * wide + x; if (w > into[i]) into[i] = w;
                }
            }
        }
        // He took the bird off with a knife: broad short strokes, most of them down and to the left.
        if (!whole) for (int k = 0; k < 150; k++)
        {
            var at = new Vector2(.5f + (random.NextSingle() - .5f) * .60f, .11f + random.NextSingle() * .62f) * new Vector2(wide, wide * 1f); float angle = 2.1f + (random.NextSingle() - .5f) * .8f, length = (50 + 120 * random.NextSingle()) * unit; var way = new Vector2(Cos(angle), Sin(angle)) * length;
            Stroke(scrape, at, at + way, (6 + 13 * random.NextSingle()) * unit, .55f + .45f * random.NextSingle(), (random.NextSingle() - .5f) * 14 * unit);
        }
        // What swords left behind.
        foreach (var (x0, y0, x1, y1, r) in ((float, float, float, float, float)[])[(.10f, .30f, .74f, .62f, 5.5f), (.62f, .06f, .92f, .40f, 4.5f), (.20f, .72f, .52f, .98f, 4), (.06f, .13f, .24f, .22f, 3.5f), (.55f, .80f, .70f, .74f, 3), (.36f, .02f, .44f, .16f, 3.5f)])
            Stroke(cut, new Vector2(x0, y0) * wide, new Vector2(x1, y1) * wide, r * unit, 1);
        for (int k = 0; k < 60; k++) { var at = new Vector2(random.NextSingle() * wide, random.NextSingle() * tall); float angle = random.NextSingle() * Tau; Stroke(cut, at, at + new Vector2(Cos(angle), Sin(angle)) * (20 + 130 * random.NextSingle()) * unit, 1.4f * unit, .25f + .3f * random.NextSingle()); }

        var height = new float[wide * tall]; var paint = new byte[wide * tall * 4]; var shape = new byte[wide * tall * 4]; var silver = new float[wide * tall]; var wood = new float[wide * tall];
        Parallel.For(0, tall, y =>
        {
            for (int x = 0; x < wide; x++)
            {
                var p = new Vector2((x + .5f) / wide, (y + .5f) / wide); int i = y * wide + x; float nx = x / unit, ny = y / unit;
                float bird = Raven(p), inside = Math.Clamp(.5f - bird * wide / 2.2f, 0, 1), outline = Math.Clamp(1.4f - Abs(bird) * wide / (2.4f * unit), 0, 1);
                float worn = Math.Clamp((Noise(broad, nx * .7f, ny * .7f) - .56f) * 5 + (Noise(fine, nx, ny) - .5f) * 1.6f, 0, 1);
                float gone = Math.Clamp(scrape[i] * 1.5f - .25f * Noise(fine, nx * 2, ny * 2), 0, 1), slash = Math.Clamp(cut[i] * 1.6f, 0, 1), leather = Noise(fine, nx * 1.7f, ny * 1.7f), grain = Noise(fibre, nx * 5.5f, ny * .32f);
                float leaf = inside * (1 - Max(gone, worn * .55f)), bare = Math.Clamp(Max(slash, gone * (inside > .1f ? .85f : .55f) * (.45f + .8f * Noise(broad, nx * 1.9f + 300, ny * 1.9f))), 0, 1);
                var red = new Vector3(.155f, .012f, .012f) * (.55f + .75f * leather) * (1 - .35f * worn) + new Vector3(.030f, .012f, .006f) * worn; var metal = new Vector3(.52f, .50f, .46f) * (.65f + .5f * leather); var timber = Vector3.Lerp(new(.15f, .085f, .042f), new(.34f, .22f, .12f), grain);
                // Where silver lay for years the leather under it kept its color.
                red = Vector3.Lerp(red, new Vector3(.24f, .030f, .024f) * (.6f + .7f * leather), inside * gone * .7f); var color = Vector3.Lerp(red, metal, leaf); color = Vector3.Lerp(color, new(.014f, .010f, .009f), outline * .75f * (1 - gone)); color = Vector3.Lerp(color, timber, bare);
                float border = Math.Clamp((Noise(broad, nx * .5f + 500, ny * .5f) - .52f) * 3, 0, 1); color *= 1 - .45f * border;
                float rough = float.Lerp(.52f + .16f * leather, .34f + .2f * leather, leaf); rough = float.Lerp(rough, .82f, Max(bare, border * .6f));
                height[i] = .35f * leather * (1 - bare) + 1.1f * leaf + .8f * outline * (1 - gone) - 2.6f * slash - 1.3f * bare + .7f * grain * bare; silver[i] = leaf; wood[i] = bare;
                paint[4 * i] = Byte(Pow(color.X, 1 / 2.2f)); paint[4 * i + 1] = Byte(Pow(color.Y, 1 / 2.2f)); paint[4 * i + 2] = Byte(Pow(color.Z, 1 / 2.2f)); paint[4 * i + 3] = Byte(rough);
            }
        });
        Parallel.For(0, tall, y =>
        {
            for (int x = 0; x < wide; x++)
            {
                int i = y * wide + x, l = Math.Max(x - 1, 0) + y * wide, r = Math.Min(x + 1, wide - 1) + y * wide, u = Math.Max(y - 1, 0) * wide + x, d = Math.Min(y + 1, tall - 1) * wide + x;
                shape[4 * i] = Byte(.5f + (height[r] - height[l]) * .22f); shape[4 * i + 1] = Byte(.5f + (height[d] - height[u]) * .22f); shape[4 * i + 2] = Byte(silver[i]); shape[4 * i + 3] = Byte(wood[i]);
            }
        });
        return (new(wide, tall, paint), new(wide, tall, shape));
    }
    private static byte Byte(float x) => (byte)Math.Clamp((int)Round(x * 255), 0, 255);

    /// <summary>The distance to a polygon, negative inside.</summary>
    private static float Distance(Vector2[] shape, Vector2 p)
    {
        float best = float.MaxValue; bool inside = false;
        for (int i = 0, j = shape.Length - 1; i < shape.Length; j = i++)
        {
            Vector2 a = shape[i], b = shape[j], e = b - a, w = p - a; float t = Math.Clamp(Vector2.Dot(w, e) / e.LengthSquared(), 0, 1); best = MathF.Min(best, Vector2.DistanceSquared(p, a + e * t));
            if (a.Y > p.Y != b.Y > p.Y && p.X < (b.X - a.X) * (p.Y - a.Y) / (b.Y - a.Y) + a.X) inside = !inside;
        }
        return (inside ? -1 : 1) * Sqrt(best);
    }
}
