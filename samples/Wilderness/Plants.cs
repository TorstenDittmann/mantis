using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>What grows and lies in the valley, and how far each kind is drawn.</summary>
internal static class Plants
{
    private static readonly string[] Firs = ["fir-tall", "fir-wide", "fir-bare", "fir-young"];
    // How far the top of each plant moves with its trunk, its branches, its leaves and under a foot, in a wind of ten units
    // per second. Then its height and how fast it sways.
    private static readonly Vector4[] FirBend = [new(.55f, .05f, .012f, 0), new(.45f, .05f, .012f, 0), new(.5f, .05f, .012f, 0), new(.35f, .05f, .012f, 0)];
    private static readonly Vector2[] FirStem = [new(19, .9f), new(14, 1.1f), new(14.5f, 1.05f), new(8.8f, 1.5f)];
    private static readonly Vector4 GrassBend = new(.32f, 0, .014f, .6f), TuftBend = new(.16f, 0, .01f, .4f), FernBend = new(.06f, .08f, .012f, .3f);

    /// <summary>Far trees are pictures. mantis bake draws them, because an interpreted browser build would take minutes.</summary>
    public static IEnumerable<ImpostorBake> Impostors() => Firs.Select((_, kind) => Far(kind));

    private static ImpostorBake Far(int kind) => new(Firs[kind], [Plain(Scenes.Load("forest"), Firs[kind] + "-1")], new()
    {
        Sway = new(FirBend[kind].X, FirStem[kind].X, FirStem[kind].Y), Columns = 12, Rows = 3, Elevation = .8f, Samples = 2, Size = 256,
        // The bake cannot run fir.glsl, so repeat it here.
        Shade = static (Mesh _, ref ImpostorSample s) =>
        {
            float open = Max(s.VertexColor.X, .05f);
            bool needle = s.UV.X < .5f && s.UV.Y < .5f;
            s.BaseColor *= (needle ? .8f + .45f * open : .82f) / open;
            s.Occlusion *= .35f + .65f * open;
            s.Thinness = needle ? open : 0;
            if (needle) s.Roughness = .62f;
        }
    });

