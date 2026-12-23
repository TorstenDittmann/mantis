using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>A kind of tree that sheds its leaves: its shape at scale 1 and its colors.</summary>
/// <param name="Reach">Length of the longest branches.</param>
/// <param name="First">Height of the lowest branch.</param>
/// <param name="LeafSize">Length of a spray of leaves.</param>
/// <param name="Bark">Multiplies the scanned bark.</param>
/// <param name="Leaf">Linear color of a leaf in summer.</param>
/// <param name="Autumn">Color of a turned leaf relative to that of summer.</param>
internal sealed record Broadleaf(string Id, float Height, float Reach, float First, int Branches, float LeafSize, Vector3 Bark, Vector3 Leaf, Vector3 Autumn, bool Blooms = false);

/// <summary>Meshes of the plants, how far each is drawn and what the year does to it.</summary>
internal static class Plants
{
    // What the season does, as sway.glsl reads it from stem.z.
    private const float Evergreen = 0, Sheds = 1, Turf = 2, Passing = 3;
    // The place in the order of falling of whatever never falls.
    private const float Stays = -1;
    // The mean linear color of a leaf in the scanned pictures. Plants divide their own color by it.
    private const float Picture = .42f;

    private static readonly PbrMaterial Green = new(Vector4.One, 0, .9f) { Translucency = new(.4f, .5f, .2f), TranslucencyDepth = .5f };
    // Leaves that turn let light of any color through.
    private static readonly PbrMaterial Thin = new(Vector4.One, 0, .85f) { Translucency = new(.55f), TranslucencyDepth = .6f };
    private static readonly PbrMaterial Solid = new(Vector4.One, 0, 1);
    private static readonly Vector3 FirBark = new(.6f, .47f, .38f);
    private static readonly Vector3 Needle = new(.04f, .085f, .045f);
    private static readonly Vector4 PineBend = new(.7f, .12f, .012f, 0), TreeBend = new(.45f, .14f, .03f, 0);
    /// <summary>Dry grass relative to that of summer.</summary>
    public static readonly Vector3 Straw = new(1.75f, 1.05f, .85f);

    public static readonly Broadleaf[] Kinds =
    [
        new("maple", 7.4f, 2.5f, 1.7f, 15, .78f, new(.74f, .67f, .6f), new(.1f, .19f, .045f), new(6.2f, 1.05f, .55f)),
        new("birch", 7.8f, 1.6f, 2, 18, .52f, Vector3.One, new(.13f, .22f, .055f), new(4.9f, 2.1f, .6f)),
        new("cherry", 5, 2.1f, 1.3f, 11, .62f, new(.6f, .45f, .4f), new(.1f, .17f, .05f), new(4.4f, .42f, .6f), Blooms: true),
    ];

    /// <summary>
    /// From about 70 meters on, a tree is a picture of itself on twelve triangles, which mantis bake draws. The surface
    /// function does not run then, so repeat what sway.glsl reads from the vertices.
    /// </summary>
    public static ImpostorBake FarPine => new("pine", [Trunk(Fir, "bark", 0, null, FirBark), Needles(0, null)], new() { Sway = new(PineBend.X, 6.4f, 1.5f), Shade = Shade });
    public static ImpostorBake Far(Broadleaf kind) => new(kind.Id, [Trunk(Grow(kind), kind.Id == "birch" ? "birch" : "bark", 0, null, kind.Bark), Crown(kind, 0, null)], new()
    {
        Rows = 2, Elevation = .7f, Sway = new(TreeBend.X, kind.Height, 1.3f), Season = new(kind.Autumn), Shade = Shade
    });

    private static void Shade(Mesh mesh, ref ImpostorSample s)
    {
        s.Leaf = mesh.Material!.Value.Translucency != default;
        if (!s.Leaf) return;
        var c = s.VertexColor;
        s.BaseColor = s.BaseColor / new Vector3(c.X, c.Y, c.Z) * (c.Y * float.Lerp(.5f, 1, c.Z));
    }

