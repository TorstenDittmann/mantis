using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

/// <summary>Draws the town. Streets and houses are resident on the graphics card. Everyone and everything that moves is a few instanced draws.</summary>
internal sealed class View
{
    /// <summary>The names of the crowd's bodies, and how fast each walks when its clip plays at its own pace.</summary>
    private static readonly (string Name, float Pace)[] Bodies =
    [
        ("salaryman", 1.013f), ("manager", 1.095f), ("student", .962f), ("worker", 1.165f), ("neighbor", 1.122f),
        ("office", .913f), ("shopper", .947f), ("artist", .964f), ("aunt", .919f), ("friend", .855f),
    ];
    private const float Near = 12, Middle = 38, Far = 210;
    /// <summary>The equinox, when the sun goes down at the end of the streets that lead west.</summary>
    private static readonly DaySky Sky = new(new() { Latitude = 35.7f, DayOfYear = 84, MoonAge = 4, Adaptation = .8f, Ground = new(.12f, .115f, .11f) });

    private readonly Scene _scene = new();
    private readonly MaterialGlobals _globals;
    private readonly ResidentScene _town = new();
    private readonly Figure[] _figures;
    private readonly Figure _rider;
    private readonly Vehicle[] _vehicles;
    private readonly Batch[] _fixed;
    private readonly Prop _helmet;
    private readonly (Mesh Mesh, RenderPass Passes, Matrix4x4 Local, bool Fork, bool Front, bool Rear)[] _scooter;
    private readonly Mesh _lamp, _arrow;
    private readonly SurfaceShader _city;
    private readonly List<LocalLight> _lights = [];
    private float _shine = 1;
    private readonly LocalLight[] _shown = new LocalLight[72];
    private readonly List<Instance>[] _people = [.. Enumerable.Range(0, Life.Figures * 3).Select(_ => new List<Instance>())];
    private readonly List<Instance>[] _bodies, _wheels;
    /// <summary>What the last picture drew, for the comparison of densities.</summary>
    public (int People, int Vehicles, int Triangles) Drawn { get; private set; }

    public View()
    {
        var assets = Assets.Load(typeof(ProjectGame).Assembly);
        _globals = assets.CreateGlobals();
        _scene.Globals = _globals;
        var city = assets.Surface("city");
        _city = city;
        var people = assets.Surface("people");
        _figures = new Figure[Bodies.Length];
        void Load(int i) => _figures[i] = new(Bodies[i].Name, Bodies[i].Pace, i, people);
        // A browser has one thread.
        if (OperatingSystem.IsBrowser()) for (int i = 0; i < _figures.Length; i++) Load(i);
        else Parallel.For(0, _figures.Length, Load);
        _rider = new("rider", .94f, Bodies.Length, people, 90);
        _globals.SetTexture("bones", Figure.Joints([.. _figures, _rider]));
        var cars = assets.Surface("cars");
        _vehicles = [.. Life.Makes.Select(m => new Vehicle(m.Name, cars))];
        _bodies = [.. Enumerable.Range(0, _vehicles.Length * 2).Select(_ => new List<Instance>())];
        _wheels = [.. Enumerable.Range(0, _vehicles.Length * 2).Select(_ => new List<Instance>())];

        var ground = assets.Surface("ground").CreateMaterial(new PbrMaterial(Vector4.One, 0, .9f)).With("asphalt", Files.Jpeg("asphalt")).With("asphaltdetail", Files.Jpeg("asphalt-detail"))
            .With("paving", Files.Jpeg("paving")).With("pavingdetail", Files.Jpeg("paving-detail"));
        var (towers, lights) = Skyline.Create(assets.Surface("tower").CreateMaterial(new PbrMaterial(Vector4.One, 0, .8f)).With("facade", Files.Jpeg("towers")).With("night", Files.Jpeg("towers-night")), new(75, 12, -470));
        _globals.SetTexture("skyline", lights);
        Instance[] here = [new(Identity, Vector4.One)];
        const float shore = 3000;
        var water = new Mesh([new(new(-shore, -1.6f, Town.Quay + 40), Vector3.UnitY, Vector4.One, default), new(new(shore, -1.6f, Town.Quay + 40), Vector3.UnitY, Vector4.One, default),
            new(new(shore, -1.6f, -shore), Vector3.UnitY, Vector4.One, default), new(new(-shore, -1.6f, -shore), Vector3.UnitY, Vector4.One, default)], [0, 1, 2, 0, 2, 3])
        { Shading = assets.Surface("bay").CreateMaterial(new PbrMaterial(Vector4.One, 0, .1f)) };
        _fixed =
        [
            new(Ground.Streets().Mesh(ground), here) { Id = "streets", StaticTransforms = true }, new(Ground.Bridge().Mesh(ground), here) { Id = "bridge", StaticTransforms = true },
            new(towers, here) { Id = "skyline", Passes = RenderPass.Color, StaticTransforms = true }, new(water, here) { Id = "bay", Passes = RenderPass.Color, StaticTransforms = true },
        ];
        Furnish(city);

        _helmet = new("skate-helmet.1", city, new(.3f, 0, 0, 0));
        _scooter = Parked(city);
        _lamp = Disc();
        _arrow = Arrow();
        _scene.SunShadows = new() { Cascades = 3, Distance = 130, Resolution = 2048, Softness = .06f, CasterReach = 130, ContactLength = .25f };
        _scene.AmbientOcclusion = new(.7f, 1.15f) { HalfResolution = true };
        _scene.Reflections = new(1, 60, 24, .5f, .32f);
        _scene.Bloom = new(1.15f, .22f, .72f);
        _scene.Temporal = new(.9f) { ShareDepth = true };
        _scene.Grading = new(.0f, .01f, 1.13f, 1.02f);
        _scene.HierarchicalDepth = true;
    }

