using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>A kind of tree that sheds its leaves: its shape at scale 1 and its colors.</summary>
/// <param name="Reach">Length of the longest branches.</param>
/// <param name="First">Height of the lowest branch.</param>
/// <param name="Leaf">Linear color of a leaf in summer.</param>
/// <param name="Autumn">Color of a turned leaf relative to that of summer.</param>
internal sealed record Broadleaf(string Id, float Height, float Reach, float First, int Branches, float LeafSize, Vector3 Bark, Vector3 Leaf, Vector3 Autumn, bool Blooms = false);

/// <summary>Meshes of the plants, how far each is drawn and what the year does to it.</summary>
internal static class Plants
{
    // What the season does, as sway.glsl reads it from stem.z.
    private const float Evergreen = 0, Sheds = 1, Turf = 2, Passing = 3;
    // The place in the order of falling, as plant.glsl and sway.glsl read it from uv.x.
    private const float Wood = -2, Stays = -1;

    private static readonly PbrMaterial Green = new(Vector4.One, 0, .9f) { Translucency = new(.4f, .5f, .2f), TranslucencyDepth = .5f };
    // Leaves that turn let light of any color through.
    private static readonly PbrMaterial Thin = new(Vector4.One, 0, .85f) { Translucency = new(.55f), TranslucencyDepth = .6f };
    private static readonly PbrMaterial Solid = new(Vector4.One, 0, 1);
    private static readonly Vector4 PineBend = new(.7f, .12f, .012f, 0), TreeBend = new(.45f, .14f, .03f, 0);
    /// <summary>Dry grass relative to that of summer.</summary>
    public static readonly Vector3 Straw = new(1.75f, 1.05f, .85f);

    public static readonly Broadleaf[] Kinds =
    [
        new("maple", 7.4f, 2.5f, 1.7f, 15, .17f, new(.13f, .1f, .075f), new(.1f, .19f, .045f), new(6.2f, 1.05f, .55f)),
        new("birch", 7.8f, 1.6f, 2, 16, .125f, new(.5f, .48f, .44f), new(.13f, .22f, .055f), new(4.9f, 2.1f, .6f)),
        new("cherry", 5, 2.1f, 1.3f, 11, .14f, new(.1f, .06f, .05f), new(.1f, .17f, .05f), new(4.4f, .42f, .6f), Blooms: true),
    ];

    /// <summary>
    /// From about 70 meters on, a tree is a picture of itself on twelve triangles, which mantis bake draws. The surface
    /// function does not run then, so repeat what plant.glsl reads from the vertices.
    /// </summary>
    public static ImpostorBake FarPine => new("pine", [Pine(18, 9, null, Green)], new() { Sway = new(PineBend.X, 6.4f, 1.5f), Shade = Shade });
    public static ImpostorBake Far(Broadleaf kind) => new(kind.Id, [Tree(kind, 0, null, Thin)], new()
    {
        Rows = 2, Elevation = .7f, Sway = new(TreeBend.X, kind.Height, 1.3f), Season = new(kind.Autumn), Shade = Shade
    });

    private static void Shade(Mesh mesh, ref ImpostorSample s)
    {
        s.Occlusion = s.VertexColor.W;
        s.Leaf = s.UV.X >= 0;
        if (s.UV.X < -1.5f) s.Thinness = 0;
    }

