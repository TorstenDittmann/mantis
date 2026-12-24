using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

/// <summary>Draws a castle from what the generators return, and everyone who walks in it.</summary>
internal sealed class View
{
    private static readonly Vector4 White = Vector4.One, Dark = new(.045f, .03f, .02f, 1), Iron = new(.05f, .052f, .06f, 1), Beam = new(.13f, .075f, .04f, 1), Oak = new(.27f, .16f, .085f, 1),
        Gold = new(1, .68f, .2f, 1), Pane = new(1, .6f, .22f, 1);
    /// <summary>The metal of each key and the paint of its doors.</summary>
    public static readonly Vector4[] KeyColors = [new(1, .55f, .06f, 1), new(.06f, .28f, 1, 1), new(.95f, .1f, .06f, 1)];
    private static readonly Vector4[] Coats = [new(.32f, .13f, .09f, 1), new(.16f, .22f, .12f, 1), new(.35f, .27f, .15f, 1), new(.13f, .17f, .27f, 1), new(.4f, .35f, .28f, 1), new(.24f, .14f, .22f, 1)];
    private static readonly Vector4[] Skins = [new(.72f, .5f, .38f, 1), new(.5f, .31f, .21f, 1), new(.27f, .16f, .1f, 1), new(.8f, .6f, .47f, 1)];
    private static readonly Vector4[] Hair = [new(.05f, .04f, .035f, 1), new(.18f, .1f, .05f, 1), new(.45f, .32f, .15f, 1), new(.4f, .39f, .38f, 1)];

    // ---- Everything that stands still: a mesh and its instances, which rise with the castle.

    /// <summary>Low and High are heights. A part of the keep disappears above the cut. Boxes and towers are cut through.</summary>
    private readonly record struct Part(Matrix4x4 At, Vector4 Color, float Delay, float Low, float High, bool Keep, bool Box);

    private sealed class Stock(Mesh mesh, RenderPass passes = RenderPass.Both)
    {
        public readonly Mesh Mesh = mesh;
        public readonly RenderPass Passes = passes;
        public readonly List<Part> Parts = [];
        public DynamicInstances? Instances;
        public Batch? Batch;
        public bool HasKeep;
    }

    private readonly List<Stock> _stocks = [];
    private readonly Stock _stone, _tower, _planks, _tiles, _spire, _plaster, _plain, _dirt, _cobbles, _gable, _crown, _pine, _glow, _cone, _barrel, _banner;
    private readonly Mesh _land;
    private readonly List<Batch> _moving = [];
    private readonly DaySky _sky = new(new DaySkySettings { Latitude = 50, DayOfYear = 190, North = 1.1f });
    private readonly Interface _interface = new();
    private readonly List<LocalLight> _lights = [];
    private Castle? _castle;
    private float _drawnCut = float.NaN;
    private bool _settled;
    private Vector4 _cloth;

    // ---- Everything that moves.

    private const int People = ProjectGame.Villagers + 1;
    private readonly DynamicInstances _coats = new(People), _heads = new(People), _hair = new(People), _limbs = new(People * 4), _knight = new(8), _steel = new(1), _keys = new(3 * 4), _doors = new(24), _crownParts = new(9), _flames = new(16);

    public View()
    {
        var assets = Assets.Load(typeof(ProjectGame).Assembly);
        var cube = Geometry.Cube;
        Mesh Block(string surface) => new(cube.Vertices, cube.Indices) { Shading = Paint(surface) };
        Mesh Shaped(Solid solid, string surface) => new(solid.Mesh.Vertices, solid.Mesh.Indices) { Shading = Paint(surface) };
        ShaderMaterial Paint(string surface) => assets.Surface(surface).CreateMaterial(new PbrMaterial(White, 0, .9f));
        Mesh Plain(PbrMaterial material) => new(cube.Vertices, cube.Indices) { Material = material };
        Stock New(Mesh mesh, RenderPass passes = RenderPass.Both)
        {
            var stock = new Stock(mesh, passes);
            _stocks.Add(stock);
            return stock;
        }

        var matte = new PbrMaterial(White, 0, .85f);
        _stone = New(Block("masonry"));
        _planks = New(Block("planks"));
        _tiles = New(Block("tiles"));
        _plaster = New(Block("plaster"));
        _dirt = New(Block("dirt"), RenderPass.Color);
        _cobbles = New(Block("cobbles"), RenderPass.Color);
        _plain = New(Plain(matte));
        _banner = New(Plain(matte with { Translucency = new(.5f) }));
        _glow = New(Plain(new PbrMaterial(White, 0, .4f, new(1.15f, .5f, .13f))), RenderPass.Color);
        // Radius 1 and height 1 from the ground up.
        _tower = New(Shaped(Solid.Turned([new(0, 0), new(1, 0), new(1, 1), new(0, 1)], 28), "tower"));
        _spire = New(Shaped(Solid.Turned([new(0, 0), new(1.16f, 0), new(1.12f, .05f), new(.5f, .52f), new(0, 1)], 28), "spire"));
        _gable = New(Shaped(Solid.Extrude(Outline.Polygon([new(-1, 0), new(1, 0), new(0, 1)]), 1), "plaster"));
        var leaves = matte with { Roughness = .95f };
        _crown = New(Merge(Solid.Turned([new(0, 0), new(.55f, .08f), new(.95f, .42f), new(1, .72f), new(.72f, 1.18f), new(.3f, 1.4f), new(0, 1.44f)], 10, 60).Mesh, leaves,
            [CreateScale(.72f, .8f, .72f) * CreateTranslation(0, .32f, 0), CreateScale(.55f, .56f, .55f) * CreateTranslation(.45f, .1f, .2f), CreateScale(.58f, .6f, .58f) * CreateTranslation(-.3f, .02f, .42f), CreateScale(.52f, .54f, .52f) * CreateTranslation(-.22f, .16f, -.46f), CreateScale(.44f, .46f, .44f) * CreateTranslation(.36f, .5f, -.3f)]));
        _pine = New(Merge(Solid.Turned([new(0, .12f), new(1, 0), new(.42f, .5f), new(0, 1)], 9, 25).Mesh, leaves,
            [CreateScale(1, .52f, 1), CreateScale(.8f, .48f, .8f) * CreateRotationY(.4f) * CreateTranslation(0, .3f, 0), CreateScale(.58f, .44f, .58f) * CreateRotationY(.9f) * CreateTranslation(0, .58f, 0), CreateScale(.36f, .42f, .36f) * CreateTranslation(0, .84f, 0)]));
        _cone = New(Solid.Cone(.5f, 1, 12).With(matte));
        _barrel = New(Solid.Turned([new(0, 0), new(.24f, 0), new(.31f, .35f), new(.31f, .5f), new(.24f, .85f), new(0, .85f)], 14).With(matte));
        _land = Land(Paint("grass"));

        // A coat wider than deep, a head and hair that covers its top and back.
        Add(_coats, Solid.Turned([new(0, .34f), new(.27f, .34f), new(.2f, .95f), new(.225f, 1.32f), new(.16f, 1.45f), new(.06f, 1.49f), new(.055f, 1.54f)], 12, 0).With(matte));
        Add(_heads, Solid.Turned([new(0, 1.48f), new(.07f, 1.5f), new(.1f, 1.59f), new(.095f, 1.68f), new(0, 1.74f)], 12, 0).With(matte));
        Add(_hair, Solid.Turned([new(.108f, 1.6f), new(.112f, 1.68f), new(.075f, 1.755f), new(0, 1.77f)], 12, 0).With(matte));
        Add(_limbs, Plain(matte));
        Add(_knight, Plain(matte with { Roughness = .6f }));
        var steel = new PbrMaterial(new(.62f, .64f, .68f, 1), .9f, .34f);
        Add(_steel, Solid.Turned([new(0, .62f), new(.23f, .62f), new(.2f, .95f), new(.25f, 1.3f), new(.17f, 1.45f), new(.09f, 1.48f), new(.12f, 1.52f), new(.135f, 1.62f), new(.125f, 1.72f), new(.07f, 1.8f), new(0, 1.82f)], 16, 30).With(steel));
        Add(_keys, Plain(new(White, .3f, .35f)));
        Add(_doors, Block("planks"));
        Add(_flames, Solid.Cone(.5f, 1, 7).With(new(new(.1f, .03f, .01f, 1), 0, 1, new(2.6f, .85f, .14f))));
        Add(_crownParts, Plain(new(Gold, .95f, .25f, new(.12f, .07f, .01f))));

        void Add(DynamicInstances instances, Mesh mesh) => _moving.Add(instances.Bind(mesh));
    }