    // ---- The town

    private void Furnish(SurfaceShader city)
    {
        var random = new Random(5);
        void Place(Prop prop, Matrix4x4 at, Vector4 color, float from, float until, BatchBounds box)
        {
            foreach (var b in prop.At([new(at, color)]))
                if (b.Passes != RenderPass.Transparent) _town.Add(b, from, until, box);
                else if (from == 0) _panes.Add((b, box, until));
        }
        Raise(city, random);

        void Put(Prop prop, Matrix4x4 at, float until, Vector4? color = null) => Place(prop, at, color ?? Vector4.One, 0, until, prop.Box(at));

        // Kerbside furniture.
        var lamp = new Prop("city-street-lamp.1", city, new(.7f, 0, 3, 0));
        var rail = new Prop("pedestrian-guardrail-straight.1", city, new(1, 0, 0, 0));
        var tree = new Prop("ginkgo-tree.1", null);
        var treeFar = new Prop("ginkgo-tree.2", null);
        var bin = new Prop("city-litter-bin.2", city, new(1, 0, 0, 0));
        var planter = new Prop("concrete-planter.1", city, new(1, 0, 0, 0));
        Prop[] boxes = [new("utility_box_01", city, new(.8f, 0, 0, 0)), new("utility_box_02", city, new(.8f, 0, 0, 0))];
        var vending = new Prop("vending-machine-bank.1", city, new(.6f, .5f, 1.2f, 0));
        for (int x = Town.West; x <= Town.East; x++)
            for (int z = Town.North; z <= Town.South; z++)
                for (int d = 1; d <= 2; d++)
                {
                    if (!Town.HasRoad(x, z, d)) continue;
                    Vector3 way = Town.Way(d), start = Town.Junction(x, z);
                    foreach (int s in (int[])[-1, 1])
                    {
                        var side = Town.Way(d + 1) * s;
                        bool under = d == 2 && x == 1, busy = z == 0 && x is -1 or 0;
                        Vector3 At(float along, float inside) => start + way * along + side * (Town.Street / 2 + inside) + new Vector3(0, Town.KerbHeight, 0);
                        bool water = d == 1 && z == Town.North && s == -1;
                        if (water) for (float at = 12; at < 70; at += 2.05f) if (Abs(At(at, 0).X - Town.RampX) > 6) Put(rail, Face(Town.Way(d + 1)) * CreateTranslation(At(at, Town.Pavement - .3f)), 60);
                        for (int k = 0; k < 3; k++)
                        {
                            float at = 21 + k * 19;
                            if (Abs(At(at, 0).X - Town.RampX) < 6 && water || Vector3.Distance(At(at, .45f), Rider.Parked) < 5) continue;
                            Put(lamp, Face(-side) * CreateTranslation(At(at, .45f)), 170);
                            var head = At(at, -2.4f) + new Vector3(0, 8.7f, 0);
                            _lights.Add(LocalLight.Spot(head, new Vector3(1, .74f, .46f) * 420, 17, -Vector3.UnitY, .75f, 1.25f) with { Specular = .5f });
                        }
                        for (int k = 0; k < 6 && !under; k++)
                        {
                            float at = 25.5f + k * 6.3f;
                            if (d == 2 && k % 2 == 0 && !(x == 0 && s == 1 && z == -1 && k == 0))
                            {
                                var p = CreateScale(.8f + .2f * random.NextSingle()) * CreateRotationY(random.NextSingle() * 6) * CreateTranslation(At(at + 2, .85f));
                                var box = tree.Box(p);
                                Place(tree, p, Vector4.One, 0, 38, box);
                                Place(treeFar, p, Vector4.One, 38, 260, box);
                            }
                            else if (random.Next(4) == 0 && Vector3.Distance(At(at, .55f), Rider.Parked) > 4) Put(random.Next(4) switch { 0 => boxes[0], 1 => boxes[1], 2 => bin, _ => planter }, Face(-side) * CreateTranslation(At(at, .55f)), 60);
                        }
                        // Rails keep people off the road beside the crossings.
                        for (int k = 0; k < 6; k++)
                            foreach (float from in (float[])[18.4f, 49.4f])
                                if (!water && !(x == 0 && z == -1 && d == 2 && s == 1 && from > 40)) Put(rail, Face(Town.Way(d + 1)) * CreateTranslation(At(from + k * 2.02f - (d == 1 ? 0 : 2), .3f)), 50);
                        if (random.Next(3) == 0 && !water) Put(vending, Face(side * -1) * CreateTranslation(At(28 + random.Next(20), Town.Pavement - .5f)), 90);
                    }
                }

        // Covers of the drains and cables in the road.
        var cover = new Prop("water_manhole_cover", city, new(.4f, 0, 0, 0));
        foreach (int id in Town.Roads)
            for (int k = 0; k < 3; k++)
                Put(cover, CreateRotationY(random.NextSingle() * 6) * CreateTranslation(Town.Map.Lanes[id].At(6 + 50 * random.NextSingle()) + new Vector3(0, -cover.Max.Y + .012f, 0) + Vector3.UnitX * (random.NextSingle() - .5f)), 60);

        // High lamps over every junction.
        for (int x = Town.West; x <= Town.East; x++)
            for (int z = Town.North; z <= Town.South; z++)
                foreach (var (sx, sz) in ((int, int)[])[(-1, -1), (1, -1), (-1, 1), (1, 1)])
                {
                    if (x == 1) continue;
                    var corner = Town.Junction(x, z) + new Vector3(sx * 4.6f, 9.5f, sz * 4.6f);
                    _lights.Add(LocalLight.Spot(corner, new Vector3(1, .82f, .6f) * (x == 0 && z == 0 ? 520 : 330), 19, -Vector3.UnitY, .7f, 1.3f) with { Specular = .5f });
                }

        // Lanterns and signs over the shopping street.
        var lantern = new Prop("red-paper-lantern-string.1", city, new(.3f, .3f, 1.2f, 0));
        for (float z = 17; z < 66; z += 6.4f)
        {
            for (int k = 0; k < 3; k++)
                Put(lantern, CreateScale(1.02f, 1, 1) * CreateTranslation(-Town.ArcadeHalf + k * 3.73f, 5.4f + .3f * Sin(z), z), 80);
            _lights.Add(LocalLight.Point(new(0, 4.4f, z), new Vector3(1, .36f, .12f) * 16, 9) with { Specular = .4f });
        }
        foreach (int s in (int[])[-1, 1])
            foreach (var (from, to) in Town.Railings)
            {
                Vector3 mirror = new(s, 1, 1), a = from * mirror, along = to * mirror - a;
                int n = Math.Max(1, (int)Round(along.Length() / 2.02f));
                for (int k = 0; k < n; k++)
                    Put(rail, CreateScale(along.Length() / n / 2, 1, 1) * CreateRotationY(Atan2(-along.Z, along.X)) * CreateTranslation(a + along * ((k + .5f) / n)), 60);
            }

        // Signals. The arm reaches over the lanes from the right.
        var signal = new Prop("horizontal-traffic-signal.1", city, new(.8f, 0, 0, 0), n => n == "horizontal-traffic-signal", mirror: true);
        foreach (var (foot, way, _) in Town.VehicleSignals) Put(signal, Face(-way) * CreateTranslation(foot with { Y = Town.KerbHeight }), 200);
        var walk = new Prop("walk-signal.1", city, new(.8f, 0, 0, 0), n => n == "walk-signal");
        foreach (var (foot, way, _) in Town.WalkSignals) Put(walk, Face(-way) * CreateTranslation(foot + way * .5f + new Vector3(0, Town.KerbHeight, 0)), 120);

        // The expressway: finished spans over the town, whose piers stand clear of the junctions.
        var span = new Prop("elevated-expressway-straight.0", city, new(1, 0, 0, 0));
        const float step = Town.Pitch / 3;
        for (float z = 13.333f + 7 * step; z > Town.Quay - 14; z -= step)
            Put(span, CreateTranslation(-15, 0, 0) * CreateScale(step / 30, 1, 1) * CreateRotationY(PI / 2) * CreateTranslation(Town.Highway, 0, z), 2000);
        var tall = new Prop("highway-street-light.2", city, new(.6f, 0, 5, 0));
        for (float z = Town.Quay - 30; z > -1000; z -= 34)
        {
            Put(tall, CreateRotationY(PI / 2) * CreateTranslation(Town.Highway + 9, Town.Deck, z), 700);
            _lights.Add(LocalLight.Spot(new(Town.Highway + 7.7f, Town.Deck + 11.4f, z), new Vector3(1, .72f, .42f) * 2300, 30, new Vector3(-.35f, -1, 0), .8f, 1.3f) with { Specular = .5f });
        }
        for (float z = Town.RampFoot - 12; z > Town.RampTop; z -= 26)
        {
            float up = Town.RampHeight(z);
            Put(tall, CreateScale(.8f) * CreateRotationY(-PI / 2) * CreateTranslation(Town.RampX - 4.3f, up, z), 700);
            _lights.Add(LocalLight.Spot(new(Town.RampX - 3.2f, up + 9.1f, z), new Vector3(1, .72f, .42f) * 800, 24, new Vector3(.3f, -1, 0), .8f, 1.3f) with { Specular = .5f });
        }
        // Two lamps on the other side light the place to stop.
        foreach (float z in (float[])[Town.Lookout.Z + 24, Town.Lookout.Z - 16])
        {
            Put(tall, CreateRotationY(-PI / 2) * CreateTranslation(Town.RampX - 4.2f, Town.Deck, z), 700);
            _lights.Add(LocalLight.Spot(new(Town.RampX - 2.9f, Town.Deck + 11.4f, z), new Vector3(1, .72f, .42f) * 1800, 24, new Vector3(.25f, -1, 0), .8f, 1.3f) with { Specular = .5f });
        }
        Put(new Prop("lattice-tv-tower.1", city, new(.2f, 0, 1.5f, -1)), CreateTranslation(Skyline.Broadcast), 4000);
    }