    public static TerrainFoliage Create(ProjectGame game, Terrain terrain, Assets assets)
    {
        var surface = assets.Surface("plant");
        var plant = surface.CreateMaterial(Green);
        var thin = surface.CreateMaterial(Thin);
        // How far the top of each plant moves with its trunk, its branches, its leaves and under a foot, in a wind of ten
        // units per second. The stem holds its height, how fast it sways and what the season does to it.
        Vector4 grass = new(.4f, 0, .012f, 1.1f), shrub = new(.12f, .1f, .012f, .3f), pine = PineBend;
        var blades = plant.With("leaf", new Vector4(.75f, 1, 0, 0)).With("bend", grass).With("stem", new Vector4(.7f, 3.2f, Turf, 0)).With("cycle", new Vector4(Straw, .82f));
        var leaves = plant.With("leaf", new Vector4(0, 1, 0, 0)).With("bend", shrub).With("stem", new Vector4(.9f, 2.6f, Turf, 0)).With("cycle", new Vector4(2f, .8f, .7f, .3f));
        var needles = plant.With("leaf", new Vector4(0, 1, 0, 0)).With("bend", pine).With("stem", new Vector4(6.4f, 1.5f, Evergreen, 0));
        var far = assets.Impostor(FarPine);
        List<FoliageLayer> layers =
        [
            new(game.Grass, new FoliageLevel(0, Tuft(9, true, blades)), new FoliageLevel(.02f, Tuft(6, false, blades)))
            {
                Reach = 85, Dense = .35f, Tilt = 1, Sway = Sway(grass, 1.5f, 0),
                Tint = p => Vector3.Lerp(new(.75f, .9f, .7f), new(1.35f, 1.15f, .8f), p.Rank * .4f + p.Turn * .3f),
            },
            // Near shadows move with the plants. Far ones stand still, so the sun's maps are drawn once.
            new(game.Shrubs, new FoliageLevel(0, Shrub(2, leaves)), new FoliageLevel(.03f, Shrub(1, leaves)))
            {
                Reach = 110, Dense = .5f, Tilt = .3f, Sway = Sway(shrub, 1.4f, .8f), Shadow = Shrub(0, null), ShadowReach = 70,
                SwayingShadow = Shrub(0, leaves), SwayCascades = 2,
                Tint = p => Vector3.Lerp(new(.8f, .95f, .8f), new(1.3f, 1.1f, .8f), p.Turn),
            },
            new(game.Pines, new FoliageLevel(0, Pine(18, 9, needles)), new FoliageLevel(.03f, Pine(12, 6, needles)), new FoliageLevel(far.Error, far.Mesh))
            {
                Reach = 260, Dense = .7f, Sway = Sway(pine, 1.5f, 1.6f), Shadow = Pine(4, 1, null), ShadowReach = 110,
                SwayingShadow = Pine(4, 1, needles), SwayCascades = 2,
                Tint = p => Vector3.Lerp(new(.75f, .85f, .85f), new(1.2f, 1.15f, .85f), p.Turn),
            },
            // Flowers open one after the other from spring to the end of summer, and leaves lie below the trees that shed them.
            new(game.Flowers, new FoliageLevel(0, Flower(Passes(plant, new(.12f, .2f, .42f, .52f), grass, .6f))))
            {
                Reach = 60, Dense = .5f, Tilt = .5f, Sway = Sway(grass, 1.3f, 0),
                Tint = p => p.Turn switch { < .3f => new(1.1f, .1f, .06f), < .55f => new(1.2f, .8f, .1f), < .8f => new(1.05f, 1.05f, 1), _ => new(.4f, .3f, 1.1f) },
            },
            new(game.Litter, new FoliageLevel(0, Fallen(Passes(thin, new(.62f, .74f, .97f, 1.06f), default, 1))))
            {
                Reach = 95, Dense = .6f, Tilt = 1,
                Tint = p => game.KindAt(p.Position) is >= 0 and var k ? Kinds[k].Leaf * Kinds[k].Autumn * (.55f + .4f * p.Rank) : new(.35f, .14f, .03f),
            },
        ];
        for (int k = 0; k < Kinds.Length; k++)
        {
            var kind = Kinds[k];
            var bark = thin.With("leaf", new Vector4(.15f, 1, 0, 0)).With("bend", TreeBend).With("stem", new Vector4(kind.Height, 1.3f, Sheds, 0)).With("cycle", new Vector4(kind.Autumn, 0));
            // The meshes that the eye sees open up in front of the courier. Their shadows do not.
            var open = bark.With("cycle", new Vector4(kind.Autumn, 1));
            var still = assets.Surface("shed").CreateMaterial(Solid).With("cycle", new Vector4(kind.Autumn, 0));
            List<Mesh> near = [Tree(kind, 0, open)], middle = [Tree(kind, 1, open)];
            if (kind.Blooms)
            {
                // Blossom opens before the leaves and falls when they are out.
                var white = thin.With("leaf", new Vector4(.15f, 1, 0, 0)).With("bend", TreeBend).With("stem", new Vector4(kind.Height, 1.3f, Passing, 0))
                    .With("cycle", new Vector4(.005f, .05f, .105f, .165f));
                near.Add(Blossom(kind, 0, white));
                middle.Add(Blossom(kind, 1, white));
            }
            List<FoliageLevel> levels = [new(0, [.. near]), new(.028f, [.. middle])];
            // The picture of a tree knows leaves and no blossom, so the few that bloom stay meshes.
            if (!kind.Blooms && assets.Impostor(Far(kind)) is var card) levels.Add(new(card.Error, card.Mesh));
            layers.Add(new(game.Trees(k), [.. levels])
            {
                Reach = kind.Blooms ? 180 : 260, Dense = .7f, Sway = Sway(TreeBend, 1.5f, kind.Reach), Shadow = Tree(kind, 2, still), ShadowReach = 90,
                ShadowMotion = ShadowVertexMotion.Fixed, SwayingShadow = Tree(kind, 2, bark), SwayCascades = 2,
                Tint = Tint,
            });
        }
        return new(terrain, [.. layers]);
    }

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
            float turn = i * 2.4f, away = .06f + .3f * Sqrt((i + .5f) / blades), height = .5f + .2f * Sin(i * 5.1f), width = curved ? .04f : .06f;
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

