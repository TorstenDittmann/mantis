using System;
using System.Collections.Generic;
using System.Numerics;
using Mantis.Rendering;
using static System.Numerics.Matrix4x4;
using static MantisProject.ProjectGame;

namespace MantisProject;

// One world, two cameras. Each piece is an instance of the same indexed cube.
internal sealed class Harbor
{
    private const int Red = 0xff4e3d, White = 0xfff9dd, Navy = 0x132747, Sun = 0xffcf31;
    private readonly Scene _scene = new();
    private readonly List<Instance> _parts = [];
    private Instance[] _coast = [];
    private int? _seed;

    public Scene Draw((int X, int Y) boat, bool[] saved, int tick, int seed, bool is3D, float aspect, float yaw, string signal)
    {
        float angle = yaw + .32f;
        float size = is3D ? Math.Max(8.6f, 9.2f / aspect) : Math.Max(7.2f, 8 / aspect);
        var camera = is3D
            ? CreateLookAt(new(MathF.Sin(angle) * 9, 9, MathF.Cos(angle) * 9), Vector3.Zero, Vector3.UnitY)
            : CreateLookAt(Vector3.UnitY * 10, Vector3.Zero, -Vector3.UnitZ);
        // A slight oblique projection exposes the faces of ducklings on the 2D grid.
        if (!is3D) camera = (Identity with { M23 = -.33f }) * camera;
        _scene.ViewProjection = camera * CreateOrthographic(size * aspect, size, .1f, 40);
        _scene.Batches.Clear();
        if (_seed != seed)
        {
            _seed = seed;
            _parts.Clear();
            Coast(new Random(seed));
            _coast = _parts.ToArray();
        }
        _scene.Add(Geometry.Cube, _coast);

        _parts.Clear();
        float t = tick / 60f;
        Tug(boat.X - 3, boat.Y - 2, t);
        int rescued = 0;
        for (int i = 0; i < Ducks.Length; i++)
        {
            if (saved[i]) rescued++;
            else Duck(Ducks[i].X - 3, Ducks[i].Y - 2, t + i);
        }
        _scene.Add(Geometry.Cube, _parts.ToArray());
        Status(signal, rescued, aspect);
        return _scene;
    }

    private void Box(float x, float y, float z, float w, float h, float d, int rgb, float turn = 0)
    {
        var model = CreateScale(w, h, d) * CreateRotationY(turn) * CreateTranslation(x, y, z);
        _parts.Add(new(model, Color(rgb)));
    }

    private static Vector4 Color(int rgb) => new((rgb >> 16) / 255f, (rgb >> 8 & 255) / 255f, (rgb & 255) / 255f, 1);

    private void Coast(Random random)
    {
        Box(0, -.25f, 0, 80, .12f, 80, 0x0c417d);
        for (int i = 0; i < 32; i++)
            Box(0, -.195f, i * .5f - 8, 80, .03f, .51f, 0x1079ad - i * 0x000201);
        for (int i = 0; i < 340; i++)
        {
            float x = random.NextSingle() * 19 - 9.5f, z = random.NextSingle() * 14 - 7;
            Box(x, -.17f + i * .0002f, z, .1f + random.NextSingle() * .6f, .01f, .053f,
                i % 6 == 0 ? 0x55c7e9 : 0x1485ba);
        }

        Box(0, -.11f, 0, 7.24f, .06f, 5.24f, 0x85e3df);
        Box(0, -.085f, 0, 7.13f, .06f, 5.13f, 0x198eb4);
        for (int x = -3; x <= 3; x++)
            for (int z = -2; z <= 2; z++)
            {
                Box(x, -.03f, z, .987f, .06f, .987f, (x + z) % 2 == 0 ? 0x23c9c4 : 0x26bfcb);
                Box(x + random.NextSingle() * .57f - .3f, .008f, z - .27f, .19f, .008f, .027f, 0x7ef1de);
            }
        foreach (var (x, y) in Reefs)
            Island(x - 3, y - 2, x == 0);
    }

    private void Island(float x, float z, bool lighthouse)
    {
        Box(x, .02f, z, .97f, .03f, .82f, 0xebfffa);
        Box(x, .03f, z, .79f, .04f, .96f, 0xebfffa);
        Box(x, .09f, z, .9f, .12f, .72f, 0xffbb64);
        Box(x, .1f, z, .73f, .14f, .85f, 0xffdc8d);
        Box(x, .17f, z, .7f, .06f, .66f, 0x89da68);
        Box(x - .29f, .24f, z + .22f, .22f, .16f, .22f, 0x688598);
        Box(x - .39f, .19f, z + .11f, .14f, .14f, .16f, 0x9db4ac);
        if (lighthouse)
        {
            for (int i = 0; i < 5; i++)
                Box(x, .3f + i * .22f, z, .52f - i * .04f, .22f, .52f - i * .04f, i % 2 == 0 ? White : Red);
            Box(x, 1.35f, z, .59f, .1f, .59f, Navy);
            Box(x, 1.53f, z, .32f, .3f, .32f, Sun);
            Box(x, 1.71f, z, .49f, .11f, .49f, Red);
            Box(x, 1.83f, z, .21f, .14f, .21f, Red);
            Box(x, 1.99f, z, .04f, .2f, .04f, Navy);
            Box(x + .16f, 2.05f, z, .3f, .16f, .035f, Red);
            return;
        }

        // A little fan palm.
        Box(x, .48f, z, .1f, .57f, .1f, 0x995232);
        for (int i = 0; i < 6; i++)
        {
            float angle = i * MathF.Tau / 6 + z * .4f;
            Box(x + .21f * MathF.Cos(angle), .71f + i * .012f, z - .21f * MathF.Sin(angle),
                .46f, .075f, .16f, i % 2 == 0 ? 0x079163 : 0x51ce62, angle);
        }
        Box(x, .81f, z, .17f, .16f, .17f, 0xc0ee51);
    }