    // ---- Houses

    private static readonly int[] Downtown = [Houses.Tenants, Houses.Office, Houses.Tenants, Houses.Flats, Houses.Brick, Houses.Glass, Houses.Tenants, Houses.Old],
        Shopping = [Houses.Tenants, Houses.Old, Houses.Tenants, Houses.Brick, Houses.Old, Houses.Tenants];

    private void Raise(SurfaceShader city, Random random)
    {
        var assets = Assets.Load(typeof(ProjectGame).Assembly);
        SurfaceShader wall = assets.Surface("wall"), plain = assets.Surface("plain");
        var materials = new Dictionary<string, ShaderMaterial>
        {
            ["glass"] = assets.Surface("glass").CreateMaterial(new PbrMaterial(Vector4.One, 0, .3f)).With("rooms", Files.Jpeg("rooms", 1)),
            ["signs"] = assets.Surface("signs").CreateMaterial(new PbrMaterial(Vector4.One, 0, .4f)).With("sheet", Files.Jpeg("signs")),
        };
        // Repeats in a metre, relief, metal and dirt.
        foreach (var (name, sheet) in new (string, Vector4)[]
        {
            ("tile-white", new(.787f, 1, 0, .75f)), ("tile-dark", new(.5f, 1, 0, .6f)), ("tile-red", new(.5f, 1.1f, 0, .7f)), ("granite", new(.556f, .8f, 0, .7f)), ("concrete", new(.5f, 1, 0, 1)),
            ("plaster", new(.5f, 1, 0, 1)), ("panel", new(.478f, 1, 0, .8f)), ("shutter", new(.5f, 1.2f, .3f, .9f)), ("corrugated", new(.37f, 1.2f, .5f, .8f)), ("bitumen", new(.05f, .8f, 0, .4f)),
        }) materials[name] = wall.CreateMaterial(new PbrMaterial(Vector4.One, 0, .8f)).With("picture", Files.Jpeg(name)).With("relief", Files.Jpeg(name + "-detail")).With("measure", sheet);
        // Metal, roughness, dirt and light.
        foreach (var (name, look) in new (string, Vector4)[] { ("steel", new(.35f, .42f, .7f, 0)), ("duct", new(.9f, .4f, .6f, 0)), ("cloth", new(0, .9f, .5f, 0)), ("coated", new(.2f, .34f, .3f, 0)), ("lamp", new(0, .5f, .1f, 4)), ("flood", new(0, .6f, .5f, .55f)) })
            materials[name] = plain.CreateMaterial(new PbrMaterial(Vector4.One, 0, .8f)).With("plain", look);
        var pieces = new Dictionary<string, Prop>();
        var bridge = new Kit(true);
        Crossing.Build(bridge);
        foreach (var (material, vertices, indices) in bridge.Meshes()) _town.Add(new(new Mesh(vertices, indices) { Shading = materials[material] }, [new(Identity, Vector4.One)]));

        for (int i = 0; i < Town.Buildings.Count; i++)
        {
            var b = Town.Buildings[i];
            float x0 = b.Min.X, x1 = b.Max.X, z0 = b.Min.Z, z1 = b.Max.Z;
            const float corner = 14.5f, deep = 13.8f;
            bool west = Abs(x1 + Town.ArcadeHalf) < .1f, east = Abs(x0 - Town.ArcadeHalf) < .1f;
            // Along the shopping street the fronts run through. Elsewhere those to the north and south do.
            if (west) Row(new(x1, 0, z1), -Vector3.UnitZ, z1 - z0, Vector3.UnitX, Shopping, true, true, corner);
            if (east) Row(new(x0, 0, z0), Vector3.UnitZ, z1 - z0, -Vector3.UnitX, Shopping, true, true, corner);
            float l = east ? x0 + corner : x0, r = west ? x1 - corner : x1;
            Row(new(l, 0, z1), Vector3.UnitX, r - l, Vector3.UnitZ, Downtown, !east, !west, deep, z1 < 0 && z1 > -20 ? x0 > 0 && x0 < 20 ? 0 : x1 < 0 && x1 > -20 ? 1 : -1 : -1);
            Row(new(r, 0, z0), -Vector3.UnitX, r - l, -Vector3.UnitZ, Downtown, !west, !east, deep);
            if (!west) Row(new(x1, 0, z1 - corner), -Vector3.UnitZ, z1 - z0 - 2 * corner, Vector3.UnitX, Downtown, false, false, deep);
            if (!east) Row(new(x0, 0, z0 + corner), Vector3.UnitZ, z1 - z0 - 2 * corner, -Vector3.UnitX, Downtown, false, false, deep);
            // High offices look over the roofs in the middle of the blocks.
            if (random.Next(5) < 3)
                Stand([(new House(random.Next(1 << 28), random.Next(2) == 0 ? Houses.Office : Houses.Glass, 21, 17, 13 + random.Next(8), true, true), CreateTranslation((x0 + x1) / 2 - 10.5f, 0, (z0 + z1) / 2 + 8.5f))]);
        }

        // Fill a street front from left to right with houses that share the remaining width.
        void Row(Vector3 from, Vector3 along, float length, Vector3 way, int[] kinds, bool first, bool last, float depth, int store = -1)
        {
            var row = new List<(int Style, float Width)>();
            float used = 0;
            for (int tries = 0; tries < 60; tries++)
            {
                bool big = row.Count == 0 && first && kinds == Downtown && random.Next(3) == 0;
                int style = big ? Houses.Store : kinds[random.Next(kinds.Length)];
                float width = style switch
                {
                    Houses.Office => 11 + 6 * random.NextSingle(), Houses.Flats => 9.5f + 6 * random.NextSingle(), Houses.Glass => 13 + 6 * random.NextSingle(), Houses.Store => 19 + 4 * random.NextSingle(),
                    Houses.Old => 6 + 2.5f * random.NextSingle(), Houses.Brick => 8 + 3 * random.NextSingle(), _ => 6.6f + 3.6f * random.NextSingle()
                };
                if (row.Count > 0 && row[^1].Style == style && style != Houses.Tenants || used + width > length + 1.5f) continue;
                row.Add((style, width));
                used += width;
            }
            // Two big stores with their screens look at the scramble.
            if (store >= 0)
            {
                int k = store == 0 ? 0 : row.Count - 1;
                used += 20 - row[k].Width;
                row[k] = (Houses.Store, 20);
            }
            float at = 0;
            var houses = new List<(House, Matrix4x4)>();
            for (int k = 0; k < row.Count; k++)
            {
                var (style, width) = row[k];
                width *= length / used;
                bool low = kinds == Shopping;
                int floors = style switch
                {
                    Houses.Office => 6 + random.Next(6), Houses.Flats => 5 + random.Next(6), Houses.Glass => 8 + random.Next(6), Houses.Store => 5, Houses.Old => 2 + random.Next(2), Houses.Brick => 4 + random.Next(2), _ => low ? 3 + random.Next(4) : 4 + random.Next(5)
                };
                houses.Add((new(random.Next(1 << 28), style, width, depth, floors, first && k == 0, last && k == row.Count - 1), Face(way) * CreateTranslation(from + along * at)));
                at += width;
            }
            Stand(houses);
        }

        void Stand(List<(House House, Matrix4x4 At)> houses)
        {
            Kit fine = new(true), coarse = new(false);
            foreach (var (house, at) in houses)
            {
                var place = at * CreateTranslation(0, Town.KerbHeight, 0);
                Houses.Build(fine, house, place);
                Houses.Build(coarse, house, place);
            }
            Vector3 min = new(float.PositiveInfinity), max = new(float.NegativeInfinity);
            foreach (var (_, vertices, _) in coarse.Meshes()) foreach (var v in vertices) (min, max) = (Vector3.Min(min, v.Position), Vector3.Max(max, v.Position));
            const float reach = 62;
            var box = new BatchBounds(min, max);
            foreach (var (material, vertices, indices) in fine.Meshes()) _town.Add(new(new Mesh(vertices, indices) { Shading = materials[material] }, [new(Identity, Vector4.One)]), 0, reach, box);
            foreach (var (material, vertices, indices) in coarse.Meshes()) _town.Add(new(new Mesh(vertices, indices) { Shading = materials[material] }, [new(Identity, Vector4.One)]), reach, float.PositiveInfinity, box);
            foreach (var group in fine.Pieces.GroupBy(p => p.Name))
            {
                if (!pieces.TryGetValue(group.Key, out var prop)) pieces[group.Key] = prop = new(group.Key, city, new(.7f, 0, 0, 0));
                foreach (var batch in prop.At([.. group.Select(p => new Instance(p.At, new(1, 1, 1, .3f)))])) _town.Add(batch, 0, 45, box);
            }
            foreach (var lamp in fine.Lamps) _lights.Add(LocalLight.Point(lamp.At, lamp.Color, lamp.Reach) with { Specular = .35f });
        }
    }