    // Three stems with five petals each. The color of the petals is the tint of the plant.
    private static Mesh Flower(ShaderMaterial material)
    {
        var shape = new Shape();
        for (int i = 0; i < 3; i++)
        {
            var (sin, cos) = SinCos(i * 2.2f + .4f);
            float height = .5f + .12f * i;
            Vector3 root = new(cos * .14f, 0, sin * .14f), top = root + new Vector3(cos * .1f, height, sin * .1f), side = new(-sin * .012f, 0, cos * .012f);
            shape.Triangle(root - side, top, root + side, Vector3.UnitY, new(.05f, .1f, .03f, .5f), Stays);
            var up = Vector3.Normalize(new(cos * .5f, 1, sin * .5f));
            var across = Vector3.Normalize(Vector3.Cross(up, new(sin, 0, -cos)));
            var along = Vector3.Cross(up, across);
            for (int k = 0; k < 5; k++)
            {
                var (s, c) = SinCos(Tau * k / 5);
                Vector3 way = across * c + along * s, wide = (along * c - across * s) * .05f, tip = top + way * .115f + up * .03f;
                shape.Triangle(top, tip - wide, tip + wide, up, new(.8f, .8f, .8f, 1), Stays);
            }
        }
        return shape.Mesh(material);
    }

    // Leaves that lie flat, a square unit of them.
    private static Mesh Fallen(ShaderMaterial material)
    {
        var shape = new Shape();
        for (int i = 0; i < 14; i++)
        {
            float turn = i * 2.4f, away = .72f * Sqrt((i + .5f) / 14);
            var at = new Vector3(Cos(turn) * away, .035f + .012f * (i % 3), Sin(turn) * away);
            var up = Vector3.Normalize(new(.5f * Sin(i * 3.7f), 1, .5f * Cos(i * 5.3f)));
            var side = Vector3.Normalize(Vector3.Cross(up, new(Cos(i * 1.7f), 0, Sin(i * 1.7f)))) * .1f;
            shape.Leaf(at, side, Vector3.Cross(side, up) * 1.4f, up, new(new(.75f + .35f * Sin(i * 7.7f)), 1), (i * 5 % 14 + .5f) / 14);
        }
        return shape.Mesh(material);
    }

