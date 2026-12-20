using System.Numerics;
using Mantis.Rendering;
using static System.MathF;
using static System.Numerics.Matrix4x4;

namespace Rookery;

/// <summary>Choices that change what the town submits, so two runs can be compared.</summary>
public sealed record TownOptions
{
    /// <summary>Blocks along each side. The town is Blocks × Pitch metres square.</summary>
    public int Blocks { get; init; } = 12;
    /// <summary>Distant houses and trees switch to a shell, and small props beyond PropDistance are skipped.</summary>
    public bool Lod { get; init; } = true;
    public float LodDistance { get; init; } = 60;
    public float PropDistance { get; init; } = 90;
    /// <summary>Blocks beyond ProxyDistance draw one merged mesh of plain houses instead of their groups.</summary>
    public bool Proxies { get; init; }
    public float ProxyDistance { get; init; } = 160;
    public int Seed { get; init; } = 1729;
    /// <summary>
    /// Submit every static caster every frame as its own shadow batch and let the renderer cull it per cascade,
    /// instead of letting each group pick its shadow by the light. The caster set then never changes.
    /// </summary>
    public bool AllCasters { get; init; }
    /// <summary>Houses and trees cast with their shell in the two far sun cascades.</summary>
    public bool ShadowLod { get; init; }
}

/// <summary>One city block: its groups of instanced houses and props, and an optional merged proxy.</summary>
public sealed class Block
{
    public required Vector3 Min, Max;
    public readonly List<(LodGroup Group, bool Small)> Groups = [];
    public Batch? Proxy;
    public int Houses;
}

/// <summary>
/// A walled market town at dusk on a grid of narrow streets: terraced houses round every block, a
/// square with a church in the middle, lamps along the streets and lit windows. Everything is seeded.
/// </summary>
public sealed class Town
{
    public const float Pitch = 28, Street = 6, Size = Pitch - Street;
    public readonly TownOptions Options;
    public readonly List<Block> Blocks = [];
    public readonly StaticGeometry Ground, Glass;
    /// <summary>Shadow batches submitted every frame when <see cref="TownOptions.AllCasters"/> is set.</summary>
    public readonly List<Batch> Casters = [];
    public readonly MeshOccluders Occluders = new();
    public readonly LocalLight[] Lights;
    public readonly float Half;
    public int Houses, Props, Trees;
    /// <summary>Triangles of every house, prop and tree at full detail: what a frame would draw with no culling.</summary>
    public long Triangles;

    static readonly PbrMaterial Matte = new(Vector4.One, 0, .85f);
    static readonly PbrMaterial Paving = new(Vector4.One, 0, .9f);
    static readonly PbrMaterial Lit = new(new(.1f, .1f, .1f, 1), 0, .5f, new Vector3(1, .72f, .42f) * 2.2f);
    static Vector4 C(float r, float g, float b) => new(r, g, b, 1);

