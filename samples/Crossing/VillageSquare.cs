using static System.Numerics.Matrix4x4;

namespace MantisProject;

internal sealed partial class Village
{
    private void Church()
    {
        using var square = At(-5, 0, -44);
        const int block = 0xbba98b, slate = 0x455160;
        // Nave, aisles and the paired buttresses either side of each tracery window.
        B(0, 4.22f, -9, 10.67f, 8.63f, 16, block);
        for (int i = 0; i < 16; i++)
            B(0, 8.5f + i * .3f, -9, 10.7f - i * .667f, .33f, 16, Tint(block, 7));
        for (int side = -1; side <= 1; side += 2)
        {
            B(2.88f * side, 10.92f, -9, 7.9f, .41f, 16.48f, slate, roll: -side * .74f);
            for (int i = 0; i < 17; i++)
                B(side * (.176f + i * .336f), 13.54f - i * .306f, -9, .48f, .17f, 16.54f,
                    Tint(slate), roll: -side * .71f);
            B(side * 4.15f, 4.09f, -1, 1.59f, 5.72f, .29f, Glass);
            B(side * 4.15f, 4.09f, -.823f, .18f, 5.74f, .25f, Limestone);
            for (int i = 0; i < 4; i++)
            {
                float z = -3.11f - 3.9f * i;
                using var aisle = At(side * 5.3f, 0, z, side * Right);
                B(-1.81f, 3.6f, .22f, .72f, 7.2f, .81f, block);
                B(-1.81f, 1.4f, .42f, .96f, 3.23f, 1, Limestone);
                B(-1.81f, 7.16f, .27f, .87f, .43f, 1.07f, Chalk, pitch: .42f);
                Arch(0, 2.06f, 5.94f, .92f, .28f, Glass);
                for (int j = -1; j <= 1; j++)
                    B(j * .53f, 4.1f, .191f, .084f, 4.1f, .103f, Chalk);
                for (int j = 0; j < 5; j++)
                    B(0, 2.54f + j * .84f, .15f, 1.84f, .08f, .093f, Iron);
            }
        }

        // Four stage Norman bell tower, visible above the rooftops from the bridge.
        B(0, 9.26f, 0, 6.19f, 18.62f, 6.19f, block);
        foreach (float y in new[] { .68f, 5.83f, 11.69f, 17.9f, 18.51f })
        {
            B(0, y, 0, 6.59f, .32f, 6.59f, Chalk);
            B(0, y + .21f, 0, 6.43f, .135f, 6.43f, 0x887966);
        }
        for (int face = 0; face < 4; face++)
        {
            using var tower = At(0, 0, 0, face * Right);
            for (int side = -1; side <= 1; side += 2)
            {
                B(side * 2.64f, 9.3f, 3.22f, .68f, 18.61f, .53f, Limestone);
                B(side * 2.64f, 2.73f, 3.58f, .88f, 5.6f, .67f, block);
                B(side * 2.64f, 5.56f, 3.53f, .99f, .34f, .97f, Chalk, pitch: .31f);
                for (int i = 0; i < 23; i++)
                    B(side * 2.64f, .47f + .777f * i, 3.49f, .72f, .21f, .068f, Tint(block, 19));
            }
            using var front = At(0, 0, 3.1f);
            for (int i = 0; i < 64; i++)
                B(Vary(2.39f), 9.1f + Vary(8.62f), .022f, .49f + Vary(.29f), .314f, .071f, Tint(block, 21));
            if (face == 0)
            {
                Arch(0, .27f, 3.12f, 1.34f, .55f, Coal);
                _s.Add(models.Mesh("fanlight"), CreateTranslation(0, 3.12f, .199f));
                // Carved voussoirs repeat around the outer order of the arch.
                for (int j = 0; j < 19; j++)
                {
                    float a = MathF.PI * (j + .5f) / 19;
                    B(MathF.Cos(a) * 1.92f, 3.12f + MathF.Sin(a) * 1.92f, .196f,
                        .235f, .298f, .483f, Tint(Limestone, 16), roll: a);
                }
                for (int i = -6; i <= 6; i++)
                    Wood(.188f * i, 1.76f, .162f, .178f, 2.77f, .095f, Tint(0x674238));
                for (int i = -1; i <= 1; i += 2)
                {
                    for (int j = 0; j < 17; j++)
                    {
                        float level = j * .322f + .16f;
                        B(i * 2.64f, level, .82f, .835f, .307f, .072f, Tint(block, 14));
                        if (j < 10)
                            B(i * 1.63f, level, .371f, .61f, .309f, .116f, Tint(Limestone, 17));
                    }
                    B(i * 1.63f, 3.105f, .271f, .754f, .21f, .61f, Chalk);
                    B(i * 1.63f, .541f, .311f, .77f, .47f, .68f, Limestone);
                    B(i * 2.64f, .299f, .615f, 1.17f, .69f, .913f, 0x958470);
                    B(i * 2.64f, .672f, .615f, 1.22f, .173f, .979f, Chalk);
                    B(i * 2.64f, 3.856f, .86f, .931f, .16f, .17f, Chalk);
                    for (int j = 0; j < 3; j++)
                    {
                        B(.83f * i, 1.04f + j * .81f, .232f, .88f, .1f, .061f, Iron);
                        for (int k = 0; k < 3; k++)
                            B((.59f + k * .246f) * i, 1.04f + j * .81f, .273f, .055f, .055f, .041f, 0x917342);
                    }
                    B(.216f * i, 1.5f, .267f, .16f, .21f, .06f, Gold);
                    using var lamp = At(i * 2.64f, 0, .82f);
                    Sconce(0, 2.31f);
                }
                for (int j = 0; j < 4; j++)
                    B(0, .056f + j * .061f, 1.34f - j * .35f, 4.72f - j * .2f, .134f + j * .113f,
                        .77f, Tint(Limestone));
            }
            for (int j = -1; j <= 1; j += 2)
            {
                Arch(j * 1.02f, 6.91f, 9.59f, .678f, .237f, Coal);
                for (int i = 0; i < 9; i++)
                    Wood(j * 1.02f, 7 + i * .31f, .158f, 1.25f, .15f, .21f, Tint(0x51443c), pitch: .38f);
            }
            _s.Add(models.Mesh("dial"), CreateTranslation(0, 14.91f, .14f));
            for (int i = -4; i <= 4; i++)
                B(i * .64f, 18.15f, .24f, .28f, .58f, .52f, Limestone);
        }

        _s.Add(models.Mesh("steeple"), CreateTranslation(0, 18.65f, 0));
    }

