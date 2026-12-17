using Mantis.Rendering;
using System.Numerics;
using static System.MathF;

namespace MantisProject;

internal sealed partial class Reef
{
    // Tile a small field of refracted cell edges over the sand. The second half
    // of the atlas holds stone grain and the radial ridges of plate corals.
    private static Atlas SurfacePatterns()
    {
        const int n = 256;
        var pixels = new byte[n * n * 8];
        var rng = new Random(658);
        var seeds = new Vector2[9, 9];
        for (int j = 0; j < 9; j++)
            for (int i = 0; i < 9; i++)
                seeds[i, j] = new(.12f + .76f * rng.NextSingle(), .12f + .76f * rng.NextSingle());

        float Caustic(float u, float v)
        {
            float x = u * 9 + .22f * Sin(v * Tau * 3) + .09f * Cos(u * Tau * 6);
            float z = v * 9 + .28f * Sin(u * Tau * 2 + v * Tau) + .12f * Cos(v * Tau * 5);
            int cellX = (int)MathF.Floor(x), cellZ = (int)MathF.Floor(z);
            float first = 20, second = 20;
            for (int j = cellZ - 1; j <= cellZ + 1; j++)
                for (int i = cellX - 1; i <= cellX + 1; i++)
                {
                    Vector2 delta = seeds[(i + 9) % 9, (j + 9) % 9] + new Vector2(i - x, j - z);
                    float d = delta.LengthSquared();
                    if (d < first) (first, second) = (d, first);
                    else second = Min(second, d);
                }
            float gap = Sqrt(second) - Sqrt(first);
            return 1 / (1 + 265 * gap * gap);
        }

        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float u = x / 255f, v = y / 255f;
                float ripple = Caustic(u, v);
                float grain = rng.NextSingle() - .5f;
                float mottling = Sin(66 * u + Sin(v * 39)) * Cos(48 * v + Sin(u * 91));
                float stratum = Sin(46 * v + Cos(13 * u + Sin(14 * v)) + .32f * mottling);
                float sand = .68f + .23f * ripple + .068f * stratum + .045f * grain;
                Write(x, y, sand + .16f * ripple, sand + .08f * ripple, sand + .05f);
                if (y < 128)
                {
                    float stone = .77f + .115f * stratum + .06f * mottling + .07f * grain + .12f * ripple;
                    Write(x+n, y, stone, stone, .35f + stone * .65f);
                }
                else
                {
                    float ribs = .82f + .06f * Cos(57 * u * Tau) + .09f * Sin(v * 99 + Sin(u * 30)) + .073f * grain;
                    Write(x+n, y, ribs, ribs, ribs);
                }
            }
        Write(0, 0, 1, 1, 1);
        return new(512, 256, pixels);

        void Write(int x, int y, float r, float g, float b)
        {
            int i = 4 * (y * 512 + x);
            pixels[i] = (byte)(255 * Min(1, r));
            pixels[i+1] = (byte)(255 * Min(1, g));
            pixels[i+2] = (byte)(255 * Min(1, b));
            pixels[i+3] = 255;
        }
    }

    // Bake contact darkening below the rock formations once, before uploading the seabed.
    private void ShadeBed()
    {
        const float step = 54f / 188;
        var shade = new float[_floor.Vertices.Length];
        foreach (var item in _garden[_stone].Items.Concat(_garden[_cliff].Items))
        {
            var p = item.Model.Translation;
            float height = item.Model.GetRow(1).Length();
            float r = item.Model.GetRow(0).Length() * 1.69f;
            float u = (p.X + 27 + height * .26f) / step, v = (p.Z + 27 + .17f * height) / step;
            int radius = (int)Ceiling(r / step);
            for (int y = Math.Max(0,(int)v-radius); y <= Math.Min(188,(int)v+radius); y++)
                for (int x = Math.Max(0,(int)u-radius); x <= Math.Min(188,(int)u+radius); x++)
                {
                    float d = ((x-u)*(x-u)+(y-v)*(y-v)) * (step*step) / (r*r);
                    int index = y*189+x;
                    shade[index] = Max(shade[index], 1-d);
                }
        }
        for (int i = 0; i < shade.Length; i++)
        {
            ref var v = ref _floor.Vertices[i];
            v = v with { Color = Vector4.Lerp(v.Color, Color(0x030e29), shade[i]) };
        }
    }
}
