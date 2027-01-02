using System.Collections.Concurrent;
using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject.Island;

/// <summary>
/// The picture of the forest: every tree of the island from close by and from afar, what grows and lies below them, and the ground close to the eye.
/// Trees and boulders stand where <see cref="Forest"/> says. Everything else comes from its place alone and stops nobody.
/// </summary>
internal sealed class Woods
{
    // How far the top moves with its trunk, its branches, its leaves and under a foot, in a wind of ten metres per second.
    /// <summary>The colour of a bamboo grass: green to blue green, paler in some patches, and straw where it has dried. More blue than .49 and Art/island/leaf.glsl takes it for a blossom.</summary>
    private static Vector3 Cane(ScatterPoint p)
    {
        float patch = Patch(p.Position, 7, 41), dice = Patch(p.Position, .31f, 43); if (p.Rank > .89f) return Vector3.Lerp(new(1.55f, .92f, .48f), new(1.15f, .74f, .48f), dice);
        var c = Vector3.Lerp(Vector3.Lerp(new(.52f, .74f, .70f), new(.92f, .92f, .46f), Smooth(.35f, .68f, patch)), new(.48f, .58f, .42f), .5f * dice) * (.60f + .50f * p.Rank); return c with { Z = Min(.49f, c.Z) };
    }

    private static readonly Vector4 TreeBend = new(.42f, .045f, .012f, 0), FernBend = new(.05f, .06f, .010f, .32f), SasaBend = new(.09f, .02f, .014f, .38f), BroadBend = new(.22f, .035f, .02f, 0);
    /// <summary>How much coarser than everything else the ground may be. More than this, and grass in the middle distance would stand beside the ground and not on it.</summary>
    private const float Rough = 2.6f;
    private const float Gale = 14, Horizon = 2300;

    public readonly TerrainGeometry Floor;
    public readonly TerrainFoliage Trees, Undergrowths;
    // What the farmer of the thousand steps has made of them.
    private readonly Func<int, TerrainFoliage> _paddy; private TerrainFoliage? _paddies; private int _grows;
    // The young cherries that the gravedigger sets, when somebody asks him to.
    private readonly Func<TerrainFoliage> _cherries; private TerrainFoliage? _orchard;
    private readonly ShaderMaterial _bark;
    private readonly (string, FoliageLayer)[] _all;
    private readonly Terrain _near;
    private readonly MaterialGlobals _shared;
    /// <summary>The surface of the land that is too far away for litter and moss.</summary>
    public readonly ShaderMaterial Beyond;
    private readonly PbrMaterial _leafy = new(Vector4.One, 1, 1) { Translucency = new(.15f, .22f, .07f), TranslucencyDepth = .25f };

    public static IEnumerable<ImpostorBake> Impostors(Assets assets)
    {
        var maps = Maps(assets, "cedars"); var bark = Bark(assets); var leaf = Leaf(assets, new(Vector4.One, 1, 1)); var broad = Maps(assets, "boughs"); var needles = Maps(assets, "needles"); return [.. Cedar.All.Concat(Cedar.Saplings[1..]).Select(c => Far(c, bark, leaf, maps)), .. Broadleaf.All[..^1].Select(b => Far(b, bark, leaf, b.Needles ? needles : broad))];
    }
    private static ImpostorBake Far(Cedar tree, ShaderMaterial bark, ShaderMaterial leaf, SurfaceMaps maps) => new("island_" + tree.Name, tree.Bones ? [tree.Trunk(bark, 0)] : [tree.Trunk(bark, 1), tree.Leaves(leaf, maps, 0)], new()
    {
        Sway = new(TreeBend.X, tree.Height, Rate(tree)), Columns = 12, Rows = 2, Gleam = .48f, Elevation = .8f, Samples = 2, Size = tree.Young ? 128 : 256,
        // The bake cannot run the functions of the surfaces, so it repeats them here.
        Shade = (Mesh mesh, ref ImpostorSample s) =>
        {
            float open = Max(s.VertexColor.X, .05f);
            if (mesh.Maps != null) { s.BaseColor *= (.72f + .5f * open) / open; s.Thinness = s.Metallic * open; s.Occlusion *= .30f + .70f * open; s.Metallic = 0; }
            else if (tree.Bones) { s.BaseColor = new Vector3(.215f, .195f, .175f) * (.6f + .4f * s.VertexColor.X); s.Roughness = .9f; s.Metallic = 0; s.Occlusion = open; s.Thinness = 0; }
            else { s.BaseColor = new Vector3(.105f, .066f, .045f) * (.6f + .4f * s.VertexColor.X); s.Roughness = .9f; s.Metallic = 0; s.Occlusion = open; s.Thinness = 0; }
        }
    });
    private static ImpostorBake Far(Broadleaf tree, ShaderMaterial bark, ShaderMaterial leaf, SurfaceMaps maps) => new("island_" + tree.Name, [tree.Trunk(bark, 1), tree.Leaves(leaf, maps, 0)], new()
    {
        Sway = new(BroadBend.X, tree.Height, 1.5f), Columns = 12, Rows = 2, Gleam = .48f, Elevation = .8f, Samples = 2, Size = 256,
        Shade = static (Mesh mesh, ref ImpostorSample s) =>
        {
            float open = Max(s.VertexColor.X, .05f);
            if (mesh.Maps != null) { s.BaseColor *= (.72f + .5f * open) / open; s.Thinness = s.Metallic * open; s.Occlusion *= .30f + .70f * open; s.Metallic = 0; }
            else { s.BaseColor = new Vector3(.085f, .075f, .07f) * (.6f + .4f * s.VertexColor.X); s.Roughness = .9f; s.Metallic = 0; s.Occlusion = open; s.Thinness = 0; }
        }
    });
    private static float Rate(Cedar tree) => tree.Young ? 2.2f : 4.2f / Sqrt(tree.Height);

