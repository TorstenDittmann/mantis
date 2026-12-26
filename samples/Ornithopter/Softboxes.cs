// Rebuild the studio light with dotnet run -c Release --file samples/Ornithopter/Softboxes.cs
#:project ../../src/Mantis.Rendering/Mantis.Rendering.csproj
#:property PublishAot=false
using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

internal static class Softboxes
{
    private readonly record struct Panel(float Longitude, float Height, float Width, float HalfHeight, Vector3 Color);

    static void Main()
    {
        static string Here([CallerFilePath] string path = "") => Path.GetDirectoryName(path)!;
        var studio = Bake();
        using var output = File.Create(Path.Combine(Here(), "Assets", "studio.mibl"));
        studio.Save(output);
    }

    private static EnvironmentMap Bake()
    {
        const int width = 256, height = 128;
        Panel[] lights =
        [
            new(2.34f, .54f, .48f, .33f, new(4.2f, 3.73f, 2.85f)),
            new(1.05f, .32f, .085f, .72f, new(8.2f, 10.6f, 11.7f)),
            new(.74f, .32f, .041f, .72f, new(2.3f, 6.6f, 8.9f)),
            new(-.57f, .36f, .31f, .39f, new(.18f, 3.3f, 5.2f)),
            new(-2.73f, -.08f, .122f, .61f, new(7.4f, 1.63f, .43f)),
            new(-1.35f, -.73f, .69f, .14f, new(.57f, .36f, 1.93f)),
            new(1.81f, -.76f, .64f, .08f, new(2.34f, .89f, .36f))
        ];
        var pixels = new Vector3[width * height];
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
        {
            float longitude = ((x + .5f) / width - .5f) * Tau;
            float latitude = (.5f - (y + .5f) / height) * PI;
            var light = new Vector3(.015f, .023f, .047f) * (1 + .64f * Sin(latitude));
            foreach (var panel in lights)
            {
                float delta = Abs(longitude - panel.Longitude);
                float dx = Min(delta, Tau - delta) - panel.Width;
                float dy = Abs(latitude - panel.Height) - panel.HalfHeight;
                float feather = Math.Clamp(.5f - 12 * Max(dx, dy), 0, 1);
                light += panel.Color * (feather * feather * (3 - 2 * feather));
            }
            pixels[y * width + x] = light;
        }
        // Extra samples smooth the broad reflections on satin without enlarging the atlas.
        return EnvironmentMap.Bake(width, height, pixels, size: 32, samples: 256);
    }
}
