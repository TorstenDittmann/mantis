using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>Skins, flesh and stone. Images and colors come from <see cref="SeededNoise"/> once at the start.</summary>
internal sealed class Looks
{
    private const int Size = 256;
    private static readonly PbrMaterial Dry = new(Vector4.One, 0, .62f), Skin = new(Vector4.One, 0, .34f),
        Wet = new PbrMaterial(Vector4.One, 0, .3f) { Scatter = new(.35f, .2f, .12f), ScatterDepth = .05f };

    private readonly SurfaceMaps _weathered = Map((u, v) =>
    {
        float cloud = SeededNoise.Fractal(new Vector2(u, v) * 5, 5, 11, period: 5), vein = Vein(u, v, 3, 21);
        return Vector3.Lerp(new Vector3(.7f, .67f, .61f) * (1 + .22f * cloud), new(.44f, .42f, .4f), .5f * vein);
    });
    private readonly SurfaceMaps _broken = Map((u, v) =>
    {
        float grain = SeededNoise.Value(new Vector2(u, v) * 128, 5, 128), cloud = SeededNoise.Fractal(new Vector2(u, v) * 4, 4, 12, period: 4);
        var stone = new Vector3(.93f, .92f, .9f) * (.86f + .14f * grain) + new Vector3(.02f, .03f, .05f) * cloud;
        return Vector3.Lerp(stone, new(.42f, .47f, .56f), .75f * Vein(u, v, 3, 31) + .3f * Vein(u, v, 6, 41));
    });
    private readonly Dictionary<string, (Mesh Mesh, CutSurface Inside)> _fruits = [];
    private readonly (Mesh[] Whole, CutSurface Inside)[] _stones = new (Mesh[], CutSurface)[Yard.Stones.Length];

    public static Mesh Paving()
    {
        var block = Solid.RoundedBox(Vector3.One, .026f, 2).Mesh;
        var maps = Map((u, v) =>
        {
            var p = new Vector2(u, v);
            float grain = SeededNoise.Value(p * 110, 131, 110) - .5f, cloud = SeededNoise.Fractal(p * 3, 5, 130, period: 3);
            float tone = .91f + .12f * cloud + .09f * grain - .12f * Vein(u, v, 4, 132);
            return new(tone, tone, tone * .99f);
        });
        return new(block.Vertices, block.Indices) { Material = new(Vector4.One, 0, .74f), Maps = maps, Uv1 = new Vector2[block.Vertices.Length] };
    }

    public Looks()
    {
        foreach (var fruit in Yard.Fruits) _fruits[fruit.Name] = Make(fruit);
        for (int i = 0; i < _stones.Length; i++) _stones[i] = Carve(Yard.Stones[i]);
    }

    public void Fruit(BreakableMeshes meshes, int source, string name)
    {
        var (mesh, inside) = _fruits[name];
        meshes.Set(source, inside, whole: mesh);
    }

    public void Stones(BreakableMeshes meshes)
    {
        for (int i = 0; i < _stones.Length; i++) meshes.Set(i, _stones[i].Inside, whole: _stones[i].Whole);
    }

    // Thin lines where the noise passes zero.
    private static float Vein(float u, float v, int period, uint seed)
    {
        var p = new Vector2(u, v) * period;
        float bend = SeededNoise.Fractal(p, 4, seed, period: period);
        float line = Abs(SeededNoise.Gradient(p, seed + 1, period) + .55f * bend);
        return Clamp01(1 - line * 13) * Clamp01(.5f + 1.5f * SeededNoise.Gradient(p, seed + 2, period));
    }

    private static float Clamp01(float x) => Math.Clamp(x, 0, 1);
    private static float Rise(float from, float to, float x)
    {
        x = Clamp01((x - from) / (to - from));
        return x * x * (3 - 2 * x);
    }