    /// <param name="near">The ground close to the eye, as fine as what one walks on.</param>
    /// <param name="season">The colour that the ground has from afar. Its fourth number says how much of it shows from close by.</param>
    public Woods(Terrain near, Assets assets, Func<Vector3, Vector3, Vector4> season)
    {
        _near = near; _shared = assets.CreateGlobals(); _shared.SetTexture("mossy", Picture(assets, "moss"));
        Beyond = assets.Surface("island_far").CreateMaterial(new PbrMaterial(Vector4.One, 0, 1));
        _bark = Bark(assets); var maps = Maps(assets); var sprays = Maps(assets, "cedars"); var leaf = Leaf(assets, _leafy); var trees = new List<FoliageLayer>(); var low = new List<FoliageLayer>();
        var stone = assets.Surface("island_stone").CreateMaterial(new PbrMaterial(Vector4.One, 0, 1));
        // Trees that somebody placed by hand.
        var own = Valley.Stones.Concat(Isle.Places.SelectMany(p => p.Plan.Pillars)).Concat(Fields.Grove.Value).ToArray();
        // What is thicker than any tree of the wood is a giant.
        PlacedPlant[] Plant(Cedar c, bool giant) => own.Where(p => p.Kind == Pillar.Trunk && p.Radius > 1.1f == giant).Select(p => { float scale = p.Radius / c.Radius; return new PlacedPlant(p.Foot.X, p.Foot.Z) { Height = Ground.Height(p.Foot.X, p.Foot.Z), Turn = c.Aside(p.Foot.X, p.Foot.Z, scale, Forest.Dice(p.Foot.X, p.Foot.Z, 8)), Scale = scale, Stretch = p.Height / c.Height / scale }; }).ToArray(); PlacedPlant[] planted = Plant(Cedar.All[2], false), giants = Plant(Cedar.All[4], true);
        var stands = new List<Cedar>(); // One for each of the first layers of trees.
        for (int kind = 0; kind < 4; kind++) { var c = Cedar.All[kind == Forest.Giant ? 4 : kind]; stands.Add(c); trees.Add(Tree(assets, c, Ahead.Places(kind, c.Radius, c.Height, p => p with { Tint = Hue(p) }, own: kind == 2 ? planted : kind == Forest.Giant ? giants : null, shape: kind == Forest.Giant ? -1 : kind, turns: c.Aside), leaf, sprays, Horizon)); }
        if (Ahead.Ready) for (int shape = Cedar.Edge; shape <= Cedar.Dead; shape++) { var c = Cedar.All[shape]; stands.Add(c); trees.Add(Tree(assets, c, Ahead.Places(0, c.Radius, c.Height, static p => p, shape: shape), leaf, sprays, Horizon)); }
        if (!Ahead.Ready) { trees.Add(Tree(assets, Cedar.All[2], new PlacedPlants(planted), leaf, sprays, 900)); trees.Add(Tree(assets, Cedar.All[4], new PlacedPlants(giants), leaf, sprays, 900)); }
        var broad = Maps(assets, "boughs"); var needles = Maps(assets, "needles");
        for (int kind = Forest.Maple; kind < Forest.Boulders; kind++) { int me = kind; var b = Broadleaf.All[kind - Forest.Maple]; /* The old ones of Tokowa stand between the houses. */ var set = kind == Forest.Cherry ? White.Yard.Cherries(b.Radius) : null; trees.Add(Broad(assets, b, Ahead.Places(kind, b.Radius, b.Height, p => p with { Tint = Dress(me, p) }, own: set), leaf, b.Needles ? needles : broad)); if (set != null && !Ahead.Ready) trees.Add(Broad(assets, b, new PlacedPlants(set), leaf, broad)); }
        var old = Broadleaf.All[^1]; var foot = Forest.Old.Value.Foot; trees.Add(Broad(assets, old, new PlacedPlants([new(foot.X, foot.Z) { Height = foot.Y, Tint = new(.74f, .075f, .028f), Rank = 0 }, new(Wayside.Gold.Value.X, Wayside.Gold.Value.Z) { Height = Wayside.Gold.Value.Y, Scale = Wayside.Grown, Tint = new(.92f, .50f, .055f), Rank = 0 }]), leaf, broad)); trees.Add(Broad(assets, Broadleaf.All[0], new PlacedPlants([Hounds.FortShape.Crown]), leaf, broad)); trees.Add(Broad(assets, Broadleaf.Eldest, new PlacedPlants([Hounds.Bees.Crown]), leaf, broad)); trees.Add(Broad(assets, Broadleaf.All[Forest.Cherry - Forest.Maple], new PlacedPlants([Hounds.Five.Crown]), leaf, broad));
        // The high ones that one sees from the roads.
        trees.Add(Tree(assets, Cedar.All[Cedar.Dead], new PlacedPlants([Afar.Cloth]), leaf, sprays, Horizon)); trees.Add(Broad(assets, Broadleaf.All[Forest.Cherry - Forest.Maple], new PlacedPlants([Afar.Pale]), leaf, broad)); trees.Add(Broad(assets, old, new PlacedPlants([Afar.Crimson, Afar.Alone]), leaf, broad));
        trees.Add(Broad(assets, Broadleaf.Eldest, new PlacedPlants(Orchard.Trees(-1)), leaf, broad)); for (int k = 0; k < 3; k++) trees.Add(Broad(assets, Broadleaf.Pears[k], new PlacedPlants(Orchard.Trees(k)), leaf, broad));

        float Hill(Vector3 p, float feet) => Path(p.X, p.Z) < feet || Valley.Water(p.X, p.Z) < 2 || Finds.Open(p) || Driftwood.Open(p) || Terraces.Open(p) || Hushed.Open(p) || Graves.Open(p) || Sites.All.Open(p) || White.Brook.Edge(p.X, p.Z) < 1 ? 0 : Room(p) * Clear(p);
        for (int k = 0; k < 3; k++)
        {
            uint seed = 5 + 7 * (uint)k; int me = k; Mesh block = Undergrowth.Stone(stone, seed), crag = Undergrowth.Crag(stone, seed + 60, 0), ledge = Undergrowth.Crag(stone, seed + 60, 1);
            // A stone sinks into the ground, so its shape is larger than the part that stops you.
            FoliageLayer Rock(ScatterSource places) => new(places, new FoliageLevel(0, block)) { Reach = 420, Dense = .8f, Shadow = block, ShadowReach = 90 };
            var set = own.Where(p => p.Kind == Pillar.Boulder).Where((_, i) => i % 3 == me).Select(p => new PlacedPlant(p.Foot.X, p.Foot.Z) { Height = Ground.Height(p.Foot.X, p.Foot.Z), Turn = Forest.Dice(p.Foot.X, p.Foot.Z, 8), Scale = p.Radius * 1.16f, Stretch = Max(p.Height / p.Radius * .92f, .6f) }).ToArray();
            trees.Add(Rock(Ahead.Places(Forest.Boulders + k, .86f, .92f, static p => p with { Stretch = Max(p.Stretch, .6f), Tint = Vector3.One * (.85f + .3f * p.Rank) }, true, set)));
            if (!Ahead.Ready) trees.Add(Rock(new PlacedPlants(set)));
            // Small ones along the stream and here and there in the wood. The dark at their feet comes from the occlusion, so the sun's maps do not draw them.
            low.Add(new(new TerrainScatter(90 + (ulong)k, 1.15f, (p, _) => { if (Strand(p.X, p.Z, p.Y) is > 0 and var strand) return Path(p.X, p.Z) < 1.3f ? 0 : strand * .85f * Smooth(.40f, .50f, Patch(p, 3.6f, 87)) * (Sites.All.Open(p) ? 0 : 1); float water = Valley.Water(p.X, p.Z); float path = Path(p.X, p.Z); if (path < 1.3f && water > 2) return 0; return Room(p) * Math.Clamp(.50f * (1 - Smooth(.4f, 2.4f, water)) + .035f + (path < 2.1f ? .30f * Smooth(.52f, .66f, Patch(p, 6, 67)) : 0), 0, 1); }) { MinScale = .09f, MaxScale = .42f, Adjust = p => p with { Scale = p.Scale * (.5f + .5f * p.Rank), Stretch = .7f } },
                new FoliageLevel(0, block)) { Reach = 60, Dense = .4f, Tilt = .8f });
            // Where nobody can climb, the rock comes out of the slope in ledges. Their front looks down the slope, and they lie in groups with bare earth between them.
            trees.Add(new(new TerrainScatter(190 + (ulong)k, 7.6f, (p, slope) => slope < Isle.Steepest * 1.02f ? 0 : Hill(p, 3.4f) * Smooth(.32f, .50f, Patch(p, 21, 211)) * .85f) { MinScale = .62f, MaxScale = 2.3f, Adjust = static p => p with { Position = p.Position with { Y = Ground.Height(p.Position.X, p.Position.Z) - .22f * p.Scale }, Turn = Fall(p) + .07f * (p.Rank - .5f), Stretch = .85f + .3f * p.Rank, Tint = Vector3.One * (.86f + .28f * p.Rank) } },
                new FoliageLevel(0, crag), new FoliageLevel(.045f, ledge)) { Reach = 320, Dense = .5f, Tilt = .9f, Shadow = ledge, ShadowReach = 90 });
        }

        // Young cedars in three shapes: the common one, round small ones at the edge of a group, and lanky ones in its middle.
        for (int k = 0; k < 3; k++) { int me = k; low.Add(Tree(assets, Cedar.Saplings[k], new TerrainScatter(51 + 300 * (ulong)k, 4.5f, (p, slope) => slope > .9f || Smooth(.50f, .68f, Patch(p, 19, 7)) is not (> 0 and var much) || Path(p.X, p.Z) < 3.3f || Valley.Water(p.X, p.Z) < 2 || Finds.Open(p) || Driftwood.Open(p) || Terraces.Open(p) || Hushed.Open(p) || Graves.Open(p) || Sites.All.Open(p) || Hounds.Astray.Follows(p) ? 0 : Room(p) * Clear(p) * .75f * (me == 0 ? .5f * much : me == 1 ? 1.6f * much * (1 - much) + .12f * much : .34f * much * much)) { MinScale = .45f, MaxScale = 1.25f, Adjust = static p => p with { Tint = Hue(p) * new Vector3(1.05f, 1.15f, .95f) } }, leaf, sprays, 110)); }
        ShaderMaterial fern = leaf.With("bend", FernBend).With("stem", new Vector4(.55f, 2.4f, 0, 0)), sasa = leaf.With("bend", SasaBend).With("stem", new Vector4(.8f, 2.9f, 0, 0)), still = leaf.With("bend", default(Vector4)).With("stem", new Vector4(1, 1, 0, 0));
        // Ferns like it damp: near the stream, in hollows, at the feet of the trees. They stand in islands with an edge, and between those the ground is bare.
        low.Add(new(new TerrainScatter(61, .95f, (p, slope) => { float path = Path(p.X, p.Z), water = Valley.Water(p.X, p.Z); return slope > 1.4f || path < .75f || water < .5f || Wayside.Tended(p) || Graves.Open(p) || Pass.Tunnel.Tended(p) || Orchard.Mown(p) || Homes.FoxGate.Tended(p) || Homes.Ridge.Tended(p) || Great.Charcoal.Tended(p) || Hounds.Wary.Glade(p) > .5f ? 0 : Room(p) * Math.Clamp(Smooth(.53f, .59f, Patch(p, 7, 11)) + .7f * (1 - Smooth(1, 6, water)), 0, 1) * (.35f + .65f * Smooth(.7f, 1.8f, path)) * .8f; }) { MinScale = .50f, MaxScale = 1.60f },
            new FoliageLevel(0, Undergrowth.Fern(fern, maps, 0)), new FoliageLevel(.014f, Undergrowth.Fern(fern, maps, 1))) { Reach = 62, Dense = .35f, Tilt = .55f, Sway = 1.3f * WindField.Reach(FernBend.X, FernBend.Y, FernBend.Z, FernBend.W, Gale), Tint = static p => Vector3.Lerp(new(.55f, .64f, .52f), new(.98f, .82f, .46f), p.Rank * p.Rank) });
        // Bamboo grass: three plants of every age. Where it is dense it stands higher, one in nine has dried, and a whole patch can be paler than the next one.
        for (int kind = 0; kind < 3; kind++)
        {
            int me = kind; low.Add(new(new TerrainScatter(71 + 200 * (ulong)kind, 1.07f, (p, slope) => slope > 1.4f || Smooth(.54f, .66f, Patch(p, 15, 23)) is not (> 0 and var much) || Path(p.X, p.Z) < 1.5f || Valley.Water(p.X, p.Z) < 1.2f || Graves.Open(p) ? 0 : Room(p) * Clear(p) * much * .8f) { MinScale = .48f, MaxScale = 1.45f, Adjust = p => p with { Scale = p.Scale * (.72f + .42f * Smooth(.56f, .74f, Patch(p.Position, 15, 23))), Stretch = .78f + .5f * Patch(p.Position, 2.3f, 77 + (uint)me) } },
                new FoliageLevel(0, Undergrowth.Sasa(sasa, maps, 0, kind)), new FoliageLevel(.02f, Undergrowth.Sasa(sasa, maps, 1, kind))) { Reach = 66, Dense = .4f, Tilt = .65f, Sway = 1.4f * WindField.Reach(SasaBend.X, SasaBend.Y, SasaBend.Z, SasaBend.W, Gale), Tint = static p => Cane(p) });
        }
        low.Add(new(new TerrainScatter(81, 1.7f, (p, _) => Valley.Water(p.X, p.Z) < .4f || Exact.Far(p, Cove.House) < 5 ? 0 : Room(p) * .40f * (Path(p.X, p.Z) < .8f ? .2f : 1)) { MinScale = .55f, MaxScale = 1.25f }, new FoliageLevel(0, Undergrowth.Fallen(still, maps, 0)), new FoliageLevel(.012f, Undergrowth.Fallen(still, maps, 1))) { Reach = 32, Dense = .5f, Tilt = 1, Tint = static p => new Vector3(1.15f, 1.02f, .88f) * (.75f + .7f * p.Rank) });
        // Between the ferns: young green in the moss, dead branches, and small twigs around them.
        low.Add(new(new TerrainScatter(161, .42f, (p, slope) => { float path = Path(p.X, p.Z); return slope > 1.2f || path < .5f || Valley.Water(p.X, p.Z) < .8f || Isle.At(p) == Region.Shut ? 0 : Room(p) * Math.Clamp(Smooth(.50f, .58f, Patch(p, 3.4f, 65)) + .60f * Smooth(.35f, .75f, Moss(p.X, p.Z)), 0, 1) * Smooth(.5f, 1.4f, path) * .75f; }) { MinScale = .65f, MaxScale = 1.45f },
            new FoliageLevel(0, Undergrowth.Sprouts(fern, maps, 0)), new FoliageLevel(.010f, Undergrowth.Sprouts(fern, maps, 1))) { Reach = 30, Dense = .4f, Tilt = .9f, Sway = 1.3f * WindField.Reach(FernBend.X, FernBend.Y, FernBend.Z, FernBend.W, Gale), Tint = static p => Vector3.Lerp(new(.62f, .80f, .42f), new(1.0f, .95f, .50f), p.Rank) });
        var dry = _bark.With("bend", default(Vector4)).With("stem", new Vector4(1, 1, 0, 0)).With("wood", new Vector4(1.55f, 1.35f, 1.12f, .45f));
        for (int k = 0; k < 2; k++) { uint seed = 31 + 8 * (uint)k; low.Add(new(new TerrainScatter(170 + (ulong)k, 1.7f, (p, _) => Valley.Water(p.X, p.Z) < .3f ? 0 : Room(p) * .5f * (Path(p.X, p.Z) < .9f ? .12f : 1)) { MinScale = .6f, MaxScale = 1.5f }, new FoliageLevel(0, Undergrowth.Twigs(dry, seed, 0)), new FoliageLevel(.008f, Undergrowth.Twigs(dry, seed, 1))) { Reach = 34, Dense = .5f, Tilt = 1 }); }

        // The large roots of the trees lie on the ground, whichever way it leans, and stay where one can walk over them.
        void Grips(Cedar c, FoliageLayer tree) => low.Add(new(tree.Scatter, new FoliageLevel(0, c.Grip(_bark.With("bend", default(Vector4)).With("stem", new Vector4(1, 1, 0, 0)), 0)), new FoliageLevel(.010f, c.Grip(_bark.With("bend", default(Vector4)).With("stem", new Vector4(1, 1, 0, 0)), 1)), new FoliageLevel(.03f, c.Grip(_bark.With("bend", default(Vector4)).With("stem", new Vector4(1, 1, 0, 0)), 2))) { Reach = c.Radius < .3f ? 34 : 60, Dense = .8f, Tilt = 1 });
        for (int k = 0; k < stands.Count; k++) Grips(stands[k], trees[k]);

        // On a slope the wood holds the earth with its roots.
        for (int k = 0; k < 2; k++) { uint seed = 91 + 8 * (uint)k; low.Add(new(new TerrainScatter(194 + (ulong)k, 3.1f, (p, slope) => slope is < .34f or > 1.5f || Path(p.X, p.Z) < 1.3f ? 0 : Hill(p, 1.3f) * Smooth(.34f, .55f, slope) * Smooth(.42f, .58f, Patch(p, 11, 213)) * Math.Clamp(1.6f * Forest.Thick(p.X, p.Z), 0, 1) * .85f) { MinScale = .65f, MaxScale = 1.5f, Adjust = static p => p with { Turn = Fall(p) + .12f * (p.Rank - .5f) } }, new FoliageLevel(0, Undergrowth.Roots(dry, seed, 0)), new FoliageLevel(.03f, Undergrowth.Roots(dry, seed, 1))) { Reach = 70, Dense = .6f, Tilt = 1 }); }

        // Grass stands where the wood lets light in: along the ways, round the towns and in clearings.
        var blade = leaf.With("bend", new Vector4(.16f, .05f, .02f, .42f)).With("stem", new Vector4(.5f, 2.6f, 0, 0)); float sway = 1.4f * WindField.Reach(.16f, .05f, .02f, .42f, Gale);
        low.Add(new(new TerrainScatter(141, .40f, (p, slope) => slope > 1.2f || Valley.Water(p.X, p.Z) < .8f || Lagoon.Edge(p.X, p.Z) < .1f ? 0 : Blade.Marsh.Edge(p.X, p.Z) < .5f ? Blade.Marsh.Sedge(p.X, p.Z) : Max(Smooth(.15f, .45f, Patch(p, 3.2f, 57)) is > 0 and var some && Light(p) is > 0 and var light ? Room(p) * light * some : 0, Max(Max(Fields.Edge(p.X, p.Z) * .95f, Bank(p)), .8f * Fields.Meadow(p.X, p.Z) * Smooth(.25f, .55f, Patch(p, 7, 59)) * Smooth(.4f, 1.6f, Path(p.X, p.Z))))) { MinScale = .55f, MaxScale = 1.2f }, new FoliageLevel(0, Undergrowth.Grass(blade, broad, 0)), new FoliageLevel(.010f, Undergrowth.Grass(blade, broad, 1)), new FoliageLevel(.03f, Undergrowth.Grass(blade, broad, 2)))
            { Reach = 58, Dense = .45f, Tilt = .5f, Sway = sway, Tint = static p => Straw(p) });
        // In the south grass stands between the wheels, short, because carts go over it.
        low.Add(new(new TerrainScatter(147, .30f, static (p, _) => Crown(p)) { MinScale = .70f, MaxScale = 1.15f }, new FoliageLevel(0, Undergrowth.Grass(blade, broad, 1)), new FoliageLevel(.005f, Undergrowth.Grass(blade, broad, 2))) { Reach = 30, Dense = .4f, Tilt = .5f, Sway = sway, Tint = static p => Straw(p) });
        // And on the hill over the hall of roots, which is no part of the ground.
        low.Add(new(new PlacedPlants(Pass.Roots.Grass()), new FoliageLevel(0, Undergrowth.Grass(blade, broad, 0)), new FoliageLevel(.010f, Undergrowth.Grass(blade, broad, 1)), new FoliageLevel(.03f, Undergrowth.Grass(blade, broad, 2))) { Reach = 110, Dense = .5f, Tilt = 0, Sway = 2 * sway, Layers = Shades.Plants, Tint = static p => Straw(p) });

        low.Add(new(new PlacedPlants(Strandways.Tufts()), new FoliageLevel(0, Undergrowth.Grass(blade, broad, 0)), new FoliageLevel(.010f, Undergrowth.Grass(blade, broad, 1)), new FoliageLevel(.03f, Undergrowth.Grass(blade, broad, 2))) { Reach = 90, Dense = .5f, Tilt = 0, Sway = 2 * sway, Layers = Shades.Plants, Tint = static p => Vector3.Lerp(new(.16f, .21f, .075f), new(.42f, .36f, .17f), p.Rank * p.Rank) });

        // The reeds of the ferry stand in the water, higher than whoever sits in the boat.
        var cane = leaf.With("bend", new Vector4(.20f, .035f, .012f, .30f)).With("stem", new Vector4(2.8f, 1.7f, 0, 0));
        trees.Add(new(new TerrainScatter(143, .78f, static (p, _) => Max(Reedy(p), Max(Lagoon.Reeds(p.X, p.Z), Blade.Marsh.Reeds(p.X, p.Z)))) { MinScale = .72f, MaxScale = 1.12f, Jitter = 1 }, new FoliageLevel(0, Undergrowth.Reeds(cane, broad, 0)), new FoliageLevel(.012f, Undergrowth.Reeds(cane, broad, 1)), new FoliageLevel(.035f, Undergrowth.Reeds(cane, broad, 2)), new FoliageLevel(.075f, Undergrowth.Reeds(cane, broad, 3)))
            { Reach = 260, Dense = .6f, Tilt = 0, Sway = 1.4f * WindField.Reach(.20f, .035f, .012f, .30f, Gale), Tint = static p => p.Position.Z < -240 ? Vector3.Lerp(new(.17f, .155f, .062f), new(.33f, .245f, .125f), p.Rank) : Vector3.Lerp(new(.16f, .21f, .075f), new(.27f, .27f, .11f), p.Rank) });

        // The fields of Momiji after the harvest: stubble in rows, sheaves on racks, stacks of straw.
        var straw = leaf.With("bend", default(Vector4)).With("stem", new Vector4(1, 1, 0, 0)); var pole = _bark.With("bend", default(Vector4)).With("stem", new Vector4(1, 1, 0, 0));
        low.Add(new(new TerrainScatter(151, 1.2f, static (p, _) => Fields.In(p.X, p.Z) > .5f ? 1 : 0) { Jitter = 0, Adjust = static p => p with { Turn = Fields.Kind(p.Position.X, p.Position.Z).Turn < .5f ? 0 : .25f, Scale = 1, Stretch = .85f + .3f * p.Rank } },
            new FoliageLevel(0, Undergrowth.Stubble(straw, broad, 0)), new FoliageLevel(.008f, Undergrowth.Stubble(straw, broad, 1)), new FoliageLevel(.022f, Undergrowth.Stubble(straw, broad, 2))) { Reach = 95, Dense = .5f, Tilt = 1, Tint = static p => new Vector3(.47f, .345f, .175f) * (.8f + .35f * Fields.Kind(p.Position.X, p.Position.Z).Dice) * (.85f + .3f * p.Rank) });
        Mesh sheaves = Undergrowth.Sheaves(straw, broad, 1), stack = Undergrowth.Stack(straw, broad, 1);
        trees.Add(new(new PlacedPlants([.. Fields.Racks.Value.Select((r, i) => new PlacedPlant(r.Foot.X, r.Foot.Z) { Height = r.Foot.Y, Turn = Atan2(-r.Along.Z, r.Along.X) / Tau, Tint = new Vector3(.50f, .355f, .165f) * (.85f + .06f * (i % 5)) })]),
            new FoliageLevel(0, Undergrowth.Sheaves(straw, broad, 0), Undergrowth.Rack(pole, 0)), new FoliageLevel(.03f, sheaves, Undergrowth.Rack(pole, 1)), new FoliageLevel(.11f, Undergrowth.Sheaves(straw, broad, 2), Undergrowth.Rack(pole, 2))) { Reach = 480, Dense = 1, Shadow = sheaves, ShadowReach = 90 });
        trees.Add(new(new PlacedPlants([.. Fields.Stacks.Value.Select((p, i) => new PlacedPlant(p.X, p.Z) { Height = p.Y, Turn = i * .37f % 1, Scale = .9f + .05f * (i % 4), Tint = new Vector3(.43f, .315f, .155f) * (.85f + .07f * (i % 4)) })]),
            new FoliageLevel(0, Undergrowth.Stack(straw, broad, 0)), new FoliageLevel(.03f, stack), new FoliageLevel(.11f, Undergrowth.Stack(straw, broad, 2))) { Reach = 480, Dense = 1, Shadow = stack, ShadowReach = 90 });

        // The hills: bushes in groups, and tussocks from where the grass ends.
        var twig = leaf.With("bend", new Vector4(.07f, .03f, .012f, .10f)).With("stem", new Vector4(1.4f, 2.0f, 0, 0)); var tuft = leaf.With("bend", new Vector4(.14f, .04f, .015f, .3f)).With("stem", new Vector4(.7f, 2.4f, 0, 0));
        trees.Add(new(new TerrainScatter(157, 2.3f, (p, slope) => Slopes.Bushes(p, slope) is > 0 and var much ? much * .62f * Hill(p, 3) : 0) { MinScale = .55f, MaxScale = 1.45f }, new FoliageLevel(0, Slopes.Bush(twig, broad, 0)), new FoliageLevel(.034f, Slopes.Bush(twig, broad, 2)))
            { Reach = 380, Dense = .50f, Tilt = .2f, Sway = 1.4f * WindField.Reach(.07f, .03f, .012f, .10f, Gale), Shadow = Slopes.Bush(twig, broad, 2), ShadowReach = 45, Tint = static p => Slopes.Leaves(p) });
        trees.Add(new(new TerrainScatter(159, 1.55f, (p, slope) => Slopes.Tussocks(p, slope) is > 0 and var much ? much * .60f * Hill(p, 1.6f) : 0) { MinScale = .6f, MaxScale = 1.35f }, new FoliageLevel(0, Slopes.Tussock(tuft, broad, 0)), new FoliageLevel(.026f, Slopes.Tussock(tuft, broad, 2)))
            { Reach = 150, Dense = .45f, Tilt = .6f, Sway = 1.4f * WindField.Reach(.14f, .04f, .015f, .3f, Gale), Layers = Shades.Plants, Tint = static p => Slopes.Blades(p) });

        // The bamboo that listens: two stems, turned and stretched. Below them lies what they have let fall.
        var bend = new Vector4(.75f, .10f, .016f, .10f); var tall = new Vector4(14, 1.0f, 0, 0); var green = leaf.With("bend", bend).With("stem", tall);
        for (int kind = 0; kind < 2; kind++) { int me = kind; FoliageLevel At(float error, int level) => new(error, Hushed.Stem(me, level).Done(green, broad)); trees.Add(new(new PlacedPlants(Hushed.Grown(kind)), At(0, 0), At(.005f, 1), At(.018f, 2), At(.06f, 3)) { Reach = 900, Dense = 1, Sway = 1.3f * WindField.Reach(bend.X, bend.Y * 3, bend.Z, 0, Gale), Shadow = Hushed.Stem(kind, 4).Plain(), ShadowReach = 60 }); }
        low.Add(new(new TerrainScatter(155, .7f, static (p, _) => Hushed.Tended(p) && Isle.RoadOff(p.X, p.Z) > 1.1f ? .85f : 0) { MinScale = .8f, MaxScale = 1.3f }, new FoliageLevel(0, Undergrowth.Shed(still, broad, 30, 1.1f)), new FoliageLevel(.008f, Undergrowth.Shed(still, broad, 15, 1.6f))) { Reach = 50, Dense = .5f, Tilt = 1, Tint = static p => Vector3.Lerp(new(.30f, .23f, .10f), new(.46f, .38f, .20f), p.Rank) });
        _cherries = () => { var b = Broadleaf.All[Forest.Cherry - Forest.Maple]; return new(Heights.At, 64, [Broad(assets, b, new PlacedPlants([.. Graves.Trees().Select(p => p with { Tint = Vector3.Lerp(new(.95f, .72f, .78f), new(1.05f, .95f, .95f), p.Rank ?? .5f) })]), leaf, broad)]) { Background = true }; };

        // The thousand steps wear what the farmer has decided, and that is known only when one comes near.
        _paddy = kind =>
        {
            var green = leaf.With("bend", new Vector4(kind == 0 ? .05f : .13f, .04f, .02f, .30f)).With("stem", new Vector4(kind == 0 ? .35f : .8f, 2.4f, 0, 0)); float moves = 1.4f * WindField.Reach(kind == 0 ? .05f : .13f, .04f, .02f, .30f, Gale);
            var layer = new FoliageLayer(new TerrainScatter(153, 1.2f, (p, _) => Terraces.Planted(p.X, p.Z) ? kind == 2 ? .8f : 1 : 0) { Jitter = kind == 2 ? .6f : 0, Adjust = p => p with { Turn = kind == 2 ? p.Turn : p.Rank < .5f ? 0 : .5f, Scale = 1, Stretch = .88f + .24f * p.Rank } },
                new FoliageLevel(0, Undergrowth.Paddy(green, broad, kind, 0)), new FoliageLevel(.008f, Undergrowth.Paddy(green, broad, kind, 1)), new FoliageLevel(.024f, Undergrowth.Paddy(green, broad, kind, 2))) { Reach = 170, Dense = .6f, Tilt = 0, Sway = moves, Layers = Shades.Plants, Tint = p => (kind switch { 0 => new Vector3(.16f, .34f, .055f), 1 => new(.50f, .385f, .135f), _ => Vector3.Lerp(new(.15f, .21f, .06f), new(.36f, .30f, .14f), p.Rank) }) * (.82f + .36f * Patch(p.Position, 9, 73)) };
            // His own field, and grass on the banks. It hangs over the walls when nobody cuts it.
            var own = layer with { Scatter = new PlacedPlants(Terraces.Sown(kind)) }; var banks = new FoliageLayer(new PlacedPlants(Terraces.Tufts(kind)), new FoliageLevel(0, Undergrowth.Grass(blade, broad, 0)), new FoliageLevel(.010f, Undergrowth.Grass(blade, broad, 1)), new FoliageLevel(.03f, Undergrowth.Grass(blade, broad, 2))) { Reach = 170, Dense = .5f, Tilt = 0, Sway = 2 * sway, Layers = Shades.Plants, Tint = static p => Straw(p) * new Vector3(.95f, 1.15f, .7f) };
            return new(static (x, z) => Ground.Height(x, z), 32, [layer, own, banks]) { Background = true };
        };

        // Below the maples the ground is red, and the wind has carried some further.
        low.Add(new(new TerrainScatter(131, .8f, (p, slope) => Isle.At(p) != Region.Red || Valley.Water(p.X, p.Z) <= 0 ? 0 : Max(Room(p) * Math.Clamp(1.25f * (Smooth(.25f, .6f, Patch(p, 5, 47)) is > 0 and var some ? some * Forest.Broad(p.X, p.Z) : 0) + .05f, 0, 1), Drift(p))) { MinScale = .8f, MaxScale = 1.25f }, new FoliageLevel(0, Undergrowth.Shed(still, broad, 24)), new FoliageLevel(.010f, Undergrowth.Shed(still, broad, 12, 1.5f)))
            { Reach = 46, Dense = .4f, Tilt = 1, Tint = static p => Dress(Forest.Maple, p) * .85f });
        // The old maple of Momiji sheds onto the square, most of all between its roots.
        var under = Forest.Old.Value.Foot; low.Add(new(new TerrainScatter(133, .50f, (p, _) => Math.Clamp(1.35f - Exact.Far(p, under) / 8, 0, 1) * (.35f + .65f * Smooth(.35f, .6f, Patch(p, 2.4f, 49)))) { MinScale = .85f, MaxScale = 1.2f }, new FoliageLevel(0, Undergrowth.Shed(still, broad, 36)), new FoliageLevel(.008f, Undergrowth.Shed(still, broad, 20, 1.5f)))
            { Reach = 70, Dense = .6f, Tilt = 1, Tint = static p => Vector3.Lerp(new(.42f, .045f, .022f), new(.78f, .16f, .035f), p.Rank) });
        for (int k = 0; k < 3; k++)
        {
            uint seed = Forest.Felled(k); var rest = _bark.With("bend", default(Vector4)).With("stem", new Vector4(1, 1, 0, 0)); Mesh far = Undergrowth.Log(rest, seed, 1);
            low.Add(new(Forest.Fallen(k), new FoliageLevel(0, Undergrowth.Log(rest, seed, 0)), new FoliageLevel(.03f, far)) { Reach = 110, Dense = .8f, Tilt = 1, Shadow = far, ShadowReach = 45 });
        }

        _all = [.. trees.Select((l, i) => ($"tree {i}", l)), .. low.Select((l, i) => ($"low {i}", l))];
        Trees = new(Heights.At, 128, [.. trees]) { Background = true };
        Undergrowths = new(near, [.. low.Select(l => l with { Layers = Shades.Plants })]) { Background = true };
        Floor = new(near, season)
        {
            // Under the brush nobody sees whether a shadow of the ground is a step off.
            WeightDetail = 1, ShadowError = 1.8f,
            Background = true, Materials = new(new TerrainMaterial("litter"), new TerrainMaterial("moss", Mask: Moss),
                new TerrainMaterial("path", Mask: Worn), new TerrainMaterial("shingle", Mask: Shingle)) { ParallelMasks = true },
            Shading = assets.Surface("island_ground").CreateMaterial(new PbrMaterial(Vector4.One, 0, 1)),
        };
        // Edges of ways and water need finer weights than moss does.
        foreach (var p in Isle.Beds.SelectMany(b => b).Concat(Valley.Way.SelectMany((p, i) => i == 0 ? [p] : (Vector3[])[p, (p + Valley.Way[i - 1]) / 2])).Concat(Enumerable.Range(0, 11).Select(i => new Vector3(Valley.Sink + 16 * i, 0, Valley.StreamZ))).Concat(Enumerable.Range(0, 9).Select(i => Isle.Of("amagaura").At + new Vector3(i % 3 * 32 - 32, 0, i / 3 * 32 - 32))))
            for (int dz = -6; dz <= 6; dz += 12) for (int dx = -6; dx <= 6; dx += 12) Floor.SetWeightDetail(new((int)MathF.Floor((p.X + dx) / 32), (int)MathF.Floor((p.Z + dz) / 32)), 2);
    }

