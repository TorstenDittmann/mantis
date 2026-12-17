using System.Numerics;

namespace MantisProject;

internal sealed partial class Village
{
    private void House(float x, float z, float yaw, float w, float d, int floors, int wall, int paint,
        int roof, bool timber, int id, bool showEnd)
    {
        using var home = At(x, 0, z, yaw);
        float eaves = floors * 2.86f + .35f;
        float rise = d * (timber ? .48f : .401f);
        bool near = id <= 8;
        B(0, eaves / 2 - .1f, -d / 2, w, eaves + .2f, d, wall);
        B(0, .26f, -d / 2, w + .13f, .68f, d + .13f, 0x877563);
        B(0, .61f, -d / 2, w + .15f, .1f, d + .155f, Tint(Limestone));
        B(0, eaves - .18f, -d / 2, w + .23f, .22f, d + .2f, timber ? Oak : Limestone);
        Wood(0, eaves - .035f, -d / 2, w + .39f, .11f, d + .35f);
        for (int i = 1; i < floors; i++)
            B(0, i * 2.86f + .23f, -d / 2, w + .15f, .18f, d + .15f, timber ? Oak : Tint(Limestone));
        Facade(w, floors, wall, paint, timber, id, near);

        for (int side = -1; side <= 1; side += 2)
        {
            bool river = showEnd && (id == 0 && side == -1 || id == 1 && side == 1);
            bool square = showEnd && (id == 6 && side == 1 || id == 7 && side == -1);
            using var end = At(side * w / 2, 0, -d / 2, side * Right);
            for (int i = 0; i < 13; i++)
                B(0, eaves + rise * (i + .5f) / 13, -w / 4, d * (13 - i) / 13,
                    rise / 13 + .008f, w / 2, wall);
            if (river || square)
            {
                Facade(d, floors, wall, paint, timber, -1, true);
                if (timber)
                {
                    Wood(0, eaves, .066f, d, .22f, .17f);
                    for (int i = -2; i <= 2; i++)
                    {
                        float h = rise * (1 - Math.Abs(i) * .27f);
                        Wood(i * d * .135f, eaves + h / 2, .063f, .14f, h, .14f);
                    }
                    for (int i = -1; i <= 1; i += 2)
                        _s.Beam(new(i * d * .48f, eaves, .095f), new(0, eaves + rise, .095f), .16f, .15f, Oak, 6);
                }
                Window(0, eaves + rise * .36f, .73f, .95f, paint, false, true, false);
            }
        }
        Roof(w, d, eaves, rise, roof, near, id);
        if (near || id == 8)
        {
            using var back = At(0, 0, -d, MathF.PI);
            for (int floor = 0; floor < floors; floor++)
                for (int side = -1; side <= 1; side += 2)
                    Window(side * w * .24f, 1.7f + floor * 2.86f, .88f, 1.44f, paint, false, false, false);
        }
    }