    public Town(TownOptions options)
    {
        Options = options;
        var random = new Random(options.Seed);
        int n = options.Blocks;
        Half = n * Pitch / 2;

        // Twelve house types: narrow and wide, one to three storeys, plain or timbered.
        var types = new HouseType[12];
        for (int i = 0; i < types.Length; i++)
            types[i] = new(4.6f + i % 4 * .9f, 6.5f + i % 3 * 1.1f, 1 + i % 3, 2.2f + i % 2 * 1.3f, i % 4 is 1 or 2, i, i * 5 / 3, i * 7 / 2);
        var full = types.Select(t => t.Build(Detail.Full, Matte)).ToArray();
        var shell = types.Select(t => t.Build(Detail.Shell, Matte)).ToArray();

        var barrel = Make(s =>
        {
            s.Cylinder(Vector3.Zero, .3f, .3f, .9f, 12, C(.4f, .27f, .16f));
            foreach (float y in new[] { .15f, .7f }) s.Cylinder(new(0, y, 0), .315f, .315f, .06f, 12, C(.2f, .2f, .2f), cap: false);
        });
        var crate = Make(s =>
        {
            s.Box(new(0, .3f, 0), new(.6f, .6f, .6f), C(.55f, .42f, .26f), bottom: false);
            for (int i = 0; i < 4; i++) s.Box(new(0, i < 2 ? .12f : .5f, 0), new(.64f, .08f, .64f), C(.4f, .3f, .18f), i % 2 * PI / 4, bottom: false);
        });
        var cart = Make(s =>
        {
            var wood = C(.42f, .3f, .18f);
            s.Box(new(0, .8f, 0), new(1.4f, .12f, 2.2f), wood);
            foreach (int side in new[] { -1, 1 })
            {
                s.Box(new(side * .7f, 1.05f, 0), new(.06f, .4f, 2.2f), wood);
                for (int k = 0; k < 2; k++) s.Box(new(side * .78f, .55f, -.4f), new(.08f, 1.1f, 1.1f), C(.25f, .2f, .15f), k * PI / 4);
                s.Box(new(side * .35f, .75f, 1.8f), new(.08f, .08f, 1.6f), wood);
            }
            s.Box(new(0, 1.05f, -1.1f), new(1.4f, .4f, .06f), wood);
        });
        var bench = Make(s =>
        {
            var wood = C(.38f, .27f, .17f);
            s.Box(new(0, .45f, 0), new(1.6f, .07f, .45f), wood);
            s.Box(new(0, .8f, -.2f), new(1.6f, .35f, .05f), wood);
            foreach (int side in new[] { -1, 1 }) s.Box(new(side * .7f, .22f, 0), new(.07f, .45f, .4f), C(.15f, .15f, .15f), bottom: false);
        });
        var post = Make(s =>
        {
            var iron = C(.09f, .09f, .1f);
            s.Box(new(0, .2f, 0), new(.35f, .4f, .35f), iron, bottom: false);
            s.Cylinder(new(0, .4f, 0), .07f, .05f, 3.4f, 8, iron);
            s.Box(new(0, 3.75f, .25f), new(.05f, .05f, .6f), iron);
            s.Box(new(0, 3.55f, .55f), new(.28f, .04f, .28f), iron);
            s.Cylinder(new(0, 3.85f, .55f), .22f, 0, .25f, 4, iron);
        });
        var tree = Make(s =>
        {
            s.Cylinder(Vector3.Zero, .22f, .15f, 2.6f, 8, C(.3f, .22f, .15f), cap: false);
            for (int i = 0; i < 7; i++)
            {
                float a = i * 2.4f, r = i == 0 ? 0 : 1.1f;
                var at = new Vector3(Cos(a) * r, 2.4f + (i % 3) * .7f, Sin(a) * r);
                s.Cylinder(at, 1.3f - (i % 2) * .3f, .7f, 1.6f, 12, C(.2f + i % 3 * .03f, .33f, .14f));
            }
        });
        var treeFar = Make(s =>
        {
            s.Cylinder(Vector3.Zero, .22f, .15f, 2.6f, 5, C(.3f, .22f, .15f), cap: false);
            s.Cylinder(new(0, 2.3f, 0), 2.2f, .9f, 2.8f, 7, C(.22f, .33f, .14f));
        });
        var stall = Make(s =>
        {
            var wood = C(.4f, .3f, .2f);
            foreach (int sx in new[] { -1, 1 })
            foreach (int sz in new[] { -1, 1 }) s.Box(new(sx * 1.2f, 1.2f, sz * .8f), new(.08f, 2.4f, .08f), wood, bottom: false);
            s.Box(new(0, .85f, .2f), new(2.4f, .08f, 1.2f), wood);
            s.Box(new(0, .45f, .2f), new(2.3f, .8f, 1.1f), C(.3f, .23f, .15f), bottom: false);
            s.Wedge(new(0, 2.4f, 0), 2.7f, 2.1f, .6f, C(.62f, .2f, .15f));
            foreach (int side in new[] { -1, 1 })
                s.Face([new(-1.35f, 2.4f, side * 1.05f), new(1.35f, 2.4f, side * 1.05f), new(1.35f, 3, 0), new(-1.35f, 3, 0)], new(0, 2.6f, 0), C(.75f, .7f, .55f));
            for (int i = 0; i < 6; i++) s.Box(new(-.9f + i * .36f, 1.0f, .2f), new(.25f, .22f, .25f), C(.6f + i % 3 * .1f, .3f + i % 2 * .3f, .15f));
        });
        var church = Make(s =>
        {
            var stone = C(.6f, .57f, .52f);
            s.Box(new(0, 6, 0), new(12, 12, 24), stone, bottom: false);
            s.Wedge(new(0, 12, 0), 12, 13, 6, stone);
            s.Face([new(-6.4f, 11.6f, -12.6f), new(-6.4f, 11.6f, 12.6f), new(0, 18.2f, 12.6f), new(0, 18.2f, -12.6f)], new(0, 13, 0), C(.3f, .3f, .33f));
            s.Face([new(6.4f, 11.6f, -12.6f), new(6.4f, 11.6f, 12.6f), new(0, 18.2f, 12.6f), new(0, 18.2f, -12.6f)], new(0, 13, 0), C(.3f, .3f, .33f));
            s.Box(new(0, 13, 14), new(6, 26, 6), stone, bottom: false);
            s.Cylinder(new(0, 26, 14), 4.3f, 0, 12, 8, C(.28f, .3f, .32f));
            for (int i = 0; i < 5; i++)
                foreach (int side in new[] { -1, 1 })
                {
                    s.Box(new(side * 6.05f, 6.5f, -9 + i * 4.5f), new(.12f, 5, 1.6f), C(.12f, .14f, .2f));
                    s.Box(new(side * 6.6f, 4, -6.8f + i * 4.5f), new(1.2f, 8, 1), stone, bottom: false);
                }
            for (int k = 0; k < 4; k++) s.Box(new(0, 20, 14), new(1.4f, 2.4f, 6.15f), C(.1f, .1f, .12f), k * PI / 2);
        });
        var lantern = new Mesh(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Material = Lit };

        var lights = new List<LocalLight>();
        var lamps = new List<Instance>();
        var glass = new List<Instance>();
        var paving = new List<Instance>();
        int plazaLo = n / 2 - 1, plazaHi = n / 2;

        for (int bx = 0; bx < n; bx++)
        for (int bz = 0; bz < n; bz++)
        {
            float x0 = -Half + bx * Pitch + Street / 2, z0 = -Half + bz * Pitch + Street / 2;
            var block = new Block { Min = new(x0, 0, z0), Max = new(x0 + Size, 30, z0 + Size) };
            var parts = new Dictionary<Mesh, List<Instance>>();
            void Put(Mesh mesh, Vector3 at, float turn, float scale = 1, Vector4? tint = null)
            {
                if (!parts.TryGetValue(mesh, out var list)) parts[mesh] = list = [];
                list.Add(new(CreateScale(scale) * CreateRotationY(turn) * CreateTranslation(at), tint ?? Vector4.One));
            }
            bool plaza = bx >= plazaLo && bx <= plazaHi && bz >= plazaLo && bz <= plazaHi;
            // Yards and the square are paved or grassed, one tile per block.
            paving.Add(new(CreateScale(Pitch, .1f, Pitch) * CreateTranslation(x0 + Size / 2, -.05f, z0 + Size / 2),
                plaza ? C(.5f, .47f, .42f) : C(.36f, .4f, .26f)));
            if (plaza)
            {
                if (bx == plazaHi && bz == plazaLo) Put(church, new(x0 + Size / 2 + 3, 0, z0 + Size / 2 + 3), PI);
                else
                    for (int i = 0; i < 6; i++)
                    {
                        var at = new Vector3(x0 + 4 + i % 3 * 6.5f, 0, z0 + 5 + i / 3 * 11);
                        Put(stall, at, (i % 2) * PI);
                        Put(crate, at + new Vector3(1.8f, 0, 1.2f), i * .4f);
                        Put(barrel, at + new Vector3(-1.9f, 0, -1.1f), 0);
                        Props += 3;
                    }
                Put(tree, new(x0 + 2, 0, z0 + Size - 2), 0);
                Trees++;
            }
            else
            {
                // Terraces round the block: full rows on the north and south, short rows between them.
                float deepest = 0;
                foreach (int side in new[] { 0, 1, 2, 3 })
                {
                    float length = side < 2 ? Size : Size - 2 * deepest, used = 0;
                    while (true)
                    {
                        var type = types[random.Next(types.Length)];
                        if (used + type.Width > length + .01f) break;
                        if (side < 2) deepest = Max(deepest, type.Depth);
                        float u = used + type.Width / 2;
                        used += type.Width + .15f;
                        // Each house stands with its front on the street.
                        var (at, turn) = side switch
                        {
                            0 => (new Vector3(x0 + u, 0, z0 + Size - type.Depth / 2), 0f),
                            1 => (new Vector3(x0 + Size - u, 0, z0 + type.Depth / 2), PI),
                            2 => (new Vector3(x0 + Size - type.Depth / 2, 0, z0 + deepest + u), PI / 2),
                            _ => (new Vector3(x0 + type.Depth / 2, 0, z0 + Size - deepest - u), -PI / 2),
                        };
                        int index = Array.IndexOf(types, type);
                        float tone = .88f + .12f * random.NextSingle();
                        Put(full[index], at, turn, 1, new(tone, tone, tone, 1));
                        var place = CreateRotationY(turn) * CreateTranslation(at);
                        Occluders.AddBox(CreateScale(type.Width - .1f, type.WallHeight - .05f, type.Depth - .1f)
                            * CreateTranslation(0, type.WallHeight / 2, 0) * place);
                        block.Houses++;
                        Houses++;
                        // A third of the houses have a lit window by the door.
                        if (random.Next(3) == 0)
                            lights.Add(LocalLight.Point(Vector3.Transform(new(type.Width * .3f, 1.9f, type.Depth / 2 + .6f), place),
                                new Vector3(1, .62f, .3f) * .9f, 3.5f));
                    }
                    if (side == 1) deepest += .2f;
                }
                // The yard in the middle holds a tree or two, a cart and a woodpile.
                var yard = new Vector3(x0 + Size / 2, 0, z0 + Size / 2);
                Put(tree, yard + new Vector3(-1.5f, 0, 0), random.NextSingle() * Tau, .8f + .3f * random.NextSingle());
                Trees++;
                if (random.Next(2) == 0) { Put(tree, yard + new Vector3(2, 0, 1), 1, .9f); Trees++; }
                Put(cart, yard + new Vector3(2.5f, 0, -1), random.NextSingle() * Tau);
                Put(crate, yard + new Vector3(0, 0, 1.6f), random.NextSingle());
                Props += 2;
            }
            // Street furniture along the block's edges: barrels and crates at doors, benches, a cart now and then.
            for (int side = 0; side < 4; side++)
            for (int k = 0; k < 3; k++)
            {
                float u = 3 + k * 7.5f + random.NextSingle() * 2;
                var (at, turn) = side switch
                {
                    0 => (new Vector3(x0 + u, 0, z0 + Size + .8f), 0f),
                    1 => (new Vector3(x0 + Size - u, 0, z0 - .8f), PI),
                    2 => (new Vector3(x0 + Size + .8f, 0, z0 + u), PI / 2),
                    _ => (new Vector3(x0 - .8f, 0, z0 + Size - u), -PI / 2),
                };
                switch (random.Next(5))
                {
                    case 0: Put(bench, at, turn); break;
                    case 1: Put(cart, at + Vector3.Transform(new Vector3(0, 0, .8f), CreateRotationY(turn)), turn + PI / 2); break;
                    default:
                        Put(barrel, at, 0);
                        Put(barrel, at + Vector3.Transform(new Vector3(.65f, 0, 0), CreateRotationY(turn)), 0);
                        Put(crate, at + Vector3.Transform(new Vector3(-.7f, 0, 0), CreateRotationY(turn)), random.NextSingle());
                        Props += 2;
                        break;
                }
                Props++;
            }

            foreach (var (mesh, list) in parts)
            {
                int fullIndex = Array.IndexOf(full, mesh);
                var simple = fullIndex >= 0 ? shell[fullIndex] : mesh == tree ? treeFar : null;
                Add(block, mesh, [.. list], options.Lod ? simple : null, options.ShadowLod ? simple : null,
                    options.Lod && simple == null && mesh != church && mesh != stall);
                Triangles += (long)mesh.Indices.Length / 3 * list.Count;
            }
            if (options.Proxies && block.Houses > 0)
            {
                // Every house of the block as walls, gables and roof in one mesh: one draw for the whole block.
                var s = new Shapes();
                foreach (var (mesh, list) in parts)
                {
                    int i = Array.IndexOf(full, mesh);
                    if (i < 0) continue;
                    foreach (var instance in list) types[i].Add(s, instance.Model, Detail.Proxy);
                }
                block.Proxy = new Batch(s.Build(Matte), [new(Identity, Vector4.One)]) { Passes = RenderPass.Color };
            }
            Blocks.Add(block);
        }

        // Lamps on both kinds of street, every 14 m, alternating sides and clear of crossings.
        for (int line = 0; line <= n; line++)
        for (int axis = 0; axis < 2; axis++)
        for (float t = -Half + Street; t < Half - Street / 2; t += 14)
        {
            if (((t + Half) % Pitch) is < 4 or > Pitch - 4) continue;
            float across = -Half + line * Pitch + ((int)((t + Half) / 14) % 2 == 0 ? 2.2f : -2.2f);
            if (line == 0 && across < -Half || line == n && across > Half) across = -Half + line * Pitch - Sign(across + Half - line * Pitch) * 2.2f;
            var at = axis == 0 ? new Vector3(across, 0, t) : new Vector3(t, 0, across);
            float turn = axis == 0 ? (across > -Half + line * Pitch ? -PI / 2 : PI / 2) : (across > -Half + line * Pitch ? PI : 0);
            var place = CreateRotationY(turn) * CreateTranslation(at);
            lamps.Add(new(place, Vector4.One));
            var bulb = Vector3.Transform(new Vector3(0, 3.68f, .55f), place);
            glass.Add(new(CreateScale(.2f, .22f, .2f) * CreateTranslation(bulb), Vector4.One));
            lights.Add(LocalLight.Point(bulb, new Vector3(1, .7f, .4f) * 6, 9));
        }
        // The four lamps nearest the middle of the square cast shadows.
        lights.Sort((a, b) => (a.Intensity.X > 2 ? 0 : 1).CompareTo(b.Intensity.X > 2 ? 0 : 1) is var c && c != 0 ? c
            : a.Position.Length().CompareTo(b.Position.Length()));
        for (int i = 0; i < 4; i++) lights[i] = lights[i] with { Shadows = true };
        Lights = [.. lights.Take(LocalLight.Limit)];
        Props += lamps.Count;
        // Lamp posts are grouped by block like everything else.
        foreach (var group in lamps.GroupBy(l => Blocks.MinBy(b => Vector3.DistanceSquared(((b.Min + b.Max) / 2) with { Y = 0 }, l.Model.Translation))!))
        {
            Add(group.Key, post, [.. group], null, null, options.Lod);
            Triangles += (long)post.Indices.Length / 3 * group.Count();
        }
        Ground = new StaticGeometry([new Batch(new Mesh(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Material = Paving }, [.. paving])
            { Passes = RenderPass.Color }], clusterSize: 4);
        Glass = new StaticGeometry([new Batch(lantern, [.. glass]) { Passes = RenderPass.Color }], clusterSize: 16);
    }