    /// <summary>Glass cannot stay on the graphics card with the rest. It is drawn while it is near.</summary>
    private readonly List<(Batch Batch, BatchBounds Box, float Until)> _panes = [];

    /// <summary>Turn a model whose front is +Z to face a direction.</summary>
    private static Matrix4x4 Face(Vector3 way) => CreateRotationY(Atan2(way.X, way.Z));

    private static (Mesh, RenderPass, Matrix4x4, bool, bool, bool)[] Parked(SurfaceShader city)
    {
        var scene = Files.Scene("scooter");
        var parts = new List<(Mesh, RenderPass, Matrix4x4, bool, bool, bool)>();
        bool Under(int node, string name)
        {
            for (; node >= 0; node = scene.Nodes[node].Parent) if (scene.Nodes[node].Name == name) return true;
            return false;
        }
        foreach (var p in scene.Primitives)
        {
            if (Under(p.NodeIndex, "kickstand")) continue;
            var mesh = new Mesh(p.Mesh.Vertices, p.Mesh.Indices)
            {
                Shading = city.CreateMaterial(p.Mesh.Material ?? new PbrMaterial(Vector4.One, 0, .5f)).With("grime", new Vector4(0, 1, p.MaterialName is "lamp" ? 9 : 2, 0)), Maps = p.Mesh.Maps, Uv1 = p.Mesh.Uv1
            };
            parts.Add((mesh, RenderPass.Both, scene.Nodes[p.NodeIndex].World, Under(p.NodeIndex, "fork"), Under(p.NodeIndex, "wheel_F"), Under(p.NodeIndex, "wheel_R")));
        }
        return [.. parts];
    }