    public static TerrainFoliage Create(ProjectGame game, Terrain terrain, Assets assets)
    {
        var surface = assets.Surface("plant");
        var plant = surface.CreateMaterial(Green);
        // How far the top of each plant moves with its trunk, its branches, its leaves and under a foot, in a wind of ten
        // units per second. The stem holds its height, how fast it sways and what the season does to it.
        Vector4 grass = new(.4f, 0, .012f, 1.1f), shrub = new(.12f, .1f, .012f, .3f), pine = PineBend;
        var blades = plant.With("leaf", new Vector4(.75f, 1, 0, 0)).With("bend", grass).With("stem", new Vector4(.7f, 3.2f, Turf, 0)).With("cycle", new Vector4(Straw, .82f));
        var leaves = Colored(new(.09f, .15f, .045f)).With("leaf", new Vector4(.35f, 0, 0, 0)).With("bend", shrub).With("stem", new Vector4(.9f, 2.6f, Turf, 1)).With("cycle", new Vector4(2.6f, .75f, .6f, .3f));
        var needles = Colored(Needle).With("leaf", new Vector4(.2f, 0, 0, 0)).With("bend", pine).With("stem", new Vector4(6.4f, 1.5f, Evergreen, 1));
        var trunk = surface.CreateMaterial(Solid).With("leaf", new Vector4(0, 0, 1, 0));
        var far = assets.Impostor(FarPine);
        List<FoliageLayer> layers =
        [
            new(game.Grass, new FoliageLevel(0, Tuft(16, true, blades)), new FoliageLevel(.02f, Tuft(8, false, blades)))
            {
                Reach = 85, Dense = .35f, Tilt = 1, Sway = Sway(grass, 1.5f, 0),
                Tint = p => Vector3.Lerp(new(.75f, .9f, .7f), new(1.35f, 1.15f, .8f), p.Rank * .4f + p.Turn * .3f),
            },
            // Near shadows move with the plants. Far ones stand still, so the sun's maps are drawn once.
            new(game.Shrubs, new FoliageLevel(0, Shrub(0, leaves)), new FoliageLevel(.03f, Shrub(1, leaves)))
            {
                Reach = 110, Dense = .5f, Tilt = .3f, Sway = Sway(shrub, 1.4f, .8f), Shadow = Shrub(1, null), ShadowReach = 60,
                SwayingShadow = Shrub(1, leaves), SwayCascades = 2,
                Tint = p => Vector3.Lerp(new(.8f, .95f, .8f), new(1.3f, 1.1f, .8f), p.Turn),
            },
            new(game.Pines, new FoliageLevel(0, Trunk(Fir, "bark", 0, trunk.With("bend", pine).With("stem", new Vector4(6.4f, 1.5f, 0, 0)), FirBark), Needles(0, needles)),
                new FoliageLevel(.03f, Trunk(Fir, "bark", 1, trunk.With("bend", pine).With("stem", new Vector4(6.4f, 1.5f, 0, 0)), FirBark), Needles(1, needles)), new FoliageLevel(far.Error, far.Mesh))
            {
                Reach = 260, Dense = .7f, Sway = Sway(pine, 1.5f, 1.6f), Shadow = Needles(2, null), ShadowReach = 100,
                SwayingShadow = Needles(2, needles), SwayCascades = 2,
                Tint = p => Vector3.Lerp(new(.75f, .85f, .85f), new(1.2f, 1.15f, .85f), p.Turn),
            },
            // Flowers open one after the other from spring to the end of summer, and leaves lie below the trees that shed them.
            new(game.Flowers, new FoliageLevel(0, Flower(Passes(plant, new(.12f, .2f, .42f, .52f), grass, .6f).With("stem", new Vector4(.6f, 3, Passing, 1)))))
            {
                Reach = 60, Dense = .5f, Tilt = .5f, Sway = Sway(grass, 1.3f, 0),
                Tint = p => p.Turn switch { < .3f => new(1.1f, .1f, .06f), < .55f => new(1.2f, .8f, .1f), < .8f => new(1.05f, 1.05f, 1), _ => new(.4f, .3f, 1.1f) },
            },
            new(game.Litter, new FoliageLevel(0, Fallen(Passes(surface.CreateMaterial(Thin), new(.62f, .74f, .97f, 1.06f), default, 1).With("stem", new Vector4(1, 3, Passing, 1)))))
            {
                Reach = 95, Dense = .6f, Tilt = 1,
                Tint = p => game.KindAt(p.Position) is >= 0 and var k ? Kinds[k].Leaf * Kinds[k].Autumn * (.55f + .4f * p.Rank) / Picture : new(.8f, .33f, .08f),
            },
        ];
        for (int k = 0; k < Kinds.Length; k++)
        {
            var kind = Kinds[k];
            var crown = Colored(kind.Leaf).With("leaf", new Vector4(.2f, 0, 0, 0)).With("bend", TreeBend).With("stem", new Vector4(kind.Height, 1.3f, Sheds, 1)).With("cycle", new Vector4(kind.Autumn, 0));
            // The meshes that the eye sees open up in front of the courier. Their shadows do not.
            var open = crown.With("cycle", new Vector4(kind.Autumn, 1));
            var still = assets.Surface("shed").CreateMaterial(Solid).With("cycle", new Vector4(kind.Autumn, 0));
            var bark = trunk.With("bend", TreeBend).With("stem", new Vector4(kind.Height, 1.3f, 0, 0));
            string skin = kind.Id == "birch" ? "birch" : "bark";
            var limbs = Grow(kind);
            List<Mesh> near = [Trunk(limbs, skin, 0, bark, kind.Bark), Crown(kind, 0, open)], middle = [Trunk(limbs, skin, 1, bark, kind.Bark), Crown(kind, 1, open)];
            if (kind.Blooms)
            {
                // Blossom opens before the leaves and falls when they are out.
                var white = surface.CreateMaterial(Thin).With("leaf", new Vector4(.3f, 0, 0, 0)).With("bend", TreeBend).With("stem", new Vector4(kind.Height, 1.3f, Passing, 1))
                    .With("cycle", new Vector4(.005f, .05f, .105f, .165f));
                near.Add(Blossom(kind, 0, white));
                middle.Add(Blossom(kind, 1, white));
            }
            List<FoliageLevel> levels = [new(0, [.. near]), new(.028f, [.. middle])];
            // The picture of a tree knows leaves and no blossom, so the few that bloom stay meshes.
            if (!kind.Blooms && assets.Impostor(Far(kind)) is var card) levels.Add(new(card.Error, card.Mesh));
            layers.Add(new(game.Trees(k), [.. levels])
            {
                Reach = kind.Blooms ? 180 : 260, Dense = .7f, Sway = Sway(TreeBend, 1.5f, kind.Reach), Shadow = Crown(kind, 2, still), ShadowReach = 90,
                ShadowMotion = ShadowVertexMotion.Fixed, SwayingShadow = Crown(kind, 2, crown), SwayCascades = 2,
                Tint = Tint,
            });
        }
        for (int k = 0; k < 7; k++) layers.Add(Still(game.Stones(k), $"stone{k}", 120));
        layers.Add(Still(game.Boulders(0), "boulder0", 220) with { Tint = p => new Vector3(1.1f, 1.15f, 1.2f) * (.8f + .4f * p.Rank) });
        layers.Add(Still(game.Boulders(1), "rock0", 220) with { Tint = p => new Vector3(.5f, .5f, .52f) * (.8f + .4f * p.Rank) });
        return new(terrain, [.. layers]);

        ShaderMaterial Colored(Vector3 leaf) => surface.CreateMaterial(Thin with { BaseColor = new(leaf / Picture, 1) });
    }

