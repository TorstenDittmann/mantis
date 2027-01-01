using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>The street faces +Z. The diner has its own facade, upstairs flats and hand-bent neon.</summary>
internal static class Diner
{
    private static readonly Vector4 Chrome = new(.49f, .57f, .64f, 1), Dark = new(.018f, .032f, .047f, 1);
    private static readonly Vector4 Mint = new(.008f, .84f, .78f, 1), Rose = new(1, .024f, .135f, 1);

    public static void Build(Kit k)
    {
        for (int j = 0; j < 3; j++)
        {
            Houses.Build(k, new(17 + j, Houses.Tenants, 9, 11, 5, false, false), Matrix4x4.CreateTranslation(-14.4f - j * 9, .12f, -.4f));
            Houses.Build(k, new(36 + j, j == 0 ? Houses.Old : Houses.Brick, 9, 11, 4, false, false), Matrix4x4.CreateTranslation(5.4f + j * 9, .12f, -.3f));
        }
        k.At = Matrix4x4.Identity;
        // The neighboring shops have closed. Only their signs are still on.
        k.Lamps.Clear();
        k.Box("road", -36, -.1f, 2.36f, 36, 0, 12, Vector4.One, "bfulr");
        k.Box("paving", -36, -.04f, -1, 36, .12f, 2.37f, new(.23f, .23f, .26f, 1));
        k.Box("paving", -36, 0, 2.37f, 36, .13f, 2.54f, new(.47f, .45f, .41f, 1));
        k.Box("brick", -5.4f, .12f, -1, 5.4f, 14, -.02f, new(.22f, .086f, .066f, 1));
        for (int row = 0; row < 3; row++)
        {
            float y = 4.45f + 3 * row;
            for (int col = 0; col < 5; col++)
            {
                float x = (col - 2) * 2.1f;
                float seed = (.29f + .37f * col + .45f * row) % 1;
                k.Box("frame", x - .76f, y - .08f, 0, x + .76f, y + 2, .04f, Dark);
                k.Pane(x - .66f, y, x + .66f, y + 1.9f, .055f, 9 + (row + col) % 6, seed, x - 1.6f, y - .65f, 3.2f, 2.8f);
                k.Box("frame", x - .028f, y, .06f, x + .028f, y + 1.9f, .1f, Dark);
                k.Box("frame", x - .68f, y + 1.36f, .06f, x + .68f, y + 1.41f, .1f, Dark);
                k.Box("paving", x - .85f, y - .13f, .02f, x + .85f, y, .22f, new(.33f, .27f, .21f, 1));
            }
        }

        // A continuous dining room behind the two banks of windows and the door.
        k.Pane(-5.25f, .14f, 5.25f, 2.91f, .1f, 1, 2.3f, -5.25f, .12f, 10.5f, 2.9f);
        foreach (int sign in new[] { -1, 1 })
        {
            k.Box("steel", .83f * sign, .12f, .12f, 5.4f * sign, .88f, .3f, Chrome);
            for (int j = 0; j < 6; j++)
            {
                float y = .24f + .101f * j;
                k.Box("steel", .83f * sign, y, .3f, 5.4f * sign, y + .027f, .34f, Chrome);
            }
            k.Box("neon", .83f * sign, .795f, .33f, 5.32f * sign, .825f, .36f, Rose);
            k.Box("steel", .76f * sign, .86f, .1f, 5.4f * sign, .91f, .39f, Chrome);
            k.Box("neon", .78f * sign, 2.58f, .2f, 5.33f * sign, 2.607f, .23f, Mint);
            for (int j = 0; j <= 3; j++)
            {
                float x = (.79f + 1.5f * j) * sign;
                k.Box("steel", x - .044f, .14f, .1f, x + .044f, 2.91f, .28f, Chrome);
            }
            // Pendant lamps over the counter.
            for (int j = 0; j < 3; j++)
            {
                float x = (1.54f + j * 1.5f) * sign;
                k.Pipe("frame", new(x, 2.29f, .17f), new(x, 2.88f, .17f), .012f, Dark);
                k.Box("frame", x - .19f, 2.19f, .12f, x + .19f, 2.31f, .19f, Dark);
                k.Box("bulb", x - .165f, 2.15f, .12f, x + .165f, 2.19f, .19f, new(2100, 0, 0, 1));
            }
            k.Lamp(new(3.1f * sign, 1.45f, .9f), new(1.35f, .5f, .2f), 5);
            k.Lamp(new(4.3f * sign, 2.8f, 1.54f), new(.08f, 2.8f, 4.8f), 6);
            k.Lamp(new(1.85f * sign, 3.7f, 1.63f), new(3, .06f, .82f), 6);
            StreetLamp(k, 5.9f * sign);
        }
        k.Box("steel", -.81f, 2.49f, .12f, .81f, 2.91f, .32f, Chrome);
        k.Box("steel", -.76f, .13f, .12f, .76f, .43f, .27f, Chrome);
        k.Pipe("steel", new(.56f, .79f, .29f), new(.56f, 1.49f, .29f), .036f, Chrome);
        k.Box("frame", -5.4f, 2.89f, 0, 5.4f, 4.05f, 1.14f, Dark);
        foreach (float y in new[] { 2.89f, 3.96f })
        {
            k.Box("steel", -5.44f, y, .04f, 5.44f, y + .09f, 1.2f, Chrome);
            k.Box("neon", -5.43f, y + .022f, 1.2f, 5.43f, y + .063f, 1.24f, Mint);
        }
        Sign(k);
        Counter(k);
        // Light from the opposite storefront catches the side of passing cars.
        k.Lamp(new(-2.6f, 3.8f, 7.9f), new(26, 13, 6), 8);
        k.Lamp(new(3.2f, 3.1f, 8.2f), new(4, 12, 21), 8);
        Grate(k, -3.3f);
        Grate(k, 7.2f);
    }