    private static Mesh Disc()
    {
        var vertices = new List<Vertex> { new(default, Vector3.UnitZ, Vector4.One, default) };
        var indices = new List<uint>();
        for (int i = 0; i <= 20; i++) vertices.Add(new(new(Cos(i * Tau / 20) * .5f, Sin(i * Tau / 20) * .5f, 0), Vector3.UnitZ, Vector4.One, default));
        for (uint i = 1; i <= 20; i++) indices.AddRange([0, i, i + 1]);
        return new([.. vertices], [.. indices]);
    }
    private readonly Dictionary<Vector3, Mesh> _glows = [];
    private Mesh Glow(Vector3 color) => _glows.TryGetValue(color, out var mesh) ? mesh : _glows[color] = new(_lamp.Vertices, _lamp.Indices)
    {
        Shading = _city.CreateMaterial(new PbrMaterial(new(.05f, .05f, .05f, 1), 0, .5f, color)).With("grime", new Vector4(0, 1, 1, 0))
    };

    // ---- Every picture

    public Scene Draw(ProjectGame game, CameraPose camera, int shot, float aspect, float blend, double? at = null)
    {
        double hour = at ?? game.Hour;
        var sky = Sky.At(hour);
        float seconds = MathF.Max(0, game.Tick - 1 + blend) / 60, dusk = Math.Clamp((float)(hour - 17.55) / .85f, 0, 1);
        _scene.Batches.Clear();
        _scene.ViewProjection = camera.ViewProjection(aspect, .1f, 4200);
        _scene.CameraShot = shot;
        _scene.Lighting = new(Lighting.DirectionalShadow(camera.Eye, sky.LightDirection, 60), new(camera.Eye, seconds), new(sky.LightDirection, 1), default, default);
        _scene.Atmosphere = new() { Density = .0028f, Height = 0, Falloff = .012f, Anisotropy = .72f, Distance = 420, SunIntensity = .4f, LocalLights = .25f, HalfResolution = true };
        float stops = .22f + .45f * dusk;
        sky.Apply(_scene, stops);
        // Lamps are given as bright as they should look. The eye gets used to the dark, so they shine less in it.
        _shine = Pow(2, -sky.Exposure - stops);
        _globals["dusk"] = new(dusk, .9f * dusk, 0, _shine);
        Light(camera, dusk);
        _scene.Batches.AddRange(_fixed);
        _town.AppendTo(_scene);
        var planes = Planes(_scene.ViewProjection);
        var sun = sky.LightDirection;
        foreach (var list in _people) list.Clear();
        foreach (var list in _bodies) list.Clear();
        foreach (var list in _wheels) list.Clear();
        Cars(game, camera, planes, sun, dusk, blend);
        People(game, camera, planes, sun, blend);
        Player(game, dusk, blend);
        Signals(game, camera);
        Guide(game, seconds);
        int triangles = 0, crowd = 0, traffic = 0;
        for (int i = 0; i < _people.Length; i++)
        {
            if (_people[i].Count == 0) continue;
            var mesh = _figures[i / 3].Levels[i % 3];
            crowd += _people[i].Count;
            triangles += mesh.Indices.Length / 3 * _people[i].Count;
            // Far away a shadow is a smudge that nobody misses.
            Instance[] group = [.. _people[i]];
            _scene.Batches.Add(new(mesh, group) { Passes = i % 3 == 1 ? RenderPass.Both : RenderPass.Color, Id = "crowd" });
            // Nobody sees the buttons of a coat in its shadow, so those nearby cast that of the second level.
            if (i % 3 == 0) _scene.Batches.Add(new(_figures[i / 3].Levels[1], group) { Passes = RenderPass.Shadow, Id = "crowd" });
        }
        for (int i = 0; i < _bodies.Length; i++)
        {
            if (_bodies[i].Count == 0) continue;
            var vehicle = _vehicles[i / 2];
            traffic += _bodies[i].Count;
            triangles += vehicle.Body[i % 2].Indices.Length / 3 * _bodies[i].Count + vehicle.Wheel[i % 2].Indices.Length / 3 * _wheels[i].Count;
            _scene.Batches.Add(new(vehicle.Body[i % 2], [.. _bodies[i]]) { Id = "traffic" });
            _scene.Batches.Add(new(vehicle.Wheel[i % 2], [.. _wheels[i]]) { Id = "traffic" });
        }
        Drawn = (crowd, traffic, triangles);
        foreach (var (pane, box, until) in _panes)
        {
            var middle = (box.Min + box.Max) / 2;
            if (Vector3.Distance(middle, camera.Eye) < until && Seen(planes, middle, Vector3.Distance(box.Min, box.Max) / 2, sun, 0)) _scene.Batches.Add(pane);
        }
        return _scene;
    }