    private static Matrix4x4 Size(Vector3 size, Vector3 center) => CreateScale(size) * CreateTranslation(center);
    private static Mesh Merge(Mesh mesh, PbrMaterial material, Matrix4x4[] places) => new(
        [.. places.SelectMany(at => mesh.Vertices.Select(v => v with { Position = Vector3.Transform(v.Position, at), Normal = Vector3.Normalize(Vector3.TransformNormal(v.Normal, at)) }))],
        [.. places.SelectMany((_, i) => mesh.Indices.Select(k => k + (uint)(i * mesh.Vertices.Length)))]) { Material = material };
    private static float Hash(float x, float z) => Abs(Sin(x * 12.9898f + z * 78.233f) * 43758.547f) % 1;

    // ---- One castle.

    private void Build(Castle castle)
    {
        _castle = castle;
        foreach (var stock in _stocks) stock.Parts.Clear();
        var random = new SeededRandom(castle.Seed, 9);
        // Each castle has its own stone, roofs and colors.
        Vector4 stone = random.Pick<Vector4>([new(.43f, .4f, .36f, 1), new(.5f, .43f, .33f, 1), new(.36f, .37f, .39f, 1), new(.48f, .38f, .32f, 1)]);
        Vector4 roof = random.Pick<Vector4>([new(.15f, .2f, .3f, 1), new(.4f, .13f, .08f, 1), new(.12f, .24f, .22f, 1), new(.26f, .15f, .24f, 1)]);
        Vector4 cloth = random.Pick<Vector4>([new(.45f, .025f, .025f, 1), new(.03f, .08f, .34f, 1), new(.55f, .3f, .015f, 1), new(.02f, .2f, .08f, 1), new(.17f, .02f, .2f, 1)]);
        _cloth = cloth;
        Curtain(castle, stone, roof, cloth);
        Keep(castle, stone, roof, cloth);
        Village(castle, stone, cloth, random);
        Trees(castle);

        foreach (var stock in _stocks)
        {
            stock.Instances = stock.Parts.Count == 0 ? null : new(stock.Parts.Count);
            stock.HasKeep = stock.Parts.Any(p => p.Keep);
            stock.Batch = stock.Instances?.Bind(stock.Mesh, stock.Passes);
        }
        _settled = false;
        _drawnCut = float.NaN;
    }

    // Parts rise from the gate outwards.
    private float Delay(Vector3 at)
    {
        float away = Vector2.Distance(new(at.X, at.Z), new(_castle!.Gate.X, _castle.Gate.Z));
        return away * 1.35f + 14 * Hash(Round(at.X / 3), Round(at.Z / 3));
    }

    private void Box(Stock stock, Vector3 min, Vector3 max, Vector4 color, bool keep = false, float? delay = null) =>
        stock.Parts.Add(new(Size(max - min, (min + max) / 2), color, delay ?? Delay((min + max) / 2), min.Y, max.Y, keep, true));

    private void Place(Stock stock, Matrix4x4 at, Vector4 color, float low, float high, bool keep = false, float? delay = null) =>
        stock.Parts.Add(new(at, color, delay ?? Delay(at.Translation), low, high, keep, false));

    /// <summary>A tower from the ground with a roof or with battlements.</summary>
    private void Tower(Vector3 foot, float radius, float height, Vector4 stone, Vector4 roof, Vector4 cloth, bool pointed)
    {
        float delay = Delay(foot);
        void Ring(float r, float from, float to, float tone = 1) =>
            Place(_tower, CreateScale(r, to - from, r) * CreateTranslation(foot + new Vector3(0, from, 0)), stone * new Vector4(tone, tone, tone, 1), from, to, delay: delay);
        Ring(radius * 1.12f, 0, .7f, .9f);
        Ring(radius, 0, height);
        Ring(radius * 1.16f, height, height + .8f, 1.05f);
        for (int i = 0; i < 5; i++)
        {
            float turn = Tau * i / 5 + .3f;
            Place(_plain, CreateScale(.24f, .95f, .1f) * CreateTranslation(0, height - 1.1f, radius) * CreateRotationY(turn) * CreateTranslation(foot), Dark, height - 1.6f, height - .6f, delay: delay);
        }
        float top = height + .8f;
        if (pointed)
        {
            float tall = radius * 2.1f;
            Place(_spire, CreateScale(radius * 1.12f, tall, radius * 1.12f) * CreateTranslation(foot + new Vector3(0, top, 0)), roof, top, top + tall, delay: delay);
            Place(_plain, Size(new(.07f, 1.7f, .07f), foot + new Vector3(0, top + tall + .5f, 0)), Iron, top, top + tall + 2, delay: delay);
            Place(_banner, Size(new(1.15f, .6f, .03f), new(.6f, 0, 0)) * CreateRotationY(-.5f + .3f * Hash(foot.X, foot.Z)) * CreateTranslation(foot + new Vector3(0, top + tall + 1, 0)), cloth, top, top + tall + 2, delay: delay);
            return;
        }
        for (int i = 0; i < 8; i++)
            Place(_stone, CreateScale(.75f, .7f, .35f) * CreateTranslation(0, top + .3f, radius * 1.02f) * CreateRotationY(Tau * i / 8) * CreateTranslation(foot), stone, top, top + .7f, delay: delay);
    }

