using System.Numerics;
using Mantis.Rendering;
using static System.MathF;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

/// <summary>
/// Flakes and drops around the courier. The engine draws its own close to the eye, for a camera that stands in the weather.
/// This one looks down on it from afar. The boxes repeat, so walking on does not move what falls.
/// </summary>
internal static class Precipitation
{
    private static readonly Vector3 SnowBox = new(76, 28, 76), RainBox = new(60, 26, 60);
    private static readonly Mesh Flake = new(
        [new(new(1, 0, 0), new(1, .6f, 0), Vector4.One, default), new(new(-1, 0, 0), new(-1, .6f, 0), Vector4.One, default), new(new(0, 1, 0), Vector3.UnitY, Vector4.One, default),
            new(new(0, -1, 0), Vector3.UnitY, Vector4.One, default), new(new(0, 0, 1), new(0, .6f, 1), Vector4.One, default), new(new(0, 0, -1), new(0, .6f, -1), Vector4.One, default)],
        [0, 2, 4, 4, 2, 1, 1, 2, 5, 5, 2, 0, 0, 4, 3, 4, 1, 3, 1, 5, 3, 5, 0, 3]) { Material = new PbrMaterial(Vector4.One, 0, 1) { Translucency = new(.6f), TranslucencyDepth = 1 } };

    public static void Append(Scene scene, WeatherConditions conditions, Vector3 around, Vector3 eye, double seconds)
    {
        if (conditions.Snow > 0)
        {
            var flakes = new Instance[(int)Ceiling(conditions.Snow * 8000)];
            for (int i = 0; i < flakes.Length; i++)
            {
                var (at, random) = Place(i, SnowBox, new(1.5f, -1.9f, .6f), around, seconds);
                // None so near that it fills the picture.
                float size = Vector3.DistanceSquared(at, eye) < 220 ? 0 : .032f + .04f * random;
                float sway = (float)(seconds * (1.1 + random) % Tau) + i;
                flakes[i] = new(CreateScale(size) * CreateTranslation(at + new Vector3(Sin(sway), 0, Cos(sway)) * .3f), new(.95f, .97f, 1, 1));
            }
            scene.Batches.Add(new(Flake, flakes) { Passes = RenderPass.Color, Id = "snow" });
        }
        if (conditions.Rain > 0)
        {
            var way = Vector3.Normalize(new(2.4f, -9, .9f));
            var drops = new Instance[(int)Ceiling(conditions.Rain * 3200)];
            for (int i = 0; i < drops.Length; i++)
            {
                var (at, random) = Place(i, RainBox, way * 11, around, seconds);
                // A thin line that shows its broad side to the eye.
                var side = Vector3.Normalize(Vector3.Cross(way, eye - at));
                var front = Vector3.Cross(side, way);
                float wide = Vector3.DistanceSquared(at, eye) < 120 ? 0 : .013f, high = .28f + .2f * random;
                drops[i] = new(new(side.X * wide, side.Y * wide, side.Z * wide, 0, way.X * high, way.Y * high, way.Z * high, 0,
                    front.X * wide, front.Y * wide, front.Z * wide, 0, at.X, at.Y, at.Z, 1), new(.7f, .77f, .85f, .4f));
            }
            scene.Batches.Add(new(Flake, drops) { Passes = RenderPass.Transparent, Id = "rain" });
        }
    }

    private static (Vector3 At, float Random) Place(int i, Vector3 box, Vector3 velocity, Vector3 around, double seconds)
    {
        // Three sequences that fill a box evenly.
        double x = i * .8191725134 % 1 * box.X + velocity.X * seconds, y = i * .6710436067 % 1 * box.Y + velocity.Y * seconds, z = i * .5497004779 % 1 * box.Z + velocity.Z * seconds;
        var low = around - new Vector3(box.X / 2, 3, box.Z / 2);
        return (new(Wrap(x, low.X, box.X), Wrap(y, low.Y, box.Y), Wrap(z, low.Z, box.Z)), (float)(i * .4142135624 % 1));
    }

    private static float Wrap(double at, double low, double size) => (float)(at - Math.Floor((at - low) / size) * size);
}
