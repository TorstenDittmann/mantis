using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>Meshes of the grass, the shrubs and the pines, and how far each is drawn.</summary>
internal static class Plants
{
    public static TerrainFoliage Create(ProjectGame game, Assets assets, Terrain land)
    {
        var green = new PbrMaterial(Vector4.One, 0, .9f) { Translucency = new(.4f, .5f, .2f), TranslucencyDepth = .5f };
        var plant = assets.Surface("plant").CreateMaterial(green);
        // How far the top of each plant moves with its trunk, its branches, its leaves and under a foot, in a wind of ten
        // units per second. Then its height and how fast it sways.
        Vector4 grass = new(.4f, 0, .012f, 1.1f), shrub = new(.12f, .1f, .012f, .3f), pine = new(.7f, .12f, .012f, 0);
        ShaderMaterial? blades = plant.With("leaf", new Vector4(.75f, 1, 0, 0)).With("bend", grass).With("stem", new Vector4(.7f, 3.2f, 0, 0));
        ShaderMaterial? leaves = plant.With("leaf", new Vector4(0, 1, 0, 0)).With("bend", shrub).With("stem", new Vector4(.9f, 2.6f, 0, 0));
        ShaderMaterial? needles = plant.With("leaf", new Vector4(0, 1, 0, 0)).With("bend", pine).With("stem", new Vector4(6.4f, 1.5f, 0, 0));
        if (Timing.Has("plain")) blades = leaves = needles = null;
        // From about 70 meters on, a pine is a picture of itself on twelve triangles. The surface function does not run
        // while it is taken, so repeat what plant.glsl reads from the vertex colors.
        var far = Impostor.Bake([Timing.Has("rich") ? Pine(28, 25, needles) : Pine(11, 6, needles)], new()
        {
            Sway = new(pine.X, 6.4f, 1.5f), Shade = static (Mesh _, ref ImpostorSample s) =>
            {
                s.Occlusion = s.VertexColor.W;
                if (s.VertexColor.X > s.VertexColor.Y) s.Thinness = 0;
            }
        });
        bool rich = Timing.Has("rich");
        FoliageLevel[] pines = [new(0, rich ? Pine(28, 25, needles) : Pine(11, 6, needles)), new(.03f, rich ? Pine(14, 12, needles) : Pine(7, 4, needles)), new(far.Error, far.Mesh)];
        if (Timing.Has("noimpostor")) pines = pines[..2];
        if (Timing.Has("nolevels")) pines = pines[..1];
        if (Timing.Has("onlyimpostor")) pines = [new(0, far.Mesh)];
        var layers = new[]
        {
            new FoliageLayer(game.Grass, new FoliageLevel(0, Tuft(7, true, blades)), new FoliageLevel(.02f, Tuft(5, false, blades)))
            {
                Reach = Timing.Value("grassreach", 75), Dense = .35f, Tilt = 1, Sway = Sway(grass, 1.5f, 0),
                Tint = p => Vector3.Lerp(new(.75f, .9f, .7f), new(1.35f, 1.15f, .8f), p.Rank * .4f + p.Turn * .3f),
            },
            // Near shadows move with the plants. Far ones stand still, so the sun's maps are drawn once.
            new FoliageLayer(game.Shrubs, new FoliageLevel(0, Shrub(2, leaves)), new FoliageLevel(.03f, Shrub(1, leaves)))
            {
                Reach = 110, Dense = .5f, Tilt = .3f, Sway = Sway(shrub, 1.4f, .8f), Shadow = Shrub(0, null), ShadowReach = 70,
                SwayingShadow = Shrub(0, leaves), SwayCascades = 2,
                Tint = p => Vector3.Lerp(new(.8f, .95f, .8f), new(1.3f, 1.1f, .8f), p.Turn),
            },
            new FoliageLayer(Timing.Pines(game.Pines), pines)
            {
                Reach = Timing.Value("pinereach", 260), Dense = .7f, Sway = Sway(pine, 1.5f, 1.6f), Shadow = Pine(4, 1, null), ShadowReach = Timing.Value("pineshadowreach", 110),
                SwayingShadow = Pine(4, 1, needles), SwayCascades = 2,
                Tint = p => Vector3.Lerp(new(.75f, .85f, .85f), new(1.2f, 1.15f, .85f), p.Turn),
            },
        };
        string[] names = ["grass", "shrubs", "pines"];
        for (int i = 0; i < layers.Length; i++)
        {
            if (Timing.Has("still")) layers[i] = layers[i] with { SwayingShadow = null };
            if (Timing.Has("nocasters")) layers[i] = layers[i] with { Shadow = null, SwayingShadow = null };
        }
        return new(land, [.. layers.Where((_, i) => !Timing.Has("no" + names[i]) && !Timing.Has("noplants"))]);
    }

