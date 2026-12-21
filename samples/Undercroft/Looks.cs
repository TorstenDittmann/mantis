using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>Procedural decal images and materials. Each image is generated once at startup from fixed seeds.</summary>
internal static class Looks
{
    private const int Size = 64, Clamp = 33071;

    /// <summary>Soot and damp: dark, rough and patchy, permanent.</summary>
    public static readonly DecalMaterial Grime = new(new PbrMaterial(new(.11f, .09f, .07f, .85f), 0, .95f),
        Maps(Image((u, v) => Mottled(u, v, 3, .55f), (u, v) => new(.8f + .2f * Noise(u * 9, v * 9, 7), .75f, .65f))));

    /// <summary>A muddy boot print that fades out over three seconds after eight seconds on the floor.</summary>
    public static readonly DecalMaterial Footprint = new(new PbrMaterial(new(.16f, .11f, .07f, .9f), 0, .85f),
        Maps(Image(Sole, (u, v) => new(.9f, .85f, .8f))))
    { FadeIn = 6, Lifetime = 660, FadeOut = 180 };

    /// <summary>A dark, glossy puddle that dries over four seconds.</summary>
    public static readonly DecalMaterial Puddle = new(new PbrMaterial(new(.02f, .025f, .03f, .8f), 0, .05f),
        Maps(Image((u, v) => Mottled(u, v, 11, .25f), (u, v) => Vector3.One)))
    { FadeIn = 45, Lifetime = 460, FadeOut = 240 };

    /// <summary>A chipped crater with exposed brick and a tangent-space dent.</summary>
    public static readonly DecalMaterial Chip = new(new PbrMaterial(new(1, 1, 1, 1), 0, .9f) { NormalScale = 1.4f },
        Maps(Image(Crater, (u, v) => Radius(u, v) < .28f ? new(.42f, .3f, .25f) : new(.36f, .34f, .31f)), Image(Dent, null)))
    { FadeOut = 45 };

    private static SurfaceMaps Maps(Atlas color, Atlas? normal = null) => new(
        new TextureMap(color, WrapS: Clamp, WrapT: Clamp), normal == null ? null : new TextureMap(normal, WrapS: Clamp, WrapT: Clamp),
        Alpha: AlphaMode.Blend);

    /// <summary>Coverage from <paramref name="alpha"/> and sRGB color from <paramref name="color"/>, or a normal map when color is null.</summary>
    private static Atlas Image(Func<float, float, float> alpha, Func<float, float, Vector3>? color)
    {
        var pixels = new byte[Size * Size * 4];
        for (int y = 0; y < Size; y++)
        for (int x = 0; x < Size; x++)
        {
            float u = (x + .5f) / Size, v = (y + .5f) / Size;
            int i = 4 * (y * Size + x);
            Vector3 rgb;
            float a;
            if (color == null)
            {
                rgb = Slope(u, v, alpha) * .5f + new Vector3(.5f);
                a = 1;
            }
            else
            {
                rgb = color(u, v);
                a = Math.Clamp(alpha(u, v), 0, 1);
            }
            pixels[i] = (byte)(Math.Clamp(rgb.X, 0, 1) * 255);
            pixels[i + 1] = (byte)(Math.Clamp(rgb.Y, 0, 1) * 255);
            pixels[i + 2] = (byte)(Math.Clamp(rgb.Z, 0, 1) * 255);
            pixels[i + 3] = (byte)(a * 255);
        }
        return new Atlas(Size, Size, pixels);
    }

    // The normal of a height field, with the image's V axis pointing down.
    private static Vector3 Slope(float u, float v, Func<float, float, float> height)
    {
        const float e = 1f / Size;
        float dx = (height(u + e, v) - height(u - e, v)) / (2 * e);
        float dy = (height(u, v + e) - height(u, v - e)) / (2 * e);
        return Vector3.Normalize(new(-dx * .08f, dy * .08f, 1));
    }

    private static float Radius(float u, float v) => Vector2.Distance(new(u, v), new(.5f, .5f));

    private static float Edge(float distance, float width) => Math.Clamp(1 - distance / width, 0, 1);

    // A soft blob with a ragged edge.
    private static float Mottled(float u, float v, int seed, float grain)
    {
        float wobble = Noise(u * 4, v * 4, seed) - .5f;
        float edge = Edge(Radius(u, v) + .12f * wobble, .48f);
        float patches = 1 - grain + grain * Noise(u * 12, v * 12, seed + 1);
        return Clamp01(Smooth(edge) * 1.6f) * patches;
    }

