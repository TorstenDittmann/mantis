using System.Numerics;
using Mantis.Rendering;

namespace Mantis.LockedGate.View;

internal static class Diorama
{
    private const int Dark = 0x211d3d;
    private const int Gold = 0xffaa34;
    private const int Mint = 0x66ffde;

    public static Mesh Island()
    {
        var model = new ModelBuilder();
        var random = new Random(2135);
        int[] stone = [0x776a91, 0x83779b, 0x736e93, 0x767396];
        int[] grass = [0x296963, 0x479c7a, 0x68c07a, 0x247366];
        for (int row = 0; row < GateMap.Height; row++)
            for (int col = 0; col < GateMap.Width; col++)
            {
                float x = col - 3, z = row - 2;
                var tile = GateMap.TileAt(col, row);
                model.Block(new(x, -.28f, z), new(1, .44f, 1), Dark);
                if (tile != '#')
                {
                    model.Block(new(x, -.045f, z), new(.982f, .09f, .982f), stone[random.Next(4)]);
                    for (int i = 0; i < 3; i++)
                        model.Block(new(x + Rand(.37f), .003f, z + Rand(.42f)), new(.13f, .005f, .036f), 0x625879);
                }
                else
                {
                    // Narrower wall caps break up the rock silhouette. The parapet at
                    // the front stays low so it never hides the key on the adjacent tile.
                    float h = row == 4 ? .19f : .34f + Rand(.06f);
                    model.Block(new(x, 0, z), new(.99f, h * 2, .99f), 0x4a426a);
                    model.Block(new(x, h, z), new(.978f, .14f, .978f), 0x9486ad);
                    model.Block(new(x, h + .07f, z), new(.89f, .08f, .89f), stone[random.Next(4)]);
                    for (int i = 0; i < 4; i++)
                    {
                        var root = new Vector3(x - .25f + i % 2 * .5f, -.54f, z - .25f + i / 2 * .5f);
                        float depth = .55f + Rand(.28f);
                        model.Block(root, new(.485f, depth, .485f), i % 2 == 0 ? 0x393256 : 0x514066);
                        model.Block(root - Vector3.UnitY * (depth / 2), new(.32f, .22f, .31f), 0x292444);
                    }

                    for (int i = 0; i < 9; i++)
                    {
                        var patch = new Vector3(x + Rand(.42f), h + .12f, z + Rand(.42f));
                        model.Block(patch, new(.23f, .07f, .21f), grass[random.Next(4)]);
                        if (i % 3 == 0)
                        {
                            model.Frustum(patch + new Vector3(0, .08f, 0), .06f, 0, .22f, 0x9ecf68, 4);
                            model.Block(patch + new Vector3(.07f, .105f, .07f), new(.072f), i == 0 ? 0xff9c85 : 0xffd986, false);
                        }
                    }

                    if (col is 0 or 6 || row is 0 or 4)
                    {
                        for (int i = 0; i < 2; i++)
                        {
                            var edge = new Vector3(x + (col is 0 or 6 ? MathF.Sign(x) * .5f : Rand(.42f)), h,
                                z + (row is 0 or 4 ? MathF.Sign(z) * .5f : Rand(.42f)));
                            int count = random.Next(3, 10);
                            for (int j = 0; j < count; j++)
                                model.Block(edge + new Vector3(Rand(.04f), -j * .13f, Rand(.04f)),
                                    new(.11f, .17f, .11f), grass[j == 0 ? 2 : j % 2]);
                        }
                    }

                    if (row == 0 && col is 0 or 6)
                        Tree(model, new(x, h, z), col == 0 ? 1.32f : 1.0f);
                    if ((row == 4 && col is 0 or 6) || (row == 0 && col is 1 or 5))
                        Lantern(model, new(x, h + .15f, z));
                }

                if (tile == 'G')
                {
                    for (int i = -1; i <= 1; i++)
                        model.Block(new(i * .14f, .012f, 0), new(.048f, .015f, 1), 0xceb074);
                    foreach (int side in new[] { -1, 1 })
                    {
                        model.Block(new(0, .46f, side * .54f), new(.37f, .92f, .24f), Dark);
                        model.Block(new(0, .86f, side * .54f), new(.41f, .12f, .28f), Gold);
                        model.Frustum(new(0, 1, side * .54f), .15f, .03f, .22f, 0x84443a, 4);
                    }
                }
                else if (tile == 'E')
                    Portal(model, new(x, 0, z));
            }
        return model.Build();

        float Rand(float radius) => (random.NextSingle() * 2 - 1) * radius;
    }

    private static void Tree(ModelBuilder g, Vector3 p, float s)
    {
        g.Block(p + new Vector3(0, .3f, 0), new(.13f, .53f, .13f), 0x50344a);
        g.Frustum(p + new Vector3(0, .58f * s, 0), .53f * s, .07f, .73f * s, 0x19535a);
        g.Frustum(p + new Vector3(0, .91f * s, 0), .41f * s, .05f, .63f * s, 0x287a68);
        g.Frustum(p + new Vector3(0, 1.21f * s, 0), .31f * s, 0, .73f * s, 0x52a16c);
    }