    private static SurfaceMaps Map(Func<float, float, Vector3> color)
    {
        var pixels = new byte[Size * Size * 4];
        for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                var c = Vector3.Clamp(color((x + .5f) / Size, (y + .5f) / Size), Vector3.Zero, Vector3.One);
                int at = 4 * (y * Size + x);
                for (int i = 0; i < 3; i++) pixels[at + i] = (byte)(255 * c[i] + .5f);
                pixels[at + 3] = 255;
            }
        return new(new TextureMap(new(Size, Size, pixels), Anisotropy: 4));
    }

    private (Mesh[], CutSurface) Carve((string Name, Part[] Parts, Vector3 At, int Course) stone)
    {
        var meshes = new Mesh[stone.Parts.Length];
        for (int i = 0; i < meshes.Length; i++)
        {
            var part = stone.Parts[i];
            var mesh = part.Mesh();
            var turn = Matrix4x4.CreateFromQuaternion(part.Shape.Rotation) * Matrix4x4.CreateTranslation(part.Shape.Position);
            var vertices = mesh.Vertices.ToArray();
            for (int v = 0; v < vertices.Length; v++)
                vertices[v] = vertices[v] with { Color = new(Outside(stone.Name, part.Finish, Vector3.Transform(vertices[v].Position, turn), Vector3.TransformNormal(vertices[v].Normal, turn)), 1) };
            meshes[i] = new(vertices, mesh.Indices)
            {
                Material = part.Finish switch { Finish.Marble => Dry, Finish.Clay => Dry with { Roughness = .45f }, _ => new(Vector4.One, .85f, .32f) },
                Maps = part.Finish == Finish.Marble ? _weathered : null, Uv1 = part.Finish == Finish.Marble ? new Vector2[vertices.Length] : null
            };
        }
        return (meshes, new(Dry with { Roughness = .4f, Scatter = new(.25f, .22f, .2f), ScatterDepth = .03f }) { Maps = _broken, TextureSize = 1.1f, Color = p => new(Inside(stone.Name, p), 1) });
    }

    private static Vector3 Outside(string name, Finish finish, Vector3 at, Vector3 normal)
    {
        float patch = SeededNoise.Fractal(at * 4, 4, 51) * .5f + .5f;
        if (finish == Finish.Bronze) return Vector3.Lerp(new(.62f, .4f, .16f), new(.24f, .36f, .28f), Rise(.5f, .75f, patch) * .6f);
        if (finish == Finish.Clay)
        {
            var clay = new Vector3(.5f, .17f, .07f) * (.85f + .3f * patch);
            // Dark painted bands and a row of teeth.
            float y = at.Y;
            bool band = y is > .42f and < .5f or > .98f and < 1.02f or > 1.16f and < 1.2f or > 1.62f;
            return band ? new(.035f, .025f, .022f) : clay;
        }
        // Rain leaves the top pale, and moss grows low on the stone.
        float moss = Rise(.45f, .7f, patch) * Rise(.75f, .1f, at.Y) * .7f, shade = .8f + .2f * Rise(-1, .6f, normal.Y);
        return Vector3.Lerp(new Vector3(1, .98f, .94f) * shade, new(.4f, .48f, .26f), name is "beam" or "gable" ? 0 : moss);
    }

    private static Vector3 Inside(string name, Vector3 at) => name switch
    {
        "jar" => new(.78f, .33f, .16f),
        "guard" when at.Z > .325f && at.Y < 1.4f => new(.75f, .5f, .22f),
        "bearer" when at.Y > 1.75f && Abs(at.X) < .4f => new(.95f, .68f, .3f),
        _ => Vector3.One
    };

    private static (Mesh, CutSurface) Make(Fruit fruit)
    {
        var radii = fruit.Radii;
        float widest = 2 * Max(radii.X, Max(radii.Y, radii.Z));
        // The colors of the flesh from the middle out to the skin.
        CutSurface Flesh(Func<float, float, float> tone, params (float At, Vector3 Color)[] layers) => new(Wet)
        {
            TextureSize = widest * 1.04f, Rings = 14,
            Color = p =>
            {
                float at = (p / radii).Length();
                for (int i = 1; i < layers.Length; i++)
                    if (at < layers[i].At) return new(Vector3.Lerp(layers[i - 1].Color, layers[i].Color, Clamp01((at - layers[i - 1].At) / (layers[i].At - layers[i - 1].At))), 1);
                return new(layers[^1].Color, 1);
            },
            // The image has its middle in the middle of the fruit, where it repeats.
            Maps = Map((u, v) =>
            {
                float x = u < .5f ? u : u - 1, y = v < .5f ? v : v - 1;
                return new Vector3(Clamp01(tone(2 * x, 2 * y)));
            })
        };
        static float Fibre(float x, float y, uint seed) => .9f + .2f * SeededNoise.Fractal(new Vector2(x, y) * 14, 3, seed);
        // Seeds sit in the cells of a noise.
        static float Seeds(float x, float y, float cells, float from, float to, float size, uint seed)
        {
            float r = Sqrt(x * x + y * y);
            if (r < from || r > to) return 1;
            return Rise(size * .75f, size, SeededNoise.Cells(new Vector2(x, y) * cells, seed, .75f).Nearest);
        }
        static float Citrus(float x, float y)
        {
            float r = Sqrt(x * x + y * y), a = Atan2(y, x), wall = Abs(Sin(5 * a)) * r;
            float juice = .74f + .2f * SeededNoise.Value(new Vector2(a * 26, r * 7), 71);
            return float.Lerp(1.15f, juice, Rise(.015f, .06f, wall) * Rise(.07f, .13f, r));
        }
        static float Dots(Vector3 p, float cells, uint seed) => SeededNoise.Cells(p * cells, seed).Nearest;

        return fruit.Name switch
        {
            "melon" => (Shells.Fruit(radii, p =>
                {
                    float a = Atan2(p.X, p.Y), wave = SeededNoise.Fractal(p * 9, 3, 81);
                    // Dark stripes run from end to end.
                    return Vector3.Lerp(new(.09f, .26f, .05f), new(.012f, .06f, .014f), Rise(-.15f, .35f, Sin(9 * a + 2.6f * wave)));
                }).As(Skin), Flesh((x, y) => Fibre(x, y, 82) * Seeds(x, y, 9, .34f, .7f, .2f, 83),
                (0, new(.86f, .1f, .08f)), (.8f, new(.8f, .07f, .06f)), (.87f, new(.85f, .42f, .3f)), (.91f, new(.82f, .86f, .62f)), (.965f, new(.5f, .7f, .28f)), (1, new(.04f, .16f, .03f)))),
            "orange" => (Shells.Fruit(radii, p => new Vector3(.93f, .3f, .012f) * (.88f + .2f * Dots(p, 40, 85)), .03f, .012f).As(Skin with { Roughness = .42f }),
                Flesh(Citrus, (0, new(1, .5f, .06f)), (.87f, new(1, .4f, .02f)), (.9f, new(1, .8f, .5f)), (.96f, new(1, .72f, .36f)), (1, new(.9f, .3f, .01f)))),
            "lemon" => (Shells.Fruit(radii, p => new Vector3(.95f, .72f, .03f) * (.9f + .16f * Dots(p, 44, 86)), 0, .012f).As(Skin with { Roughness = .4f }),
                Flesh(Citrus, (0, new(1, .92f, .38f)), (.85f, new(1, .87f, .26f)), (.88f, new(1, .97f, .8f)), (.95f, new(1, .95f, .7f)), (1, new(.95f, .72f, .03f)))),
            "apple" => (Shells.Fruit(radii, p =>
                {
                    float streak = SeededNoise.Value(new Vector2(Atan2(p.X, p.Z) * 11, p.Y * 6), 87), light = SeededNoise.Fractal(p * 6, 3, 88) + .5f * p.Y / radii.Y;
                    return Vector3.Lerp(new(.52f, .018f, .02f), new(.75f, .42f, .06f), Rise(.25f, .9f, light) * (.4f + .6f * streak));
                }, .17f).As(Skin with { Roughness = .25f }), Flesh((x, y) =>
                {
                    float r = Sqrt(x * x + y * y), a = Atan2(y, x), core = .2f + .07f * Cos(5 * a);
                    return (1 - .13f * Rise(.03f, 0, Abs(r - core))) * (Abs(r - .13f) < .05f && Abs(Sin(2.5f * a)) < .22f ? .16f : 1) * Fibre(x, y, 89);
                }, (0, new(.93f, .83f, .56f)), (.93f, new(.95f, .87f, .62f)), (.975f, new(.9f, .7f, .4f)), (1, new(.55f, .03f, .03f)))),
            "kiwi" => (Shells.Fruit(radii, p => new Vector3(.23f, .13f, .055f) * (.65f + .7f * SeededNoise.Value(p * 90, 90)), 0, .02f).As(Skin with { Roughness = .9f }), Flesh((x, y) =>
                {
                    float r = Sqrt(x * x + y * y), a = Atan2(y, x);
                    return Seeds(x, y, 14, .27f, .5f, .26f, 91) * (.86f + .16f * Sin(26 * a) * Rise(.2f, .4f, r));
                }, (0, new(.93f, .95f, .7f)), (.2f, new(.88f, .93f, .55f)), (.31f, new(.38f, .62f, .08f)), (.7f, new(.3f, .58f, .05f)), (.95f, new(.34f, .6f, .1f)), (1, new(.22f, .15f, .05f)))),
            _ => (Shells.Fruit(radii, p =>
                {
                    float scale = Dots(p, 10, 92);
                    return Vector3.Lerp(new(.8f, .025f, .2f), new(.42f, .5f, .1f), Rise(.42f, .62f, scale));
                }, 0, .06f).As(Skin), Flesh((x, y) => Seeds(x, y, 17, 0, .86f, .2f, 93),
                (0, new(.95f, .94f, .93f)), (.9f, new(.96f, .93f, .93f)), (.935f, new(.95f, .45f, .62f)), (1, new(.8f, .03f, .22f))))
        };
    }
}

internal static class Dressing
{
    /// <summary>The same mesh in a material.</summary>
    public static Mesh As(this Mesh mesh, PbrMaterial material) => new(mesh.Vertices, mesh.Indices) { Material = material };
}