    private FoliageLayer Tree(Assets assets, Cedar tree, ScatterSource places, ShaderMaterial leaf, SurfaceMaps maps, float reach)
    {
        var stem = new Vector4(tree.Height, Rate(tree), 0, 0); ShaderMaterial bark = _bark.With("bend", TreeBend).With("stem", stem), green = leaf.With("bend", TreeBend).With("stem", stem); if (tree.Bones) bark = bark.With("wood", new Vector4(1.75f, 1.62f, 1.48f, .8f)); var far = assets.Impostor(Far(tree, _bark, leaf, maps));
        FoliageLevel Level(float error, int level) => tree.Bones ? new(error, tree.Trunk(bark, level)) : new(error, tree.Trunk(bark, level), tree.Leaves(green, maps, level));
        // The sun and the moon see a tree of a few wedges, and light falls between them. A giant grows to twice its size, so its steps come sooner.
        return new(places, Level(0, 0), Level(tree.Young ? .012f : tree.Radius > .9f ? .016f : .028f, 1), Level(tree.Young ? .03f : tree.Radius > .9f ? .045f : .075f, 2), new FoliageLevel(Max(far.Error, tree.Young ? .06f : .13f), far.Distant))
        {
            Reach = reach, Dense = tree.Young ? .4f : .95f, Sway = 1.3f * WindField.Reach(TreeBend.X, TreeBend.Y * tree.Crown * 1.4f, TreeBend.Z, 0, Gale), Shadow = tree.Shade(), SwayingShadow = tree.Bones ? null : tree.Shade(close: true), SwayCascades = 2, ShadowReach = tree.Young ? 20 : 120,
        };
    }