    private void Curtain(Castle castle, Vector4 stone, Vector4 roof, Vector4 cloth)
    {
        var ground = new Vector4(.3f, .24f, .16f, 1);
        foreach (var p in castle.Walls.Pieces)
        {
            if (p.Piece.Name == "field") continue;
            var c = castle.PieceAt(p);
            // The yard covers the quarters of a cell on the inside of its wall.
            for (int i = 0; i < 4; i++)
            {
                var q = new Vector3(i % 2 * 3 - 1.5f, 0, i / 2 * 3 - 1.5f);
                bool inside = p.Piece.Name switch { "yard" => true, "corner" => q.X < 0 && q.Z > 0, "notch" => !(q.X > 0 && q.Z < 0), _ => q.Z > 0 };
                if (!inside) continue;
                var at = c + p.Rotate(q);
                Box(_dirt, new(at.X - 1.5f, -.05f, at.Z - 1.5f), new(at.X + 1.5f, .03f, at.Z + 1.5f), ground);
            }
            if (p.Piece.Name == "yard") continue;

            (float From, float To, bool Along)[] arms = p.Piece.Name switch
            {
                "corner" => [(-3, 0, true), (0, 3, false)],
                "notch" => [(0, 3, true), (-3, 0, false)],
                _ => [(-3, 3, true)]
            };
            float wall = Castle.WallHeight, half = Castle.WallThickness / 2;
            if (p.Piece.Name == "gate")
            {
                Span(new(-3, 0, -half), new(-Castle.GateWidth / 2, wall, half), stone);
                Span(new(Castle.GateWidth / 2, 0, -half), new(3, wall, half), stone);
                Span(new(-1.5f, Castle.GateHeight, -half - .15f), new(1.5f, wall + .5f, half + .15f), stone);
                for (int i = -1; i <= 1; i++) Span(new(i * .85f - .28f, wall + .5f, -half - .15f), new(i * .85f + .28f, wall + 1.2f, -half + .2f), stone);
                foreach (int s in (int[])[-1, 1])
                {
                    Tower(c + p.Rotate(new(s * 2.7f, 0, 0)), 1.35f, 7.4f, stone, roof, cloth, true);
                    // A leaf of the gate stands open inside, and a banner hangs outside.
                    Span(new(s * 1.38f - .07f, .05f, .7f), new(s * 1.38f + .07f, 2.9f, 2.1f), Oak, _planks);
                    Span(new(s * 2.7f - .42f, 3.4f, -1.47f), new(s * 2.7f + .42f, 6, -1.41f), cloth, _banner);
                }
                for (int i = 0; i < 5; i++) Span(new(-1.1f + i * .55f - .04f, 2.55f, -.05f), new(-1.1f + i * .55f + .04f, 3.05f, .05f), Iron, _plain);
                continue;
            }
            foreach (var (from, to, along) in arms)
            {
                Span(along ? new(from, 0, -half) : new(-half, 0, from), along ? new(to, wall, half) : new(half, wall, to), stone);
                // Battlements on both sides of the walk.
                foreach (int s in (int[])[-1, 1])
                {
                    float line = s * (half - .16f);
                    Span(along ? new(from, wall, line - .16f) : new(line - .16f, wall, from), along ? new(to, wall + .3f, line + .16f) : new(line + .16f, wall + .3f, to), stone);
                    for (float t = from + .75f; t < to; t += 1.5f)
                        Span(along ? new(t - .4f, wall + .3f, line - .16f) : new(line - .16f, wall + .3f, t - .4f), along ? new(t + .4f, wall + .95f, line + .16f) : new(line + .16f, wall + .95f, t + .4f), stone);
                }
            }
            if (p.Piece.Name != "wall") Tower(c, Castle.Tower, p.Piece.Name == "turret" ? 6 : 6.8f + Hash(c.X, c.Z), stone, roof, cloth, p.Piece.Name != "turret");

            void Span(Vector3 a, Vector3 b, Vector4 color, Stock? stock = null)
            {
                Vector3 u = c + p.Rotate(a), v = c + p.Rotate(b);
                Box(stock ?? _stone, Vector3.Min(u, v), Vector3.Max(u, v), color, delay: Delay(c));
            }
        }
    }

