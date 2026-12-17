namespace MantisProject;

internal sealed partial class Village
{
    private void MarketAndCottages()
    {
        Bicycle();
        Wayfinder();
        Barrel(4.77f, .10f, 6.41f);
        Barrel(4.66f, .10f, 5.64f);
        Barrel(-4.54f, .10f, -16.27f);
        Barrel(-7.52f, 0, -27.29f);
        Barrel(-7.14f, 0, -27.93f);
        Barrel(7.62f, 0, -28.7f);
        Bench(-4.52f, .1f, 5.38f, Right);
        Bench(-4.47f, .1f, -2.24f, Right);
        Bench(4.46f, .1f, -19.11f, -Right);
        Bench(8.24f, 0, -33.34f, -Right);
        Bench(-8.22f, 0, -33.45f, Right);
        Bench(-10.01f, 0, -34.68f, MathF.PI);
        Ivy(-5.29f, 7.19f, Right, 6.61f);
        Ivy(-5.29f, 7.28f, 0, 4.24f);
        Ivy(5.61f, 7.09f, 0, 4.07f);
        Ivy(5.12f, .025f, -Right, 5.78f);
        Ivy(-5.4f, -17.27f, Right, 5.89f);
        Ivy(5.18f, -23.13f, MathF.PI, 5.24f);
        Ivy(-5.57f, -23.12f, MathF.PI, 3.91f);
        Ivy(-.18f, -40.67f, 0, 5.88f);
        Ivy(-10.37f, -41.72f, 0, 6.08f);

        // Fallen leaves and a pair of stone urns mark the west doors.
        for (int side = -1; side <= 1; side += 2)
        {
            float x = -5 + 3.67f * side;
            B(x, .176f, -39.7f, .64f, .392f, .64f, Limestone);
            B(x, .393f, -39.7f, .79f, .158f, .79f, Chalk);
            Flowers(x, .545f, -39.7f, .728f);
            Flowers(x, .547f, -39.93f, .641f);
            for (int i = 0; i < 71; i++)
            {
                float dx = 10 * side + Vary(7.56f), z = -33 + Vary(6.08f);
                B(dx, .013f, z, .113f + Vary(.04f), .017f, .069f, Tint(Pick(Ochre, 0x968447), 21), Vary(3));
            }
        }

        // Moss and pockets of grass grow out from the joins between the houses.
        foreach (float x in new[] { -1, 1 })
        {
            foreach (float z in new[] { 7.45f, -.25f, -17.33f, -23.18f })
            {
                for (int i = 0; i < 24; i++)
                {
                    float h = .21f + Vary(.127f);
                    B(x * (4.87f + Vary(.36f)), .07f + h / 2, z + Vary(.46f), .075f, h, .071f,
                        Tint(Moss, 21), Vary(3), Vary(.35f), Vary(.45f), 1);
                }
            }
            for (int i = 0; i < 9; i++)
            {
                float z = 6.78f - 3.31f * i;
                if (z < -7.8f && z > -10.3f) continue;
                B(x * 3.931f, .009f, z, .154f, .015f, .46f, Iron);
                for (int j = -2; j <= 2; j++)
                    B(x * 3.931f, .015f, z + .077f * j, .107f, .01f, .047f, 0x262627);
            }
            // Scorched timbers, slate and brick dust just outside the roadblock.
            for (int i = 0; i < 43; i++)
            {
                float w = .109f + Vary(.082f);
                B(x * (4.44f + Vary(.42f)), .131f + Vary(.043f), -6.95f + Vary(.84f),
                    w, w, w * 1.55f, Tint(Pick(Brick, 0x57453d)), Vary(3), Vary(.36f), Vary(.24f));
            }
            for (int i = 0; i < 6; i++)
                Wood(4.55f * x + Vary(.3f), .18f, -10.77f + Vary(.36f), .121f, .129f, 1.23f,
                    Tint(0x664f3b), yaw: Vary(.55f), pitch: Vary(.16f));
        }
        // Low drystone garden walls frame the pair of houses facing the river.
        for (int side = -1; side <= 1; side += 2)
        {
            for (int i = 0; i < 15; i++)
            {
                float x = side * (6.23f + i * .732f);
                for (int j = 0; j < 3; j++)
                    B(x + j % 2 * .289f, .124f + .247f * j, 9.13f, .723f, .24f, .4f + Vary(.064f), Tint(0x9b8972, 18));
                B(x, .782f, 9.13f, .713f, .107f, .512f, Tint(Limestone));
                if (i % 3 == 0)
                    for (int j = 0; j < 9; j++)
                        B(x + Vary(.42f), .88f + Vary(.15f), 9.1f + Vary(.19f), .26f, .24f, .26f, Tint(Moss, 17), Vary(2), mat: 1);
            }
            B(6.05f * side, .52f, 9.13f, .63f, 1.18f, .64f, Limestone);
            B(6.05f * side, 1.19f, 9.13f, .78f, .18f, .781f, Chalk);
        }
    }