    // The nearest street lamps, as many as fit. They come on one by one with the dusk.
    private void Light(CameraPose camera, float dusk)
    {
        if (dusk <= .02f)
        {
            _scene.LocalLights = [];
            return;
        }
        var ahead = Vector3.Normalize(camera.Target - camera.Eye);
        int n = 0;
        foreach (var light in _lights.OrderBy(l => Vector3.DistanceSquared(l.Position, camera.Eye + ahead * 30)).Take(_shown.Length))
        {
            float when = Abs(light.Position.X * .37f + light.Position.Z * .71f) % 1 * .45f;
            _shown[n++] = light with { Intensity = light.Intensity * Math.Clamp((dusk - when) * 5, 0, 1) * _shine };
        }
        _scene.LocalLights = _shown;
    }

    private static Plane[] Planes(Matrix4x4 m)
    {
        Plane Side(float sign, int c) => Plane.Normalize(new(m.M14 + sign * m[0, c], m.M24 + sign * m[1, c], m.M34 + sign * m[2, c], m.M44 + sign * m[3, c]));
        return [Side(1, 0), Side(-1, 0), Side(1, 1), Side(-1, 1)];
    }

    /// <summary>Whether something is in the picture, or near enough that its long shadow may be.</summary>
    private static bool Seen(Plane[] planes, Vector3 at, float radius, Vector3 sun, float shadow)
    {
        bool Inside(Vector3 p, float r)
        {
            foreach (var plane in planes) if (Plane.DotCoordinate(plane, p) < -r) return false;
            return true;
        }
        if (Inside(at, radius)) return true;
        if (shadow <= 0) return false;
        for (int k = 1; k <= 3; k++) if (Inside(at - sun * (shadow * k / 3), radius + shadow / 6)) return true;
        return false;
    }