    /// <param name="wind">The strongest gust in units per second.</param>
    public static TerrainFoliage Create(Terrain terrain, Mantis.Game.Assets assets, float wind)
    {
        var forest = Scenes.Load("forest");
        var layers = new List<FoliageLayer>();
        var needles = assets.Surface("fir").CreateMaterial(new PbrMaterial(Vector4.One, 0, 1) { Translucency = new(.24f, .34f, .09f), TranslucencyDepth = .4f });
        for (int kind = 0; kind < Firs.Length; kind++)
        {
            string name = Firs[kind];
            var (bend, stem) = (FirBend[kind], FirStem[kind]);
            var shading = needles.With("bend", bend).With("stem", new Vector4(stem.X, stem.Y, 0, 0));
            var far = assets.Impostor(Far(kind));
            // Shadows come from simpler trees. The nearest ones move with the wind, the far ones stand still, so the sun's maps
            // are drawn once.
            layers.Add(new(Valley.Trees(kind), new FoliageLevel(0, Shaded(forest, name + "-0", shading)), new FoliageLevel(.022f, Shaded(forest, name + "-1", shading)),
                new FoliageLevel(.055f, Shaded(forest, name + "-2", shading)), new FoliageLevel(Max(far.Error, .08f), far.Mesh))
            {
                // A cut often changes just a few trees in each of four levels. Keep repacks local.
                PlantsPerDraw = 1024,
                Reach = Valley.Radius - Valley.Ahead, Dense = .85f, Sway = Sway(bend, 1.3f, 3, wind), Tint = Needles,
                Shadow = Plain(forest, name + "-3"), ShadowReach = 130, SwayingShadow = Shaded(forest, name + "-2", shading), SwayCascades = 1,
            });
        }

        var leaf = assets.Surface("plant").CreateMaterial(new PbrMaterial(Vector4.One, 0, .8f) { Translucency = new(.35f, .45f, .14f), TranslucencyDepth = .2f });
        var fern = leaf.With("leaf", new Vector4(.45f, 0, 0, 0)).With("bend", FernBend).With("stem", new Vector4(.45f, 2.4f, 0, 0));
        layers.Add(new(Valley.Ferns, new FoliageLevel(0, Shaded(forest, "fern-large-0", fern)), new FoliageLevel(.012f, Shaded(forest, "fern-large-1", fern)))
        {
            Reach = 60, Dense = .4f, Tilt = .6f, Sway = Sway(FernBend, 1.6f, 1, wind),
            Tint = p => Vector3.Lerp(new(.8f, .85f, .62f), new(1.35f, 1.3f, .7f), p.Turn) * (.9f + .3f * p.Rank),
        });

        var blade = leaf.With("leaf", new Vector4(.72f, 1, 0, 0));
        ShaderMaterial tall = blade.With("bend", GrassBend).With("stem", new Vector4(.8f, 2.8f, 0, 0)), low = blade.With("bend", TuftBend).With("stem", new Vector4(.8f, 3.4f, 0, 0));
        layers.Add(new(Valley.Meadow, new FoliageLevel(0, Tuft(11, 3, true, tall)), new FoliageLevel(.008f, Tuft(8, 2, true, tall)), new FoliageLevel(.024f, Tuft(6, 1, false, tall)))
        {
            Reach = 95, Dense = .3f, Tilt = .8f, Sway = Sway(GrassBend, 1.3f, 0, wind), Tint = Grass,
        });
        layers.Add(new(Valley.Tufts, new FoliageLevel(0, Tuft(12, 2, false, low)), new FoliageLevel(.015f, Tuft(7, 1, false, low)))
        {
            Reach = 55, Dense = .35f, Tilt = 1, Sway = Sway(TuftBend, 1, 0, wind), Tint = p => Grass(p) * new Vector3(.8f, .9f, .75f),
        });
        layers.Add(new(Valley.Flowers, new FoliageLevel(0, Flower(6, tall)), new FoliageLevel(.012f, Flower(4, tall)))
        {
            Reach = 60, Dense = .4f, Tilt = .5f, Sway = Sway(GrassBend, 1.3f, 0, wind),
            Tint = p => p.Turn < .55f ? new(1, 1, 1) : p.Turn < .85f ? new(1, .72f, .12f) : new(.5f, .42f, 1),
        });

        for (int kind = 0; kind < 3; kind++)
            layers.Add(Still(Valley.Stones(kind), forest, "mossy-" + (kind == 0 ? 0 : kind + 1), 150));
        layers.Add(Still(Valley.Logs, forest, "log", 80));
        layers.Add(Still(Valley.Stumps, forest, "stump", 80));
        return new(terrain, [.. layers]) { Background = true };
    }

    private static FoliageLayer Still(TerrainScatter places, Mantis.Game.ModelScene forest, string name, float reach) =>
        new(places, new FoliageLevel(0, Plain(forest, name + "-0")), new FoliageLevel(.03f, Plain(forest, name + "-1")))
        {
            Reach = reach, Dense = .6f, Tilt = .7f, Shadow = Plain(forest, name + "-1"), ShadowReach = 60,
        };

    private static Vector3 Needles(ScatterPoint p) => Vector3.Lerp(new(.62f, .8f, .72f), new(1.25f, 1.12f, .72f), Valley.Pick(p.Position, 5)) * (.85f + .3f * p.Rank);
    private static Vector3 Grass(ScatterPoint p) => Vector3.Lerp(new(.7f, .95f, .6f), new(1.5f, 1.15f, .7f), p.Rank * .5f + Valley.Pick(p.Position * .02f, 6) * .3f);

    // How far the largest plant of a layer can leave its mesh in the strongest gust.
    private static float Sway(Vector4 bend, float scale, float width, float wind) => scale * WindField.Reach(bend.X, bend.Y * width, bend.Z, bend.W, wind);

    private static Mesh Plain(Mantis.Game.ModelScene forest, string name) => forest.Primitives.Single(p => p.MeshName == name).Mesh;

    private static Mesh Shaded(Mantis.Game.ModelScene forest, string name, ShaderMaterial shading)
    {
        var mesh = Plain(forest, name);
        return new(mesh.Vertices, mesh.Indices) { Shading = shading, Maps = mesh.Maps, Uv1 = mesh.Uv1 };
    }

