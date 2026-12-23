using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>The two pictures that are drawn instead of photographed: a spray of leaves and a plan on paper.</summary>
internal static class Pictures
{
    private const int Clamp = 33071;
    public static readonly SurfaceMaps Leaves = new(new TextureMap(Spray(), WrapS: Clamp, WrapT: Clamp), Alpha: AlphaMode.Mask, Cutoff: .45f, DoubleSided: true);
    public static readonly SurfaceMaps Plan = new(new TextureMap(Drawing(), WrapS: Clamp, WrapT: Clamp, Anisotropy: 8), DoubleSided: true);

    private static Atlas Paint(int size, Func<float, float, Vector4> color)
    {
        var pixels = new byte[size * size * 4];
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            var c = Vector4.Clamp(color((x + .5f) / size, (y + .5f) / size), Vector4.Zero, Vector4.One) * 255;
            int i = 4 * (y * size + x);
            (pixels[i], pixels[i + 1], pixels[i + 2], pixels[i + 3]) = ((byte)c.X, (byte)c.Y, (byte)c.Z, (byte)c.W);
        }
        return new(size, size, pixels);
    }

    private static Atlas Spray()
    {
        var random = new Random(9);
        var leaves = new (Vector2 At, float Turn, float Length, float Shade)[26];
        for (int i = 0; i < leaves.Length; i++)
            leaves[i] = (new(.5f + (random.NextSingle() - .5f) * .72f, .5f + (random.NextSingle() - .5f) * .72f), random.NextSingle() * Tau, .11f + .05f * random.NextSingle(), .62f + .38f * random.NextSingle());
        return Paint(256, (u, v) =>
        {
            var color = new Vector4(.55f, .62f, .4f, 0);
            foreach (var (at, turn, length, shade) in leaves)
            {
                var d = new Vector2(u, v) - at;
                float a = (d.X * Cos(turn) + d.Y * Sin(turn)) / length, b = Abs(-d.X * Sin(turn) + d.Y * Cos(turn)) / length;
                float width = .42f * Sqrt(MathF.Max(0, 1 - a * a)) * (1 - .35f * a), edge = Math.Clamp((width - b) * length * 256, 0, 1);
                if (edge <= 0 || Abs(a) > 1) continue;
                float vein = b < .035f ? 1.18f : 1 - .1f * Abs(Sin((a * 9 + b * 5) * 2));
                color = new Vector4(new Vector3(.86f, .95f, .6f) * shade * vein, MathF.Max(color.W, edge));
            }
            return color;
        });
    }

    /// <summary>The plan of a small guitar in blue pencil: its outline, sound hole, frets and measures.</summary>
    private static Atlas Drawing() => Paint(512, (u, v) =>
    {
        float x = Abs(u - .5f), y = 1 - v, ink = 0;
        // Half the width of the body over its height, in units of the sheet.
        float Body(float h)
        {
            float t = Math.Clamp((h - .08f) / .42f, 0, 1);
            return .2f * Sqrt(MathF.Max(0, 1 - Pow(2 * t - 1, 6))) * (1 - .2f * t) * (1 - .22f * Exp(-Pow((t - .6f) / .14f, 2)));
        }
        void Line(float distance, float width, float dark) => ink = MathF.Max(ink, dark * Math.Clamp(1.4f - Abs(distance) / width, 0, 1));
        if (y is > .08f and < .5f)
        {
            float slope = (Body(y + .002f) - Body(y - .002f)) / .004f;
            Line((x - Body(y)) / Sqrt(1 + slope * slope), .0024f, 1);
            Line((x - Body(y) + .012f) / Sqrt(1 + slope * slope), .0014f, .4f);
        }
        Line(new Vector2(x, y - .38f).Length() - .045f, .002f, .9f);
        Line(new Vector2(x, y - .38f).Length() - .055f, .0013f, .5f);
        if (y is > .44f and < .84f)
        {
            Line(x - .026f, .002f, 1);
            for (int i = 0; i < 14; i++)
                if (x < .026f) Line(y - (.2f + .64f * Pow(2, -i / 12f)), .0014f, .7f);
        }
        if (y is > .84f and < .94f) Line(x - .034f - .06f * (y - .84f), .002f, 1);
        if (x < .036f) Line(y - .94f, .002f, 1);
        if (x < .06f) Line(y - .2f, .004f, .9f);
        if (y is > .05f and < .96f && (int)(y * 60) % 3 != 0) Line(x, .0011f, .5f);
        // Measures beside it and a border.
        if (u is > .8f and < .803f && y is > .08f and < .94f) ink = MathF.Max(ink, .6f);
        foreach (float mark in (ReadOnlySpan<float>)[.08f, .5f, .84f, .94f])
            if (u is > .74f and < .82f) Line(y - mark, .0012f, .6f);
        if (u is > .07f and < .24f && y > .66f && y < .92f && (int)(y * 100) % 3 == 0 && Sin(u * 260 + Floor(y * 100) * 2.1f) + Sin(u * 97) > -.6f) ink = MathF.Max(ink, .5f);
        float rim = MathF.Min(MathF.Min(u, 1 - u), MathF.Min(v, 1 - v));
        Line(rim - .03f, .0016f, .7f);
        float stain = .97f - .05f * Exp(-new Vector2(u - .22f, v - .8f).Length() * 9) - .06f * Exp(-rim * 40);
        return new(Vector3.Lerp(new Vector3(.93f, .89f, .78f) * stain, new(.16f, .25f, .45f), ink), 1);
    });
}