    private FoliageLayer Broad(Assets assets, Broadleaf tree, ScatterSource places, ShaderMaterial leaf, SurfaceMaps maps)
    {
        var stem = new Vector4(tree.Height, 1.5f, 0, 0); ShaderMaterial bark = _bark.With("bend", BroadBend).With("stem", stem).With("wood", tree.Needles ? new Vector4(1.70f, 1.32f, 1.05f, .8f) : new Vector4(1.45f, 1.36f, 1.24f, .8f)), green = leaf.With("bend", BroadBend).With("stem", stem);
        FoliageLevel Level(float error, int level) => new(error, tree.Trunk(bark, level), tree.Leaves(green, maps, level));
        // There is only one like this, so nobody draws it ahead for the distance.
        if (tree.Few) return new(places, Level(0, 0), Level(.03f, 1), Level(.09f, 2)) { Reach = 900, Dense = 1, Sway = 1.3f * WindField.Reach(BroadBend.X, BroadBend.Y * 6, BroadBend.Z, 0, Gale), Shadow = tree.Ancient ? tree.Leaves(green, maps, 1) : tree.Shade(), SwayingShadow = tree.Ancient ? null : tree.Shade(close: true), SwayCascades = 2, ShadowReach = 120 };
        var far = assets.Impostor(Far(tree, _bark, leaf, maps));
        return new(places, Level(0, 0), Level(tree.Needles ? .020f : .028f, 1), Level(tree.Needles ? .055f : .075f, 2), new FoliageLevel(Max(far.Error, .13f), far.Distant)) { Reach = Horizon, Dense = .95f, Sway = 1.3f * WindField.Reach(BroadBend.X, BroadBend.Y * 6, BroadBend.Z, 0, Gale), Shadow = tree.Shade(), SwayingShadow = tree.Shade(close: true), SwayCascades = 2, ShadowReach = 120 };
    }