    private static Mesh Shrub(int detail, ShaderMaterial? material)
    {
        var shape = new Shape();
        ReadOnlySpan<(Vector3 Center, float Size)> balls = [(new(0, .42f, 0), .55f), (new(.38f, .3f, .15f), .4f), (new(-.25f, .28f, .36f), .38f)];
        foreach (var (center, size) in detail == 0 ? balls[..1] : balls)
        {
            int rings = 2 + detail * 2, sides = 4 + detail * 2;
            for (int r = 0; r < rings; r++)
                for (int s = 0; s < sides; s++)
                {
                    Vector3 a = At(r, s), b = At(r + 1, s), c = At(r + 1, s + 1), d = At(r, s + 1);
                    if (r < rings - 1) shape.Flat(center + a, center + b, center + c, Leaf, Stays);
                    if (r > 0) shape.Flat(center + a, center + c, center + d, Leaf, Stays);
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
        return shape.Mesh(material, Solid);

        static Vector4 Leaf(Vector3 p) => Vector4.Lerp(new(.05f, .09f, .03f, .4f), new(.17f, .25f, .07f, 1), Math.Clamp(p.Y / .9f, 0, 1));
    }

    private static Mesh Pine(int sides, int tiers, ShaderMaterial? material, PbrMaterial? plain = null)
    {
        var shape = new Shape();
        const float Trunk = .16f, Height = 6.4f, Crown = 1.1f;
        for (int s = 0; s < 5; s++)
        {
            Vector3 a = Ring(s, 5, Trunk, -.4f), b = Ring(s + 1, 5, Trunk, -.4f);
            Vector3 c = Ring(s, 5, Trunk * .7f, Crown + .8f), d = Ring(s + 1, 5, Trunk * .7f, Crown + .8f);
            shape.Flat(a, b, d, Bark, Wood);
            shape.Flat(a, d, c, Bark, Wood);
        }
        for (int t = 0; t < tiers; t++)
        {
            float from = (float)t / tiers, low = Crown + from * (Height - Crown), wide = 1.55f * (1 - from * .82f);
            float high = t == tiers - 1 ? Height : Min(Height, low + (Height - Crown) * 2.1f / tiers);
            for (int s = 0; s < sides; s++)
            {
                Vector3 a = Edge(s), b = Edge(s + 1), top = new(0, high, 0), inner = new(0, low + .35f, 0);
                shape.Flat(a, b, top, Needle, Stays);
                shape.Flat(b, a, inner, static _ => new(.02f, .035f, .015f, .3f), Stays);
            }

            // Branches of different length.
            Vector3 Edge(int s)
            {
                s %= sides;
                if (tiers == 1) return Ring(s, sides, wide * .85f, low);
                // Every other point lies between two branches.
                bool gap = s % 2 == 1;
                return Ring(s, sides, wide * (gap ? .62f : 1 + .14f * Sin(s * 4.3f + t * 2.1f)), low + (gap ? .16f : -.1f) * (1.4f - from) + .07f * Sin(s * 3.1f + t), t * .6f);
            }
        }
        return shape.Mesh(material, plain ?? Solid);

        static Vector3 Ring(int s, int sides, float radius, float y, float turn = 0)
        {
            var (sin, cos) = SinCos(Tau * s / sides + turn);
            return new(cos * radius, y, -sin * radius);
        }
        static Vector4 Bark(Vector3 p) => new(.16f, .1f, .06f, .7f);
        static Vector4 Needle(Vector3 p) => Vector4.Lerp(new(.06f, .13f, .06f, 1), new(.035f, .075f, .035f, .65f),
            Math.Clamp((1.2f - new Vector2(p.X, p.Z).Length()) * .6f, 0, 1));
    }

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
            }
        }
        return (limbs, ends);
    }

    private static Mesh Tree(Broadleaf kind, int level, ShaderMaterial? material, PbrMaterial? plain = null)
    {
        var shape = new Shape();
        var (limbs, ends) = Grow(kind);
        int sides = level == 0 ? 6 : 3;
        foreach (var (from, to, thick, thin) in limbs)
        {
            if (level == 2 && thick < .045f) continue;
            var along = Vector3.Normalize(to - from);
            var a = Vector3.Normalize(Vector3.Cross(along, new(.2f, .1f, 1)));
            var b = Vector3.Cross(along, a);
            uint first = shape.Next;
            for (int s = 0; s < 2 * sides; s++)
            {
                var (sin, cos) = SinCos(s % sides * Tau / sides);
                var normal = a * cos + b * sin;
                bool low = s < sides;
                // Birches have dark marks where branches were.
                float mark = kind.Id == "birch" && s % 3 == 0 ? .35f : 1;
                shape.Add((low ? from : to) + normal * (low ? thick : thin), normal, new(kind.Bark * mark, .8f), Wood);
            }
            for (uint s = 0, n = (uint)sides; s < n; s++)
            {
                uint i = first + s, j = first + (s + 1) % n;
                shape.Indices.AddRange([i, i + n, j, j, i + n, j + n]);
            }
        }
        // Fewer leaves grow larger, so the crown stays as dense.
        var (count, grow) = level switch { 0 => (24, 1f), 1 => (7, 1.8f), _ => (2, 3.2f) };
        Leaves(shape, kind, ends, count, kind.LeafSize * grow, kind.Id.Length * 7 + level, kind.Leaf);
        return shape.Mesh(material, plain ?? Solid);
    }

    private static Mesh Blossom(Broadleaf kind, int level, ShaderMaterial material)
    {
        var shape = new Shape();
        Leaves(shape, kind, Grow(kind).Ends, level == 0 ? 16 : 6, level == 0 ? .11f : .19f, 91 + level, new(.95f, .62f, .7f));
        return shape.Mesh(material);
    }

    private static void Leaves(Shape shape, Broadleaf kind, List<Vector3> ends, int count, float size, int seed, Vector3 color)
    {
        var random = new Random(seed);
        uint start = shape.Next;
        int from = shape.Indices.Count;
        var middle = new Vector3(0, kind.First + (kind.Height - kind.First) * .42f, 0);
        float cloud = kind.Reach * .27f;
        foreach (var end in ends)
            for (int i = 0; i < count; i++)
            {
                float up = 2 * random.NextSingle() - 1, around = Tau * random.NextSingle(), wide = Sqrt(1 - up * up);
                var away = new Vector3(wide * Cos(around), up, wide * Sin(around));
                var at = end + away * cloud * Pow(random.NextSingle(), .45f);
                var outward = (at - middle) / new Vector3(kind.Reach, kind.Height * .45f, kind.Reach);
                // The crown is shaded as one round shape, and each leaf a little on its own.
                var normal = Vector3.Normalize(Vector3.Normalize(outward) + away * .45f + new Vector3(0, .25f, 0));
                var side = Vector3.Normalize(Vector3.Cross(normal, new(random.NextSingle() - .5f, 1, random.NextSingle() - .5f))) * size * (.8f + .4f * random.NextSingle());
                float open = Math.Clamp(.25f + .75f * outward.Length(), 0, 1);
                shape.Leaf(at, side, Vector3.Cross(side, normal) * 1.35f, normal, new(color * (.78f + .44f * random.NextSingle()), open), 0);
            }
        shape.Order(start, from);
    }

    /// <summary>Collects the triangles of a mesh. uv.x tells the shaders what a vertex belongs to.</summary>
    private sealed class Shape
    {
        private readonly List<Vertex> _vertices = [];
        public readonly List<uint> Indices = [];
        public uint Next => (uint)_vertices.Count;

        public void Add(Vector3 at, Vector3 normal, Vector4 color, float part = Stays) => _vertices.Add(new(at, normal, color, new(part, 0)));

        public void Triangle(Vector3 a, Vector3 b, Vector3 c, Vector3 normal, Vector4 color, float part)
        {
            foreach (var p in (ReadOnlySpan<Vector3>)[a, b, c])
            {
                Indices.Add(Next);
                Add(p, normal, color, part);
            }
        }

        public void Flat(Vector3 a, Vector3 b, Vector3 c, Func<Vector3, Vector4> color, float part)
        {
            var normal = Vector3.Normalize(Vector3.Cross(b - a, c - a));
            foreach (var p in (ReadOnlySpan<Vector3>)[a, b, c])
            {
                Indices.Add(Next);
                Add(p, normal, color(p), part);
            }
        }

        public void Leaf(Vector3 at, Vector3 side, Vector3 tip, Vector3 normal, Vector4 color, float part)
        {
            uint first = Next;
            foreach (var p in (ReadOnlySpan<Vector3>)[at - side, at + side, at + tip, at - tip]) Add(p, normal, color, part);
            Indices.AddRange([first, first + 1, first + 2, first, first + 3, first + 1]);
        }

        /// <summary>Give every leaf from a vertex and an index on its place in the order of falling.</summary>
        public void Order(uint start, int from)
        {
            var leaves = System.Runtime.InteropServices.CollectionsMarshal.AsSpan(_vertices)[(int)start..];
            var order = LeafOrder.Of(leaves, [.. Indices.Skip(from).Select(i => i - start)]);
            for (int i = 0; i < order.Length; i++) leaves[i] = leaves[i] with { UV = new(order[i], 0) };
        }

        public Mesh Mesh(ShaderMaterial? material, PbrMaterial? plain = null) => new([.. _vertices], [.. Indices]) { Shading = material, Material = material == null ? plain : null };
    }
}