    private void People(ProjectGame game, CameraPose camera, Plane[] planes, Vector3 sun, float blend)
    {
        var life = game.Life;
        for (int i = 0; i < life.People.Length; i++)
        {
            var at = life.Person(i, blend);
            float away = Vector3.Distance(at.Position, camera.Eye);
            if (away > Far || away < 6 && Film.Hides(at.Position, camera, game.Rider.Now.Position) || !Seen(planes, at.Position + new Vector3(0, .9f, 0), 1.2f, sun, away < Middle ? 7 : 0)) continue;
            ref readonly var looks = ref life.People[i];
            var figure = _figures[looks.Figure];
            float turns = at.Stride / (figure.Stride * looks.Height);
            var walk = figure.Clips[looks.Phone ? "walkphone" : "walk"];
            var rest = figure.Clips[looks.Phone ? "idlephone" : looks.Talks ? "talk" : "idle"];
            int first = rest.Row((at.Rest + looks.Seed) / rest.Seconds), second = walk.Row(turns);
            // One pose is enough unless the person is just starting or stopping.
            float share = at.Walk < .02f ? 0 : at.Walk > .98f ? 1 : at.Walk;
            if (share == 1) (first, share) = (second, 0);
            var place = CreateScale(looks.Height) * CreateRotationY(at.Heading) * CreateTranslation(at.Position);
            _people[looks.Figure * 3 + (away < Near ? 0 : away < Middle ? 1 : 2)].Add(new(place, new(first + 1024 * second, share, looks.Seed, (looks.Phone ? 1 : 0) + (looks.Bag ? 2 : 0))));
        }
    }

    private void Cars(ProjectGame game, CameraPose camera, Plane[] planes, Vector3 sun, float dusk, float blend)
    {
        var life = game.Life;
        for (int i = 0; i < life.Cars.Length; i++)
        {
            var car = life.Car(i, blend);
            var (make, paint, rider) = life.Cars[i];
            var kind = Life.Makes[make];
            float away = Vector3.Distance(car.Position, camera.Eye);
            if (away > 900 || !Seen(planes, car.Position + Vector3.UnitY, kind.Driver.Length * .6f, sun, away < 90 ? 10 : 0)) continue;
            // Lamps come on early in the evening, not all at once.
            int lamps = car.Lamps | (dusk > .04f + i % 7 * .03f ? 8 : 0);
            var color = new Vector4(kind.Paints[paint], lamps);
            var vehicle = _vehicles[make];
            int level = away < 26 ? 0 : 1;
            var way = car.Forward;
            var place = CreateRotationX(-Asin(Math.Clamp(way.Y, -1, 1))) * CreateRotationY(Atan2(way.X, way.Z)) * CreateTranslation(car.Position);
            _bodies[make * 2 + level].Add(new(place, color));
            float turn = car.Rolled / kind.Wheel % Tau;
            for (int w = 0; w < vehicle.Wheels.Length; w++)
            {
                bool right = vehicle.Wheels[w].M11 < 0;
                _wheels[make * 2 + level].Add(new(CreateRotationX(right ? -turn : turn) * vehicle.Wheels[w] * place, color));
            }
            if (!kind.Scooter || away > Far) continue;
            var figure = rider % Life.Figures;
            int row = _figures[figure].Clips["ride"].First;
            _people[figure * 3 + (away < Near ? 0 : away < Middle ? 1 : 2)].Add(new(place, new(row, 0, rider, 2)));
            _scene.Batches.AddRange(_helmet.At([new(Helmet(_figures[figure], row) * place, new(.5f, .5f, .5f, 0))]));
        }
    }

    // The shell sits on the crown of the head.
    private static Matrix4x4 Helmet(Figure figure, int row) => CreateScale(1.08f) * CreateTranslation(0, .02f, .02f) * figure.Head(row);