    private void Wayfinder()
    {
        using var post = At(-4.61f, .1f, 8.62f, .22f);
        Wood(0, 1.12f, 0, .124f, 2.36f, .124f, 0x735b46);
        Wood(0, 1.94f, 0, 1.5f, .374f, .127f, Cream);
        for (int i = 0; i < 5; i++)
            Wood(-.765f - i * .047f, 1.94f, 0, .052f, .351f - i * .073f, .127f, Cream);
        Letters("CAEN", -.09f, 1.94f, .07f, .051f, 0x262d35);
        B(.56f, 1.94f, .068f, .329f, .377f, .031f, Red);
        Wood(.05f, 1.514f, -.082f, 1.12f, .31f, .14f, Teal, roll: -.043f);
        using var back = At(0, 0, 0, MathF.PI);
        Letters("CAEN", .09f, 1.94f, .07f, .051f, 0x262d35);
        B(-.56f, 1.94f, .068f, .329f, .377f, .031f, Red);
    }

    private void Ivy(float x, float z, float yaw, float height)
    {
        using var corner = At(x, 0, z, yaw);
        int steps = (int)(height / .145f);
        for (int i = 0; i < steps; i++)
        {
            float t = i / (float)steps;
            float y = t * height + .12f;
            float dx = .127f * MathF.Sin(t * 12);
            Wood(dx, y, .082f, .085f, .3f, .069f, Tint(0x4f5130));
            for (int j = 0; j < 4; j++)
            {
                float size = .216f + Vary(.086f);
                int leaf = Tint(j == 0 ? 0x719448 : 0x43633a, 19);
                B(dx + Vary(.345f * (1 - .32f * t)), y + Vary(.14f), .135f + Vary(.127f),
                    size, size * .777f, size, leaf, Vary(.72f), Vary(.37f), Vary(.41f), 1);
            }
        }
    }

    private void Bench(float x, float y, float z, float yaw)
    {
        using var seat = At(x, y, z, yaw);
        for (int side = -1; side <= 1; side += 2)
        {
            B(.75f * side, .439f, -.247f, .063f, .949f, .066f, Iron, pitch: -.096f);
            B(.75f * side, .196f, .186f, .067f, .414f, .069f, Iron);
            B(.75f * side, .381f, 0, .066f, .046f, .595f, Iron);
        }
        for (int i = -1; i <= 1; i++)
            Wood(0, .422f, .167f * i, 1.878f, .051f, .157f, Tint(Walnut));
        for (int j = 0; j < 2; j++)
            Wood(0, .642f + j * .176f, -.241f - j * .026f, 1.878f, .132f, .062f, Tint(Walnut));
    }

    private void Barrel(float x, float y, float z)
    {
        using var cask = At(x, y, z);
        for (int i = 0; i < 12; i++)
        {
            using var stave = At(0, 0, 0, i * MathF.Tau / 12);
            Wood(0, .427f, .29f, .168f, .427f, .06f, Tint(0x936240));
            for (int side = -1; side <= 1; side += 2)
            {
                Wood(0, .427f + side * .302f, .261f, .157f, .256f, .067f, Tint(0x936240), pitch: -.201f * side);
                B(0, .427f + side * .326f, .303f, .164f, .061f, .027f, Iron);
            }
            B(0, .427f, .32f, .172f, .057f, .024f, Iron);
        }
        for (int i = -2; i <= 2; i++)
            Wood(.094f * i, .814f, 0, .093f, .055f, .535f - i * i * .038f, Tint(0x8f6144));
    }

    private void Bicycle()
    {
        // An abandoned roadster propped against the first cottage.
        using var cycle = At(-4.87f, .106f, 1.66f, Right, -.164f);
        for (int side = -1; side <= 1; side += 2)
        {
            using var wheel = At(side * .572f, .364f, 0);
            for (int i = 0; i < 18; i++)
            {
                using var spoke = At(0, 0, 0, roll: i * MathF.Tau / 18);
                B(0, .342f, 0, .13f, .054f, .058f, 0x282422);
                B(0, .313f, 0, .116f, .012f, .041f, 0xada79d);
                if (i % 2 == 0) B(0, .162f, 0, .013f, .31f, .012f, Iron);
            }
        }
        void Tube(float x1, float y1, float x2, float y2) =>
            _s.Beam(new(x1, y1, .031f), new(x2, y2, .031f), .043f, .041f, 0x394a42);
        Tube(-.57f, .36f, -.07f, .296f);
        Tube(-.57f, .36f, -.248f, .83f);
        Tube(-.07f, .29f, -.298f, .968f);
        Tube(-.251f, .829f, .395f, .829f);
        Tube(-.07f, .29f, .409f, .779f);
        Tube(.57f, .357f, .325f, 1.047f);
        B(-.281f, .991f, 0, .247f, .079f, .132f, Oak);
        B(.325f, 1.055f, 0, .052f, .044f, .417f, Iron);
        B(-.07f, .29f, .058f, .167f, .16f, .049f, Iron);
        B(-.138f, .223f, .091f, .065f, .079f, .137f, Iron);
    }
}