    // Blades with a bend in them. Vertex alpha is how open a point is to the sky.
    private static Mesh Tuft(int blades, int joints, bool seeds, ShaderMaterial material)
    {
        var vertices = new List<Vertex>();
        var indices = new List<uint>();
        for (int i = 0; i < blades; i++)
        {
            float turn = i * 2.4f, away = .02f + .2f * Sqrt((i + .5f) / blades), height = .62f + .22f * Sin(i * 5.1f), width = joints == 1 ? .017f : .0095f;
            var (sin, cos) = SinCos(turn);
            var (aside, along) = SinCos(turn + 1.1f * Sin(i * 3.7f));
            var root = new Vector3(cos * away, -.03f, sin * away);
            var side = new Vector3(-aside, 0, along) * width;
            var normal = Vector3.Normalize(new(cos * .7f, 1, sin * .7f));
            bool stalk = seeds && i % 4 == 0;
            Vector4 low = new(.065f, .1f, .026f, .45f), high = stalk ? new(.42f, .34f, .17f, 1) : new(.17f, .23f, .055f, 1);
            for (int j = 0; j <= joints; j++)
            {
                float t = (float)j / (joints + 1), lean = t * t * height * (stalk ? .22f : .62f);
                var at = root + new Vector3(cos * lean, height * (stalk ? 1.25f : 1) * t * (1 - .12f * t), sin * lean);
                float wide = 1 - t * .55f;
                var color = Vector4.Lerp(low, high, t);
                vertices.Add(new(at - side * wide, normal, color, default));
                vertices.Add(new(at + side * wide, normal, color, default));
                uint k = (uint)vertices.Count;
                if (j > 0) indices.AddRange([k - 4, k - 2, k - 3, k - 3, k - 2, k - 1]);
            }
            float tip = height * (stalk ? .22f : .62f);
            uint last = (uint)vertices.Count;
            vertices.Add(new(root + new Vector3(cos * tip, height * (stalk ? 1.25f : 1) * .88f, sin * tip), normal, high, default));
            indices.AddRange([last - 2, last, last - 1]);
        }
        return new([.. vertices], [.. indices]) { Shading = material };
    }

    // A few stems with an open bloom each. The tint of the plant colors stem and bloom, so the stem is almost black.
    private static Mesh Flower(int petals, ShaderMaterial material)
    {
        var vertices = new List<Vertex>();
        var indices = new List<uint>();
        for (int i = 0; i < 4; i++)
        {
            var (sin, cos) = SinCos(i * 2.4f + .7f);
            float away = .04f + .05f * i, height = .42f + .11f * Sin(i * 4.1f), size = .026f + .005f * Sin(i * 2.2f);
            Vector3 root = new(cos * away, 0, sin * away), top = root + new Vector3(cos * .08f, height, sin * .08f), side = new(-sin * .004f, 0, cos * .004f);
            uint first = (uint)vertices.Count;
            Vector4 stem = new(.05f, .09f, .03f, .8f);
            vertices.Add(new(root - side, Vector3.UnitY, stem, default));
            vertices.Add(new(root + side, Vector3.UnitY, stem, default));
            vertices.Add(new(top, Vector3.UnitY, stem, default));
            indices.AddRange([first, first + 1, first + 2]);
            uint middle = (uint)vertices.Count;
            var up = Vector3.Normalize(new(cos * .4f, 1, sin * .4f));
            vertices.Add(new(top, up, new(.5f, .42f, .1f, 1), default));
            Vector3 across = Vector3.Normalize(Vector3.Cross(up, new(0, 0, 1))), over = Vector3.Cross(across, up);
            for (int p = 0; p < petals * 2; p++)
            {
                var (ps, pc) = SinCos(p * PI / petals);
                float reach = p % 2 == 0 ? size : size * .55f;
                vertices.Add(new(top + (across * pc + over * ps) * reach + up * (p % 2 == 0 ? .006f : 0), up, new(.8f, .8f, .8f, 1), default));
                indices.AddRange([middle, middle + 1 + (uint)p, middle + 1 + (uint)((p + 1) % (petals * 2))]);
            }
        }
        return new([.. vertices], [.. indices]) { Shading = material };
    }
}
