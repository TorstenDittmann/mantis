using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// One tile of what other people's weapons do to steel, about half a metre wide: sword cuts with a burr on each lip, nicks, bundles of scrapes, dents and
/// pocks. The slope lies in RG, how deep the metal was opened in B and where the oil was rubbed off in A.
/// </summary>
internal static class Scars
{
    /// <param name="metres">How wide the tile is on the armour.</param>
    public static Atlas Bake(int size, float metres, int seed)
    {
        var random = new Random(seed); var height = new float[size * size]; var open = new float[size * size]; var bare = new float[size * size]; float dot = size / metres / 1000;
        int At(int x, int y) => (y & size - 1) * size + (x & size - 1);
        float R(float from, float to) => from + (to - from) * random.NextSingle();
        // All lengths are in millimetres. A cut is a wedge that a blade left, deepest where it landed.
        void Cut(float x, float y, float angle, float length, float wide, float deep, float curl)
        {
            int steps = Math.Max(2, (int)(length * dot * 1.5f)); float land = R(.25f, .6f), jag = R(0, 9);
            for (int i = 0; i < steps; i++)
            {
                float t = i / (float)(steps - 1), run = t < land ? t / land : (1 - t) / (1 - land), k = Pow(Sin(run * PI / 2), .7f), w = wide * (.35f + .65f * k) * (.85f + .3f * Abs(Sin(t * 23 + jag))) * dot / 2;
                x += Cos(angle) * length * dot / steps; y += Sin(angle) * length * dot / steps; angle += curl / steps; int r = (int)Ceiling(w * 2.4f + 1);
                for (int v = -r; v <= r; v++) for (int u = -r; u <= r; u++)
                {
                    float dx = Floor(x) + u + .5f - x, dy = Floor(y) + v + .5f - y, side = dx * Sin(angle) - dy * Cos(angle), along = dx * Cos(angle) + dy * Sin(angle); if (Abs(along) > .8f) continue;
                    int a = At((int)Floor(x) + u, (int)Floor(y) + v); float d = Abs(side) / w, burr = side > 0 ? .34f : .16f;
                    float h = d < 1 ? -deep * k * (1 - d) : deep * k * burr * Math.Clamp(1 - Abs(d - 1.45f) / .55f, 0, 1);
                    if (Abs(h) > Abs(height[a]) || h < 0 && height[a] > 0) height[a] = h; open[a] = Max(open[a], k * Math.Clamp(1.25f - d, 0, 1) * Math.Clamp(deep * 2.4f, .3f, 1)); bare[a] = Max(bare[a], .55f * k * Math.Clamp(2.2f - d, 0, 1));
                }
            }
        }
        // What bends the sheet without opening it goes into its own layer, so that a cut runs through a dent.
        var sheet = new float[size * size];
        void Dent(float x, float y, float radius, float deep, float squash, float turn, float rub)
        {
            float r = radius * dot; int n = (int)Ceiling(r * 1.7f);
            for (int v = -n; v <= n; v++) for (int u = -n; u <= n; u++)
            {
                float p = (u * Cos(turn) + v * Sin(turn)) / r, q = (v * Cos(turn) - u * Sin(turn)) / (r * squash), d = Sqrt(p * p + q * q); if (d > 1.6f) continue; int a = At((int)x + u, (int)y + v);
                sheet[a] += deep * (-Exp(-d * d * 2.6f) + .11f * Exp(-(d - 1.05f) * (d - 1.05f) * 22)); bare[a] = Max(bare[a], rub * Math.Clamp(1 - Abs(d - 1.05f) * 3.5f, 0, 1));
            }
        }
        float Place() => random.NextSingle() * size;
        for (int i = 0; i < 40; i++) Dent(Place(), Place(), R(9, 30), R(.9f, 3.0f), R(.38f, .85f), R(0, PI), R(.1f, .55f));
        for (int i = 0; i < 70; i++) Dent(Place(), Place(), R(2, 6), R(.2f, .7f), R(.35f, .8f), R(0, PI), R(.2f, .8f));
        for (int i = 0; i < 330; i++) Dent(Place(), Place(), R(.7f, 1.8f), R(.10f, .30f), 1, 0, R(0, .6f));
        for (int i = 0; i < 30; i++)
        {
            // Somebody's edge slid along here.
            float x = Place(), y = Place(), angle = R(0, Tau), length = R(28, 90); int lines = random.Next(5, 13); float gap = R(.9f, 2.1f) * dot;
            for (int k = 0; k < lines; k++) Cut(x - Sin(angle) * gap * (k + R(-.4f, .4f)) + Cos(angle) * R(-8, 8) * dot, y + Cos(angle) * gap * (k + R(-.4f, .4f)) + Sin(angle) * R(-8, 8) * dot, angle + R(-.05f, .05f), length * R(.5f, 1), R(.35f, .8f), R(.06f, .16f), R(-.05f, .05f));
        }
        for (int i = 0; i < 170; i++) Cut(Place(), Place(), R(0, Tau), R(5, 24), R(.7f, 1.6f), R(.12f, .34f), R(-.2f, .2f));
        for (int i = 0; i < 75; i++) Cut(Place(), Place(), R(0, Tau), R(25, 125), R(.8f, 2.4f), R(.16f, .50f), R(-.22f, .22f));
        for (int i = 0; i < 11; i++) Cut(Place(), Place(), R(0, Tau), R(60, 120), R(2.4f, 3.6f), R(.5f, .8f), R(-.12f, .12f));
        var worn = Grain.Fractal(size, 9, 4, random); var pixels = new byte[size * size * 4]; float slope = dot / 2;
        static byte Pack(float x) => (byte)Math.Clamp((int)Round(x * 255), 0, 255);
        for (int y = 0; y < size; y++) for (int x = 0; x < size; x++)
        {
            float H(int u, int v) { int a = At(x + u, y + v); return height[a] + sheet[a]; }
            int o = At(x, y), i = o * 4; pixels[i] = Pack(.5f + .5f * (H(1, 0) - H(-1, 0)) * slope); pixels[i + 1] = Pack(.5f + .5f * (H(0, 1) - H(0, -1)) * slope);
            pixels[i + 2] = Pack(open[o]); pixels[i + 3] = Pack(Max(bare[o], .8f * Turn.Smooth(.62f, .86f, worn[o])));
        }
        return new Atlas(size, size, pixels);
    }
}