    private static FoliageLayer Still(TerrainScatter places, string name, float reach) => new(places, new FoliageLevel(0, Scans.Prop(name + "-0")), new FoliageLevel(.04f, Scans.Prop(name + "-1")))
    {
        Reach = reach, Dense = .6f, Tilt = .7f, Shadow = Scans.Prop(name + "-1"), ShadowReach = 90,
        Tint = p => new Vector3(1.9f, 1.85f, 1.75f) * (.8f + .4f * p.Rank),
    };

    /// <summary>No two trees have quite the same color.</summary>
    public static Vector3 Tint(ScatterPoint p) => Vector3.Lerp(new(.8f, 1.05f, .8f), new(1.25f, .92f, 1), p.Turn) * (.85f + .3f * p.Rank);

    private static ShaderMaterial Passes(ShaderMaterial plant, Vector4 cycle, Vector4 bend, float height) =>
        plant.With("leaf", new Vector4(.6f, 1, 0, 0)).With("bend", bend).With("stem", new Vector4(height, 3, Passing, 0)).With("cycle", cycle);

    // How far the largest plant of a layer can leave its mesh in the strongest gust.
    private static float Sway(Vector4 bend, float scale, float width) => scale * WindField.Reach(bend.X, bend.Y * width, bend.Z, bend.W, Almanac.Gale);