    private void Arch(float x, float bottom, float spring, float radius, float trim, int color)
    {
        float h = spring - bottom;
        B(x, bottom + h / 2, .07f, 2 * radius, h + .037f, .1f, color);
        for (int side = -1; side <= 1; side += 2)
            B(x + side * (radius + trim / 2), bottom + h / 2, .108f, trim, h, .4f, Limestone);
        for (int i = 0; i < 13; i++)
        {
            float a = MathF.PI * (i + .5f) / 13;
            float r = radius + trim / 2;
            B(x + MathF.Cos(a) * r, spring + MathF.Sin(a) * r, .12f, trim, .247f * r, .47f, Tint(Chalk), roll: a);
            float t = i / 13f;
            B(x, spring + t * radius, .07f, 2 * radius * MathF.Sqrt(1 - t * t), radius / 12, .12f, color);
        }
    }

    private void Fountain()
    {
        using var fountain = At(-2.6f, 0, -29);
        _s.Add(models.Mesh("basin"), Identity);
        // Retain the water shader and the four animated streams between the two pools.
        for (int i = 0; i < 12; i++)
        {
            using var sector = At(0, 0, 0, i * MathF.Tau / 12);
            B(0, .31f, .812f, .83f, .37f, 1.63f, 0x57867b, mat: 2);
            B(0, 1.65f, .303f, .31f, .046f, .611f, 0x638979, mat: 2);
        }
    }

    private void FountainSpray(float seconds)
    {
        using var fountain = At(-2.6f, 0, -29);
        for (int i = 0; i < 4; i++)
        {
            using var spout = At(0, 0, 0, i * Right);
            for (int j = 0; j < 16; j++)
            {
                float t = (seconds * 1.5f + j / 16f + i * .37f) % 1;
                B(0, 2.22f + t * .4f - 2.14f * t * t, .197f + t * 1.04f, .057f, .091f + .095f * t, .061f,
                    j % 4 == 0 ? 0x728794 : 0x5f7780, pitch: -.86f * (1 - t), mat: 3);
            }
            for (int j = 0; j < 5; j++)
            {
                float t = (seconds * 2 + j * .2f) % 1;
                B(.159f * MathF.Sin(j * 4), .48f + t * (1 - t) * .57f, 1.2f + .31f * t, .041f, .067f, .042f, 0xb1d0c7);
            }
        }
    }
}
