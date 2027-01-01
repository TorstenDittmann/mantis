using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>Fine pigment in the climber's two texture sheets. Applied once, before mipmaps are built.</summary>
internal static class Portrait
{
    // The portrait lies on its side, with the nose pointing toward increasing x.
    public static void Skin(Atlas sheet)
    {
        var random = new Random(315);
        // Preserve the irregular lip outline from the photograph. The sun and skin
        // scattering wash out the difference between the lips and surrounding skin.
        for (int y = 884; y < 1164; y++)
            for (int x = 1450; x < 1640; x++)
            {
                int p = (y * sheet.Width + x) * 4;
                float u = (x - 1536) / 93f, v = (y - 1024) / 140f;
                float red = Math.Clamp((sheet.Pixels[p] - sheet.Pixels[p + 1] - 43) / 35f, 0, 1);
                float lip = red * Math.Clamp(2 * (1 - u * u - v * v), 0, 1);
                sheet.Pixels[p] = (byte)Round(sheet.Pixels[p] * (1 - .08f * lip));
                sheet.Pixels[p + 1] = (byte)Round(sheet.Pixels[p + 1] * (1 - .36f * lip));
                sheet.Pixels[p + 2] = (byte)Round(sheet.Pixels[p + 2] * (1 - .22f * lip));
            }

        foreach (int side in new[] { -1, 1 })
        {
            // A sparse band of freckles across each cheek and the bridge of the nose.
            for (int i = 0; i < 115; i++)
            {
                float across = random.NextSingle();
                float y = 1024 + side * (18 + 337 * across);
                float x = 1265 - 55 * across + 82 * (random.NextSingle() + random.NextSingle() - 1);
                float radius = 1.8f + 6 * Pow(random.NextSingle(), 3);
                float darkness = .06f + .18f * random.NextSingle();
                Spot(sheet, x, y, radius, radius * (.65f + .6f * random.NextSingle()), darkness);
            }
            // A soft crease under the lower eyelid, fading out at both ends.
            for (int i = 0; i <= 90; i++)
            {
                float t = i / 90f;
                Spot(sheet, 1170 + 48 * Sin(PI * t) - 20 * t, 1024 + side * (50 + 167 * t), 14, 5, .05f * Sin(PI * t));
            }
        }
    }

    private static void Spot(Atlas sheet, float x, float y, float width, float height, float depth)
    {
        for (int row = (int)(y - height); row <= y + height; row++)
            for (int col = (int)(x - width); col <= x + width; col++)
            {
                float u = (col - x) / width, v = (row - y) / height;
                float fade = Max(0, 1 - u * u - v * v);
                Tint(sheet, col, row, -depth * fade * fade);
            }
    }

    public static void Eyes(Atlas sheet)
    {
        // Both irises already have radial fibres. Open up their amber midtones while keeping
        // the pupil dark and defining the limbal ring. Reflections come from the wet material.
        foreach (var (cx, cy) in new[] { (296, 729), (723, 305) })
            for (int y = cy - 126; y <= cy + 126; y++)
                for (int x = cx - 126; x <= cx + 126; x++)
                {
                    float r = Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
                    float iris = Math.Clamp((r - 39) / 14, 0, 1) * Math.Clamp((109 - r) / 24, 0, 1);
                    float rim = Max(0, 1 - Abs(r - 112) / 13);
                    Tint(sheet, x, y, .24f * iris - .21f * rim);
                }
    }

    private static void Tint(Atlas sheet, int x, int y, float amount)
    {
        int p = (y * sheet.Width + x) * 4;
        for (int c = 0; c < 3; c++)
        {
            byte value = sheet.Pixels[p + c];
            sheet.Pixels[p + c] = (byte)Min(255, Round(value * (1 + amount)));
        }
    }
}