    private void Facade(float w, int floors, int wall, int paint, bool timber, int id, bool near)
    {
        float h = floors * 2.86f + .35f;
        bool shop = id is 1 or 2 or 4 or 9 or 11;
        bool hall = id == 8;
        int cols = hall ? 4 : 3;
        float bay = w / cols;
        // Rough stones poking through old limewash. Corners alternate long
        // and short quoins, with darker staining toward the foot of the wall.
        int rows = near ? 18 : 11;
        for (int i = 0; i < rows; i++)
        {
            float y = (i + .5f) * h / rows;
            if (timber && y > 3.04f) continue;
            for (int side = -1; side <= 1; side += 2)
            {
                float length = i % 2 == 0 ? .54f : .34f;
                B(side * (w / 2 - length / 2), y, .039f, length, h / rows - .023f, .103f, Tint(Limestone, 25));
            }
            for (int j = 0; j < (near ? 6 : 2); j++)
            {
                float x = Vary(w / 2 - .49f);
                int stone = y < .62f ? Tint(0x807365, 18) : Tint(wall, 23);
                B(x, y + Vary(.04f), y < .62f ? .068f : .006f, .4f + Vary(.24f),
                    .21f + Vary(.08f), .036f, stone);
            }
        }

        if (timber)
        {
            for (int i = 0; i <= cols; i++)
            {
                float x = i * bay - w / 2;
                Wood(x, (h + 3) / 2, .075f, .17f, h - 3, .18f);
                if (i == 0 || i == cols) Wood(x, 1.55f, .067f, .21f, 3.1f, .17f);
                if (i == cols) continue;
                for (int j = 1; j < floors; j++)
                {
                    float y = .27f + 2.86f * j;
                    Wood(x + bay / 2, y + .69f, .057f, bay, .11f, .124f);
                    Wood(x + bay / 2, y + 2.22f, .053f, bay, .11f, .115f);
                    for (int side = -1; side <= 1; side += 2)
                        _s.Beam(new(x + bay / 2, y, .063f), new(x + bay / 2 + side * bay * .44f,
                            y + .7f, .063f), .121f, .14f, Tint(Oak), 6);
                }
            }
        }

        for (int floor = 0; floor < floors; floor++)
            for (int col = 0; col < cols; col++)
            {
                float x = (col + .5f) * bay - w / 2;
                float y = 1.69f + floor * 2.86f;
                if (floor == 0)
                {
                    if (shop) continue;
                    if (col == 1 && id != -1)
                    {
                        Door(x, paint, hall);
                        continue;
                    }
                }
                bool broken = id == 5 && col == 2 || id == 3 && col == 0 && floor == 0;
                if (broken)
                {
                    B(x, y, .14f, 1.23f, 1.65f, .1f, 0x292220);
                    for (int i = 0; i < 3; i++)
                        Wood(x + Vary(.13f), y + (i - 1) * .38f, .215f + i * .04f, 1.43f, .15f,
                            .04f, Tint(Walnut), roll: Vary(.43f));
                    for (int i = 0; i < 12; i++)
                        B(x + Vary(.8f), y + Vary(1.03f), .119f, .15f + Vary(.08f), .12f, .056f, Tint(0x52403a));
                }
                else
                {
                    bool flower = near && (id is 0 or 1 or 4 or 6 or 8) && (col + floor) % 2 == 0;
                    Window(x, y, MathF.Min(1.04f, bay * .46f), 1.45f, paint, near || hall, near, flower);
                }
            }

        if (shop) Shop(w, paint, id);
        if (hall)
        {
            B(0, 2.95f, .219f, 5.03f, .56f, .26f, 0x364854);
            Letters("MAIRIE", 0, 2.97f, .359f, .069f, Cream);
            B(0, 3.32f, .127f, 5.28f, .16f, .61f, Cream);
            for (int side = -1; side <= 1; side += 2)
            {
                B(side * 1.93f, 2.951f, .359f, .165f, .165f, .064f, Gold, roll: .785f);
                B(side * 1.44f, 2.95f, .351f, .591f, .032f, .032f, Gold);
            }
            Sconce(-2.21f, 1.935f);
            Sconce(-.09f, 1.935f);
            for (int i = 0; i < 3; i++)
                B(0, .045f + i * .061f, 1.1f - i * .35f, 5.6f - i * .27f, .14f + i * .1f, .55f, Tint(Limestone));
        }
        if (near)
        {
            float side = id % 2 == 0 ? -1 : 1;
            float pipe = side * (w / 2 - .16f);
            B(pipe, h / 2, .22f, .092f, h, .094f, 0x625d55);
            for (int i = 0; i < 4; i++) B(pipe, .41f + i * 1.51f, .18f, .13f, .093f, .21f, Iron);
            Sconce(-side * (w / 2 - .3f), 2.14f);
        }
    }

