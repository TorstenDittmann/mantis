using System.Numerics;
using static System.MathF;

namespace MantisProject;

internal sealed partial class Square
{
    private void Courtyard()
    {
        // A narrow passage between two adjoining houses opens onto a more distant lane.
        Building(new(-4.15f, 0, -3.27f), X, Z, 5, 0xba8168);
        Building(new(3.66f, 0, -3.96f), X, Z, 6.64f, 0x9694a1);
        Building(new(-.44f, 0, -8.53f), X, Z, 4.8f, 0x766979);
        Window(new(-.65f, 2.11f, -8.24f), X, Z, .41f);
        foreach (int side in Signs)
        {
            var wall = new Vector3(5.32f * side, 0, .31f);
            Building(wall, Z, -side * X, 7.55f, side == 1 ? 0x92807a : 0x8d9194);
            Window(wall + 1.89f * Y + .24f * -side * X - Z * 1.62f, Z, -side * X, .55f);
            Window(wall + 4.22f * Y + .24f * -side * X + Z * 1.22f, Z, -side * X, .47f);
            Box(_wall, new(-.62f + side * 1.11f, 3.52f, -6.15f), new(.23f, 7.1f, 5.1f), 0x6a6374);
        }
        Box(_timber, new(-.62f, 3.45f, -4.25f), new(2.69f, .3f, 1.38f), Oak);
        for (int i = -5; i <= 5; i++)
            Box(_timber, new(-.62f + i * .216f, 3.88f, -3.68f), new(.062f, .68f, .074f), 0x5c3940);
        Box(_timber, new(-.62f, 4.21f, -3.68f), new(2.65f, .091f, .132f), Oak);
        Door();
        Window(new(-3.46f, 1.81f, -3f), X, Z, .92f);
        Window(new(-3.77f, 4.74f, -3f), X, Z, .48f);
        Window(new(4.64f, 4.92f, -3.68f), X, Z, .43f);
        Garden();
        for (int i = -8; i < 8; i++)
        {
            Vector3 Cable(int k) => Shot.Hook + X * (.76f * k) + .011f * k * k * Y;
            Bar(_iron, Cable(i), Cable(i + 1), .033f, Iron);
        }
        Arc(_metal, Shot.Hook, X * .077f, Y * .077f, .027f, Brass, 12);
    }

    private void Building(Vector3 origin, Vector3 axis, Vector3 facing, float width, int plaster)
    {
        var x = Vector3.Abs(axis);
        var z = Vector3.Abs(facing);
        Box(_wall, origin + Y * 3.5f, x * width + Y * 7.2f + z * .28f, plaster);
        foreach (float height in new[] { .95f, 3.59f, 5.98f })
            Box(_timber, origin + Y * height + facing * .18f, x * width + Y * .164f + z * .193f, Oak);
        int columns = (int)Ceiling(width / .61f);
        for (int row = 0; row < 3; row++)
        for (int k = 0; k < columns; k++)
        {
            var p = origin + ((k + .5f) / columns - .5f) * width * axis;
            Box(_slab, p + Y * (.153f + row * .3f) + facing * .21f,
                x * (width / columns - .013f) + Y * .284f + z * Range(.16f, .22f), Slate, strength: Range(.72f, 1.4f));
        }
        foreach (int side in Signs)
        {
            var edge = origin + side * (.5f * width - .115f) * axis;
            Box(_timber, edge + 3.47f * Y + .18f * facing, x * .191f + 7.05f * Y + z * .23f, Oak);
            for (int j = 0; j < 11; j++)
                Box(_slab, edge + (.17f + .331f * j) * Y + .253f * facing, x * (j % 2 == 0 ? .43f : .31f)
                    + Y * .32f + z * .147f, Slate);
        }
    }

    private void Window(Vector3 p, Vector3 axis, Vector3 front, float radius)
    {
        var x = Vector3.Abs(axis);
        var z = Vector3.Abs(front);
        Box(_iron, p, x * radius * 2.07f + Y * 1.59f + z * .14f, Iron);
        int panes = radius > .7f ? 4 : 2;
        for (int col = 0; col < panes; col++)
        for (int row = -1; row <= 1; row++)
        {
            float w = 2 * radius / panes;
            var center = p + .092f * front + row * .471f * Y + (w * (col + .5f) - radius) * axis;
            Box(_window, center, x * (w - .061f) + Y * .409f + z * .05f, 0xffffff);
        }
        foreach (int s in Signs)
        {
            Box(_timber, p + s * .802f * Y + .074f * front, x * (radius * 2 + .4f) + Y * .141f + z * .319f, Oak);
            var side = p + axis * s * (radius + .255f);
            Box(_timber, side, x * .43f + Y * 1.59f + z * .18f, 0x306971);
            for (int j = -6; j <= 6; j++)
                Box(_timber, side + j * .112f * Y + front * .13f, x * .39f + Y * .091f + z * .115f, 0x326b6e);
            Box(_metal, p + (s * radius) * axis + .136f * front, x * .046f + Y * 1.6f + z * .067f, Brass);
        }
    }

