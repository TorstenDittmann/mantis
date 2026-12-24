using System.Numerics;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>The light under the clouds: the pale gap ahead, how dark the clouds are and how thick the air is.</summary>
public readonly record struct Mood(Vector3 Dawn, float Gap, float Dark, float Thick, float Rain, float Wind)
{
    public static Mood Lerp(Mood a, Mood b, float t) => new(Vector3.Lerp(a.Dawn, b.Dawn, t), float.Lerp(a.Gap, b.Gap, t),
        float.Lerp(a.Dark, b.Dark, t), float.Lerp(a.Thick, b.Thick, t), float.Lerp(a.Rain, b.Rain, t), float.Lerp(a.Wind, b.Wind, t));

    private Vector3 Way => new(MathF.Cos(Gap), 0, MathF.Sin(Gap));

    /// <summary>hazeLight in Art/storm.glsl.</summary>
    public Vector3 Haze(Vector3 d)
    {
        float ahead = Vector3.Dot(Vector3.Normalize(new(d.X + 1e-4f, 0, d.Z + 1e-4f)), Way);
        var dull = Vector3.Lerp(new(.060f, .078f, .084f), new(.020f, .027f, .031f), Dark);
        return dull * (.75f + .35f * ahead) + Dawn * (.30f * Sea.Smooth(.35f, 1, ahead) + .22f * MathF.Pow(MathF.Max(ahead, 0), 24));
    }

    /// <summary>mirrorSky in Art/storm.glsl, without strikes.</summary>
    public Vector3 Sky(Vector3 d)
    {
        if (d.Y < 0) return Vector3.Lerp(Haze(d), Vector3.Lerp(new(.012f, .017f, .019f), new(.0036f, .0052f, .0060f), Dark), Sea.Smooth(0, .25f, -d.Y));
        var roof = Vector3.Lerp(new(.075f, .094f, .100f), new(.0165f, .0215f, .0240f), Dark);
        float ahead = Vector3.Dot(Vector3.Normalize(new(d.X + 1e-4f, 0, d.Z + 1e-4f)), Way), high = .030f + .05f * MathF.Max(ahead, 0);
        float gap = MathF.Exp(-MathF.Pow(d.Y / high, 1.3f)) * Sea.Smooth(.3f, 1, ahead);
        return Vector3.Lerp(Haze(d), roof, Sea.Smooth(0, .22f, d.Y)) + Dawn * (gap * .75f);
    }

    public EnvironmentMap Bake()
    {
        const int wide = 96, high = 48;
        var light = new Vector3[wide * high];
        for (int y = 0; y < high; y++)
            for (int x = 0; x < wide; x++)
            {
                float around = (x + .5f) / wide * MathF.Tau - MathF.PI, up = MathF.PI * (.5f - (y + .5f) / high);
                light[y * wide + x] = Sky(new(MathF.Cos(up) * MathF.Cos(around), MathF.Sin(up), MathF.Cos(up) * MathF.Sin(around)));
            }
        return EnvironmentMap.Bake(wide, high, light, size: 16, samples: 48);
    }

    /// <summary>Haze colors are stored as a display shows them.</summary>
    public static Vector3 Display(Vector3 c)
    {
        static float One(float v) => v <= .0031308f ? v * 12.92f : 1.055f * MathF.Pow(v, 1 / 2.4f) - .055f;
        return new(One(c.X), One(c.Y), One(c.Z));
    }
}