    private void Window(float x, float y, float w, float h, int paint, bool shutters, bool near, bool flower)
    {
        using var frame = At(x, y, .095f);
        B(0, 0, 0, w + .28f, h + .26f, .14f, Tint(Limestone));
        B(0, 0, .063f, w + .074f, h + .061f, .093f, Walnut);
        B(0, 0, .102f, w - .037f, h - .028f, .03f, Tint(Glass, 10));
        if (near)
        {
            bool lit = _random.Next(6) == 0;
            for (int j = -1; j <= 1; j++)
                for (int side = -1; side <= 1; side += 2)
                    B(side * w * .242f, j * h * .318f, .118f, w * .433f, h * .299f, .016f,
                        lit ? Tint(0xe39f55, 31) : Tint(j > 0 ? 0x637478 : 0x3c484b, 12), mat: lit ? 3 : 0);
            for (int side = -1; side <= 1; side += 2)
                Wood(0, side * h / 6, .135f, w, .041f, .039f, Cream);
        }
        else Wood(0, 0, .113f, w, .053f, .069f, Chalk);
        Wood(0, 0, .138f, .066f, h, .042f, Cream);
        B(0, -.5f * h - .089f, .065f, w + .42f, .15f, .42f, Chalk);
        if (shutters)
            for (int side = -1; side <= 1; side += 2)
            {
                float width = w * .412f;
                float sx = side * (w / 2 + width / 2 + .05f);
                Wood(sx, 0, .095f, width, h, .082f, Tint(paint));
                if (!near) continue;
                for (int i = -1; i <= 1; i += 2)
                {
                    Wood(sx + i * width * .36f, 0, .14f, .052f, h, .047f, paint);
                    Wood(sx, i * h * .372f, .151f, width, .108f, .05f, paint);
                    B(sx - side * width * .24f, i * h * .372f, .188f, width * .55f, .04f, .025f, Iron);
                }
                for (int i = -2; i <= 2; i++)
                    Wood(sx, .154f * i, .137f, width * .81f, .096f, .039f, Tint(paint), pitch: .32f);
            }
        if (flower) Flowers(0, -h / 2, .36f, w);
    }

    private void Door(float x, int paint, bool hall = false, bool shop = false)
    {
        using var door = At(x, 0, .12f);
        B(0, 1.3f, -.036f, 1.66f, 2.52f, .22f, Tint(Chalk));
        B(0, 1.27f, .054f, 1.37f, 2.39f, .123f, Coal);
        for (int i = -3; i <= 3; i++)
            Wood(i * .17f, 1.13f, .121f, .162f, 2.04f, .083f, Tint(paint));
        for (int side = -1; side <= 1; side += 2)
        {
            Wood(.55f * side, 1.12f, .166f, .122f, 2.08f, .052f, paint);
            B(.27f * side, 1.56f, .17f, .388f, .868f, .03f, Glass);
            for (int j = 0; j < 2; j++)
                Wood(.27f * side, 1.39f + j * .32f, .204f, .399f, .035f, .053f, Chalk);
        }
        Wood(0, 1.035f, .193f, 1.15f, .16f, .066f, paint);
        Wood(0, .25f, .193f, 1.15f, .17f, .066f, paint);
        B(.43f, 1.05f, .26f, .08f, .08f, .092f, Gold);
        B(0, 2.33f, .124f, 1.12f, .21f, .046f, 0x5f7376);
        B(0, .107f, .191f, 1.75f, hall ? .28f : .178f, .66f, Limestone);
        if (!shop) B(0, 2.559f, .043f, 1.88f, .128f, .41f, Limestone);
    }