    /// <summary>The colour of a wild tree, from its place alone.</summary>
    public static Vector3 Wear(int kind, ScatterPoint p) => kind < Forest.Maple ? Hue(p) : Dress(kind, p);

    /// <summary>What a tree with broad leaves wears. Neighbors turn at nearly the same time, but no two are the same.</summary>
    private static Vector3 Dress(int kind, ScatterPoint p)
    {
        float near = SeededNoise.Value(new Vector2(p.Position.X, p.Position.Z) / 28, 19), t = Math.Clamp(near * .75f + .45f * (p.Rank - .3f), 0, 1), light = .8f + .4f * Forest.Dice(p.Position.X, p.Position.Z, 12);
        if (kind == Forest.Oak) return Vector3.Lerp(new(.115f, .215f, .055f), new(.27f, .33f, .075f), t) * light;
        if (kind is Forest.Pine or Forest.Pine + 1) return Vector3.Lerp(new(.105f, .185f, .080f), new(.215f, .285f, .100f), t) * light;
        if (kind == Forest.Cherry) return Vector3.Lerp(new(.98f, .79f, .84f), new(1.06f, .97f, .97f), t) * light;
        // The cold comes down from the ridge: up there the maples are wine red, and below they still turn. Where the sun lies on the slope for longer, and where one tree has more light than its neighbor, it is further on.
        float at = Autumn(p.Position.X, p.Position.Z) + .30f * (near - .5f) + .26f * (p.Rank - .5f); light = .82f + .36f * Forest.Dice(p.Position.X, p.Position.Z, 12); if (at <= 0) return Turning[0] * light; float s = Min(at, .999f) * (Turning.Length - 1); int k = (int)s; return Vector3.Lerp(Turning[k], Turning[k + 1], s - k) * light;
    }