    // Vertex alpha is how open a point is to the sky.
    private static Mesh Tuft(int blades, bool curved, ShaderMaterial material)
    {
        var shape = new Shape();
        for (int i = 0; i < blades; i++)
        {
            float turn = i * 2.4f, away = .06f + .3f * Sqrt((i + .5f) / blades), height = .46f + .24f * Sin(i * 5.1f), width = (curved ? .03f : .06f) * (1 + .5f * Sin(i * 3.3f));
            var (sin, cos) = SinCos(turn);
            var root = new Vector3(cos * away, 0, sin * away);
            var side = new Vector3(-sin, 0, cos) * width;
            var lean = new Vector3(cos, 0, sin) * height * .45f;
            var normal = Vector3.Normalize(new(cos * .5f, 1, sin * .5f));
            Vector4 low = new(.08f, .13f, .03f, .35f), high = new(.26f, .34f, .09f, 1);
            uint first = shape.Next;
            shape.Add(root - side, normal, low);
            shape.Add(root + side, normal, low);
            if (curved)
            {
                var middle = root + lean * .3f + new Vector3(0, height * .6f, 0);
                shape.Add(middle - side * .7f, normal, Vector4.Lerp(low, high, .6f));
                shape.Add(middle + side * .7f, normal, Vector4.Lerp(low, high, .6f));
                shape.Indices.AddRange([first, first + 2, first + 1, first + 1, first + 2, first + 3]);
                first += 2;
            }
            shape.Add(root + lean + new Vector3(0, height, 0), normal, high);
            shape.Indices.AddRange([first, first + 2, first + 1]);
        }
        return shape.Mesh(material);
    }

    // Four stems with a flower each. The color of the petals is the tint of the plant.
    private static Mesh Flower(ShaderMaterial material)
    {
        var shape = new Shape();
        for (int i = 0; i < 4; i++)
        {
            var (sin, cos) = SinCos(i * 2.2f + .4f);
            float height = .4f + .1f * i, size = .085f + .018f * Sin(i * 2.7f);
            Vector3 root = new(cos * .15f, 0, sin * .15f), top = root + new Vector3(cos * .1f, height, sin * .1f), side = new(-sin * .009f, 0, cos * .009f);
            uint first = shape.Next;
            // A spot of the picture without holes.
            foreach (var p in (ReadOnlySpan<Vector3>)[root - side, top, root + side]) shape.Vertices.Add(new(p, Vector3.UnitY, new(0, .16f, .6f, 1), new(.875f, .12f)));
            shape.Indices.AddRange([first, first + 1, first + 2]);
            var up = Vector3.Normalize(new(cos * .6f, 1, sin * .6f));
            var across = Vector3.Normalize(Vector3.Cross(up, new(sin, 0, -cos)));
            var along = Vector3.Cross(up, across);
            shape.Card(top - along * size + up * .01f, along * 2 * size, across * size, up, new(3, 0, 3), Stays, 1, 1);
        }
        return shape.Mesh(material, maps: Scans.Foliage);
    }

    // Leaves that lie flat, a square unit of them. Most are of the maple, some of the others.
    private static Mesh Fallen(ShaderMaterial material)
    {
        var shape = new Shape();
        for (int i = 0; i < 22; i++)
        {
            float turn = i * 2.4f, away = .74f * Sqrt((i + .5f) / 22), size = .15f + .05f * Sin(i * 2.9f);
            var at = new Vector3(Cos(turn) * away, .03f + .012f * (i % 4), Sin(turn) * away);
            var up = Vector3.Normalize(new(.45f * Sin(i * 3.7f), 1, .45f * Cos(i * 5.3f)));
            var side = Vector3.Normalize(Vector3.Cross(up, new(Cos(i * 1.7f), 0, Sin(i * 1.7f))));
            var along = Vector3.Cross(side, up);
            shape.Card(at - along * size, along * 2 * size, side * size, up, new(3, 0, i % 5 == 1 ? 1 : i % 7 == 2 ? 2 : 0), (i * 5 % 22 + .5f) / 22, .7f + .3f * Sin(i * 7.7f), 1);
        }
        return shape.Mesh(material, maps: Scans.Foliage);
    }