    private void Roof(float w, float d, float h, float rise, int roof, bool near, int id)
    {
        float a = MathF.Atan2(rise, d / 2), length = MathF.Sqrt(rise * rise + d * d / 4) + .43f;
        for (int side = -1; side <= 1; side += 2)
        {
            using var slope = At(0, h + rise, -d / 2, side < 0 ? MathF.PI : 0, a);
            B(0, 0, length / 2, w + .58f, .21f, length, roof);
            Wood(0, -.063f, length, w + .65f, .24f, .14f, Oak);
            int rows = near ? 14 : 8;
            for (int row = 0; row < rows; row++)
            {
                float z = (row + .5f) * length / rows;
                B(0, .121f, z, w + .58f, .086f, length / rows + .018f, Tint(roof, 6), pitch: -.019f);
                int count = near ? 7 : 2;
                for (int i = 0; i < count; i++)
                    B(Vary(w / 2 - .12f), .158f, z, .48f + Vary(.19f), .026f, length / rows - .01f,
                        Tint(roof, 16), pitch: -.019f);
            }
            for (int i = 0; i < 2; i++)
                Wood((w / 2 + .25f) * (2 * i - 1), .065f, length / 2, .132f, .27f, length + .18f);
            if (!near) continue;
            for (int i = -5; i <= 5; i++)
                Wood(i * w / 11, -.21f, length - .31f, .13f, .18f, .87f, Walnut);
            B(0, -.13f, length + .1f, w + .64f, .14f, .16f, 0x656565);
        }
        for (int i = 0; i < 15; i++)
            B((i - 7) * (w + .62f) / 15, h + rise + .11f, -d / 2, (w + .62f) / 15 - .01f,
                .23f, .37f, Tint(roof, 13));
        if (id is 0 or 2 or 3 or 6 or 8 or 10)
        {
            float y = h + rise * .41f;
            using var dormer = At(0, 0, -d * .118f);
            B(0, y, -1.025f, 1.31f, 1.66f, 2.05f, Chalk);
            Window(0, y, .76f, .96f, Teal, false, near, false);
            for (int side = -1; side <= 1; side += 2)
                B(.393f * side, y + .917f, -1.075f, 1.04f, .163f, 2.53f, Tint(roof), roll: -.42f * side);
        }
        float cx = (id % 2 == 0 ? 1 : -1) * w * .34f;
        float cy = h + rise;
        B(cx, cy, -d * .47f, .82f, 2.4f, .65f, 0x875346);
        for (int i = 0; i < 8; i++)
            B(cx + Vary(.23f), cy + .14f + .12f * i, -d * .47f + .329f, .29f, .11f, .046f, Tint(Brick));
        B(cx, cy + 1.14f, -d * .47f, 1, .19f, .88f, 0x604840);
        for (int i = -1; i <= 1; i += 2)
        {
            B(cx + i * .21f, cy + 1.42f, -d * .47f, .26f, .41f, .26f, Brick);
            B(cx + i * .21f, cy + 1.64f, -d * .47f, .31f, .104f, .31f, 0x6c4336);
        }
        if (id is 0 or 2 or 5 or 7 or 8 or 10)
            Chimneys.Add(Vector3.Transform(new(cx + .21f, cy + 1.72f, -d * .47f), _s.Transform));
    }

    private void DistantHouse(float x, float z, float yaw)
    {
        using var building = At(x, 0, z, yaw);
        int wall = Tint(0xceb896, 28), roof = Tint(Pick(Slate, Brick));
        float h = 6 + Vary(1.46f), d = 6 + Vary(.68f);
        if (z > -10) h = 6.07f;
        B(0, h / 2 - .08f, -d / 2, 7.6f, h + .16f, d, wall);
        int trim = x > 0 ? 0x586574 : 0x736354;
        Wood(0, h - .135f, -d / 2, 7.87f, .21f, d + .21f);
        B(0, .34f, -d / 2, 7.72f, .78f, d + .115f, 0x867663);
        B(0, h * .498f, -d / 2, 7.79f, .155f, d + .155f, Limestone);
        for (int i = 0; i < 7; i++)
            B(0, h + i * .348f, -d / 2, 7.6f, .36f, (7 - i) * d / 7, wall);
        for (int side = -1; side <= 1; side += 2)
        {
            float a = MathF.Atan2(2.45f, d / 2);
            B(0, h + 1.18f, -d / 2 + side * d * .25f, 8.08f, .31f, d * .5f / MathF.Cos(a) + .6f,
                roof, pitch: side * a);
            if (side == 1 && z > -10) Facade(7.6f, 2, wall, trim, true, 20, false);
            else
            {
                using var face = At(0, 0, side == 1 ? 0 : -d, side == 1 ? 0 : MathF.PI);
                for (int i = -1; i <= 1; i++)
                    for (int j = 0; j < 2; j++)
                        Window(i * 2.33f, 1.43f + j * h * .48f, .94f, 1.33f, trim, false, false, false);
            }
            using var gable = At(side * 3.8f, 0, -d / 2, side * Right);
            Window(0, h * .67f, .94f, 1.44f, trim, true, false, false);
            Wood(0, h + .97f, .02f, .161f, 2.01f, .11f);
            for (int i = -1; i <= 1; i += 2)
                _s.Beam(new(i * d * .478f, h, .065f), new(0, h + 2.23f, .065f), .173f, .134f, Oak, 6);
        }
        B(2.28f, h + 2.43f, -d / 2, .91f, 2.33f, .61f, Brick);
        B(2.28f, h + 3.46f, -d / 2, 1.06f, .21f, .81f, Oak);
    }
}