    private void Keep(Castle castle, Vector4 stone, Vector4 roof, Vector4 cloth)
    {
        var keep = castle.Keep;
        var shape = castle.KeepShape;
        float delay = Delay(castle.KeepDoor) + 25, storey = shape.FloorHeight, y0 = shape.Origin.Y;
        var pale = stone * new Vector4(1.16f, 1.14f, 1.1f, 1);
        foreach (var wall in castle.KeepWalls) Box(_stone, wall.Min, wall.Max, pale, true, delay);
        foreach (var solid in castle.Footings) Box(_stone, solid.Min, solid.Max, pale, true, delay);
        foreach (var floor in castle.KeepShell.Floors)
        {
            // The highest floor of a place is its roof.
            int level = (int)Round((floor.Max.Y - y0) / storey);
            bool isRoof = floor.Max.Y - y0 > level * storey - .05f && level > 0 && Above(castle, floor);
            if (level == 0) Box(_cobbles, floor.Min with { Y = -.05f }, floor.Max, new(.36f, .33f, .3f, 1), true, delay);
            else Box(isRoof ? _stone : _planks, floor.Min, floor.Max, isRoof ? stone * new Vector4(.8f, .8f, .8f, 1) : Oak, true, delay);
        }
        foreach (var ramp in castle.KeepShell.Ramps)
        {
            bool alongX = ramp.Gradient.X != 0;
            const int steps = 13;
            float run = (alongX ? ramp.Max.X - ramp.Min.X : ramp.Max.Y - ramp.Min.Y) / steps, slope = ramp.Gradient.X + ramp.Gradient.Y;
            float foot = Min(ramp.BaseHeight, ramp.BaseHeight + slope * run * steps);
            for (int i = 0; i < steps; i++)
            {
                float high = ramp.BaseHeight + slope * run * (i + .5f), a = (alongX ? ramp.Min.X : ramp.Min.Y) + run * i;
                Box(_stone, alongX ? new(a, foot, ramp.Min.Y + .2f) : new(ramp.Min.X + .2f, foot, a), alongX ? new(a + run, high, ramp.Max.Y - .2f) : new(ramp.Max.X - .2f, high, a + run), pale, true, delay);
            }
        }

        int Top(int x, int z)
        {
            for (int f = keep.Floors - 1; f >= 0; f--) if (keep[x, z, f] >= 0) return f;
            return -1;
        }
        for (int z = 0; z < keep.Depth; z++)
            for (int x = 0; x < keep.Width; x++)
            {
                int top = Top(x, z);
                foreach (var (dx, dz) in ((int, int)[])[(0, -1), (1, 0), (0, 1), (-1, 0)])
                {
                    int next = Top(x + dx, z + dz);
                    var side = new Vector3(dx, 0, dz);
                    var along = new Vector3(Abs(dz), 0, Abs(dx));
                    if (next < top)
                    {
                        // Battlements where the roof ends, a little outside of the wall.
                        var edge = shape.Center(x, z, top) + side * .98f + new Vector3(0, storey, 0);
                        Slab(edge + new Vector3(0, .05f, 0), along * 1.12f + side * .3f + new Vector3(0, .5f, 0));
                        foreach (float s in (float[])[-.5f, .5f]) Slab(edge + along * s + new Vector3(0, .65f, 0), along * .28f + side * .2f + new Vector3(0, .36f, 0));
                    }
                    for (int f = Math.Max(0, next + 1); f <= top; f++)
                    {
                        // A lit window in every other cell of the outer wall.
                        if (keep[x, z, f] < 0 || (x + z + f) % 2 == 0) continue;
                        var at = shape.Center(x, z, f) + side * 1.2f + new Vector3(0, 1.75f, 0);
                        if (Vector3.Distance(at with { Y = 0 }, castle.KeepDoor with { Y = 0 }) < 1.6f) continue;
                        Slab(at, along * .3f + side * .025f + new Vector3(0, .62f, 0), Iron, _plain);
                        Slab(at + side * .02f, along * .2f + side * .025f + new Vector3(0, .5f, 0), Pane, _glow);
                    }
                }
            }

        // Turrets on the corners of the keep that reach highest.
        foreach (var (x, z) in ((int, int)[])[(0, 0), (keep.Width - 1, 0), (0, keep.Depth - 1), (keep.Width - 1, keep.Depth - 1)])
        {
            var out2 = new Vector3(x == 0 ? -1 : 1, 0, z == 0 ? -1 : 1);
            var foot = shape.Center(x, z) with { Y = 0 } + out2 * 1.1f;
            if (Vector3.Distance(foot, castle.KeepDoor) < 5) continue;
            float high = y0 + Math.Max(1, Top(x, z) + 1) * storey + 1.4f;
            int first = _tower.Parts.Count, tip = _spire.Parts.Count, slits = _plain.Parts.Count, flag = _banner.Parts.Count;
            Tower(foot, 1.05f, high, pale, roof, cloth, true);
            foreach (var (stock, from) in new[] { (_tower, first), (_spire, tip), (_plain, slits), (_banner, flag) })
                for (int i = from; i < stock.Parts.Count; i++) stock.Parts[i] = stock.Parts[i] with { Keep = true, Delay = delay };
        }

        // Banners and an arch at the door, and carpets in the two rooms that matter.
        var door = castle.KeepDoor;
        foreach (int s in (int[])[-1, 1])
        {
            Slab(door + new Vector3(s * 1.6f, 1.9f, .24f), new(.36f, .85f, .02f), cloth, _banner);
            Slab(door + new Vector3(s * 1.05f, 1.25f, .1f), new(.17f, 1.3f, .24f));
        }
        Slab(door + new Vector3(0, 2.62f, .1f), new(1.25f, .2f, .26f));
        foreach (var room in new[] { keep.Entrance, keep.Exit })
        {
            var spot = room.Spot;
            var middle = shape.Origin + new Vector3((spot.X + spot.Width / 2f) * shape.Cell, room.Floor * storey, (spot.Z + spot.Depth / 2f) * shape.Cell);
            Slab(middle + new Vector3(0, .012f, 0), new(spot.Width - 1.3f, .012f, spot.Depth - 1.3f), Gold * new Vector4(.55f, .5f, .4f, 1), _plain);
            Slab(middle + new Vector3(0, .02f, 0), new(spot.Width - 1.5f, .012f, spot.Depth - 1.5f), cloth * new Vector4(.7f, .7f, .7f, 1), _plain);
        }
        foreach (var at in castle.Braziers)
        {
            Put(_cone, CreateScale(.55f, -.4f, .55f) * CreateTranslation(at + new Vector3(0, .85f, 0)), Iron, at.Y + .6f, at.Y + 1.05f);
            Put(_plain, Size(new(.09f, .8f, .09f), at + new Vector3(0, .4f, 0)), Iron, at.Y, at.Y + .8f);
        }
        foreach (var prop in castle.Props) Furniture(prop);

        void Slab(Vector3 middle, Vector3 half, Vector4? color = null, Stock? stock = null) => Box(stock ?? _stone, middle - half, middle + half, color ?? pale, true, delay);
        void Put(Stock stock, Matrix4x4 at, Vector4 color, float low, float high) => Place(stock, at, color, low, high, true, delay);

        void Furniture(Prop prop)
        {
            var stand = CreateRotationY(prop.Yaw) * CreateTranslation(prop.Position);
            float y = prop.Position.Y, tone = .75f + .5f * Hash(prop.Position.X, prop.Position.Z);
            var wood = Oak * new Vector4(tone, tone, tone, 1);
            void Piece(float x, float up, float z, float w, float h, float d, Vector4 color) => Put(_plain, Size(new(w, h, d), new(x, up + h / 2, z)) * stand, color, y + up, y + up + h);
            switch (prop.Kind)
            {
                case PropKind.Bed:
                    Piece(0, 0, 0, 1.5f, .35f, .56f, wood);
                    Piece(0, .35f, 0, 1.42f, .14f, .52f, new(.7f, .66f, .56f, 1));
                    Piece(.22f, .47f, 0, .98f, .06f, .55f, cloth);
                    Piece(-.74f, 0, 0, .07f, .9f, .56f, wood);
                    break;
                case PropKind.Books:
                    Piece(0, 0, -.2f, 1.5f, 1.9f, .06f, wood);
                    for (int row = 0; row < 4; row++)
                    {
                        Piece(0, row * .47f, 0, 1.5f, .05f, .4f, wood);
                        for (int book = 0; book < 10; book++)
                        {
                            float h = Hash(book * 3 + prop.Position.X, row * 7 + prop.Position.Z);
                            Piece(-.63f + book * .14f, row * .47f + .05f, 0, .1f, .24f + .14f * h, .26f, Coats[(int)(h * 97) % Coats.Length] * new Vector4(1.5f, 1.5f, 1.5f, 1));
                        }
                    }
                    break;
                case PropKind.Barrels:
                    for (int i = 0; i < 2; i++)
                    {
                        var at = CreateTranslation(-.36f + .72f * i, 0, 0) * stand;
                        Put(_barrel, at, wood, y, y + .85f);
                        foreach (float up in (float[])[.2f, .62f]) Put(_barrel, CreateScale(1.1f, .07f, 1.1f) * CreateTranslation(0, up, 0) * at, Iron, y + up, y + up + .08f);
                    }
                    break;
                case PropKind.Weapons:
                    Piece(0, .9f, -.15f, 1.5f, .08f, .1f, wood);
                    Piece(0, .25f, -.15f, 1.5f, .08f, .1f, wood);
                    for (int i = 0; i < 4; i++)
                    {
                        Piece(-.55f + i * .36f, .1f, -.05f, .045f, 1.75f, .045f, wood);
                        Piece(-.55f + i * .36f, 1.7f, -.05f, .11f, .3f, .03f, new(.55f, .57f, .6f, 1));
                    }
                    break;
                case PropKind.Chest:
                    Piece(0, 0, 0, .95f, .45f, .5f, wood);
                    Piece(0, .45f, 0, .99f, .16f, .54f, wood * new Vector4(1.25f, 1.25f, 1.25f, 1));
                    foreach (int s in (int[])[-1, 1]) Piece(s * .3f, 0, 0, .07f, .63f, .57f, Gold * new Vector4(.6f, .6f, .6f, 1));
                    break;
                default:
                    Piece(0, .4f, 0, 1.5f, .08f, .4f, wood);
                    foreach (int s in (int[])[-1, 1]) Piece(s * .6f, 0, 0, .08f, .4f, .34f, wood);
                    break;
            }
        }
    }