    // Stems that spread from one root, with leaves along them.
    private static Mesh Shrub(int level, ShaderMaterial? material)
    {
        var shape = new Shape();
        var random = new Random(17);
        int stems = level == 0 ? 11 : 6, sprays = level == 0 ? 8 : 4;
        for (int i = 0; i < stems; i++)
        {
            float turn = i * 2.4f, lean = .25f + .75f * Sqrt((i + .5f) / stems), length = .95f - .3f * lean + .12f * Sin(i * 4.1f);
            var way = Vector3.Normalize(new(Cos(turn) * lean, 1.05f - .55f * lean, Sin(turn) * lean));
            for (int k = 0; k < sprays; k++)
            {
                float t = (k + .6f) / sprays, around = random.NextSingle() * Tau;
                var at = way * (length * t) + new Vector3(0, .04f, 0);
                var up = Vector3.Normalize(way * .8f + new Vector3(Cos(around), .25f, Sin(around)) * .8f);
                var normal = Vector3.Normalize(at + new Vector3(0, .15f, 0) + .3f * new Vector3(Sin(around), .5f, Cos(around)));
                float size = (level == 0 ? .4f : .58f) * (.8f + .4f * random.NextSingle());
                shape.Card(at, up * size, Across(up, normal, random) * size * .5f, normal, new(k % 3, 0, 2), 0, .75f + .25f * random.NextSingle(), .15f + .85f * t);
            }
        }
        return shape.Mesh(material, Solid, Scans.Foliage);
    }

    // A side of a card that hangs on a twig: it faces about the way of the normal, but never quite.
    private static Vector3 Across(Vector3 up, Vector3 normal, Random random)
    {
        var side = Vector3.Cross(up, normal + .9f * new Vector3(random.NextSingle() - .5f, random.NextSingle() - .5f, random.NextSingle() - .5f));
        return side.LengthSquared() < 1e-6f ? Vector3.Normalize(Vector3.Cross(up, new(1, .3f, .2f))) : Vector3.Normalize(side);
    }

    // A fir: whorls of branches that hang lower and grow longer towards the ground. Each branch has three sprays of needles.
    private static Mesh Needles(int level, ShaderMaterial? material)
    {
        var shape = new Shape();
        var random = new Random(23);
        const float Low = .7f, High = 6.2f;
        var (tiers, around) = level switch { 0 => (19, 8), 1 => (12, 6), _ => (8, 5) };
        for (int t = 0; t < tiers; t++)
        {
            float from = (t + .5f) / tiers, y = Low + from * (High - Low), reach = (1.75f * (1 - Pow(from, 1.25f)) + .16f) * (.9f + .2f * random.NextSingle());
            for (int k = 0; k < around; k++)
            {
                float turn = Tau * (k + .5f * (t % 2) + .35f * random.NextSingle()) / around, length = reach * (.78f + .4f * random.NextSingle());
                var (sin, cos) = SinCos(turn);
                // Young branches at the top rise and old ones hang.
                var way = Vector3.Normalize(new(cos, float.Lerp(-.38f, .85f, from * from), sin));
                var root = new Vector3(cos * .05f, y + .12f * random.NextSingle(), sin * .05f);
                var flat = Vector3.Normalize(Vector3.Cross(new(-sin, 0, cos), way));
                if (flat.Y < 0) flat = -flat;
                float wide = length * (level == 0 ? .42f : .55f);
                Spray(root, way, 1, 0);
                if (level == 2) continue;
                foreach (int side in (ReadOnlySpan<int>)[-1, 1])
                    Spray(root + way * length * .22f, Vector3.Normalize(way + new Vector3(-sin, .1f, cos) * side * .75f), .72f, side * .5f);

                void Spray(Vector3 at, Vector3 along, float share, float roll)
                {
                    var side = Vector3.Normalize(Vector3.Cross(along, flat));
                    side = Vector3.Normalize(side + flat * roll);
                    var normal = Vector3.Normalize(flat + .55f * new Vector3(cos, .1f, sin));
                    shape.Card(at, along * length * share, side * wide * share, normal, new((k + t) % 2, 0, 3), Stays, .8f + .35f * random.NextSingle(), .1f + .3f * from, 1, droop: .1f * length * (1 - from));
                }
            }
        }
        if (level == 2) Stem(shape, Fir);
        // The leader.
        for (int k = 0; k < 3; k++)
        {
            var (sin, cos) = SinCos(k * PI / 3);
            shape.Card(new(0, High - .55f, 0), new(0, .95f, 0), new Vector3(cos, 0, sin) * .2f, new(-sin * .4f, .9f, cos * .4f), new(k % 2, 0, 3), Stays, 1, 1);
        }
        return shape.Mesh(material, material == null && level < 2 ? Thin with { BaseColor = new(Needle / Picture, 1) } : Solid, Scans.Foliage);
    }

