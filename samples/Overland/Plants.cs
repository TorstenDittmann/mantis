using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>Meshes of the grass and the pines, and how far each is drawn.</summary>
internal static class Plants
{
    public static TerrainFoliage Create(Terrain terrain, Assets assets)
    {
        var plant = assets.Surface("plant").CreateMaterial(new PbrMaterial(Vector4.One, 0, .9f));
        // How far the top of each plant moves with its trunk, its branches, its leaves and under a wheel, in a wind of ten
        // units per second. Then its height and how fast it sways.
        Vector4 grass = new(.4f, 0, .012f, .9f), pine = new(.7f, .12f, .012f, 0);
        var blades = plant.With("leaf", new Vector4(.75f, 1, 0, 0)).With("bend", grass).With("stem", new Vector4(.56f, 3.2f, 0, 0));
        var needles = plant.With("leaf", new Vector4(0, 1, 0, 0)).With("bend", pine).With("stem", new Vector4(6.4f, 1.5f, 0, 0));
        return new(terrain,
            new FoliageLayer(Course.Grass, new FoliageLevel(0, Tuft(6, blades)), new FoliageLevel(.03f, Tuft(4, blades)))
            {
                Reach = 45, Dense = .4f, Tilt = 1, Sway = Sway(grass, 1.3f, 0),
                Tint = p => Vector3.Lerp(new(.75f, .9f, .7f), new(1.35f, 1.15f, .8f), p.Rank * .4f + p.Turn * .3f),
            },
            // Shadows use coarse shapes that stand still, so the sun's maps are drawn once.
            new FoliageLayer(Course.Pines, new FoliageLevel(0, Pine(11, 6, needles)), new FoliageLevel(.05f, Pine(7, 4, needles)),
                new FoliageLevel(.14f, Pine(5, 2, needles)))
            {
                Reach = 130, Dense = .7f, Sway = Sway(pine, 1.7f, 1.6f), Shadow = Pine(4, 1, null), ShadowReach = 70,
                Tint = p => Vector3.Lerp(new(.75f, .85f, .85f), new(1.2f, 1.15f, .85f), p.Turn),
            });
    }

    // How far the largest plant of a layer can leave its mesh in the strongest gust.
    private static float Sway(Vector4 bend, float scale, float width) =>
        scale * WindField.Reach(bend.X, bend.Y * width, bend.Z, bend.W, 1.5f * ProjectGame.Weather.Wind(0).Velocity.Length());

    // Vertex alpha is how open a point is to the sky.
    private static Mesh Tuft(int blades, ShaderMaterial material)
    {
        var vertices = new List<Vertex>();
        var indices = new List<uint>();
        for (int i = 0; i < blades; i++)
        {
            float turn = i * 2.4f, away = .06f + .3f * Sqrt((i + .5f) / blades), height = .4f + .16f * Sin(i * 5.1f);
            var (sin, cos) = SinCos(turn);
            var root = new Vector3(cos * away, 0, sin * away);
            var side = new Vector3(-sin, 0, cos) * .05f;
            var normal = Vector3.Normalize(new(cos * .5f, 1, sin * .5f));
            uint first = (uint)vertices.Count;
            vertices.Add(new(root - side, normal, new(.08f, .13f, .03f, .35f), default));
            vertices.Add(new(root + side, normal, new(.08f, .13f, .03f, .35f), default));
            vertices.Add(new(root + new Vector3(cos * height * .45f, height, sin * height * .45f), normal, new(.26f, .34f, .09f, 1), default));
            indices.AddRange([first, first + 2, first + 1]);
        }
        return new([.. vertices], [.. indices]) { Shading = material };
    }

    private static Mesh Pine(int sides, int tiers, ShaderMaterial? material)
    {
        var vertices = new List<Vertex>();
        var indices = new List<uint>();
        const float Trunk = .16f, Height = 6.4f, Crown = 1.1f;
        for (int s = 0; s < 5; s++)
        {
            Vector3 a = Ring(s, 5, Trunk, -.4f), b = Ring(s + 1, 5, Trunk, -.4f);
            Vector3 c = Ring(s, 5, Trunk * .7f, Crown + .8f), d = Ring(s + 1, 5, Trunk * .7f, Crown + .8f);
            Triangle(vertices, indices, a, b, d, Bark);
            Triangle(vertices, indices, a, d, c, Bark);
        }
        for (int t = 0; t < tiers; t++)
        {
            float from = (float)t / tiers, low = Crown + from * (Height - Crown), wide = 1.55f * (1 - from * .82f);
            float high = t == tiers - 1 ? Height : Min(Height, low + (Height - Crown) * 1.7f / tiers);
            for (int s = 0; s < sides; s++)
            {
                Vector3 a = Edge(s), b = Edge(s + 1), top = new(0, high, 0), inner = new(0, low + .35f, 0);
                Triangle(vertices, indices, a, b, top, Needle);
                Triangle(vertices, indices, b, a, inner, static _ => new(.02f, .035f, .015f, .3f));
            }

            // Branches of different length.
            Vector3 Edge(int s) => Ring(s % sides, sides, wide * (1 + (tiers > 1 ? .16f * Sin(s % sides * 4.3f + t * 2.1f) : 0)),
                low + .12f * Sin(s % sides * 3.1f + t), t * .6f);
        }
        return new([.. vertices], [.. indices]) { Shading = material, Material = material == null ? new PbrMaterial(Vector4.One, 0, 1) : null };

        static Vector3 Ring(int s, int sides, float radius, float y, float turn = 0)
        {
            var (sin, cos) = SinCos(Tau * s / sides + turn);
            return new(cos * radius, y, -sin * radius);
        }
        static Vector4 Bark(Vector3 p) => new(.16f, .1f, .06f, .7f);
        static Vector4 Needle(Vector3 p) => Vector4.Lerp(new(.06f, .13f, .06f, 1), new(.035f, .075f, .035f, .65f),
            Math.Clamp((1.2f - new Vector2(p.X, p.Z).Length()) * .6f, 0, 1));
    }

    private static void Triangle(List<Vertex> vertices, List<uint> indices, Vector3 a, Vector3 b, Vector3 c, Func<Vector3, Vector4> color)
    {
        var normal = Vector3.Normalize(Vector3.Cross(b - a, c - a));
        foreach (var p in (ReadOnlySpan<Vector3>)[a, b, c])
        {
            indices.Add((uint)vertices.Count);
            vertices.Add(new(p, normal, color(p), default));
        }
    }
}
