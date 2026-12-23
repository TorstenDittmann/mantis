using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>A spray of scanned leaves, and the two pictures that are drawn: a plan on paper and a cobweb.</summary>
internal static class Pictures
{
    private const int Clamp = 33071;
    public static readonly SurfaceMaps Leaves = new(new TextureMap(Spray(), WrapS: Clamp, WrapT: Clamp), Alpha: AlphaMode.Mask, Cutoff: .45f, DoubleSided: true);
    public static readonly SurfaceMaps Plan = new(new TextureMap(Drawing(), WrapS: Clamp, WrapT: Clamp, Anisotropy: 8), DoubleSided: true);

    public static readonly SurfaceMaps Web = new(new TextureMap(Cobweb(), WrapS: Clamp, WrapT: Clamp), Alpha: AlphaMode.Blend, DoubleSided: true);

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
        Atlas color = Finishes.Picture("surfaces/leaves-color.jpg"), mask = Finishes.Picture("surfaces/leaves-mask.jpg");
        for (int i = 0; i < color.Pixels.Length; i += 4) color.Pixels[i + 3] = mask.Pixels[i];
        return color;
    }

    /// <summary>A web in the upper left corner: threads from the corner, sagging ones between them, and gaps.</summary>
    private static Atlas Cobweb() => Paint(512, (u, v) =>
    {
        float r = new Vector2(u, v).Length(), a = Atan2(v, u) / (PI / 2), thread = 0;
        for (int i = 0; i <= 9; i++)
        {
            float at = (i + .35f * Sin(i * 5.1f)) / 9;
            thread = MathF.Max(thread, .8f * Math.Clamp(1.5f - Abs(a - at) * r * 1.57f * 512 / 1.1f, 0, 1));
        }
        float cell = a * 9 % 1, sag = r * (1 + .11f * 4 * cell * (1 - cell)) * 15 + .5f * Sin(Floor(a * 9) * 2.7f), ring = Abs(sag - Round(sag));
        if (Sin(Round(sag) * 7.3f + Floor(a * 9) * 3.9f) > -.45f) thread = MathF.Max(thread, .55f * Math.Clamp(1.4f - ring / 15 * 512 / 1.1f, 0, 1));
        // Dust thickens it toward the corner.
        float film = .13f * Exp(-r * 4) * (.6f + .4f * Sin(u * 61 + Sin(v * 43) * 2));
        float reach = Math.Clamp((.86f + .12f * Sin(a * 11) - r) * 9, 0, 1);
        return new(1, 1, 1, MathF.Max(0, MathF.Max(thread * .5f, film)) * reach);
    });

    /// <summary>The plan of a small guitar in blue pencil: its outline, sound hole, frets and measures.</summary>
    private static Atlas Drawing() => Paint(1024, (u, v) =>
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
        // Folded twice, handled with oily fingers, and a cup stood on it.
        float cup = Abs(new Vector2(u - .74f, v - .8f).Length() - .085f), fold = MathF.Min(Abs(u - .5f), MathF.Min(Abs(v - .33f), Abs(v - .67f)));
        float stain = .97f - .09f * Exp(-new Vector2(u - .22f, v - .8f).Length() * 9) - .14f * Exp(-rim * 34) - .16f * Exp(-cup * 330) * (.6f + .4f * Sin(u * 40 + v * 23)) - .1f * Exp(-fold * 420) + .04f * Exp(-Abs(fold - .004f) * 500)
            - .035f * Sin(u * 13 + Sin(v * 9) * 2) * Sin(v * 11 + Sin(u * 7) * 2);
        return new(Vector3.Lerp(new Vector3(.93f, .89f, .78f) * stain, new(.16f, .25f, .45f), ink), 1);
    });
}