    // How far the largest plant of a layer can leave its mesh in the strongest gust.
    private static float Sway(Vector4 bend, float scale, float width) =>
        scale * WindField.Reach(bend.X, bend.Y * width, bend.Z, bend.W, 1.5f * ProjectGame.Weather.Wind(0).Velocity.Length());

    // Vertex alpha is how open a point is to the sky.
    private static Mesh Tuft(int blades, bool curved, ShaderMaterial? material)
    {
        var vertices = new List<Vertex>();
        var indices = new List<uint>();
        for (int i = 0; i < blades; i++)
        {
            float turn = i * 2.4f, away = .06f + .3f * Sqrt((i + .5f) / blades), height = .5f + .2f * Sin(i * 5.1f), width = curved ? .04f : .06f;
            var (sin, cos) = SinCos(turn);
            var root = new Vector3(cos * away, 0, sin * away);
            var side = new Vector3(-sin, 0, cos) * width;
            var lean = new Vector3(cos, 0, sin) * height * .45f;
            var normal = Vector3.Normalize(new(cos * .5f, 1, sin * .5f));
            Vector4 low = new(.08f, .13f, .03f, .35f), high = new(.26f, .34f, .09f, 1);
            uint first = (uint)vertices.Count;
            vertices.Add(new(root - side, normal, low, default));
            vertices.Add(new(root + side, normal, low, default));
            if (curved)
            {
                var middle = root + lean * .3f + new Vector3(0, height * .6f, 0);
                vertices.Add(new(middle - side * .7f, normal, Vector4.Lerp(low, high, .6f), default));
                vertices.Add(new(middle + side * .7f, normal, Vector4.Lerp(low, high, .6f), default));
                indices.AddRange([first, first + 2, first + 1, first + 1, first + 2, first + 3]);
                first += 2;
            }
            vertices.Add(new(root + lean + new Vector3(0, height, 0), normal, high, default));
            indices.AddRange([first, first + 2, first + 1]);
        }
        return new([.. vertices], [.. indices]) { Shading = material, Material = material == null ? new PbrMaterial(Vector4.One, 0, 1) : null };
    }

    private static Mesh Shrub(int detail, ShaderMaterial? material)
    {
        var vertices = new List<Vertex>();
        var indices = new List<uint>();
        ReadOnlySpan<(Vector3 Center, float Size)> balls = [(new(0, .42f, 0), .55f), (new(.38f, .3f, .15f), .4f), (new(-.25f, .28f, .36f), .38f)];
        foreach (var (center, size) in detail == 0 ? balls[..1] : balls)
        {
            int rings = 2 + detail * 2, sides = 4 + detail * 2;
            for (int r = 0; r < rings; r++)
                for (int s = 0; s < sides; s++)
                {
                    Vector3 a = At(r, s), b = At(r + 1, s), c = At(r + 1, s + 1), d = At(r, s + 1);
                    if (r < rings - 1) Triangle(vertices, indices, center + a, center + b, center + c, Leaf);
                    if (r > 0) Triangle(vertices, indices, center + a, center + c, center + d, Leaf);
                }

            // Uneven, so that it does not look like a ball.
            Vector3 At(int r, int s)
            {
                s %= sides;
                float up = PI * r / rings, around = Tau * s / sides + r * .5f;
                float bump = r == 0 || r == rings ? 1 : 1 + .22f * Sin(s * 4.7f + r * 2.9f + size * 30);
                return new Vector3(Sin(up) * Cos(around), Cos(up) * .85f, -Sin(up) * Sin(around)) * size * bump;
            }
        }
        return new([.. vertices], [.. indices]) { Shading = material, Material = material == null ? new PbrMaterial(Vector4.One, 0, 1) : null };

        static Vector4 Leaf(Vector3 p) => Vector4.Lerp(new(.05f, .09f, .03f, .4f), new(.17f, .25f, .07f, 1), Math.Clamp(p.Y / .9f, 0, 1));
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