    private static bool Above(Castle castle, PhysicsBox floor)
    {
        // A slab is a roof when no place of the keep lies on top of it.
        var p = new Vector3(floor.Min.X + 1, floor.Max.Y + .1f, floor.Min.Z + 1);
        return castle.Inside(p) is not { } place || place.Floor * castle.KeepShape.FloorHeight + castle.KeepShape.Origin.Y < floor.Max.Y - 1;
    }

    private void Village(Castle castle, Vector4 stone, Vector4 cloth, SeededRandom random)
    {
        Vector4 cobble = new(.33f, .3f, .27f, 1), ground = new(.31f, .25f, .17f, 1);
        foreach (var street in castle.Village.Streets) Strip(street.Area, street.Main ? _cobbles : _dirt, street.Main ? cobble : ground, street.Main ? .035f : .025f);
        foreach (var square in castle.Village.Squares) Strip(square, _cobbles, cobble * new Vector4(1.1f, 1.1f, 1.1f, 1), .04f);
        // From the gate to the village, and on into the land.
        Box(_dirt, new(castle.Gate.X - 1.7f, -.05f, castle.Gate.Z - 3), new(castle.Gate.X + 1.7f, .032f, Castle.VillageCorner.Z + 1), ground);
        Box(_dirt, new(castle.Start.X - 2.2f, -.05f, castle.Start.Z), new(castle.Start.X + 2.2f, .03f, 76), ground);

        foreach (var lot in castle.Village.Lots)
        {
            if (lot.Building is not { } b) continue;
            Vector3 middle = Castle.OnVillage(b.Center), door = Castle.OnVillage(lot.Door);
            var way = lot.Front switch { LevelSide.North => -Vector3.UnitZ, LevelSide.South => Vector3.UnitZ, LevelSide.East => Vector3.UnitX, _ => -Vector3.UnitX };
            House(middle, new(b.Width - .7f, b.Depth - .7f), lot.Kind!, way, door, stone, random);
        }
        foreach (var square in castle.Village.Squares)
        {
            var at = Castle.OnVillage(square.Center);
            Place(_tower, CreateScale(1, .75f, 1) * CreateTranslation(at), stone, 0, .75f);
            Place(_plain, Size(new(1.35f, .02f, 1.35f), at + new Vector3(0, .755f, 0)), new(.03f, .06f, .08f, 1), .7f, .8f);
            foreach (int s in (int[])[-1, 1]) Place(_plain, Size(new(.12f, 2.3f, .12f), at + new Vector3(s * .85f, 1.15f, 0)), Beam, 0, 2.3f);
            foreach (int s in (int[])[-1, 1]) Place(_tiles, CreateScale(2.3f, .08f, 1.05f) * CreateRotationX(s * .7f) * CreateTranslation(at + new Vector3(0, 2.45f, s * .38f)), new(.3f, .13f, .08f, 1), 2, 3);
        }
        for (int i = 0; i < castle.Stalls.Count; i++)
        {
            var at = castle.Stalls[i];
            float delay = Delay(at);
            Box(_planks, at - new Vector3(1.2f, 0, .55f), at + new Vector3(1.2f, .85f, .55f), Oak, delay: delay);
            foreach (int s in (int[])[-1, 1]) Box(_plain, at + new Vector3(s * 1.2f - .05f, 0, -.6f), at + new Vector3(s * 1.2f + .05f, 2.2f, -.5f), Beam, delay: delay);
            var paint = i % 2 == 0 ? cloth : new(.62f, .56f, .42f, 1);
            for (int k = 0; k < 5; k++)
                Place(_banner, CreateScale(.54f, .05f, 1.7f) * CreateRotationX(.28f) * CreateTranslation(at + new Vector3(-1.08f + k * .54f, 2.2f, 0)), k % 2 == 0 ? paint : new(.75f, .7f, .6f, 1), 2, 2.5f, delay: delay);
            for (int k = 0; k < 9; k++)
                Place(_barrel, CreateScale(.42f, .24f, .42f) * CreateTranslation(at + new Vector3(-.95f + k * .24f, .85f, .2f - k % 2 * .35f)), random.Pick<Vector4>([new(.55f, .1f, .05f, 1), new(.6f, .4f, .06f, 1), new(.2f, .36f, .08f, 1)]), .8f, 1.1f, delay: delay);
        }

        void Strip(TownRect r, Stock stock, Vector4 color, float high)
        {
            var from = Castle.OnVillage(new(r.X, r.Z));
            // In pieces, so that a street grows along its way.
            for (int x = 0; x < r.Width; x += 8)
                for (int z = 0; z < r.Depth; z += 8)
                    Box(stock, from + new Vector3(x, -.05f, z), from + new Vector3(Math.Min(x + 8, r.Width), high, Math.Min(z + 8, r.Depth)), color);
        }
    }