    private static readonly (List<(Vector3 From, Vector3 To, float Thick, float Thin)> Limbs, List<Vector3> Ends) Fir =
        ([(new(0, -.4f, 0), new(0, .6f, 0), .19f, .13f), (new(0, .6f, 0), new(.03f, 3.4f, .02f), .13f, .075f), (new(.03f, 3.4f, .02f), new(0, 6.3f, 0), .075f, .012f)], []);

    // The limbs of a tree as lines with a thickness at both ends, and the places around which leaves grow.
    private static (List<(Vector3 From, Vector3 To, float Thick, float Thin)> Limbs, List<Vector3> Ends) Grow(Broadleaf kind)
    {
        var limbs = new List<(Vector3, Vector3, float, float)>();
        var ends = new List<Vector3>();
        float top = kind.Height * .86f;
        Vector3 Trunk(float y) => new(.13f * Sin(y * .9f), y, .1f * Sin(y * 1.3f + 1));
        float Thick(float y) => .16f * (1 - .8f * Math.Clamp(y / top, 0, 1));
        limbs.Add((Trunk(0) - new Vector3(0, .4f, 0), Trunk(kind.First), .2f, Thick(kind.First)));
        for (int i = 0; i < 3; i++)
        {
            float a = kind.First + (top - kind.First) * i / 3, b = kind.First + (top - kind.First) * (i + 1) / 3;
            limbs.Add((Trunk(a), Trunk(b), Thick(a), Thick(b)));
        }
        ends.Add(Trunk(top));
        for (int i = 0; i < kind.Branches; i++)
        {
            float up = (i + .3f) / kind.Branches, y = kind.First + up * (top - kind.First) * .92f, turn = i * 2.4f + .3f * Sin(i * 3.1f);
            // Longest a third of the way up.
            float reach = kind.Reach * Sqrt(Math.Clamp(1 - Pow((up - .28f) / .8f, 2), .08f, 1)) * (.88f + .16f * Sin(i * 4.7f));
            var (sin, cos) = SinCos(turn);
            Vector3 from = Trunk(y), bend = from + new Vector3(cos, .55f, sin) * reach * .5f, to = bend + new Vector3(cos, .8f, sin) * reach * .45f;
            float thick = Thick(y) * .55f;
            limbs.Add((from, bend, thick, thick * .65f));
            limbs.Add((bend, to, thick * .65f, .012f));
            ends.Add(to);
            ends.Add(Vector3.Lerp(bend, to, .35f));
            for (int k = 0; k < 4; k++)
            {
                var (s, c) = SinCos(turn + (k % 2 == 0 ? 1 : -1) * (.7f + .15f * k));
                Vector3 twig = k < 2 ? Vector3.Lerp(from, bend, .75f + .2f * k) : Vector3.Lerp(bend, to, .25f + .3f * (k - 2));
                var end = twig + new Vector3(c, .7f, s) * reach * (.34f - .04f * k);
                limbs.Add((twig, end, thick * .4f, .008f));
                ends.Add(end);
                // The finest twigs, which are what remains of the crown in winter.
                for (int m = 0; m < 3; m++)
                {
                    var (p, q) = SinCos(turn + k * 1.7f + m * 2.2f);
                    var side = Vector3.Lerp(twig, end, .4f + .22f * m);
                    limbs.Add((side, side + new Vector3(q, .75f, p) * reach * (.17f - .025f * m), .0095f, .004f));
                }
            }
        }
        return (limbs, ends);
    }