    // One group of instances in a block. The camera may switch to the distant mesh. Shadows come from the
    // group, or from a batch submitted every frame, with the shadow mesh in the far cascades if there is one.
    void Add(Block block, Mesh mesh, Instance[] instances, Mesh? distant, Mesh? shadow, bool small)
    {
        const int near = 0b0011, far = 0b1100;
        int cascades = shadow == null ? Batch.AllCascades : near;
        var passes = Options.AllCasters ? RenderPass.Color : RenderPass.Both;
        block.Groups.Add((new LodGroup(new Batch(mesh, instances) { Passes = passes, ShadowCascades = cascades },
            distant, distant == null ? 0 : Options.LodDistance), small));
        if (Options.AllCasters)
        {
            Casters.Add(new Batch(mesh, instances) { Passes = RenderPass.Shadow, ShadowCascades = cascades });
            if (shadow != null) Casters.Add(new Batch(shadow, instances) { Passes = RenderPass.Shadow, ShadowCascades = far });
        }
        else if (shadow != null)
            block.Groups.Add((new LodGroup(new Batch(shadow, instances) { Passes = RenderPass.Shadow, ShadowCascades = far }), false));
    }

    static Mesh Make(Action<Shapes> build)
    {
        var s = new Shapes();
        build(s);
        return s.Build(Matte);
    }
}