    private static void Counter(Kit k)
    {
        // The countertop and the stools hide the bottom of the panorama.
        foreach (int side in new[] { -1, 1 })
        {
            k.Box("frame", .86f * side, 1.03f, .11f, 5.24f * side, 1.13f, .19f, Dark);
            k.Box("steel", .86f * side, 1.05f, .19f, 5.24f * side, 1.08f, .21f, Chrome);
            for (int j = 0; j < 6; j++)
            {
                float x = (1.18f + .745f * j) * side;
                k.Box("frame", x - .18f, .89f, .22f, x + .18f, 1.22f, .24f, new(.31f, .016f, .021f, 1));
                k.Box("steel", x - .18f, 1.21f, .22f, x + .18f, 1.23f, .25f, Chrome);
            }
        }
        // A hanging OPEN sign. Coordinates are in tenths of a metre.
        k.Box("frame", 2.43f, 1.46f, .24f, 3.65f, 1.94f, .3f, Dark);
        foreach (float x in new[] { 2.52f, 3.56f })
            k.Pipe("frame", new(x, 1.93f, .28f), new(x, 2.55f, .28f), .009f, Dark);
        void Tube(float x, float y, float endX, float endY) =>
            k.Pipe("neon", new(2.51f + x * .1f, 1.56f + y * .1f, .34f),
                new(2.51f + endX * .1f, 1.56f + endY * .1f, .34f), .013f, Rose);
        Tube(0, 0, 0, 3); Tube(0, 3, 1.8f, 3); Tube(1.8f, 3, 1.8f, 0); Tube(1.8f, 0, 0, 0);
        Tube(3, 0, 3, 3); Tube(3, 3, 4.7f, 3); Tube(4.7f, 3, 4.7f, 1.5f); Tube(4.7f, 1.5f, 3, 1.5f);
        Tube(6, 0, 6, 3); Tube(6, 0, 7.6f, 0); Tube(6, 1.5f, 7.4f, 1.5f); Tube(6, 3, 7.6f, 3);
        Tube(8.7f, 0, 8.7f, 3); Tube(8.7f, 3, 10.5f, 0); Tube(10.5f, 0, 10.5f, 3);
        k.Lamp(new(3, 1.68f, .6f), new(.6f, .008f, .06f), 1.6f);
    }

    private static void StreetLamp(Kit k, float x)
    {
        k.Pipe("frame", new(x, .12f, 2.15f), new(x, 4.3f, 2.15f), .069f, Dark, 12);
        k.Pipe("steel", new(x, .12f, 2.15f), new(x, .58f, 2.15f), .13f, Chrome, 12);
        k.Pipe("frame", new(x, 4.23f, 2.15f), new(x, 4.23f, 3.15f), .056f, Dark);
        k.Pipe("frame", new(x, 4.15f, 3.13f), new(x, 4.29f, 3.13f), .32f, Dark, 16);
        k.Pipe("bulb", new(x, 3.86f, 3.13f), new(x, 4.16f, 3.13f), .15f, new(2350, 0, 0, 1), 16);
        k.Lamp(new(x, 3.84f, 3.13f), ShaderPrimitives.BlackbodyColor(2350) * 3.8f, 9);
    }

    private static void Grate(Kit k, float x)
    {
        k.Box("frame", x - .53f, .12f, 1.77f, x + .53f, .134f, 2.34f, Dark);
        for (int j = -6; j <= 6; j++)
            k.Box("steel", x + j * .08f, .134f, 1.78f, x + j * .08f + .029f, .15f, 2.33f, Chrome);
        // One transparent plume with UV in [0,1] above the grate.
        k.At = Matrix4x4.CreateScale(3, 2.55f, 1) * Matrix4x4.CreateTranslation(x - 1.5f, .15f, 2.1f);
        k.Box("steam", 0, 0, -.01f, 1, 1, 0, new(.53f, .68f, .88f, 1), "btlru");
        k.At = Matrix4x4.Identity;
    }

    private static void Sign(Kit k)
    {
        // Each stroke is a run of neon tubing, in a 4 by 6 letter cell.
        void Stroke(int letter, params int[] points)
        {
            Vector3 At(int xy) => new((letter - 3.5f) * .84f + (xy / 10 - 2) * .125f, 3.135f + xy % 10 * .11f, 1.24f);
            for (int j = 1; j < points.Length; j++)
                k.Pipe("neon", At(points[j - 1]), At(points[j]), .028f, Rose, 8);
        }
        Stroke(0, 0, 6, 23, 46, 40);
        Stroke(1, 20, 26);
        Stroke(2, 0, 6, 26, 45, 41, 20, 0);
        Stroke(3, 0, 6, 40, 46);
        Stroke(4, 20, 26);
        Stroke(5, 45, 36, 16, 5, 1, 10, 30, 41, 43, 23);
        Stroke(6, 0, 6);
        Stroke(6, 3, 43);
        Stroke(6, 40, 46);
        Stroke(7, 6, 46);
        Stroke(7, 26, 20);
        foreach (int side in new[] { -1, 1 })
            for (int j = -1; j <= 1; j++)
            {
                float y = 3.47f + j * .135f;
                k.Pipe("neon", new((3.6f + .18f * Abs(j)) * side, y, 1.21f), new(5.14f * side, y, 1.21f), .017f, Rose);
            }
    }
}