    // Bark around the limbs. They bend a little, the trunk spreads at its foot, and no ring is quite round.
    private static Mesh Trunk((List<(Vector3 From, Vector3 To, float Thick, float Thin)> Limbs, List<Vector3> Ends) tree, string skin, int level, ShaderMaterial? material, Vector3? color = null)
    {
        var shape = new Shape();
        var random = new Random(5);
        foreach (var (from, to, thick, thin) in tree.Limbs)
        {
            if (level == 1 && thick < .009f) continue;
            int sides = level == 1 ? 4 : thick > .08f ? 9 : thick > .03f ? 6 : thick > .01f ? 4 : 3, joints = level == 1 || thick < .01f ? 1 : thick > .03f ? 4 : 2;
            var along = Vector3.Normalize(to - from);
            var a = Vector3.Normalize(Vector3.Cross(along, new(.2f, .1f, 1)));
            var b = Vector3.Cross(along, a);
            float length = Vector3.Distance(from, to), wander = length * .035f, phase = random.NextSingle() * 6;
            // A whole number of pictures around, and their length in proportion.
            float repeat = Max(1, Round(Tau * thick / .7f)), tall = Max(.35f, Tau * thick / repeat) * 1.1f;
            uint first = shape.Next;
            for (int j = 0; j <= joints; j++)
            {
                float t = (float)j / joints, bend = Sin(t * PI) * wander, radius = float.Lerp(thick, thin, t);
                var middle = Vector3.Lerp(from, to, t) + a * bend * Sin(phase) + b * bend * Cos(phase);
                // Thin twigs of every tree are dark.
                var tone = Vector3.Lerp(new(.3f, .23f, .19f), color ?? Vector3.One, Math.Clamp((radius - .012f) / .05f, 0, 1));
                for (int s = 0; s <= sides; s++)
                {
                    var (sin, cos) = SinCos(s % sides * Tau / sides);
                    var normal = a * cos + b * sin;
                    float uneven = 1 + .1f * Sin(s % sides * 2.3f + j * 1.7f + phase), low = middle.Y < .5f ? 1 + .9f * Pow(Math.Clamp((.5f - middle.Y) / .9f, 0, 1), 2) * (1 + .5f * Sin(s % sides * 2.1f)) : 1;
                    shape.Vertices.Add(new(middle + normal * radius * uneven * low, normal, new(tone, 1), new((float)s / sides * repeat, t * length / tall + phase)));
                }
            }
            uint n = (uint)sides + 1;
            for (uint j = 0; j < joints; j++)
                for (uint s = 0; s < sides; s++)
                {
                    uint i = first + j * n + s;
                    shape.Indices.AddRange([i, i + n, i + 1, i + 1, i + n, i + n + 1]);
                }
        }
        return shape.Mesh(material, Solid, Scans.Solid(skin, worn: false));
    }

    // The thick limbs again for the shadow, on a spot of the picture that has no holes.
    private static void Stem(Shape shape, (List<(Vector3 From, Vector3 To, float Thick, float Thin)> Limbs, List<Vector3> Ends) tree)
    {
        foreach (var (from, to, thick, thin) in tree.Limbs)
        {
            if (thick < .03f) continue;
            uint first = shape.Next;
            for (int s = 0; s < 6; s++)
            {
                var (sin, cos) = SinCos(s % 3 * Tau / 3);
                var normal = new Vector3(cos, 0, sin);
                shape.Vertices.Add(new((s < 3 ? from : to) + normal * (s < 3 ? thick : thin), normal, new(0, 1, 1, 1), new(.875f, .12f)));
            }
            for (uint s = 0; s < 3; s++)
            {
                uint i = first + s, j = first + (s + 1) % 3;
                shape.Indices.AddRange([i, i + 3, j, j, i + 3, j + 3]);
            }
        }
    }

    // Sprays of leaves around the ends of the limbs. The leaves of the farthest level stand for more and are larger.
    private static Mesh Crown(Broadleaf kind, int level, ShaderMaterial? material)
    {
        var shape = new Shape();
        var tree = Grow(kind);
        if (level == 2) Stem(shape, tree);
        var (count, grow) = level switch { 0 => (9, 1f), 1 => (3, 1.5f), _ => (1, 2.1f) };
        Sprays(shape, kind, tree.Ends, count, kind.LeafSize * grow, kind.Id.Length * 7 + level, Array.IndexOf(Kinds, kind), 3, 0);
        return shape.Mesh(material, level < 2 ? Thin with { BaseColor = new(kind.Leaf / Picture, 1) } : Solid, Scans.Foliage);
    }

    private static Mesh Blossom(Broadleaf kind, int level, ShaderMaterial material)
    {
        var shape = new Shape();
        Sprays(shape, kind, Grow(kind).Ends, level == 0 ? 6 : 3, level == 0 ? .52f : .75f, 91 + level, 3, 1, 2);
        return shape.Mesh(material, maps: Scans.Foliage);
    }