    private void Door()
    {
        var p = new Vector3(2.53f, 0, -3.43f);
        Box(_slab, p + .077f * Y + .04f * Z, new(2.95f, .154f, .74f), Chalk);
        Box(_slab, p + .184f * Y, new(2.67f, .104f, .48f), Slate);
        for (int j = -6; j <= 6; j++)
        {
            float x = j * .147f;
            float h = 2.24f + Sqrt(1.038f - x * x);
            Box(_timber, p + x * X + Y * (.5f * h), new(.14f, h, .159f),
                j % 2 == 0 ? 0x357680 : 0x377078, strength: Range(.77f, 1.23f));
        }
        foreach (int s in Signs)
        {
            for (int j = 0; j < 7; j++)
                Box(_keystone, p + 1.174f * s * X + (.163f + j * .32f) * Y + .058f * Z,
                    new(.352f, .31f, .55f), j % 2 == 0 ? Chalk : 0x9899a5);
            Box(_keystone, p + s * 1.183f * X + .206f * Y + .082f * Z, new(.51f, .41f, .68f), Slate);
            Box(_keystone, p + s * 1.183f * X + 2.24f * Y + .082f * Z, new(.51f, .16f, .68f), Chalk);
            foreach (float height in new[] { .57f, 1.84f })
            {
                var hinge = p + .737f * s * X + height * Y + .121f * Z;
                Box(_casting, hinge, new(.573f, .111f, .064f), Iron);
                Arc(_iron, hinge - s * .23f * X, X * .105f, Y * .159f, .042f, Iron, 14);
                for (int i = -1; i <= 1; i++)
                    Box(_metal, hinge + i * .17f * X + Z * .049f, new(.037f), Brass);
            }
        }
        var spring = p + .058f * Z + 2.24f * Y;
        for (int i = 0; i < 15; i++)
        {
            Vector3 Arch(float k) => spring + 1.17f * (Cos(k * PI / 15) * X + Sin(k * PI / 15) * Y);
            Bar(_keystone, Arch(i), Arch(i + 1), i == 7 ? .52f : .36f, i % 2 == 0 ? Chalk : 0xb5afac, .566f);
        }
        Box(_casting, spring + .067f * Z, new(2.04f, .129f, .139f), Iron);
        Arc(_metal, spring + Z * .125f, .903f * X, .903f * Y, .046f, Brass, 20, 0, PI);
        for (int j = 1; j <= 9; j++)
        {
            var radial = X * Cos(j * PI / 10) + Y * Sin(j * PI / 10);
            Bar(_metal, spring + .036f * radial + Z * .131f, spring + .9f * radial + Z * .131f, .033f, Brass);
        }
        var knob = p + new Vector3(.41f, 1.26f, .172f);
        Arc(_metal, knob, .14f * X, .17f * Y, .038f, Brass, 18);
        Box(_casting, knob + .136f * Y, new(.112f, .144f, .135f), Brass);
        Box(_timber, p + Y * 4.24f, new(4.56f, .22f, .72f), Oak);
    }

    private void Garden()
    {
        PlantVines();
        // Bench beneath the shuttered shop window.
        var center = new Vector3(-3.61f, .51f, -1.91f);
        for (int j = -1; j <= 1; j++)
            Box(_timber, center + .162f * j * Z, new(1.86f, .081f, .152f), Oak);
        foreach (int side in Signs)
        {
            foreach (int end in Signs)
                Box(_iron, center + side * X * .77f + end * .176f * Z - Y * .245f, new(.076f, .5f, .076f), Iron);
            Bar(_iron, center + side * X * .77f - .196f * Z,
                center + side * X * .77f - .32f * Z + .594f * Y, .061f, Iron);
        }
        for (int j = 1; j <= 3; j++)
            Box(_timber, center + (.122f + .132f * j) * Y - .282f * Z, new(1.86f, .119f, .071f), Oak);
    }
}