    private void Tug(float x, float z, float t)
    {
        float y = .18f + .033f * MathF.Sin(t * 4);
        Box(x, .03f, z, .89f, .035f, .68f, 0x118496);
        Box(x, y, z, .83f, .24f, .55f, Red);
        Box(x, y + .14f, z, .79f, .06f, .58f, White);
        Box(x, y + .19f, z, .7f, .06f, .49f, 0xfca73a);
        Box(x, y + .34f, z, .42f, .23f, .38f, White);
        Box(x, y + .36f, z, .43f, .12f, .39f, Navy);
        Box(x, y + .47f, z, .5f, .07f, .44f, Red);
        Box(x + .24f, y + .58f, z, .12f, .35f, .16f, Navy);
        Box(x + .24f, y + .77f, z, .17f, .05f, .19f, Red);
        Box(x - .06f, y + .51f, z, .08f, .015f, .27f, White);
        Box(x - .06f, y + .51f, z, .27f, .015f, .08f, White);
        for (int i = -1; i <= 1; i += 2)
            Box(x + i * .23f, y, z + .28f, .15f, .17f, .08f, Navy);
        for (int i = 0; i < 3; i++)
        {
            float age = (i / 3f + t * .67f) % 1;
            float s = .12f * (1 - age);
            Box(x + .24f + age * .3f, y + .87f + age * .43f, z, s, s, s, White);
        }
    }

    private void Duck(float x, float z, float t)
    {
        float y = .18f + .052f * MathF.Sin(t * 4);
        Box(x, .04f, z, .63f, .022f, .49f, 0x108e9f);
        Box(x, y, z, .43f, .27f, .4f, Sun);
        Box(x - .24f, y + .08f, z, .16f, .14f, .25f, 0xffed71);
        Box(x + .13f, y + .25f, z, .36f, .35f, .34f, 0xffe840);
        Box(x + .35f, y + .21f, z, .16f, .085f, .28f, 0xff7429);
        for (int i = -1; i <= 1; i += 2)
        {
            Box(x - .06f, y, z + i * .21f, .29f, .17f, .067f, 0xffeb75);
            Box(x + .22f, y + .32f, z + i * .166f, .069f, .079f, .036f, Navy);
        }
        for (int i = 0; i < 10; i++)
        {
            float angle = i * MathF.Tau / 10 + .4f * t;
            Box(x + .45f * MathF.Cos(angle), .03f, z - .45f * MathF.Sin(angle), .05f, .02f, .15f, White, angle);
        }
    }

    private static readonly Mesh Pixel = new(Array.ConvertAll(Geometry.Cube.Vertices,
        v => v with { Normal = Vector3.Zero }), Geometry.Cube.Indices);

    private void Status(string text, int rescued, float aspect)
    {
        // Five rows per glyph. Clip-space pixels stay fixed when the camera turns.
        const string alphabet = " ABCDEFKLORSUV";
        ReadOnlySpan<int> glyphs = [0x0000, 0x2bed, 0x6bae, 0x3923, 0x6b6e, 0x79a7, 0x79a4, 0x5bad, 0x4927, 0x2b6a, 0x6bad, 0x388e, 0x5b6f, 0x5b6a];
        Invert(_scene.ViewProjection, out var screen);
        _parts.Clear();
        float unit = .018f * Math.Min(1, aspect);
        float left = -(text.Length * 4 + Ducks.Length * 4) / 2f;
        Rect(0, 0, -2 * left + 5, 10, .06f, Navy);
        for (int i = 0; i < text.Length; i++)
        {
            int glyph = glyphs[alphabet.IndexOf(text[i])];
            for (int bit = 0; bit < 15; bit++)
                if ((glyph & (1 << bit)) != 0)
                    Rect(left + i * 4 + 2 - bit % 3, bit / 3 - 2, 1, 1, .04f, White);
        }
        for (int i = 0; i < Ducks.Length; i++)
            Rect(left + text.Length * 4 + i * 4 + 2, 0, 2.7f, 2.7f, .04f, i < rescued ? Sun : 0x445c75);
        _scene.Add(Pixel, _parts.ToArray());

        void Rect(float x, float y, float w, float h, float depth, int rgb)
        {
            var box = CreateScale(w * unit / aspect, h * unit, .01f) * CreateTranslation(x * unit / aspect, -.87f + y * unit, depth);
            _parts.Add(new(box * screen, Color(rgb)));
        }
    }
}
