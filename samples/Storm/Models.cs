using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>Puts the models from Art/ in place: the boat, the pier's timbers and the shore. The ground itself is made here from the simulation's own.</summary>
internal static class Models
{
    public static PbrMaterial Glow(Vector3 color) => new(new(.02f, .02f, .02f, 1), 0, .6f, color);

    /// <summary>Lamps on the boat: place, color, size of the bulb, light and its range.</summary>
    public static readonly (Vector3 At, Vector3 Color, float Size, float Light, float Range)[] Lamps =
    [
        (new(2.05f, 9, 0), new(1, .88f, .66f), .07f, 2.5f, 12),
        // Two lamps over the working deck, one at the mast and one inside.
        (new(-2.75f, 3.5f, -.95f), new(1, .72f, .4f), 0, 3.6f, 9), (new(-2.75f, 3.5f, .85f), new(1, .72f, .4f), 0, 3.6f, 9),
        (new(1.6f, 5.5f, 0), new(1, .72f, .4f), 0, 2.5f, 7), (new(-.75f, 3.45f, 0), new(1, .64f, .32f), .05f, 1.6f, 3.4f),
        // Red to port, green to starboard and white over the name at the stern.
        (new(.7f, 3.9f, -1.62f), new(1, .05f, .02f), .05f, .8f, 4), (new(.7f, 3.9f, 1.62f), new(.03f, 1, .25f), .05f, .8f, 4),
        (new(-7.6f, 2.5f, 0), new(1, .9f, .74f), 0, 1.6f, 5),
    ];

    /// <summary>The meshes for each size of timber, with the pieces that use it.</summary>
    public static (Mesh[] Meshes, int[] Pieces)[] Pier() =>
    [
        .. Enumerable.Range(0, Harbour.Pier.Pieces.Count).GroupBy(p =>
        {
            var low = new Vector3(float.PositiveInfinity);
            foreach (var point in Harbour.Pier.Pieces[p].Hull.Points) low = Vector3.Min(low, point);
            return $"{Harbour.Parts[p]}-{-low.X * 200:0}-{-low.Y * 200:0}-{-low.Z * 200:0}";
        }).Select(group => (Scenes.Part(group.Key), group.ToArray()))
    ];