    private void House(Vector3 middle, Vector2 size, LotKind kind, Vector3 way, Vector3 door, Vector4 stone, SeededRandom random)
    {
        float delay = Delay(middle), high = kind.Height, w = size.X / 2, d = size.Y / 2;
        bool church = kind.Name == "church", ridgeX = church ? way.X != 0 : size.X >= size.Y;
        var wall = church ? stone * new Vector4(1.2f, 1.2f, 1.2f, 1) : random.Pick<Vector4>([new(.72f, .66f, .52f, 1), new(.68f, .55f, .38f, 1), new(.62f, .42f, .3f, 1), new(.7f, .69f, .64f, 1)]);
        var roof = church ? new Vector4(.17f, .19f, .24f, 1) : random.Pick<Vector4>([new(.36f, .13f, .07f, 1), new(.3f, .16f, .09f, 1), new(.25f, .11f, .08f, 1), new(.33f, .25f, .13f, 1)]);
        void Solid(Stock stock, Vector3 a, Vector3 b, Vector4 color) => Box(stock, middle + a, middle + b, color, delay: delay);

        Solid(_stone, new(-w - .08f, 0, -d - .08f), new(w + .08f, .5f, d + .08f), stone);
        Solid(church ? _stone : _plaster, new(-w, .5f, -d), new(w, high, d), wall);
        float half = ridgeX ? d : w, length = (ridgeX ? w : d) + .35f, rise = half * (church ? 1.35f : .95f), tilt = Atan2(rise, half), slope = Sqrt(rise * rise + half * half) + .45f;
        var turn = ridgeX ? CreateRotationY(PI / 2) : Identity;
        Place(_gable, CreateScale(half, rise, 2 * (length - .35f)) * turn * CreateTranslation(middle + new Vector3(0, high, 0)), wall, high, high + rise, delay: delay);
        foreach (int s in (int[])[-1, 1])
        {
            var slab = CreateScale(slope, .16f, 2 * length) * CreateTranslation(slope / 2 - .02f, .08f, 0) * CreateRotationZ(-tilt) * (s < 0 ? CreateRotationY(PI) : Identity) * turn * CreateTranslation(middle + new Vector3(0, high + rise, 0));
            Place(_tiles, slab, roof, high, high + rise, delay: delay);
        }

        if (!church)
        {
            // Beams at the corners, below the roof and between the floors.
            foreach (int x in (int[])[-1, 1])
                foreach (int z in (int[])[-1, 1]) Solid(_plain, new(x * w - .11f, .5f, z * d - .11f), new(x * w + .11f, high, z * d + .11f), Beam);
            for (float y = high; y > 1.6f; y -= 2.6f)
            {
                foreach (int s in (int[])[-1, 1])
                {
                    Solid(_plain, new(-w, y - .2f, s * d - .06f), new(w, y, s * d + .06f), Beam);
                    Solid(_plain, new(s * w - .06f, y - .2f, -d), new(s * w + .06f, y, d), Beam);
                }
            }
            var chimney = ridgeX ? new Vector3(w * .55f, 0, d * .3f) : new(w * .3f, 0, d * .55f);
            Solid(_stone, chimney + new Vector3(-.32f, high, -.32f), chimney + new Vector3(.32f, high + rise + .7f, .32f), stone);
        }
        else
        {
            // The tower stands over the door.
            var tower = way * ((way.X != 0 ? w : d) - 1.1f);
            Solid(_stone, tower + new Vector3(-1.45f, 0, -1.45f), tower + new Vector3(1.45f, high + 5.4f, 1.45f), wall);
            Place(_spire, CreateScale(1.55f, 4.6f, 1.55f) * CreateTranslation(middle + tower + new Vector3(0, high + 5.4f, 0)), roof, 10, 15, delay: delay);
            foreach (var side in new[] { Vector3.UnitX, -Vector3.UnitX, Vector3.UnitZ, -Vector3.UnitZ })
            {
                var at = tower + side * 1.46f + new Vector3(0, high + 4, 0);
                var out3 = Vector3.Abs(new(side.Z, 0, side.X)) * .4f + Vector3.Abs(side) * .03f + new Vector3(0, .75f, 0);
                Solid(_plain, at - out3, at + out3, Dark);
            }
            Solid(_plain, tower + new Vector3(-.04f, high + 10, -.04f), tower + new Vector3(.04f, high + 11.2f, .04f), Gold);
            Solid(_plain, tower + new Vector3(-.3f, high + 10.75f, -.04f), tower + new Vector3(.3f, high + 10.83f, .04f), Gold);
        }

        // Door and windows. Windows on each side with room for them, some lit.
        var across = new Vector3(Abs(way.Z), 0, Abs(way.X));
        var face = way * (way.X != 0 ? w : d) + (church ? way * .38f : default);
        Span(face, across * .55f + Vector3.Abs(way) * .08f, 0, 2.05f, Beam, _plain);
        Span(face, across * .44f + Vector3.Abs(way) * .1f, .02f, 1.95f, Oak, _planks);
        foreach (var side in new[] { Vector3.UnitX, -Vector3.UnitX, Vector3.UnitZ, -Vector3.UnitZ })
        {
            var run = new Vector3(Abs(side.Z), 0, Abs(side.X));
            float span = side.X != 0 ? d : w;
            int count = Math.Max(1, (int)(2 * span / 2.3f));
            for (int f = 0; f * 2.6f + 2 < high; f++)
                for (int i = 0; i < count; i++)
                {
                    float along = ((i + .5f) / count - .5f) * 2 * span;
                    if (side == way && f == 0 && Abs(along) < 1) continue;
                    var at = side * (side.X != 0 ? w : d) + run * along;
                    float low = f * 2.6f + (church ? 1.6f : 1.05f), top = low + (church ? 2.2f : .95f);
                    Span(at, run * .46f + Vector3.Abs(side) * .05f, low - .08f, top + .08f, church ? stone : Beam, _plain);
                    bool lit = random.Chance(church ? 1 : .55f);
                    Span(at, run * .37f + Vector3.Abs(side) * .07f, low, top, lit ? Pane : Dark, lit ? _glow : _plain);
                }
        }
        void Span(Vector3 at, Vector3 reach, float low, float top, Vector4 color, Stock stock) => Solid(stock, at - reach + new Vector3(0, low, 0), at + reach + new Vector3(0, top, 0), color);
    }

    private void Trees(Castle castle)
    {
        foreach (var tree in castle.Trees) Tree(new(tree.X, 0, tree.Y), .85f + .5f * Hash(tree.X, tree.Y));
        // A wood around everything, thicker further out. The road leaves through it.
        var random = new SeededRandom(castle.Seed, 11);
        for (int i = 0; i < 420; i++)
        {
            float turn = Tau * random.Value(), away = 1.08f + .75f * random.Value();
            var at = new Vector3(56 * away * Cos(turn) * 1.05f, 0, -8 + 74 * away * Sin(turn));
            if (Abs(at.X) < 46 && at.Z is > -72 and < 60 || Abs(at.X - castle.Start.X) < 5 && at.Z > 0) continue;
            Tree(at with { Y = Height(at.X, at.Z) - .1f }, .9f + .8f * random.Value());
        }

        void Tree(Vector3 at, float size)
        {
            float tone = .75f + .5f * Hash(at.X, at.Z), delay = Delay(at) * .8f;
            bool pine = Hash(at.Z, at.X) > .55f;
            Place(_plain, Size(new(.28f * size, 2.4f * size, .28f * size), at + new Vector3(0, 1.1f * size, 0)), Beam, at.Y, at.Y + 2, delay: delay);
            if (pine) Place(_pine, CreateScale(1.7f * size, 4.6f * size, 1.7f * size) * CreateRotationY(at.X) * CreateTranslation(at + new Vector3(0, .9f * size, 0)), new(.045f * tone, .1f * tone, .05f * tone, 1), at.Y, at.Y + 6, delay: delay);
            else Place(_crown, CreateScale(1.9f * size, 2.3f * size, 1.9f * size) * CreateRotationY(at.Z) * CreateTranslation(at + new Vector3(0, 1.5f * size, 0)), new(.12f * tone, .17f * tone, .04f, 1), at.Y, at.Y + 5, delay: delay);
        }
    }

    // ---- The land: flat where the castle stands, with hills behind.

    private static float Height(float x, float z)
    {
        float ox = Max(0, Abs(x) - 60), oz = Max(0, Abs(z + 8) - 80), away = Sqrt(ox * ox + oz * oz);
        return Easing.Smooth(away / 150) * (9 + 34 * (SeededNoise.Fractal(new Vector2(x, z) * .012f, 4, 61) * .5f + .5f));
    }

    private static Mesh Land(ShaderMaterial grass)
    {
        const int cells = 96;
        const float reach = 420;
        var vertices = new Vertex[(cells + 1) * (cells + 1)];
        var indices = new List<uint>();
        for (int j = 0; j <= cells; j++)
            for (int i = 0; i <= cells; i++)
            {
                float u = 2f * i / cells - 1, v = 2f * j / cells - 1, x = reach * u * (.3f + .7f * u * u), z = reach * v * (.3f + .7f * v * v) - 8, y = Height(x, z);
                vertices[j * (cells + 1) + i] = new(new(x, y, z), Vector3.Normalize(new(Height(x - 1, z) - Height(x + 1, z), 2, Height(x, z - 1) - Height(x, z + 1))), White, default);
                if (i == cells || j == cells) continue;
                uint k = (uint)(j * (cells + 1) + i);
                indices.AddRange([k, k + cells + 1, k + 1, k + 1, k + cells + 1, k + cells + 2]);
            }
        return new(vertices, [.. indices]) { Shading = grass };
    }