    /// <summary>A maple from green over yellow, orange and red to dark wine.</summary>
    private static readonly Vector3[] Turning = [new(.15f, .23f, .045f), new(.50f, .45f, .055f), new(.92f, .58f, .070f), new(.88f, .30f, .040f), new(.74f, .105f, .030f), new(.50f, .036f, .024f), new(.235f, .018f, .022f)];
    /// <summary>How far autumn has come at a place, from 0 to about 1. South is toward -Z.</summary>
    private static float Autumn(float x, float z) { float high = Ahead.Height(x, z); return .40f + .46f * Smooth(-6, 74, high) + .17f * Math.Clamp((high - Ahead.Height(x, z - 10)) * .11f, -1, 1); }

    /// <summary>How much of the ground is moss, trodden earth or shingle. Hounds presses prints into the same ground.</summary>
    internal static float Moss(float x, float z) => (1 - Blade.Marsh.Mud(x, z)) * Math.Clamp(Smooth(.44f, .62f, Patch(new(x, 0, z), 6.5f, 31)) + .8f * (1 - Smooth(1, 4.5f, Valley.Water(x, z))) + 1.3f * Fields.Meadow(x, z) + White.Yard.Lawn(x, z) + Mountain.Hermit.Moss(x, z) + Mountain.Gate.Moss(x, z) + Mountain.Hall.Moss(x, z), 0, 1) * Smooth(.6f, 1.7f, Path(x, z));
    internal static float Trodden(float x, float z) => 1 - Smooth(.35f, 1.35f, Path(x, z) + .9f * (Patch(new(x, 0, z), 1.6f, 37) - .5f));
    /// <summary>How near the middle of the way is, for the picture: 1 there, 0 where nobody walks any more. Wheels run at .8, and only on roads.</summary>
    private static float Worn(float x, float z)
    {
        if (Blade.Marsh.Mud(x, z) is > 0 and var mud) return .72f * mud;
        if (Strandways.Sand(x, z) is > .5f) return .74f * Strandways.Worn(x, z);
        if (Fields.In(x, z) is > 0 and var field) return .62f * field; var p = new Vector3(x, 0, z); if (Path(x, z) > 3 && Graves.Bare(p) <= 0 && Stranger.Bare(p) <= 0 && TwoRoofs.Worn(p) <= 0) return 0; float road = Math.Clamp(1 - Isle.RoadOff(x, z) / 3.6f, 0, 1), town = Max(.60f * Math.Clamp(1 - Town(p) / 3, 0, 1), .62f * Smooth(0, .7f, Math.Max(TwoRoofs.Worn(p), Math.Max(Graves.Bare(p), Stranger.Bare(p)))));
        float trail = x is > -120 and < 150 && z is > -260 and < 110 ? .50f * Math.Clamp(1 - Valley.Near(p).Off / 1.7f, 0, 1) : 0; return Max(Max(road, Square.Worn(x, z)), Max(town, trail));
    }
    internal static float Shingle(float x, float z) => Max(z > -240 ? 0 : Strand(x, z, Ahead.Height(x, z)) * Smooth(1.0f, 2.2f, Path(x, z) + .8f * (Patch(new(x, 0, z), 1.6f, 37) - .5f)), Max(Max(1 - Smooth(0, 1.1f, White.Brook.Edge(x, z) + 1.2f * (Patch(new(x, 0, z), 1.3f, 41) - .5f)), 1 - Smooth(0, 1.3f, Valley.Water(x, z) + 1.2f * (Patch(new(x, 0, z), 1.3f, 41) - .5f))), Strandways.Sand(x, z) > .5f ? Strandways.Loose(x, z) : Beach(x, z)));
    /// <summary>The still shore in the north, below the maples: stones and wet gravel from a little below the water to where the litter begins. From 0 to 1.</summary>
    private static float Strand(float x, float z, float y) { float up = y - Isle.Sea; return z > -240 || up is < -1.6f or > 3.4f ? 0 : Smooth(-1.6f, -.8f, up) * (1 - Smooth(1.0f, 2.2f, up + 1.5f * (Patch(new(x, 0, z), 6, 81) - .5f))); }
    /// <summary>Where a road runs over a dam or along that shore, grass has come up between the wheels' way and the stones.</summary>
    private static float Bank(Vector3 p) => p.Z > -240 || p.Y - Isle.Sea is < .4f or > 2.6f || Path(p.X, p.Z) is var off && off is < .7f or > 4.5f || Sites.All.Open(p) ? 0 : .9f * Smooth(.7f, 1.3f, off) * Smooth(.36f, .52f, Patch(p, 3.0f, 89));
    /// <summary>Reeds wade out from it in thick groups, and between them one gets to the water.</summary>
    private static float Reedy(Vector3 p) { float up = p.Y - Isle.Sea; return p.Z > -240 || up is < -1.1f or > .45f ? 0 : Smooth(.45f, .15f, up) * Smooth(-1.1f, -.7f, up) * Smooth(.52f, .60f, Patch(p, 17, 83)) * .9f * (Sites.All.Open(p) || Isle.RoadOff(p.X, p.Z) < 3 ? 0 : 1); }
    /// <summary>The sea throws pebbles up to where the grass begins, in long low walls.</summary>
    private static float Beach(float x, float z) { float off = Coast.Bay.Off(x, z); return off > 24 ? 0 : 1 - Smooth(9, 14, off + 11 * (Patch(new(x, 0, z), 7, 43) - .5f) + 4 * (Patch(new(x, 0, z), 1.6f, 44) - .5f)); }
    /// <summary>Metres from the edge of what feet keep free: the way of the hunt or a road.</summary>
    private static float Path(float x, float z) => Ahead.Off(x, z);
    /// <summary>The same, measured and not looked up.</summary>
    public static float Free(float x, float z) => Min(Max(0, Hounds.Tarn.Off(x, z) - .1f), Min(Town(new(x, 0, z)), Min(x is > -120 and < 150 && z is > -260 and < 110 ? Min(Min(Valley.Near(new(x, 0, z)).Off, Ground.SegmentFar(new(x, 0, z), Valley.Way[8], Valley.DeadEnd) + .15f), Hounds.Trail.Aside(new(x, 0, z))) : 99, Max(0, Isle.RoadOff(x, z) - 1.2f))));
    /// <summary>Leaves gather where wheels do not go: along both edges of a way, below maples.</summary>
    private static float Drift(Vector3 p) { float path = Path(p.X, p.Z); return path > 1.1f ? 0 : Math.Clamp(1.6f * Forest.Broad(p.X, p.Z), 0, 1) * (.22f + .78f * Smooth(.05f, .30f, path)) * Smooth(.30f, .55f, Patch(p, 3.5f, 71)); }
    // Streets, yards and the square of a town are beaten earth.
    private static float Town(Vector3 p) { float best = 99; foreach (var place in Isle.Places) if (place.Kind is "town" or "village") best = Min(best, Max(0, place.Id == "tokowa" ? White.Yard.Bare(p.X - place.At.X, p.Z - place.At.Z) : place.Id == "momiji" ? Homes.Outskirts.Bare(p) : place.Kind == "town" ? Fields.Street(p) - 21 : Exact.Far(p, place.At) - place.Radius * .8f)); return Min(best, Coast.Bay.Trodden(p.X, p.Z)); }
    private static float Patch(Vector3 p, float size, uint seed) => .5f + .65f * SeededNoise.Fractal(new Vector2(p.X, p.Z) / size, 3, seed);
    /// <summary>Whether plants may stand here: not in houses, camps, arenas and under the sea.</summary>
    private static float Room(Vector3 p)
    {
        if (p.Y < Isle.Sea + 1.3f || Mountain.Hermit.Tended(p)) return 0;
        if (Sites.All.Bare(p)) return 0;
        if (Yokai.DryBed.Outside(p.X, p.Z) < 1.1f || Tale.Bed.Outside(p.X, p.Z) < 0 || Hounds.Tarn.Shore(p) < .3f || Pass.Forty.Stands(p.X, p.Z, .55f) || Pass.Wolves.Tended(p) || Yokai.SilkHouse.Bare(p.X, p.Z) || Pass.Tunnel.Tended(p) || Hounds.Coldfire.Outside(p.X, p.Z) < 0) return 0;
        if (p.Y < Isle.Sea + 1.3f || Lagoon.Edge(p.X, p.Z) < .15f || Blade.Marsh.Edge(p.X, p.Z) < .5f) return 0;
        if (Exact.Far(p, Isle.Of("momiji").At) < 95 && Homes.Outskirts.Bare(p) < .25f) return 0;
        foreach (var place in Isle.Places) if (place.Kind != "view" && place.Id != "momiji" && Exact.Far(p, place.At) < place.Radius * (place.Id is "hermit" or "hall" or "ropeway" ? .2f : place.Kind switch { "hunt" => .55f, "town" => 1, "village" or "great" or "hut" or "mill" => .85f, _ => .3f })) return 0;
        return Exact.Far(p, Valley.Camp) < 4 || Fields.Taken(p.X, p.Z) || Terraces.Tended(p) || Hushed.Tended(p) || Graves.Tended(p) ? 0 : 1;
    }