    public static IEnumerable<Batch> Shore()
    {
        Batch Still(Mesh mesh, params Instance[] at) => new(mesh, at.Length > 0 ? at : [new(Matrix4x4.Identity, Vector4.One)]) { StaticTransforms = true };
        IEnumerable<Batch> Place(string node, List<Instance> at) => Scenes.Part(node).Select(mesh => Still(mesh, [.. at]));

        // The headland. Grass lies on what is nearly level, and everything else is rock.
        const float x0 = -90, x1 = 330, z0 = -150;
        // Past the harbour the headland turns south and closes the bay.
        static float Row(float x, float v) => float.Lerp(z0, -6 + 1.1f * Max(0, x - 180), 1 - Pow(1 - v, 1.7f));
        foreach (bool grass in new[] { false, true })
        {
            var skin = Scenes.Part(grass ? "grass" : "cliff")[0];
            float tile = grass ? 1 / 7f : 1 / 9f;
            var ground = new Shapes().Sheet(300, 100, (u, v) =>
            {
                // More rows near the water, where the cliff is.
                float x = float.Lerp(x0, x1, u), z = Row(x, v), y = Harbour.Ground(x, z);
                // The two skins cross where the ground gets steep.
                float steep = Abs(Harbour.Ground(x, z + 1) - Harbour.Ground(x, z - 1)) + Abs(Harbour.Ground(x + 1, z) - Harbour.Ground(x - 1, z));
                float green = Math.Clamp(1.3f - steep * .75f + .5f * (Harbour.Noise(x * .5f, z * .5f) - .5f), -1, 1) - (y < 3 ? 2 : 0);
                return new(x, y + (grass ? .35f * green - .1f : .5f * (Harbour.Noise(x * .8f, z * .8f + y) - .5f) * Math.Clamp(y + 2, 0, 1)), z);
            }, (u, v) =>
            {
                float x = float.Lerp(x0, x1, u), z = Row(x, v), y = Harbour.Ground(x, z);
                return new Vector3(.75f + .5f * Harbour.Noise(x * .11f, z * .11f)) * (y < 1.8f ? .5f : 1);
            }, default, map: p => grass ? new(p.X * tile, p.Z * tile) : new((p.X + .3f * p.Z) * tile, (p.Y * 1.1f + p.Z * .5f) * tile));
            yield return Still(ground.Build(skin.Material!.Value, skin.Maps));
        }
        // Far off, the seabed goes on.
        yield return Still(new Shapes().Quad(new(-900, Harbour.SeaBed - .02f, 700), new(1100, Harbour.SeaBed - .02f, 700), new(1100, Harbour.SeaBed - .02f, -700), new(-900, Harbour.SeaBed - .02f, -700), new(.2f, .18f, .14f), new(2000, 1400)).Build(new(Vector4.One, 0, 1)));

        // Faces of rock stand along the foot of the cliff, and broken ones lie in the surf before them.
        var faces = new List<Instance>();
        List<Instance>[] rocks = [[], [], []];
        for (int i = 0; i < 34; i++)
        {
            float x = -40 + 7.4f * i + 3 * Harbour.Chance(i, 40), z = Shoreline(x);
            float size = 5 + 5 * Harbour.Chance(i, 41);
            faces.Add(new(Matrix4x4.CreateScale(size * 1.1f, size * (.9f + .5f * Harbour.Chance(i, 42)), size) * Matrix4x4.CreateRotationY(.7f * (Harbour.Chance(i, 43) - .5f) + (x > 60 && x < 128 ? -.45f : 0)) *
                Matrix4x4.CreateTranslation(x, size * .32f - .6f, z - size * .22f), new(new Vector3(.8f + .4f * Harbour.Chance(i, 44)), 1)));
            for (int k = 0; k < 3; k++)
            {
                float s = .7f + 1.9f * Pow(Harbour.Chance(i, 50 + k), 2);
                rocks[(i + k) % 3].Add(new(Matrix4x4.CreateScale(s) * Matrix4x4.CreateFromYawPitchRoll(Tau * Harbour.Chance(i, 60 + k), .5f * Harbour.Chance(i, 70 + k), .5f * Harbour.Chance(i, 80 + k)) *
                    Matrix4x4.CreateTranslation(x + 5 * Harbour.Chance(i, 90 + k), -.2f, z + 1.5f + 3.5f * Harbour.Chance(i, 95 + k)), new(new Vector3(.6f + .3f * Harbour.Chance(i, 99 + k)), 1)));
            }
        }
        for (int i = 0; i < Harbour.Rocks.Length; i++)
        {
            var rock = Harbour.Rocks[i];
            rocks[i % 2].Add(new(Matrix4x4.CreateScale(rock.Z * 1.15f, rock.Z * .95f, rock.Z * 1.1f) * Matrix4x4.CreateRotationY(i * 2.1f) * Matrix4x4.CreateTranslation(rock.X, -.3f, rock.Y), new(.75f, .75f, .75f, 1)));
        }
        // Armour stones at the feet of the moles.
        for (int i = 0; i < 64; i++)
        {
            bool south = i % 4 != 0;
            float along = i * .75f, z = south ? Harbour.SouthLight + 1 + along : Harbour.NorthLight - 1 - along * .3f;
            rocks[i % 2].Add(new(Matrix4x4.CreateScale(.8f + .7f * Harbour.Chance(i, 1)) * Matrix4x4.CreateFromYawPitchRoll(i * 1.9f, i * 2.7f, i) *
                Matrix4x4.CreateTranslation(Harbour.Mouth - 5.6f - 2 * Harbour.Chance(i, 2), -.3f + .8f * Harbour.Chance(i, 3), z), new(.8f, .8f, .8f, 1)));
        }
        foreach (var batch in Place("cliff-face", faces).Concat(rocks.SelectMany((at, i) => Place($"rock-{i}", at)))) yield return batch;
        foreach (var mesh in Scenes.Part("mouth")) yield return Still(mesh);

        // Houses above the harbour. Their lit windows look out to sea.
        List<Instance>[] houses = [[], []];
        for (int i = 0; i < 15; i++)
        {
            float x = 146 + 10.5f * i + 4 * Harbour.Chance(i, 11), z = -29 - 24 * Harbour.Chance(i, 12), y = Harbour.Ground(x, z) + .2f;
            houses[i % 2].Add(new(Matrix4x4.CreateRotationY(-.35f + .5f * (Harbour.Chance(i, 13) - .5f)) * Matrix4x4.CreateTranslation(x, y, z), new(new Vector3(.75f + .4f * Harbour.Chance(i, 15)), 1)));
        }
        foreach (var batch in houses.SelectMany((at, i) => Place($"house-{i}", at))) yield return batch;
    }

    // Where the ground comes out of the water, seen from the sea.
    private static float Shoreline(float x)
    {
        float z = -4;
        while (z > -140 && Harbour.Ground(x, z) < .5f) z -= .5f;
        return z;
    }

    /// <summary>The lamps of the harbour mouth: north, then south.</summary>
    public static Vector3 Light(int index) => index == 0 ? new(Harbour.Mouth - 1.4f, 14, Harbour.NorthLight - 2.6f) : new(Harbour.Mouth - 1.4f, 7.15f, Harbour.SouthLight + 2);
}
