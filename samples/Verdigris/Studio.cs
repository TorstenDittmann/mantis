using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>A procedural studio panorama: one warm key, a cool strip and a dim floor bounce.</summary>
internal static class Studio
{
    public static EnvironmentMap Bake()
    {
        const int width = 256, height = 128;
        (float Longitude, float Latitude, float Width, float HalfHeight, Vector3 Color)[] panels =
        [
            (2.1f, .5f, .5f, .3f, new(6.4f, 5.1f, 3.6f)),
            (-.9f, .3f, .09f, .62f, new(2.2f, 3.6f, 4.8f)),
            (.2f, .9f, 1.4f, .12f, new(1.1f, 1.2f, 1.35f)),
            (-2.6f, -.45f, .8f, .2f, new(.55f, .34f, .2f))
        ];
        var pixels = new Vector3[width * height];
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
        {
            float longitude = ((x + .5f) / width - .5f) * Tau;
            float latitude = (.5f - (y + .5f) / height) * PI;
            var light = new Vector3(.03f, .034f, .045f) * (1 + .7f * Sin(latitude));
            foreach (var panel in panels)
            {
                float delta = Abs(longitude - panel.Longitude);
                float dx = Min(delta, Tau - delta) - panel.Width;
                float dy = Abs(latitude - panel.Latitude) - panel.HalfHeight;
                float feather = Math.Clamp(.5f - 10 * Max(dx, dy), 0, 1);
                light += panel.Color * (feather * feather * (3 - 2 * feather));
            }
            pixels[y * width + x] = light;
        }
        return EnvironmentMap.Bake(width, height, pixels, size: 32, samples: 48);
    }
}