    // ---- Every frame.

    public Scene Draw(ProjectGame game, float blend, float aspect)
    {
        var castle = game.Castle;
        if (_castle != castle) Build(castle);
        float age = game.Age + blend, standing = game.Standing(blend), cut = game.Cut(blend), seconds = (game.Tick + blend) / 60;
        Raise(age, standing, cut);
        var knight = game.Knight(blend);
        for (int i = 0; i < ProjectGame.Villagers; i++) Person(i + 1, game.Villager(i, blend), Coats[i * 5 % Coats.Length], .93f + .12f * (i * 7 % 11 / 10f), standing);
        Knight(knight, game, standing);
        Treasure(game, castle, knight, seconds, standing, cut, age);
        Doors(game, castle, blend, standing, cut, age);

        var scene = new Scene { ClearColor = new(.5f, .63f, .78f, 1) };
        scene.Add(_land, Identity, White);
        scene.Batches.AddRange(_moving);
        foreach (var stock in _stocks)
            if (stock.Batch is { } batch) scene.Batches.Add(batch);

        var shot = game.Shot(blend);
        var camera = shot.Pose;
        scene.ViewProjection = camera.ViewProjection(aspect, .5f, 700);
        scene.Lighting = new(Lighting.DirectionalShadow(shot.Focus, Vector3.UnitY, 90), new(camera.Eye, seconds), new(0, 1, 0, 1), default, default);
        scene.SunShadows = new() { Distance = 40 + shot.Distance * 1.5f, Softness = .05f, Resolution = 2048 };
        scene.AmbientOcclusion = new(.8f, 1.1f);
        scene.Bloom = new Bloom(1.1f, .35f);
        scene.Atmosphere = new Atmosphere { Density = .0016f, Falloff = .05f, Distance = 300, Steps = 12, HalfResolution = true };
        scene.LocalLights = Lights(castle, game, seconds, standing, cut);
        _sky.At(17.4).Apply(scene, -.12f);
        _interface.Draw(scene, game, aspect, blend);
        return scene;
    }

    // Write the instances again only while something moves.
    private void Raise(float age, float standing, float cut)
    {
        bool moves = age < ProjectGame.Rise + 60 || standing < 1;
        bool all = moves || !_settled, some = Abs(cut - _drawnCut) > .001f || float.IsNaN(_drawnCut);
        if (!all && !some) return;
        _settled = !moves;
        _drawnCut = cut;
        foreach (var stock in _stocks)
        {
            if (stock.Instances is not { } instances || !all && !stock.HasKeep) continue;
            for (int i = 0; i < stock.Parts.Count; i++)
            {
                var part = stock.Parts[i];
                if (!all && !part.Keep) continue;
                float grown = Grown(age - part.Delay * .9f, standing);
                var at = part.At;
                if (part.Keep && part.High > cut)
                {
                    bool round = stock == _tower;
                    if (!part.Box && !round || part.Low >= cut - .06f) grown = 0;
                    else
                    {
                        // Cut through the box, or through the tower, which stands on its origin.
                        at.M22 *= (cut - part.Low) / (part.High - part.Low);
                        at.M42 = round ? part.Low : (cut + part.Low) / 2;
                    }
                }
                instances[i] = new(grown < .04f ? Gone : at * CreateScale(1, grown, 1), part.Color);
            }
        }
    }

    // A tiny speck below the ground, because an instance needs a valid matrix.
    private static readonly Matrix4x4 Gone = CreateScale(.2f) * CreateTranslation(0, -9, 0);

    private static float Grown(float age, float standing) => (age <= 0 ? 0 : age >= 48 ? 1 : Easing.OutBack(age / 48)) * (standing >= 1 ? 1 : Easing.InOutCubic(standing));

    private static Matrix4x4 Stand(Vector3 position, Vector3 facing) => CreateRotationY(Atan2(facing.X, facing.Z)) * CreateTranslation(position);

    private void Person(int i, in Stance at, Vector4 coat, float height, float standing)
    {
        float pace = Min(1, at.Speed / 1.2f), stride = at.Walked * 4.2f, bob = .02f * pace * Abs(Sin(stride));
        var body = CreateScale(height * Max(.01f, standing)) * Stand(at.Position + new Vector3(0, bob, 0), at.Facing);
        _coats[i] = new(CreateScale(1.05f, 1, .85f) * body, coat);
        _heads[i] = new(body, Skins[i * 3 % Skins.Length]);
        _hair[i] = new(CreateTranslation(0, 0, -.012f) * body, Hair[i * 7 % Hair.Length]);
        for (int side = 0; side < 2; side++)
        {
            float s = side * 2 - 1, swing = .5f * pace * Sin(stride + side * PI);
            _limbs[i * 4 + side] = new(CreateScale(.13f, .68f, .15f) * CreateTranslation(0, -.34f, 0) * CreateRotationX(swing) * CreateTranslation(.09f * s, .69f, 0) * body, new(.09f, .07f, .05f, 1));
            _limbs[i * 4 + 2 + side] = new(CreateScale(.09f, .6f, .11f) * CreateTranslation(0, -.28f, 0) * CreateRotationX(-swing * .8f) * CreateTranslation(.255f * s, 1.38f, 0) * body, coat * new Vector4(.85f, .85f, .85f, 1));
        }
    }

    private void Knight(in Stance at, ProjectGame game, float standing)
    {
        float pace = Min(1, at.Speed / 3), stride = at.Walked * 2.9f, bob = .05f * pace * Abs(Sin(stride));
        var body = CreateScale(1.12f * Max(.01f, standing)) * CreateRotationX(.1f * pace) * Stand(at.Position + new Vector3(0, bob, 0), at.Facing);
        // The knight takes the first places among the people, but wears steel.
        _coats[0] = new(CreateScale(1.1f, .94f, .92f) * body, _cloth);
        _heads[0] = _hair[0] = new(Gone, White);
        _steel[0] = new(CreateScale(1, 1, .9f) * body, White);
        for (int side = 0; side < 2; side++)
        {
            float s = side * 2 - 1, swing = .75f * pace * Sin(stride + side * PI), lift = -swing * .7f;
            if (game.CrownedAt > 0) lift = -2.6f;
            _limbs[side] = new(CreateScale(.15f, .7f, .17f) * CreateTranslation(0, -.35f, 0) * CreateRotationX(swing) * CreateTranslation(.1f * s, .7f, 0) * body, new(.3f, .31f, .34f, 1));
            _limbs[2 + side] = new(CreateScale(.12f, .6f, .13f) * CreateTranslation(0, -.27f, 0) * CreateRotationX(lift) * CreateTranslation(.29f * s, 1.36f, 0) * body, new(.34f, .35f, .38f, 1));
        }
        var pale = new Vector4(.8f, .77f, .7f, 1);
        // A cape that streams behind, a plume, a shield with a cross and a sword on the hip.
        _knight[0] = new(CreateScale(.46f, .95f, .04f) * CreateTranslation(0, -.47f, 0) * CreateRotationX(.12f + .5f * pace + .06f * Sin(stride * 1.3f)) * CreateTranslation(0, 1.42f, -.17f) * body, _cloth * new Vector4(.8f, .8f, .8f, 1));
        _knight[1] = new(CreateScale(.05f, .2f, .3f) * CreateRotationX(-.35f) * CreateTranslation(0, 1.92f, -.08f) * body, _cloth * new Vector4(1.3f, 1.3f, 1.3f, 1));
        var shield = CreateRotationY(-PI / 2) * CreateTranslation(-.4f, 1.02f, .06f) * body;
        _knight[2] = new(CreateScale(.44f, .58f, .05f) * shield, _cloth);
        _knight[3] = new(CreateScale(.09f, .58f, .07f) * shield, pale);
        _knight[4] = new(CreateScale(.44f, .09f, .07f) * CreateTranslation(0, .08f, 0) * shield, pale);
        _knight[5] = new(CreateScale(.055f, .78f, .03f) * CreateRotationX(.5f) * CreateTranslation(.3f, .62f, -.12f) * body, Iron);
        _knight[6] = new(CreateScale(.05f, .05f, .22f) * CreateRotationX(.5f) * CreateTranslation(.3f, .97f, .07f) * body, Gold);
        _knight[7] = new(CreateScale(.24f, .035f, .16f) * CreateTranslation(0, 1.63f, .06f) * body, Dark);
    }

