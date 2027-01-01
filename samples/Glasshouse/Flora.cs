using System.Numerics;
using static System.MathF;
using static System.Numerics.Vector3;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

internal sealed partial class Conservatory
{
    private static Vector3 Radial(float a) => new(Cos(a), 0, Sin(a));
    private static readonly int[] Greens = [0x31794f, 0x246d51, 0x759f43, 0x10473e, 0x185649, 0x256338];

    private void PlantBeds()
    {
        foreach (int side in Signs)
        {
            for (int i = 0; i < 10; i++)
            {
                float z = -10.9f + i * 2.38f;
                var root = new Vector3(side * Range(3.6f, 4.54f), .12f, z);
                Palm(root, Range(1.3f, 3.16f));
                for (int j = 0; j < 3; j++)
                {
                    var basePoint = new Vector3(side * Range(2.87f, 3.35f), .17f, z + j * .84f);
                    Rosette(basePoint, Range(.71f, 1.42f));
                    if (j != 2) Flowers(basePoint - UnitX * side * .33f, Range(.76f, 1.53f));
                    Lily(new(side * Range(1.94f, 2.38f), -.084f, z + j * .77f), j == 0);
                }
            }
            for (int z = -9; z <= 9; z += 3)
            {
                var basket = new Vector3(side * 3.39f, Range(3.2f, 4.46f), z);
                var hook = basket + UnitY * .74f;
                Bar(hook, basket with { Y = 6.28f }, .027f, Iron);
                for (int k = 0; k < 3; k++)
                    Bar(basket + .33f * Radial(k * MathF.Tau / 3), hook, .019f, Bronze);
                _urns.Add(basket, One, 0xffffff);
                Rosette(basket + UnitY * .14f, .75f);
                for (int k = 0; k < 6; k++)
                {
                    var p = basket + Radial(k * 2.4f) * .34f + .17f * UnitY;
                    int count = _random.Next(5, 17);
                    for (int j = 0; j < count; j++)
                    {
                        var q = p + new Vector3(.037f * Cos(2 * j + k), -.117f, .038f * Sin(j));
                        // One trailing vine carries all the leaves and moves with them in the breeze.
                        var stem = UnitX * .007f;
                        _leaves.Quad(p - stem, p + stem, q + stem, q - stem, UnitZ, Rgb(0x537333), Rgb(0x688632));
                        Blade(p, q - p + Radial(j * 2.4f) * .186f, .047f, .084f, Greens[(k + j) % 6], 4);
                        p = q;
                    }
                }
            }
        }
    }

    private void Rosette(Vector3 basePoint, float size)
    {
        for (int i = 0; i < 13; i++)
        {
            float a = i * 2.4f;
            float height = .14f + i / 14f;
            var delta = Radial(a) * (1.17f - height * .81f) + UnitY * height;
            Blade(basePoint, delta * size, size * Range(.2f, .54f), size * .158f, Greens[_random.Next(6)], 8);
        }
    }

    // Two banks of leaflets on an arched rachis. Lift the tips to catch a thin rim of sunlight.
    private void Palm(Vector3 root, float height)
    {
        var crown = root + UnitY * height + Radial(height * 8) * .37f;
        Bar(root, crown, .158f, 0x5d5030);
        for (int i = 0; i < 8; i++)
        {
            var dir = Radial(i * 2.4f + height);
            var side = Cross(dir, UnitY);
            float lift = Range(.11f, 1.24f);
            var previous = crown;
            int green = Greens[_random.Next(6)];
            for (int j = 1; j <= 10; j++)
            {
                float t = j / 10f;
                var stem = crown + dir * (1.97f * t) + UnitY * (lift * t + 3.31f * t * (1 - t));
                var rib = side * .018f;
                _leaves.Quad(previous - rib, previous + rib, stem + rib, stem - rib, UnitY, Rgb(0x778638), Rgb(0x95a345));
                foreach (int sign in Signs)
                {
                    var end = dir * .48f + sign * side * (.66f - t * .46f) - UnitY * (.18f + .4f * t);
                    Blade(previous, end, .087f, .064f, green, 4);
                }
                previous = stem;
            }
        }
    }

    private void Blade(Vector3 p, Vector3 delta, float lift, float width, int color, int steps)
    {
        var side = Normalize(Cross(delta, UnitY));
        var root = Rgb(color);
        var tip = root + new Vector4(.116f, .092f, .006f, 0);
        var prev = p;
        var prevEdge = Zero;
        var prevColor = root * new Vector4(.37f, .52f, .65f, 1);
        for (int j = 1; j <= steps; j++)
        {
            float t = j / (float)steps;
            var mid = p + delta * t + UnitY * (lift * 4 * t * (1 - t));
            float size = j == steps ? 0 : width * Sin(t * MathF.PI) * (1.2f - .45f * t);
            var edge = side * size;
            var tint = Vector4.Lerp(root, tip, t);
            var normal = Normalize(Cross(side, mid - prev));
            foreach (int sign in Signs)
            {
                // A folded blade with a lighter midrib. Wind both halves towards the same side.
                var n = Normalize(normal + side * (.28f * sign));
                var a = prev + sign * prevEdge - UnitY * (.28f * prevEdge.Length());
                var b = mid + sign * edge - UnitY * (.28f * size);
                if (sign > 0) _leaves.Quad(prev, a, b, mid, n, prevColor, tint, sign);
                else _leaves.Quad(a, prev, mid, b, n, prevColor, tint, sign);
            }
            prev = mid;
            prevEdge = edge;
            prevColor = tint;
        }
    }

    private void Flowers(Vector3 p, float height)
    {
        int color = _random.Next(3) switch { 0 => 0xf84141, 1 => 0xff9431, _ => 0xf64c74 };
        for (int k = 0; k < 3; k++)
        {
            var bloom = p + UnitY * (height + Range(-.24f, .22f)) + Radial(k * 2.4f) * .27f;
            Bar(p, bloom, .026f, 0x518229);
            if (k != 0)
            {
                var face = CreateRotationX(.79f) * CreateRotationY(-Sign(p.X) * (.38f + k * .46f));
                var size = .97f + .19f * Sin(p.Z + k);
                _hibiscus.Items.Add(new(CreateScale(size) * face * CreateTranslation(bloom), Vector4.One));
                continue;
            }
            for (int j = 0; j < 7; j++)
            {
                var petal = Radial(j * 2.4f) * (.26f - j * .025f) + UnitY * .19f;
                Blade(bloom + UnitY * (j * .057f), petal, .022f, .068f, j < 5 ? color : 0xffc338, 4);
            }
        }
    }

    private void Lily(Vector3 p, bool flower)
    {
        float size = Range(.27f, .48f);
        _round.Add(p, new(size, .014f, size), 0x589448);
        if (flower) _lotus.Add(p, new(1.14f), 0xffffff, p.Z);
    }
}
