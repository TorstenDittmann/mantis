using System.Numerics;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// How the presentation draws the recorded shell: its trail, spark ribbons, embers and dust, chips that land in the
/// street, a scorch on the surviving wall and a shock ring. ImpactEffects rebuilds all of it from the event the
/// simulation records, so a seek, a rewind or the camera cut at 16.86 s never starts it twice.
/// Only graphical hosts touch this class.
/// </summary>
internal static class Impact
{
    public static readonly ImpactEffect Shell = new()
    {
        Trail = new ImpactTrail
        {
            Lead = .4f, Length = .055f, Width = .09f, HeadColor = new(5, 3.6f, 1.8f), TailColor = new(1.1f, .42f, .1f)
        },
        Ribbons = new ImpactRibbons
        {
            Count = 56, Lifetime = new(.3f, 1.1f), Speed = new(3.5f, 13), Spread = 1.35f, Drag = 1.1f, Length = .045f,
            Width = .03f, HeadColor = new(4.5f, 3, 1.3f), TailColor = new(1.6f, .42f, .08f)
        },
        Particles =
        [
            // Embers that hang in the air after the flash.
            new(new ParticleEffect
            {
                Capacity = 160, Bursts = [new(0, 160)], Lifetime = new(.8f, 2.2f), Shape = ParticleShape.Sphere,
                ShapeSize = new(.5f), Spread = 1.2f, Speed = new(1, 4), Gravity = new(0, -1.5f, 0), Drag = 1.6f,
                Size = new(.03f, .06f), Opacity = new(1, 1, .7f, 0), StartColor = new(4, 2.2f, .7f), EndColor = new(1.4f, .25f, .05f)
            }, Lift: .3f),
            // Stone dust rolling along the street, lit by the sun and soft where it meets the ground.
            new(new ParticleEffect
            {
                Capacity = 140, Rate = 140, Duration = .7f, Lifetime = new(2.2f, 3.6f), Shape = ParticleShape.Box,
                ShapeSize = new(2, .3f, .3f), Spread = 1, Speed = new(.6f, 2.2f), Gravity = new(0, .25f, 0), Drag = 1.3f,
                Size = new(.7f, 1.4f), SizeCurve = new(.5f, 1, 1.4f, 1.7f), Opacity = new(0, .42f, .26f, 0),
                StartColor = new(.62f, .54f, .44f), EndColor = new(.74f, .69f, .62f), Look = ParticleLook.Lit, SoftDistance = .5f
            }, Delay: .08f, Lift: .2f)
        ],
        Decal = new ImpactDecal(new DecalMaterial(new PbrMaterial(Vector4.One, 0, .95f),
            new SurfaceMaps(new TextureMap(Scorch(), WrapS: 33071, WrapT: 33071), Alpha: AlphaMode.Blend)) { FadeIn = 4 },
            "wall", new(7.4f, 3.6f), Depth: .5f, Turn: false),
        Debris = new ImpactDebris(Geometry.Cube)
        {
            Count = 90, Size = new(.025f, .085f), Speed = new(2, 7.5f), Spread = 1.3f, Lifetime = new(9, 14), Fade = 1.5f,
            Floor = 0, Restitution = .28f, Friction = .45f,
            Colors = [new(.68f, .61f, .51f, 1), new(.58f, .53f, .46f, 1), new(.43f, .38f, .33f, 1), new(.33f, .29f, .26f, 1)]
        },
        Distortion = new ImpactDistortion { Duration = .5f, Radius = 3.6f, Width = .28f, Strength = .07f, Lift = .4f }
    };

    // A soot mark: dark at the center, broken up at the rim. The wall's opening takes the middle out of it, so only the
    // rim lands on the stones either side.
    private static Atlas Scorch()
    {
        const int Size = 128;
        var pixels = new byte[Size * Size * 4];
        var rng = new Random(780);
        var lumps = new float[16, 16];
        for (int y = 0; y < 16; y++)
            for (int x = 0; x < 16; x++)
                lumps[x, y] = rng.NextSingle();
        float Noise(float u, float v)
        {
            float x = u * 15, y = v * 15;
            int i = (int)x, j = (int)y;
            float fx = x - i, fy = y - j;
            float a = float.Lerp(lumps[i, j], lumps[Math.Min(i + 1, 15), j], fx);
            float b = float.Lerp(lumps[i, Math.Min(j + 1, 15)], lumps[Math.Min(i + 1, 15), Math.Min(j + 1, 15)], fx);
            return float.Lerp(a, b, fy);
        }
        for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                float u = (x + .5f) / Size, v = (y + .5f) / Size;
                float r = Vector2.Distance(new(u, v), new(.5f)) * 2;
                float rough = .75f + .5f * Noise(u, v);
                float cover = Math.Clamp((1.12f - r * rough) * 2.6f, 0, 1) * .93f;
                int k = (y * Size + x) * 4;
                byte shade = (byte)(8 + 18 * Noise(v, u));
                pixels[k] = shade;
                pixels[k + 1] = (byte)(shade * .85f);
                pixels[k + 2] = (byte)(shade * .7f);
                pixels[k + 3] = (byte)(cover * 255);
            }
        return new Atlas(Size, Size, pixels);
    }
}