    // Keys and the crown float and turn where they lie. The crown ends on the head of the knight.
    private void Treasure(ProjectGame game, Castle castle, in Stance knight, float seconds, float standing, float cut, float age)
    {
        for (int key = 0; key < _keys.Count / 4; key++)
        {
            bool there = key < castle.Keys.Count && !game.Held[key] && castle.Keys[key].Y + .4f < cut && age > ProjectGame.Rise - 40 && standing >= 1;
            var place = there ? CreateScale(1.5f) * CreateRotationY(seconds * 1.8f) * CreateTranslation(castle.Keys[key] + new Vector3(0, .85f + .1f * Sin(seconds * 2.4f), 0)) : Gone;
            var color = KeyColors[key];
            _keys[key * 4] = new(CreateScale(.07f, .5f, .07f) * place, color);
            _keys[key * 4 + 1] = new(CreateScale(.3f, .3f, .07f) * CreateRotationZ(PI / 4) * CreateTranslation(0, .38f, 0) * place, color);
            _keys[key * 4 + 2] = new(CreateScale(.17f, .07f, .07f) * CreateTranslation(.1f, -.2f, 0) * place, color);
            _keys[key * 4 + 3] = new(CreateScale(.13f, .07f, .07f) * CreateTranslation(.09f, -.08f, 0) * place, color);
        }
        bool seen = castle.Crown.Y + .4f < cut && standing >= 1 && age > ProjectGame.Rise - 40 || game.CrownedAt > 0;
        var lies = castle.Crown + new Vector3(0, .95f + .1f * Sin(seconds * 2), 0);
        float taken = game.CrownedAt == 0 ? 0 : Easing.InOutCubic((game.Tick - game.CrownedAt) / 50f);
        var crown = !seen || standing < 1 ? Gone : CreateScale(float.Lerp(1.9f, 1.15f, taken)) * CreateRotationY(seconds * 1.2f) *
            CreateTranslation(Vector3.Lerp(lies, knight.Position + new Vector3(0, 2.02f, 0), taken) + new Vector3(0, 1.2f * Sin(PI * taken), 0));
        for (int i = 0; i < 8; i++)
        {
            var side = CreateRotationY(Tau * i / 8);
            _crownParts[i] = new(CreateScale(.115f, i % 2 == 0 ? .22f : .14f, .025f) * CreateTranslation(0, i % 2 == 0 ? .04f : 0, .135f) * side * crown, White);
        }
        _crownParts[8] = new(CreateScale(.19f, .02f, .19f) * CreateTranslation(0, -.06f, 0) * crown, White);
    }

    private void Doors(ProjectGame game, Castle castle, float blend, float standing, float cut, float age)
    {
        int n = 0;
        for (int i = 0; i < castle.Locks.Length && n + 1 < _doors.Count; i++)
        {
            int key = castle.Keep.Doors[i].Lock;
            if (key < 0) continue;
            var box = castle.KeepShell.Doors[i];
            bool alongX = box.HalfSize.X > box.HalfSize.Z;
            float swing = game.OpenedAt(i) == 0 ? 0 : Easing.OutBack((game.Tick + blend - game.OpenedAt(i)) / 40), high = Min(box.Max.Y, cut) - box.Min.Y, wide = 2 * Max(box.HalfSize.X, box.HalfSize.Z);
            var hinge = box.Center with { Y = box.Min.Y } - (alongX ? Vector3.UnitX : Vector3.UnitZ) * (wide / 2);
            bool there = high > .05f && age > ProjectGame.Rise * .8f && standing >= 1;
            // The leaf turns about its edge.
            var turn = CreateTranslation(0, 0, wide / 2) * CreateRotationY((alongX ? PI / 2 : 0) + swing * 1.75f) * CreateTranslation(hinge);
            _doors[n++] = new(there ? Size(new(.1f, high, wide - .06f), new(0, high / 2, 0)) * turn : Gone, KeyColors[key] * new Vector4(.55f, .55f, .55f, 1));
            _doors[n++] = new(there ? Size(new(.14f, .1f, wide - .1f), new(0, .55f, 0)) * turn : Gone, Iron);
        }
        while (n < _doors.Count) _doors[n++] = new(Gone, White);
    }

    private LocalLight[] Lights(Castle castle, ProjectGame game, float seconds, float standing, float cut)
    {
        _lights.Clear();
        if (standing < 1 || game.Age < ProjectGame.Rise - 30)
        {
            for (int i = 0; i < _flames.Count; i++) _flames[i] = new(Gone, White);
            return [];
        }
        float floor = cut - 1.45f;
        int flame = 0;
        foreach (var at in castle.Braziers)
        {
            // Only fires on the floor that one sees.
            float flicker = .8f + .13f * Sin(seconds * 11 + at.X) + .09f * Sin(seconds * 17.3f + at.Z);
            bool seen = at.Y < cut - 1 && Abs(at.Y - floor) < 1.8f && flame < _flames.Count;
            if (!seen) continue;
            _lights.Add(LocalLight.Point(at + new Vector3(0, 1.35f, 0), new Vector3(9, 3.7f, 1) * flicker, 6.5f));
            _flames[flame++] = new(CreateScale(.2f, .55f * flicker, .2f) * CreateRotationY(seconds * 3 + at.X) * CreateTranslation(at + new Vector3(0, 1.3f, 0)), White);
        }
        while (flame < _flames.Count) _flames[flame++] = new(Gone, White);
        for (int key = 0; key < castle.Keys.Count; key++)
            if (!game.Held[key] && castle.Keys[key].Y < cut - 1) Shine(castle.Keys[key], KeyColors[key]);
        if (castle.Crown.Y < cut - 1 && game.CrownedAt == 0) Shine(castle.Crown, Gold);
        return [.. _lights];

        void Shine(Vector3 at, Vector4 color) => _lights.Add(LocalLight.Point(at + new Vector3(0, 1.1f, 0), new Vector3(color.X, color.Y, color.Z) * 5, 4));
    }
}