    /// <summary>Where one fights the floor stays free: a foe that leaps onto a trunk, or a step back that ends on one, would decide a fight by chance. The first hunt is fought all along its way.</summary>
    private static bool Fought(Vector3 p) => Valley.Near(p).Off < 30 || Exact.Far(p, Valley.Den) < 42 || Isle.Places.Any(q => q.Kind is "hunt" or "great" && Exact.Far(p, q.At) < q.Radius + 12);

    /// <summary>Whether a fallen trunk may lie here. The rules ask this too, so it measures everything itself and takes nothing from the picture.</summary>
    internal static float Lies(Vector3 p) => Fought(p) || Ground.Slope(p.X, p.Z) > .7f || Wayside.Open(p) || Sites.All.Open(p) || Free(p.X, p.Z) < 4.2f || Valley.Water(p.X, p.Z) < 3 || Orchard.Mown(p) ? 0 : Room(Ground.On(p)) * .33f;

    /// <summary>The strip between the two wheels of a road in the south, where the ground has the same green (Art/island/ground.glsl).</summary>
    private static float Crown(Vector3 p)
    {
        if (p.Z < 120 || Path(p.X, p.Z) > .4f || Isle.At(p) is not (Region.Rain or Region.White) || Room(p) <= 0 || Blade.Marsh.Mud(p.X, p.Z) > 0 || Isle.RoadOff(p.X, p.Z) is not (< .58f and var off)) return 0;
        return .95f * Smooth(.58f, .40f, off) * Smooth(.30f, .42f, Patch(p, 2.4f, 149));
    }