    private static void Lantern(ModelBuilder g, Vector3 p)
    {
        g.Block(p, new(.4f, .16f, .4f), Dark);
        g.Block(p + new Vector3(0, .23f, 0), new(.27f, .33f, .27f), Gold, false);
        g.Block(p + new Vector3(0, .23f, 0), new(.16f, .23f, .28f), 0xfff4a3, false);
        g.Block(p + new Vector3(0, .41f, 0), new(.41f, .07f, .41f), Dark);
        g.Frustum(p + new Vector3(0, .53f, 0), .28f, .045f, .18f, 0xba6346, 4);
        g.Block(p + new Vector3(0, .65f, 0), new(.09f), Gold);
    }

    private static void Portal(ModelBuilder g, Vector3 p)
    {
        g.Disc(p + new Vector3(0, .012f, 0), .52f, .52f, 0x264461);
        g.Disc(p + new Vector3(0, .013f, 0), .44f, .44f, Mint);
        g.Disc(p + new Vector3(0, .014f, 0), .34f, .34f, 0x288b89);
        p += new Vector3(0, .65f, -.16f);
        for (int i = 0; i < 16; i++)
        {
            float angle = i * MathF.Tau / 16;
            Vector3 axis = new(-MathF.Sin(angle), MathF.Cos(angle), 0);
            g.Block(p + axis * .6f, new(.214f, .175f, .25f), i % 4 == 0 ? 0x95b7a9 : 0x546988, true, angle);
            g.Block(p + axis * .48f, new(.194f, .075f, .18f), Mint, false, angle);
            g.Block(p + axis * .39f, new(.158f, .13f, .11f), 0x249d90, false, angle);
        }
        g.Block(p, new(.65f, .65f, .038f), 0x1b4c66, false);
        g.Block(p, new(.65f, .65f, .038f), 0x1b4c66, false, MathF.PI / 4);
        g.Block(p, new(.2f, .2f, .15f), 0xcaffd6, false, MathF.PI / 4);
    }

    public static Mesh Gate()
    {
        var g = new ModelBuilder();
        for (int i = -2; i <= 2; i++)
        {
            float z = i * .177f;
            g.Block(new(0, .38f, z), new(.098f, .76f, .094f), 0xb56945);
            g.Frustum(new(0, .825f, z), .102f, 0, .2f, Gold, 4);
        }
        g.Block(new(0, .18f, 0), new(.15f, .105f, .92f), 0xf1a246);
        g.Block(new(0, .67f, 0), new(.15f, .1f, .92f), 0xf1a246);
        g.Block(new(0, .45f, 0), new(.26f, .37f, .42f), 0xffc54b, false);
        g.Block(new(0, .50f, 0), new(.275f, .13f, .13f), Dark);
        g.Block(new(0, .41f, 0), new(.275f, .135f, .062f), Dark);
        return g.Build();
    }

    public static Mesh Key()
    {
        var g = new ModelBuilder();
        for (int i = 0; i < 10; i++)
        {
            float a = i * MathF.Tau / 10;
            g.Block(new(.16f - MathF.Sin(a) * .157f, .16f + MathF.Cos(a) * .157f, 0),
                new(.105f, .085f, .09f), i is 0 or 1 or 9 ? 0xffffa6 : 0xffcc41, false, a);
        }
        g.Block(new(-.13f, -.13f, 0), new(.51f, .085f, .09f), 0xffcb32, false, MathF.PI / 4);
        for (int i = 0; i < 2; i++)
            g.Block(new(-.24f + i * .115f, -.33f + i * .115f, 0), new(.09f, .16f, .09f), 0xffbc31, false, MathF.PI / 4);
        return g.Build();
    }

    public static Mesh Player()
    {
        var g = new ModelBuilder();
        foreach (int side in new[] { -1, 1 })
            g.Block(new(.1f * side, .108f, 0), new(.15f, .19f, .22f), 0x4e2937);
        g.Frustum(new(0, .32f, 0), .27f, .16f, .34f, 0xff9235);
        g.Block(new(0, .375f, 0), new(.41f, .15f, .4f), 0xff693a);
        g.Block(new(-.32f, .39f, -.08f), new(.42f, .135f, .085f), 0xff763b, true, -.17f);
        g.Block(new(-.57f, .44f, -.09f), new(.215f, .125f, .09f), Gold, true, .22f);
        g.Frustum(new(0, .56f, 0), .25f, .325f, .21f, 0xffdda5);
        g.Frustum(new(0, .72f, 0), .325f, .25f, .18f, 0xffffe0);
        g.Frustum(new(0, .87f, 0), .25f, .12f, .12f, 0xfff8d6);
        g.Block(new(0, .626f, .266f), new(.395f, .25f, .128f), Dark);
        g.Block(new(0, .626f, .27f), new(.32f, .30f, .112f), Dark);
        foreach (int side in new[] { -1, 1 })
            g.Block(new(.092f * side, .646f, .337f), new(.05f, .113f, .028f), 0xfff3a2, false);
        g.Block(new(-.1f, .953f, -.01f), new(.17f, .072f, .095f), 0x3fb793, true, -.5f);
        g.Block(new(.08f, .97f, -.01f), new(.18f, .075f, .09f), Mint, true, .65f);
        return g.Build();
    }
}