    private static void Sprays(Shape shape, Broadleaf kind, List<Vector3> ends, int count, float size, int seed, int row, int cells, int cell)
    {
        var random = new Random(seed);
        uint start = shape.Next;
        int from = shape.Indices.Count;
        var middle = new Vector3(0, kind.First + (kind.Height - kind.First) * .42f, 0);
        // Birch twigs hang.
        float lift = kind.Id == "birch" ? -.55f : .35f;
        foreach (var end in ends)
            for (int i = 0; i < count; i++)
            {
                float up = 2 * random.NextSingle() - 1, around = Tau * random.NextSingle(), wide = Sqrt(1 - up * up);
                var away = new Vector3(wide * Cos(around), up, wide * Sin(around));
                var outward = (end - middle) / new Vector3(kind.Reach, kind.Height * .45f, kind.Reach);
                var way = Vector3.Normalize(away + outward * .5f + new Vector3(0, lift, 0));
                float length = size * (.78f + .44f * random.NextSingle());
                var at = end + away * kind.Reach * .07f;
                var tip = (at + way * length - middle) / new Vector3(kind.Reach, kind.Height * .45f, kind.Reach);
                // The crown is shaded as one round shape, and each spray a little on its own.
                var normal = Vector3.Normalize(Vector3.Normalize(tip) + away * .4f + new Vector3(0, .3f, 0));
                float open = Math.Clamp(.1f + .85f * tip.Length(), 0, 1), shade = .72f + .28f * random.NextSingle();
                shape.Card(at, way * length, Across(way, normal, random) * length * .5f, normal, new(cell + i % cells, 0, row), 0, shade, open * .7f, open, length * .12f);
            }
        shape.Order(start, from);
    }

    /// <summary>
    /// Collects the triangles of a mesh. Without a picture, uv.x tells the shaders which leaf a vertex belongs to. With one,
    /// the color holds the order of the leaf, its shade and how open its place is.
    /// </summary>
    private sealed class Shape
    {
        public readonly List<Vertex> Vertices = [];
        public readonly List<uint> Indices = [];
        public uint Next => (uint)Vertices.Count;

        public void Add(Vector3 at, Vector3 normal, Vector4 color, float part = Stays) => Vertices.Add(new(at, normal, color, new(part, 0)));

        /// <summary>A picture from a root along a twig. Its place in the order is stored so that wood, below zero, stays above zero.</summary>
        /// <param name="cell">X is the column of the picture and Z the row.</param>
        /// <param name="low">How open the root is.</param>
        /// <param name="high">How open the tip is.</param>
        /// <param name="droop">How far the tip hangs below a straight card. Zero makes two triangles, otherwise four.</param>
        public void Card(Vector3 root, Vector3 way, Vector3 side, Vector3 normal, Vector3 cell, float order, float shade, float low, float high = -1, float droop = 0)
        {
            uint first = Next;
            if (high < 0) high = low;
            float place = (order < 0 ? 0 : order + .25f) / 1.25f;
            int joints = droop == 0 ? 1 : 2;
            for (int j = 0; j <= joints; j++)
            {
                float t = (float)j / joints;
                var at = root + way * t - new Vector3(0, droop * t * t, 0);
                foreach (int s in (ReadOnlySpan<int>)[-1, 1])
                    Vertices.Add(new(at + side * s, normal, new(place, shade, float.Lerp(low, high, t), 1), new((cell.X + .5f + .485f * s) / 4, (cell.Z + .985f - .97f * t) / 4)));
            }
            for (uint j = 0; j < joints; j++)
                Indices.AddRange([first + 2 * j, first + 2 * j + 1, first + 2 * j + 2, first + 2 * j + 1, first + 2 * j + 3, first + 2 * j + 2]);
        }

        /// <summary>Give every leaf from a vertex and an index on its place in the order of falling.</summary>
        public void Order(uint start, int from)
        {
            var leaves = System.Runtime.InteropServices.CollectionsMarshal.AsSpan(Vertices)[(int)start..];
            var order = LeafOrder.Of(leaves, [.. Indices.Skip(from).Select(i => i - start)]);
            for (int i = 0; i < order.Length; i++) leaves[i] = leaves[i] with { Color = leaves[i].Color with { X = (order[i] + .25f) / 1.25f } };
        }

        public Mesh Mesh(ShaderMaterial? material, PbrMaterial? plain = null, SurfaceMaps? maps = null) => new([.. Vertices], [.. Indices])
        {
            Shading = material, Material = material == null ? plain : null, Maps = maps, Uv1 = maps == null ? null : new Vector2[Vertices.Count],
        };
    }
}