    // A boot sole pointing up the image: a broad ball and a separate heel, with tread gaps.
    private static float Sole(float u, float v)
    {
        float ball = Ellipse(u, v, .5f, .32f, .36f, .26f), heel = Ellipse(u, v, .5f, .78f, .3f, .17f);
        float tread = Sin(v * 70) > .55f ? .35f : 1;
        return Smooth(Math.Max(ball, heel)) * tread * (.75f + .25f * Noise(u * 10, v * 10, 5));
    }

    private static float Ellipse(float u, float v, float cx, float cy, float rx, float ry)
    {
        float x = (u - cx) / rx, y = (v - cy) / ry;
        return Clamp01((1 - Sqrt(x * x + y * y)) * 6);
    }

    // Cracked plaster around a hole that shows brick.
    private static float Crater(float u, float v)
    {
        float r = Radius(u, v), angle = Atan2(v - .5f, u - .5f);
        float rim = Edge(r + .08f * (Noise(angle * 3, 0, 13) - .5f), .42f);
        float cracks = Cos(angle * 5 + 1.3f + 2 * r) > .985f ? .8f * Edge(r, .5f) : 0;
        return Clamp01(Smooth(rim) * 1.5f + cracks);
    }

    // A bowl one fifth as deep as it is wide, inside a raised lip.
    private static float Dent(float u, float v)
    {
        float r = Radius(u, v);
        return r < .3f ? -.2f * (1 - r * r / .09f) : .04f * Edge(Abs(r - .34f), .06f);
    }

    private static float Clamp01(float x) => Math.Clamp(x, 0, 1);
    private static float Smooth(float x) => x * x * (3 - 2 * x);

    // Value noise from an integer hash, smooth between lattice points.
    private static float Noise(float x, float y, int seed)
    {
        int xi = (int)Floor(x), yi = (int)Floor(y);
        float fx = Smooth(x - xi), fy = Smooth(y - yi);
        float a = Hash(xi, yi, seed), b = Hash(xi + 1, yi, seed), c = Hash(xi, yi + 1, seed), d = Hash(xi + 1, yi + 1, seed);
        return a + (b - a) * fx + (c - a) * fy + (a - b - c + d) * fx * fy;
    }

    private static float Hash(int x, int y, int seed)
    {
        uint h = (uint)(x * 374761393 + y * 668265263 + seed * 144665);
        h = (h ^ (h >> 13)) * 1274126177;
        return (h ^ (h >> 16)) / (float)uint.MaxValue;
    }

    private static readonly Mesh Rubble = new(Geometry.Cube.Vertices, Geometry.Cube.Indices)
    {
        Material = new PbrMaterial(new(.5f, .46f, .4f, 1), 0, .9f)
    };
    private static readonly Vector4[] Shades = [Vector4.One, new(.8f, .78f, .75f, 1), new(.62f, .58f, .54f, 1)];

    private static ParticleEffect Dust(int count, float size, float life) => new()
    {
        Capacity = count, Bursts = [new(0, count)], Lifetime = new(life * .6f, life), Shape = ParticleShape.Sphere,
        ShapeSize = new(size * .6f), Spread = 1.2f, Speed = new(.3f, 1.4f), Gravity = new(0, -.15f, 0), Drag = 2,
        Size = new(size * .5f, size), SizeCurve = new(.5f, 1, 1.4f, 1.7f), Opacity = new(0, .32f, .18f, 0),
        StartColor = new(.5f, .46f, .4f), EndColor = new(.55f, .51f, .46f), Look = ParticleLook.Lit, SoftDistance = .4f
    };

    /// <summary>One blow against the panel: a few sparks, a puff and crumbs that fall to the flags.</summary>
    public static readonly ImpactEffect Strike = new()
    {
        Ribbons = new ImpactRibbons { Count = 9, Lifetime = new(.15f, .4f), Speed = new(2, 5), Width = .014f },
        Particles = [new(Dust(10, .3f, .8f), Lift: .05f)],
        Debris = new ImpactDebris(Rubble) { Count = 9, Size = new(.02f, .055f), Speed = new(.6f, 2.2f), Lifetime = new(1.2f, 2), Floor = 0, Colors = Shades }
    };

    /// <summary>The panel bursts into the cellar. The last pieces are gone before it is rebuilt two seconds later.</summary>
    public static readonly ImpactEffect Collapse = new()
    {
        Particles = [new(Dust(56, 1.1f, 1.8f), Lift: .2f)],
        Debris = new ImpactDebris(Rubble)
        {
            Count = 110, Size = new(.05f, .2f), Speed = new(1, 5), Spread = 1.25f, Lifetime = new(1.55f, 1.9f), Fade = .4f, Floor = 0, Colors = Shades
        },
        Distortion = new ImpactDistortion { Duration = .35f, Radius = 2.4f, Strength = .05f }
    };
}