    private void Player(ProjectGame game, float dusk, float blend)
    {
        var now = game.Rider.At(blend);
        bool riding = game.Rider.Mounted;
        var bike = riding ? now : new Pose(Rider.Parked, 0, 0, 0, 0, 0, 0, 0, 0);
        // The model's front is +Z and heading 0 looks to -Z.
        var place = CreateRotationZ(bike.Lean) * CreateRotationX(-bike.Pitch) * CreateRotationY(PI - bike.Heading) * CreateTranslation(bike.Position);
        var fork = new Vector3(0, .86f, .318f);
        var axis = Vector3.Normalize(new(0, 1, -.48f));
        foreach (var (mesh, passes, local, onFork, front, rear) in _scooter)
        {
            var m = local;
            float turn = bike.Rolled / .236f % Tau;
            if (front || rear)
            {
                var hub = front ? new Vector3(0, .236f, .62f) : new Vector3(0, .236f, -.636f);
                m *= CreateTranslation(-hub) * CreateRotationX(turn) * CreateTranslation(hub);
            }
            if (onFork) m *= CreateTranslation(-fork) * CreateFromAxisAngle(axis, -bike.Steer) * CreateTranslation(fork);
            _scene.Batches.Add(new(mesh, [new(m * place, Vector4.One)]) { Passes = passes, Id = "scooter" });
        }
        if (dusk > .02f && riding)
        {
            var ahead = now.Forward;
            _scene.LocalLights = [.. _scene.LocalLights.Take(_shown.Length - 1), LocalLight.Spot(bike.Position + ahead * .7f + new Vector3(0, .85f, 0), new Vector3(1, .92f, .78f) * 90 * dusk * _shine, 24, ahead + new Vector3(0, -.16f, 0), .2f, .5f)];
        }

        var c = _rider.Clips;
        int first, second = 0;
        float share = 0;
        Matrix4x4 stand;
        if (riding)
        {
            // Swing onto the seat.
            float t = now.Seat * now.Seat * (3 - 2 * now.Seat);
            (first, second, share) = (c["idle"].Row(game.Tick / 60f / c["idle"].Seconds), c["ride"].First, t);
            stand = CreateTranslation(-.55f * (1 - t), .25f * Sin(t * PI), -.35f * (1 - t)) * place;
        }
        else
        {
            float walk = Math.Clamp(now.Speed / .8f, 0, 1), run = Math.Clamp((now.Speed - 1.9f) / 1.2f, 0, 1), turns = now.Stride / float.Lerp(_rider.Stride, 3.1f, run);
            if (walk < 1) (first, second, share) = (c["idle"].Row(game.Tick / 60f / c["idle"].Seconds), c["walk"].Row(turns), walk);
            else (first, second, share) = (c["walk"].Row(turns), c["run"].Row(turns), run);
            stand = CreateRotationY(PI - now.Heading) * CreateTranslation(now.Position);
        }
        _scene.Batches.Add(new(_rider.Levels[0], [new(stand, new(first + 1024 * second, share, 0, 2))]) { Id = "rider" });
        if (riding) foreach (var b in _helmet.At([new(Helmet(_rider, now.Seat > .5f ? second : first) * stand, new(1.1f, .75f, .2f, 0))])) _scene.Batches.Add(b);
    }

    // Someone who plays sees where the way goes on: the scooter, the ramp and the place with the view.
    private void Guide(ProjectGame game, float seconds)
    {
        if (game.Alone || game.Rider.Done) return;
        var at = !game.Rider.Mounted ? Rider.Parked + new Vector3(0, 1.75f, 0) : game.Rider.Now.Position.Y < 5 ? new(Town.RampX, 4, Town.RampFoot - 2) : Town.Lookout + new Vector3(0, 3, 0);
        float size = Math.Clamp(Vector3.Distance(at, _scene.Lighting!.Value.EyeTime.AsVector3()) * .06f, .35f, 5);
        _scene.Batches.Add(new(_arrow, [new(CreateScale(size) * CreateRotationY(seconds * 2) * CreateTranslation(at + new Vector3(0, size * (.25f + .15f * Sin(seconds * 4)), 0)), Vector4.One)]) { Passes = RenderPass.Color });
    }

    private Mesh Arrow()
    {
        Vector3[] p = [default, new(.3f, .6f, .3f), new(-.3f, .6f, .3f), new(-.3f, .6f, -.3f), new(.3f, .6f, -.3f)];
        var vertices = new List<Vertex>();
        foreach (var (a, b, c) in ((int, int, int)[])[(0, 2, 1), (0, 3, 2), (0, 4, 3), (0, 1, 4), (1, 2, 3), (1, 3, 4)])
            foreach (int i in (int[])[a, b, c]) vertices.Add(new(p[i], Vector3.Normalize(Vector3.Cross(p[b] - p[a], p[c] - p[a])), Vector4.One, default));
        return new([.. vertices], [.. Enumerable.Range(0, vertices.Count).Select(i => (uint)i)])
        {
            Shading = _city.CreateMaterial(new PbrMaterial(new(.05f, .05f, .05f, 1), 0, .5f, new(1.6f, .75f, .1f))).With("grime", new Vector4(0, 1, 1, 0))
        };
    }

    private void Signals(ProjectGame game, CameraPose camera)
    {
        int tick = game.Life.Traffic.Tick;
        List<Instance> red = [], amber = [], green = [];
        foreach (var (foot, way, signal) in Town.VehicleSignals)
        {
            if (Vector3.DistanceSquared(foot, camera.Eye) > 40000) continue;
            var light = signal.At(tick);
            float x = light == SignalLight.Red ? 4.37f : light == SignalLight.Amber ? 3.95f : 3.53f;
            (light == SignalLight.Red ? red : light == SignalLight.Amber ? amber : green).Add(new(CreateScale(.31f) * CreateTranslation(-x, 5.2f, .285f) * Face(-way) * CreateTranslation(foot with { Y = Town.KerbHeight }), Vector4.One));
        }
        foreach (var (foot, way, signal) in Town.WalkSignals)
        {
            if (Vector3.DistanceSquared(foot, camera.Eye) > 14400) continue;
            bool go = signal.At(tick) == SignalLight.Green || signal.At(tick) == SignalLight.Amber && tick / 20 % 2 == 0;
            (go ? green : red).Add(new(CreateScale(.24f) * CreateTranslation(0, go ? 2.35f : 2.75f, .35f) * Face(-way) * CreateTranslation(foot + way * .5f + new Vector3(0, Town.KerbHeight, 0)), Vector4.One));
        }
        Add(red, new(2.6f, .04f, .02f));
        Add(amber, new(4.6f, 1.9f, .06f));
        Add(green, new(.1f, 3.6f, 1.7f));
        void Add(List<Instance> lamps, Vector3 color)
        {
            if (lamps.Count > 0) _scene.Batches.Add(new(Glow(color), [.. lamps]) { Passes = RenderPass.Color });
        }
    }
}