    /// <summary>How much light falls between the trees, for grass.</summary>
    private static float Light(Vector3 p)
    {
        if (Hounds.Wary.Tended(p)) return 0;
        float off = Path(p.X, p.Z), verge = Smooth(.5f, 1.5f, off) * (1 - .92f * Smooth(3.5f, 8, off)); if (Valley.Near(p).Off < 70) return .55f * verge;
        float grove = SeededNoise.Value(new Vector2(p.X / 95, p.Z / 95), 31), open = Isle.At(p) switch { Region.Red => 1 - Smooth(.32f, .44f, grove), Region.Dark => 0, Region.Shut => .1f, _ => 1 - Smooth(.5f, .62f, grove) }; return Max(Max(verge, (TwoRoofs.Open(p) ? .8f : .85f * open) * Smooth(1, 3, off)), .8f * Hounds.Wary.Glade(p) * Smooth(1, 3, off));
    }
    /// <summary>Grass turns from green to straw in the red forest, and is fresh on the coast and in the spring valley.</summary>
    private static Vector3 Straw(ScatterPoint p)
    {
        float dry = Math.Clamp(Patch(p.Position, 11, 63) + .5f * (p.Rank - .5f), 0, 1); var (a, b) = Isle.At(p.Position) switch { Region.Red => (new Vector3(.17f, .20f, .055f), new Vector3(.62f, .42f, .15f)), Region.Rain => (new(.09f, .20f, .045f), new(.20f, .28f, .07f)), Region.White => (new(.17f, .32f, .07f), new(.34f, .42f, .13f)), _ => (new(.30f, .27f, .18f), new(.50f, .44f, .32f)) }; return Vector3.Lerp(a, b, dry) * (.75f + .5f * p.Rank);
    }

    /// <summary>Whether something may grow here that hides the view from a lookout.</summary>
    private static float Clear(Vector3 p) { if (Wayside.Tended(p) || Orchard.Mown(p) || Homes.Seven.Tended(p) || Homes.Ridge.Tended(p) || Homes.FoxGate.Tended(p) || Great.Charcoal.Tended(p) || Hounds.Wary.Glade(p) > .4f) return 0; foreach (var place in Isle.Places) if (place.Kind == "view" && Exact.Far(p, place.At) is var far && far < 90) return Smooth(70, 90, far); return 1; }

    /// <summary>The turn with which the front of a thing looks down the slope.</summary>
    private static float Fall(ScatterPoint p) => Atan2(p.Normal.X, p.Normal.Z) / Tau;

    private static Vector3 Hue(ScatterPoint p)
    {
        // Cedars turn to bronze when it gets cold, one earlier than its neighbor. In summer and spring some are only a little paler.
        float old = SeededNoise.Value(new Vector2(p.Position.X, p.Position.Z) / 23, 13); return Vector3.Lerp(new(.80f, .96f, .86f), Isle.At(p.Position) is Region.Rain or Region.White ? new(.86f, 1.0f, .80f) : new(1.35f, 1.02f, .62f), Smooth(.55f, .95f, old * .6f + p.Rank * .5f)) * (.82f + .32f * p.Rank);
    }
    private static float Smooth(float a, float b, float at) => Easing.Smooth((at - a) / (b - a));

    /// <summary>The bark of an old cedar for what stands still, such as where a tree has grown round something.</summary>
    internal static ShaderMaterial OldBark() { var assets = Assets.Load(typeof(ProjectGame).Assembly); return Bark(assets).With("bend", default(Vector4)).With("stem", new Vector4(1, 1, 0, 0)).With("wood", new Vector4(1, 1, 1, 0)); }
    /// <summary>The green of a tree that no wind moves any more, because it lies.</summary>
    internal static Mesh OldGreen(Cedar tree, int level) { var assets = Assets.Load(typeof(ProjectGame).Assembly); return tree.Leaves(Leaf(assets, new PbrMaterial(Vector4.One, 1, 1) { Translucency = new(.15f, .22f, .07f), TranslucencyDepth = .25f }).With("bend", default(Vector4)).With("stem", new Vector4(1, 1, 0, 0)), Maps(assets, "cedars"), level); }
    private static ShaderMaterial Bark(Assets assets) => assets.Surface("island_bark").CreateMaterial(new PbrMaterial(Vector4.One, 0, 1));
    private static ShaderMaterial Leaf(Assets assets, PbrMaterial factors) => assets.Surface("island_leaf").CreateMaterial(factors, new MaterialState { Blend = MaterialBlend.Opaque, Cull = MaterialCull.None });
    private static SurfaceMaps Maps(Assets assets, string sheet = "leaves") => assets.Scene("island_" + sheet).Primitives[0].Mesh.Maps!;
    internal static TextureMap Picture(Assets assets, string name) => assets.Scene("island_" + name).Primitives[0].Mesh.Maps!.BaseColor! with { Anisotropy = 8 };
    internal static TextureMap Facts(Assets assets, string name) => assets.Scene("island_" + name).Primitives[0].Mesh.Maps!.MetallicRoughness! with { Anisotropy = 8 };

    /// <param name="sudden">The eye has just come here. What is closest is placed at once and everything else in the next pictures.</param>
    public void Append(Scene scene, int width, int height, bool sudden)
    {
        scene.Globals = _shared; float fine = scene.LodPixelError; int first = scene.Batches.Count;
        // A stroke of the brush on the ground is a dozen pixels wide, so its shape may be off by a few.
        scene.LodPixelError = Rough * fine; Floor.Together = sudden || ProjectGame.Looking; int land = Floor.AppendVisible(scene, width, height); scene.LodPixelError = fine; for (int i = first; i < scene.Batches.Count; i++) scene.Batches[i] = scene.Batches[i] with { Layers = Shades.Soil };
        if (scene.Lighting is { } light && Vector3.Normalize(light.SunExposure.AsVector3()) is var sun) { int kept = first; for (int i = first; i < scene.Batches.Count; i++) if (scene.Batches[i] is var b && (b.Passes != RenderPass.Shadow || Lee.Shades(b.Mesh, sun))) scene.Batches[kept++] = b; scene.Batches.RemoveRange(kept, scene.Batches.Count - kept); }
        Weight.Part("floor", scene);
        // Without workers the calls place plants themselves, the nearest first. A browser has none.
        var details = scene.Details; if (sudden || OperatingSystem.IsBrowser() && details is { Wait: false }) scene.Details = null;
        if (Cost.Bare < 1) Trees.Append(scene, sudden ? 14 : 3); Weight.Part("trees", scene); if (Cost.Bare < 2) Undergrowths.Append(scene, sudden ? 12 : 2); Weight.Part("undergrowth", scene);
        if (Terraces.Shown && Cost.Bare < 2) { if (_paddies == null || _grows != Terraces.Grows) (_paddies, _grows) = (_paddy(Terraces.Grows), Terraces.Grows); _paddies.Append(scene, sudden ? 30 : 2); }
        if (Graves.Blooms && Cost.Bare < 1) (_orchard ??= _cherries()).Append(scene, sudden ? 30 : 2);
        scene.Details = details; Cost.Tell(scene, _near, _all, land);
    }

    /// <summary>
    /// The land at every second metre, for the feet of trees as far as one sees. Other threads work ahead, because the whole island is a million heights.
    /// </summary>
    internal static class Heights
    {
        private const int Cells = 32;
        private static readonly ConcurrentDictionary<(int, int), float[]> Squares = [];
        private static float[] Of((int X, int Z) at)
        {
            if (Squares.TryGetValue(at, out var made)) return made; made = new float[Cells * Cells];
            for (int k = 0; k < Cells; k++) for (int i = 0; i < Cells; i++) made[k * Cells + i] = Isle.Shape((at.X * Cells + i) * 2, (at.Z * Cells + k) * 2);
            Squares[at] = made; return made;
        }
        /// <summary>Make all of them, those next to a point first.</summary>
        public static void Begin(Vector3 eye) { if (!Island.Ahead.Ready) Task.Run(() =>
        {
            var all = from x in Enumerable.Range(-32, 40) from z in Enumerable.Range(-18, 38) let far = Exact.Far(new((x + .5f) * 64, 0, (z + .5f) * 64), eye) where Exact.Far(new((x + .5f) * 64, 0, (z + .5f) * 64), Isle.Middle) < 1330 orderby far select (x, z);
            Parallel.ForEach(Partitioner.Create(all, EnumerablePartitionerOptions.NoBuffering), new ParallelOptions { MaxDegreeOfParallelism = Math.Max(Environment.ProcessorCount - 1, 1) }, at => Of(at));
        }); }
        public static float At(float x, float z) { if (Island.Ahead.Ready) return Island.Ahead.Height(x, z); int i = (int)Floor(x / 2), k = (int)Floor(z / 2); return Of((i >> 5, k >> 5))[(k & 31) * Cells + (i & 31)]; }
    }
}
