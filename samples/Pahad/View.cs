using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

/// <summary>Draws the hill, the village on it and everybody who lives there.</summary>
internal sealed partial class View
{
    internal const float Size = 2 * Hill.Half;
    private const int MapSize = 288;
    private const int Popping = 48;

    private static readonly DaySky Sky = new(new DaySkySettings { Latitude = 28, DayOfYear = 299, MoonAge = 11.5f, Stars = 1.4f, MoonIntensity = .016f, Ground = new(.16f, .17f, .1f) });
    private readonly MaterialGlobals _globals;
    private readonly Atlas _lay = new(MapSize, MapSize, new byte[MapSize * MapSize * 4]);
    private readonly byte[] _wild = new byte[MapSize * MapSize * 4];
    private readonly List<Batch> _land = [], _mist = [];
    private readonly List<LodGroup> _near = [];
    private readonly Dictionary<Kind, Mesh[]> _models = [];
    private readonly Mesh _water, _rice, _riceDry, _stair, _diyo, _bird, _bridge, _stupaFlags;
    private readonly Mesh[] _slabs, _houses, _body;
    private readonly Brook _brook;
    private readonly ShaderMaterial _craft, _flag;
    private readonly List<Batch> _village = [];
    private readonly Dictionary<int, Mesh> _ditches = [];
    private readonly Dictionary<int, (Mesh? Solid, Mesh? Cloth)> _finds = [];
    private readonly Mesh _swing;
    private readonly List<ParticleEmitter> _dust = [], _burst = [];
    private int _dusty = -1, _burstLand = -1;
    private Vector2[] _preview = [];
    private (Vector2 At, int Turn, int Count, Kind Kind) _previewed;
    private readonly Dictionary<(Mesh, int), DynamicInstances> _moving = [];
    private readonly Dictionary<int, ParticleEmitter> _smoke = [];
    private readonly List<ParticleEmitter> _sparks = [];
    private readonly List<(Mesh Mesh, Instance Instance)> _loose = [];
    private readonly Interface _interface = new();
    private (int Count, int Last, int Lands, int Hurt) _built = (-1, -1, -1, -1);
    private Vector4 _spotShown;

    public View()
    {
        var assets = Assets.Load(typeof(ProjectGame).Assembly);
        _globals = assets.CreateGlobals();
        var matte = new PbrMaterial(Vector4.One, 0, .9f);
        ShaderMaterial Surface(string name, MaterialState? state = null) => assets.Surface(name).CreateMaterial(matte, state ?? new());
        _craft = Surface("craft");
        _flag = Surface("flag");
        var leaf = Surface("leaf");
        ShaderMaterial Trunk(float height) => Surface("trunk").With("stem", new Vector4(height, 1.3f, 0, 0));
        ShaderMaterial Crown(float height, float flutter = .1f) => leaf.With("stem", new Vector4(height, 1.3f, 0, 0)).With("bend", new Vector4(.5f, .35f, flutter, 0));

        _houses = [.. Enumerable.Range(0, 3).Select(i => Models.House(i).Mesh(_craft))];
        _models[Kind.House] = [_houses[0]];
        _models[Kind.Field] = [Models.Field().Mesh(_craft)];
        _models[Kind.Tree] = [Models.PipalTrunk().Mesh(Trunk(5.4f)), Models.PipalCrown().Mesh(Crown(5.4f))];
        _models[Kind.Tap] = [Models.Tap().Mesh(_craft)];
        _models[Kind.Stall] = [Models.Stall().Mesh(_craft)];
        _models[Kind.Shed] = [Models.Shed().Mesh(_craft)];
        _stupaFlags = Models.StupaFlags().Mesh(_flag);
        _models[Kind.Stupa] = [Models.Stupa().Mesh(_craft), _stupaFlags];
        _models[Kind.Pagoda] = [Models.Pagoda().Mesh(_craft)];
        _water = Models.FieldWater().Mesh(_craft);
        var rice = Models.Rice().Raw();
        var stalks = leaf.With("stem", new Vector4(1, 3.4f, 0, 0)).With("bend", new Vector4(.45f, 0, .03f, 0));
        _rice = new(rice.Vertices, rice.Indices) { Shading = stalks };
        _riceDry = _rice;
        _stair = Models.Stair().Mesh(_craft);
        _slabs = [.. Enumerable.Range(0, 4).Select(i => Models.Slab(1100 + i).Mesh(_craft))];
        _diyo = Models.Diyo().Mesh(_craft);
        _swing = Finds.Swing().Mesh(_craft);
        _bird = Models.Bird().Mesh(_craft);
        _bridge = Models.Bridge().Mesh(_craft);
        _body = [.. new[] { Models.Body(), Models.Sash(), Models.Head(), Models.Topi(), Models.Limb(true), Models.Limb(false), Models.Basket() }.Select(c => c.Mesh(_craft))];

        _coats = new()
        {
            [Coat.Craft] = _craft, [Coat.Flag] = _flag, [Coat.Trunk] = Trunk(5.4f), [Coat.Crown] = Crown(5.4f), [Coat.OldTrunk] = Trunk(8.6f), [Coat.OldCrown] = Crown(8.6f)
        };
        Land(Surface("ground"), Surface("peaks"), Surface("far"));
        Heart(Trunk(8.6f), Crown(8.6f));
        Wild(Trunk(6), Crown(6));
        Under(assets.Surface("bush").CreateMaterial(matte));
        Terraces(Surface("stones"));
        _brook = new(assets.Surface("fall"), assets.Surface("foam"));
        Grass(Surface("grass"));
        Mist(assets.Surface("mist"));
        Paint();
        _globals.SetTexture("lay", new TextureMap(_lay, WrapS: 33071, WrapT: 33071));
        _globals.SetTexture("veil", new TextureMap(Veil(), WrapS: 33071, WrapT: 33071, MinFilter: 9729));
    }

    private static Batch Still(Mesh mesh, params Instance[] at) => new(mesh, at) { StaticTransforms = true };
    private static readonly Instance[] Here = [new(Identity, Vector4.One)];

    private void Land(ShaderMaterial ground, ShaderMaterial far, ShaderMaterial leaves)
    {
        const int blocks = 8, cells = 36;
        const float cell = Size / (blocks * cells);
        for (int bz = 0; bz < blocks; bz++)
            for (int bx = 0; bx < blocks; bx++)
            {
                var vertices = new Vertex[(cells + 1) * (cells + 1)];
                for (int z = 0; z <= cells; z++)
                    for (int x = 0; x <= cells; x++)
                    {
                        float px = (bx * cells + x) * cell - Hill.Half, pz = (bz * cells + z) * cell - Hill.Half;
                        vertices[z * (cells + 1) + x] = new(new(px, Hill.Height(px, pz), pz), Hill.Normal(px, pz), Vector4.One, new(px, pz));
                    }
                _land.Add(Still(new Mesh(vertices, Weave(cells, cells)) { Shading = ground }, Here));
            }
        // Foothills and mountains stand around the north in rings that grow with distance.
        const int turns = 480, rings = 130;
        var ridges = new TerrainNoise(5, 0, new(420, 1, 3), new TerrainLayer(150, .28f, 3));
        // Crests that branch into smaller ones, as ice and water cut them.
        var crests = new TerrainNoise(12, 0, new(230, .62f, 4, true), new TerrainLayer(70, .2f, 4, true));
        float High(float x, float z)
        {
            float r = Sqrt(x * x + z * z), a = Atan2(x, -z);
            float north = Smooth(1.25f - Abs(a) / 1.7f), n = 1 - Abs(ridges.Height(x, z)) * 1.15f;
            float hills = 74 * Smooth((r - 95) / 190) * north * Max(.25f, n), snow = Smooth((r - 400) / 480) * north * (92 * Pow(Max(n, .1f), 1.3f) + 128 * Max(.2f, n + .2f) * crests.Height(x, z) - 30);
            hills += 26 * Smooth((r - 130) / 160) * north * (crests.Height(x * 1.7f, z * 1.7f) - .3f);
            float low = 22 * north - 34;
            return low + hills + snow - 30 * Smooth((r - 950) / 200);
        }
        var peaks = new Vertex[(turns + 1) * (rings + 1)];
        for (int j = 0; j <= rings; j++)
            for (int i = 0; i <= turns; i++)
            {
                float a = Tau * i / turns, r = 70 * Pow(16.5f, j / (float)rings), x = Sin(a) * r, z = -Cos(a) * r, d = r * .006f;
                var n = Vector3.Normalize(new(High(x - d, z) - High(x + d, z), 2 * d, High(x, z - d) - High(x, z + d)));
                peaks[j * (turns + 1) + i] = new(new(x, High(x, z), z), n, Vector4.One, default);
            }
        // A forest stands on the foothills, simple because nobody comes near.
        var random = new Random(88);
        List<Instance> pines = [], oaks = [];
        for (int i = 0; i < 16000 && pines.Count + oaks.Count < 7500; i++)
        {
            float a = -1.9f + 3.8f * random.NextSingle(), r = 84 + 230 * Pow(random.NextSingle(), 1.4f), x = Sin(a) * r, z = -Cos(a) * r, y = High(x, z);
            if (y is < -16 or > 78 || Max(Abs(x), Abs(z)) < 76 || ridges.Height(x * 5 + 90, z * 5) > .42f) continue;
            float size = (3.2f + 3.4f * random.NextSingle()) * (1 - Max(0, y - 40) / 90), tone = .6f + .6f * random.NextSingle();
            var list = random.NextSingle() < .35f + y / 60 ? pines : oaks;
            list.Add(new(CreateScale(size * .55f, size, size * .55f) * CreateRotationY(random.NextSingle() * 6) * CreateTranslation(x, y - .4f, z), new(tone * 1.05f, tone, tone * .85f, 1)));
        }
        Mesh pine = Models.Faraway(81, true).Mesh(leaves), oak = Models.Faraway(82, false).Mesh(leaves);
        foreach (var (mesh, list) in (ReadOnlySpan<(Mesh, List<Instance>)>)[(pine, pines), (oak, oaks)])
            foreach (var part in list.GroupBy(t => (int)Floor(Atan2(t.Model.M41, -t.Model.M43) * 2.5f))) _land.Add(Still(mesh, [.. part]) with { Passes = RenderPass.Color });
        _land.Add(Still(new Mesh(peaks, [.. Weave(turns, rings).Chunk(3).SelectMany(t => new[] { t[0], t[2], t[1] })]) { Shading = far }, Here) with { Passes = RenderPass.Color });
    }

    internal static uint[] Weave(int wide, int deep)
    {
        var indices = new uint[wide * deep * 6];
        for (int z = 0, at = 0; z < deep; z++)
            for (int x = 0; x < wide; x++)
            {
                uint a = (uint)(z * (wide + 1) + x), b = a + 1, c = a + (uint)wide + 1, d = c + 1;
                foreach (uint i in (ReadOnlySpan<uint>)[a, c, b, b, c, d]) indices[at++] = i;
            }
        return indices;
    }

    private static float Smooth(float t) => (t = Math.Clamp(t, 0, 1)) * t * (3 - 2 * t);

    /// <summary>The old tree on its seat, the bridge and the flags between them.</summary>
    private void Heart(ShaderMaterial trunk, ShaderMaterial crown)
    {
        var at = Hill.On(Hill.Heart);
        _marks.Add((1, Still(Models.Chautari().Mesh(_craft), new Instance(CreateTranslation(at), Vector4.One))));
        var raised = CreateTranslation(at + new Vector3(0, .8f, 0));
        _marks.Add((0, new(Models.OldTrunk().Mesh(trunk), [new(raised, Vector4.One)])));
        _marks.Add((0, new(Models.OldCrown().Mesh(crown), [new(raised, Vector4.One)])));
        var bend = Roads.Deck;
        _marks.Add((2, Still(_bridge, new Instance(CreateTranslation(bend), Vector4.One))));
        var strings = new Craft(33);
        Vector3 top = at + new Vector3(0, 6.4f, 0);
        foreach (var end in (ReadOnlySpan<Vector2>)[new(4.6f, 8.6f), new(-9.4f, 9.6f), new(-10, -.6f), new(4.4f, -1.4f)])
        {
            var foot = Hill.On(end);
            strings.With(Stuff.Wood, 0x8a6238);
            strings.Post(foot - new Vector3(0, .3f, 0), 3.6f, .06f, 7, .045f);
            Models.Flags(strings, top + Vector3.Normalize(foot - top) * new Vector3(2.2f, 0, 2.2f), foot + new Vector3(0, 3.2f, 0), .7f, .3f);
        }
        _marks.Add((0, new(strings.Mesh(_flag), Here)));
    }

    private void Wild(ShaderMaterial trunk, ShaderMaterial crown)
    {
        var random = new Random(7);
        List<Instance>[] trunks = [[], []], crowns = [[], []];
        List<Instance>[] rocks = [[], [], [], []];
        List<Vector2> taken = [];
        for (int i = 0; i < 9000 && taken.Count < 520; i++)
        {
            Vector2 at = new((random.NextSingle() * 2 - 1) * 71, (random.NextSingle() * 2 - 1) * 71);
            float inside = Hill.Inside(Hill.Lands, at);
            if (inside > -1.5f || Hill.ToStream(at.X, at.Y) < 3 || Hill.Normal(at.X, at.Y).Y < .72f || taken.Any(t => Vector2.DistanceSquared(t, at) < 6.5f)) continue;
            taken.Add(at);
            float size = .75f + .65f * random.NextSingle(), tone = random.NextSingle();
            int kind = random.NextSingle() < .55f ? 0 : 1;
            var place = CreateScale(size) * CreateRotationY(random.NextSingle() * 6) * CreateTranslation(Hill.On(at, -.1f));
            trunks[kind].Add(new(place, Vector4.One));
            crowns[kind].Add(new(place, new(Vector3.Lerp(new(.72f, .82f, .8f), new(1.25f, 1.08f, .7f), tone), 1)));
        }
        void Boulder(Vector3 at, float size)
        {
            float tone = .7f + .5f * random.NextSingle();
            var shape = new Vector3(.85f + .4f * random.NextSingle(), .62f + .3f * random.NextSingle(), .85f + .4f * random.NextSingle()) * size;
            rocks[random.Next(4)].Add(new(CreateScale(shape) * CreateRotationY(random.NextSingle() * 6) * CreateTranslation(at), new(tone, tone * (.96f + .06f * random.NextSingle()), tone * .95f, 1)));
        }
        // Boulders line the stream, pebbles lie between them, and big ones hold the lip of every fall.
        for (int i = 0; i < 900; i++)
        {
            float z = -60 + 118 * random.NextSingle(), side = random.Next(2) * 2 - 1, roll = random.NextSingle();
            bool large = i % 4 == 0;
            float off = large ? 1.75f + .8f * roll : 1.45f + 1.5f * roll, size = large ? .3f + .42f * random.NextSingle() * random.NextSingle() : .07f + .14f * random.NextSingle();
            Vector2 at = new(Hill.StreamX(z) + side * off, z);
            if (Abs(z - Hill.BridgeZ) < 1.5f && Abs(off) < 3.4f) size *= .4f;
            Boulder(Hill.On(at, size * .1f), size);
        }
        foreach (var fall in Hill.Falls)
            foreach (int s in (ReadOnlySpan<int>)[-1, 1])
                for (int k = 0; k < (fall.Drop > 4 ? 22 : 7); k++)
                {
                    float down = random.NextSingle(), ahead = -.2f + (fall.Drop > 4 ? 3.2f : 1.5f) * down, off = 1.35f + .55f * random.NextSingle();
                    var at = new Vector2(fall.Lip.X, fall.Lip.Z) + fall.Way * ahead + new Vector2(-fall.Way.Y, fall.Way.X) * s * off;
                    float size = .3f + .34f * random.NextSingle();
                    Boulder(Hill.On(at, -.05f), size);
                }
        foreach (var stone in Hill.Stones)
        {
            Hill.Stream.Sample(stone.X, stone.Y, out float level, out _, out _);
            Boulder(new(stone.X, level - stone.Z * .12f, stone.Y), stone.Z * 1.25f);
        }
        Mesh[] stems = [Models.Trunk(51, 5.4f, .24f, 4, false).Mesh(trunk), Models.Trunk(52, 6, .16f, 0, false).Mesh(trunk)];
        // Trees far from the camera have fewer and larger leaves, and so have those that only cast a shadow.
        Mesh Oak(int leaves, float size) => Models.Crown(53, 6.2f, 2.7f, leaves, size, 0x587f2f, 17, null, 1.1f).Mesh(crown);
        Mesh[] tops = [Oak(1500, .26f), Pine(9, .29f).Mesh(crown)], thin = [Oak(760, .35f), Pine(4, .5f).Mesh(crown)], shade = [Oak(170, .72f), Pine(2, .7f).Mesh(crown)];
        for (int kind = 0; kind < 2; kind++)
        {
            static (int, int) Cell(Instance t) => ((int)Floor(t.Model.M41 / 13), (int)Floor(t.Model.M43 / 13));
            _land.Add(new(stems[kind], [.. trunks[kind]]));
            _land.Add(new(shade[kind], [.. crowns[kind]]) { Passes = RenderPass.Shadow });
            foreach (var cell in crowns[kind].GroupBy(Cell)) _near.Add(new(new(tops[kind], [.. cell]) { Passes = RenderPass.Color }, thin[kind], 44));
        }
        for (int i = 0; i < 4; i++) _land.Add(Still(Models.Boulder(61 + i).Mesh(_craft), [.. rocks[i]]));
    }

    /// <summary>Dry walls that hold the terraces, laid stone by stone in uneven courses along every bank.</summary>
    private void Terraces(ShaderMaterial shading)
    {
        var random = new Random(77);
        var shapes = Enumerable.Range(0, 4).Select(i => Models.Cobble(300 + i, true).Mesh(shading)).ToArray();
        var plain = Enumerable.Range(0, 4).Select(i => Models.Cobble(300 + i, false).Mesh(shading)).ToArray();
        Dictionary<(int, int, int), List<Instance>> cells = [];
        for (int terrace = -4; terrace < 11; terrace++)
        {
            const float course = .25f;
            for (int row = 0; row < 17; row++)
                for (float x = -62 + random.NextSingle() * .4f; x < 62;)
                {
                    float wide = .26f + .34f * random.NextSingle() * (row == 0 ? 1.3f : 1);
                    if (Hill.Bank(terrace, x) is not { } bank || Hill.Inside(Hill.Lands, bank.At) < -7 || Hill.ToStream(x, bank.At.Y) < 2.5f)
                    {
                        x += .5f;
                        continue;
                    }
                    float y = bank.Low + .02f + course * (row + .5f);
                    // Follow the bank up to this course.
                    float low = bank.At.Y + 1.05f, high = bank.At.Y - 1.05f;
                    if (y > bank.High - .03f)
                    {
                        x += wide;
                        continue;
                    }
                    for (int i = 0; i < 9; i++)
                    {
                        float middle = (low + high) / 2;
                        if (Hill.Height(x, middle) < y) low = middle;
                        else high = middle;
                    }
                    Vector2 at = new(x, high);
                    var n = Hill.Normal(at.X, at.Y);
                    var face = Vector2.Normalize(new(n.X, n.Z));
                    x += wide * Max(Abs(face.Y), .35f);
                    if (random.NextSingle() < .035f || face.Y < .1f || n.Y > .83f) continue;
                    float tone = .5f + .5f * random.NextSingle(), warm = random.NextSingle() * 1.6f - .6f;
                    var place = CreateScale(wide * 1.03f, course * (.94f + .2f * random.NextSingle()), .34f) * CreateRotationX(-.2f - .5f * Max(0, n.Y - .6f) + .08f * (random.NextSingle() - .5f)) * CreateRotationY(Atan2(face.X, face.Y) + .12f * (random.NextSingle() - .5f))
                        * CreateTranslation(at.X + face.X * (.02f + .05f * random.NextSingle()), y, at.Y + face.Y * (.02f + .05f * random.NextSingle()));
                    var key = ((int)Floor(at.X / 15), (int)Floor(at.Y / 15), random.Next(shapes.Length));
                    if (!cells.TryGetValue(key, out var list)) cells[key] = list = [];
                    list.Add(new(place, new(tone * (1 + .1f * warm), tone, tone * (1.06f - .13f * warm), 1)));
                }
        }
        foreach (var (key, list) in cells) _near.Add(new(Still(shapes[key.Item3], [.. list]) with { Passes = RenderPass.Color }, plain[key.Item3], 44));
    }

    /// <summary>Bushes and ferns under the trees, along the stream and at the foot of the walls.</summary>
    private void Under(ShaderMaterial shading)
    {
        var random = new Random(15);
        Mesh[] kinds = [Models.Bush(71, false, 0x4d7a2c).Mesh(shading), Models.Bush(72, true, 0x5d8f33).Mesh(shading), Models.Bush(73, false, 0x557f31, 0xc8472f).Mesh(shading)];
        Dictionary<(int, int, int), List<Instance>> cells = [];
        void Put(Vector2 at, int kind, float size)
        {
            var key = ((int)Floor(at.X / 24), (int)Floor(at.Y / 24), kind);
            if (!cells.TryGetValue(key, out var list)) cells[key] = list = [];
            float tone = .75f + .5f * random.NextSingle();
            list.Add(new(CreateScale(size, size * (.8f + .4f * random.NextSingle()), size) * CreateRotationY(random.NextSingle() * 6) * CreateTranslation(Hill.On(at, -.04f)), new(tone * 1.05f, tone, tone * .85f, 1)));
        }
        for (int i = 0; i < 2600; i++)
        {
            Vector2 at = new((random.NextSingle() * 2 - 1) * 70, (random.NextSingle() * 2 - 1) * 70);
            if (Hill.Inside(Hill.Lands, at) > -1 || Hill.ToStream(at.X, at.Y) < 2.6f || Hill.Normal(at.X, at.Y).Y < .6f) continue;
            Put(at, random.Next(5) switch { 0 or 1 => 1, 2 => 2, _ => 0 }, .8f + 1.1f * random.NextSingle());
        }
        // Things grow where the scythe does not reach.
        for (int terrace = -4; terrace < 11; terrace++)
            for (float x = -50; x < 50; x += .5f + 2.6f * random.NextSingle() * random.NextSingle())
                if (Hill.Bank(terrace, x) is { } bank && Hill.Inside(Hill.Lands, bank.At) > -6 && Hill.ToStream(x, bank.At.Y) > 2.8f && Noise(x * .16f + terrace * 3) > .1f)
                    Put(bank.At + new Vector2(0, random.Next(4) == 0 ? -1.25f : 1.05f), random.Next(9) switch { < 6 => 1, 6 => 2, _ => 0 }, .45f + .5f * random.NextSingle());
        for (float z = -44; z < 46; z += .55f + 1.6f * random.NextSingle())
        {
            float side = random.Next(2) * 2 - 1;
            if (Abs(z - Hill.BridgeZ) > 2) Put(new(Hill.StreamX(z) + side * (2.5f + .8f * random.NextSingle()), z), 1, .5f + .5f * random.NextSingle());
        }
        foreach (var (key, list) in cells) _near.Add(new(new(kinds[key.Item3], [.. list]) { Passes = RenderPass.Color }));
        static float Noise(float x) => Sin(x * 1.7f) * .6f + Sin(x * 4.1f + 2) * .4f;
    }

    private static Craft Pine(int needles, float size)
    {
        var c = new Craft(54);
        // Whorls of boughs that hang at the tips.
        for (int row = 0; row < 13; row++)
        {
            float t = row / 13f, reach = 1.8f * Pow(1 - t, .8f) + .14f, y = 1.3f + 5.3f * t;
            int boughs = 9 - row / 3;
            for (int b = 0; b < boughs; b++)
            {
                float a = b * Tau / boughs + row * .7f + c.Wobble(.2f), length = reach * c.Next(.78f, 1.08f);
                for (int k = 0; k < needles; k++)
                {
                    float out_ = (k + .6f) / needles, r = length * out_, side = c.Wobble(.26f) * (1.1f - out_) * length;
                    Vector3 at = new(Cos(a) * r - Sin(a) * side, y + .1f - .42f * out_ * out_ * reach + c.Wobble(.05f), Sin(a) * r + Cos(a) * side);
                    c.Open = Math.Clamp(.16f + .8f * out_ * (.75f + .4f * t), 0, 1);
                    c.With(Stuff.Leaf, 0x3f6a35, .2f);
                    c.Leaf(at, new(0, y - .7f, 0), size * (1 - .35f * t));
                }
            }
        }
        return c;
    }

    private void Grass(ShaderMaterial shading)
    {
        var random = new Random(9);
        Mesh Tuft(bool flower, bool simple)
        {
            List<Vertex> vertices = [];
            List<uint> indices = [];
            for (int i = 0; i < 7; i++)
            {
                float a = Tau * i / 7 + random.NextSingle(), lean = .08f + .2f * random.NextSingle(), high = .24f + .26f * random.NextSingle(), away = .22f * Sqrt(random.NextSingle());
                Vector3 way = new(Cos(a), 0, Sin(a)), side = new Vector3(-way.Z, 0, way.X) * .022f, foot = way * away;
                uint first = (uint)vertices.Count;
                var n = Vector3.Normalize(new Vector3(0, 1, 0) + way * .5f);
                void Put(Vector3 p, float tip) => vertices.Add(new(p, n, new(1, 1, 1, tip), default));
                if (simple)
                {
                    Put(foot - side * 1.6f, 0);
                    Put(foot + side * 1.6f, 0);
                    Put(foot + way * lean + new Vector3(0, high, 0), 1);
                    indices.AddRange([first, first + 1, first + 2]);
                    goto Bloom;
                }
                Put(foot - side, 0);
                Put(foot + side, 0);
                Put(foot + way * lean * .4f + side * .8f + new Vector3(0, high * .6f, 0), .6f);
                Put(foot + way * lean * .4f - side * .8f + new Vector3(0, high * .6f, 0), .6f);
                Put(foot + way * lean + new Vector3(0, high, 0), 1);
                indices.AddRange([first, first + 1, first + 2, first, first + 2, first + 3, first + 3, first + 2, first + 4]);
            Bloom:
                if (!flower || i % 2 != 0) continue;
                first = (uint)vertices.Count;
                var head = foot + way * lean + new Vector3(0, high + .02f, 0);
                var petal = i % 4 == 0 ? new Vector3(.95f, .36f, .02f) : new Vector3(.98f, .72f, .1f);
                for (int k = 0; k < 5; k++) vertices.Add(new(head + new Vector3(Cos(k * Tau / 5) * .055f, .012f * (k % 2), Sin(k * Tau / 5) * .055f), Vector3.UnitY, new(petal, 1), new(1, 0)));
                indices.AddRange([first, first + 1, first + 2, first, first + 2, first + 3, first, first + 3, first + 4]);
            }
            return new([.. vertices], [.. indices]) { Shading = shading };
        }
        Dictionary<(int, int, int), List<Instance>> cells = [];
        Mesh[] kinds = [Tuft(false, false), Tuft(false, false), Tuft(true, false)], plain = [Tuft(false, true), Tuft(false, true), Tuft(true, true)];
        for (int i = 0, made = 0; i < 200000 && made < 34000; i++)
        {
            Vector2 at = new((random.NextSingle() * 2 - 1) * 46, (random.NextSingle() * 2 - 1) * 46);
            if (Hill.Inside(Hill.Lands, at) < -5 || Hill.ToStream(at.X, at.Y) < 2.6f || Hill.Normal(at.X, at.Y).Y < .7f || Vector2.Distance(at, Hill.Heart) < 4) continue;
            made++;
            // Flowers grow in patches.
            bool bloom = Sin(at.X * .7f) + Sin(at.Y * .6f + at.X * .2f) > 1.05f && random.Next(3) == 0;
            // It stands higher along the edges of the terraces, where nobody mows.
            float edge = Smooth((.985f - Hill.Normal(at.X, at.Y).Y) / .1f), size = .62f + .6f * random.NextSingle() + .4f * edge;
            var key = ((int)Floor(at.X / 13), (int)Floor(at.Y / 13), bloom ? 2 : random.Next(2));
            if (!cells.TryGetValue(key, out var list)) cells[key] = list = [];
            float tone = .85f + .3f * random.NextSingle();
            list.Add(new(CreateScale(size) * CreateRotationY(random.NextSingle() * 6) * CreateTranslation(Hill.On(at, -.02f)), new(tone, tone, tone * .95f, 78)));
        }
        foreach (var (key, list) in cells) _near.Add(new(new(kinds[key.Item3], [.. list]) { Passes = RenderPass.Color }, plain[key.Item3], 24));
    }

    private void Mist(SurfaceShader shader)
    {
        const int cells = 80;
        const float reach = 104;
        for (int layer = 0; layer < 4; layer++)
        {
            float above = .35f + layer * 1.15f;
            var vertices = new Vertex[(cells + 1) * (cells + 1)];
            for (int z = 0; z <= cells; z++)
                for (int x = 0; x <= cells; x++)
                {
                    float px = (2f * x / cells - 1) * reach, pz = (2f * z / cells - 1) * reach, ground = 0;
                    // The sheet lies over the terraces without following each step.
                    for (int k = 0; k < 9; k++) ground += Hill.Height(px + (k % 3 - 1) * 2.6f, pz + (k / 3 - 1) * 2.6f) / 9;
                    float rim = Smooth((ground + 8) / 9) * Smooth((100 - Max(Abs(px), Abs(pz))) / 26);
                    vertices[z * (cells + 1) + x] = new(new(px, Max(ground, -9) + above, pz), Vector3.UnitY, new(1, 1, 1, rim), default);
                }
            var look = shader.CreateMaterial(new PbrMaterial(Vector4.One, 0, 1), new MaterialState { Blend = MaterialBlend.Mix, Order = layer, Fog = false })
                .With("sheet", new Vector4(layer, above, 0, .74f - .08f * layer));
            _mist.Add(new(new Mesh(vertices, Weave(cells, cells)) { Shading = look }, Here) { Passes = RenderPass.Transparent, SoftDistance = 1.6f, StaticTransforms = true });
        }
        // Clouds fill the valley below.
        for (int layer = 0; layer < 2; layer++)
        {
            Vector3 Corner(int k) => new((k % 2 * 2 - 1) * 1300, -13 + 2.5f * layer, (k / 2 * 2 - 1) * 1300);
            var look = shader.CreateMaterial(new PbrMaterial(Vector4.One, 0, 1), new MaterialState { Blend = MaterialBlend.Mix, Order = layer - 5 })
                .With("sheet", new Vector4(8 + layer, 0, 1, .85f));
            _mist.Add(new(new Mesh([.. Enumerable.Range(0, 4).Select(k => new Vertex(Corner(k), Vector3.UnitY, Vector4.One, default))], [0, 2, 1, 1, 2, 3]) { Shading = look }, Here)
                { Passes = RenderPass.Transparent, SoftDistance = 6, StaticTransforms = true });
        }
    }

    private static Atlas Veil()
    {
        const int size = 128;
        var pixels = new byte[size * size * 4];
        for (int z = 0; z < size; z++)
            for (int x = 0; x < size; x++)
                for (int land = 1; land <= 3; land++)
                    pixels[(z * size + x) * 4 + land - 1] = (byte)Math.Clamp((Hill.Inside(land, new((x + .5f) / size * Size - Hill.Half, (z + .5f) / size * Size - Hill.Half)) / 32 + .5f) * 255, 0, 255);
        return new(size, size, pixels);
    }

    // What the hill is like without the village: wet beside the stream, bare around the old tree.
    private void Paint()
    {
        for (int z = 0; z < MapSize; z++)
            for (int x = 0; x < MapSize; x++)
            {
                Vector2 at = Place(x, z);
                float wet = Smooth((3.3f - Hill.ToStream(at.X, at.Y)) / 1.5f), bare = Smooth((5.6f - Vector2.Distance(at, Hill.Heart)) / 1.2f);
                int i = (z * MapSize + x) * 4;
                (_wild[i + 1], _wild[i + 2], _wild[i + 3]) = ((byte)(bare * 190), (byte)(wet * 255), (byte)(Max(wet, bare) * 255));
            }
    }
    private static Vector2 Place(int x, int z) => new((x + .5f) / MapSize * Size - Hill.Half, (z + .5f) / MapSize * Size - Hill.Half);

    private void Brush(Vector2 at, float radius, float soft, int channel, float strength = 1)
    {
        float cell = Size / MapSize;
        int x0 = (int)((at.X - radius - soft + Hill.Half) / cell), x1 = (int)((at.X + radius + soft + Hill.Half) / cell), z0 = (int)((at.Y - radius - soft + Hill.Half) / cell), z1 = (int)((at.Y + radius + soft + Hill.Half) / cell);
        for (int z = Math.Max(z0, 0); z <= Math.Min(z1, MapSize - 1); z++)
            for (int x = Math.Max(x0, 0); x <= Math.Min(x1, MapSize - 1); x++)
            {
                float amount = Math.Clamp((radius + soft - Vector2.Distance(at, Place(x, z))) / (soft + .001f), 0, 1) * strength;
                ref byte value = ref _lay.Pixels[(z * MapSize + x) * 4 + channel];
                value = Math.Max(value, (byte)(amount * 255));
            }
    }

    private static Matrix4x4 Stand(Piece p) => CreateRotationY(p.Angle) * CreateTranslation(p.At.X, p.Floor, p.At.Y);
    private Mesh[] Model(Kind kind, int id) => kind == Kind.House ? [_houses[id % 3]] : _models[kind];

    /// <summary>Whatever stands still is kept from one frame to the next, until somebody builds.</summary>
    private void Rebuild(ProjectGame game)
    {
        _village.Clear();
        Array.Copy(_wild, _lay.Pixels, _wild.Length);
        Dictionary<Mesh, List<Instance>> still = [];
        void Add(Mesh mesh, Matrix4x4 at, Vector4 color)
        {
            if (!still.TryGetValue(mesh, out var list)) still[mesh] = list = [];
            list.Add(new(at, color));
        }
        foreach (var p in game.Pieces)
        {
            float reach = Rules.Reach(p.Kind);
            Brush(p.At, reach * .92f, .5f, 3);
            if (p.Kind is not Kind.Field and not Kind.Tree) Brush(p.At, reach * .8f, 1.1f, 1, .75f);
            foreach (var step in p.Road)
            {
                Brush(step, .34f, .5f, 1);
                Brush(step, .42f, .35f, 3);
            }
            if (p.Ditch is { } ditch)
                foreach (var step in ditch)
                {
                    Brush(step, .3f, .4f, 2, .7f);
                    Brush(step, .4f, .3f, 3);
                }
            if (game.Tick - p.Tick < Popping || !Whole(game.Raid, p)) continue;
            foreach (var mesh in Model(p.Kind, p.Id)) Add(mesh, Stand(p), Vector4.One);
        }
        foreach (var p in game.Pieces)
            foreach (var (mesh, at) in Steps(p)) if (game.Tick - p.Tick >= Popping + 60) Add(mesh, at, Vector4.One);
        foreach (var (mesh, list) in still) _village.Add(new(mesh, [.. list]) { StaticTransforms = true });
        _lay.MarkPixelsChanged();
    }

    // Slabs on level ground and stairs on the banks.
    private IEnumerable<(Mesh Mesh, Matrix4x4 At)> Steps(Piece p)
    {
        float passed = 0, next = .2f;
        for (int i = 1; i < p.Road.Length; i++)
        {
            var (a, b) = (p.Road[i - 1], p.Road[i]);
            float length = Vector2.Distance(a, b);
            if (length < .01f) continue;
            var way = (b - a) / length;
            for (; next < passed + length;)
            {
                var at = a + way * (next - passed);
                float slope = Abs(Hill.Height(at + way * .4f) - Hill.Height(at - way * .4f)) / .8f;
                bool steep = slope > .28f;
                next += steep ? .3f : .66f;
                if (Abs(at.Y - Roads.Deck.Z) < 1.2f && Abs(at.X - Roads.Deck.X) < 3.3f) continue;
                int roll = (int)(Abs(at.X * 7.3f + at.Y * 13.1f) * 10);
                if (steep) yield return (_stair, CreateRotationY(Atan2(way.X, way.Y)) * CreateTranslation(Hill.On(at, .02f)));
                else
                {
                    var side = new Vector2(way.Y, -way.X) * ((roll % 7 - 3) * .05f);
                    float size = .62f + roll % 5 * .05f;
                    yield return (_slabs[roll % 4], CreateScale(size, .9f, size * .85f) * CreateRotationY(roll) * CreateTranslation(Hill.On(at + side, -.015f)));
                }
            }
            passed += length;
        }
    }

    private Mesh Ditch(Piece p)
    {
        if (_ditches.TryGetValue(p.Id, out var known)) return known;
        var c = new Craft(p.Id);
        var line = p.Ditch!;
        for (int i = 1; i < line.Length; i++)
        {
            var (a, b) = (line[i - 1], line[i]);
            var way = Vector2.Normalize(b - a);
            Vector2 side = new Vector2(-way.Y, way.X) * .2f;
            c.With(Stuff.Water, 0x35605c);
            c.Face([Hill.On(a - side, .07f), Hill.On(a + side, .07f), Hill.On(b + side, .07f), Hill.On(b - side, .07f)], .5f, Vector3.UnitY);
            foreach (int s in (ReadOnlySpan<int>)[-1, 1])
            {
                c.With(Stuff.Stone, 0x978b7a, .16f);
                var at = Hill.On((a + b) / 2 + side * s * 1.55f, .04f);
                using (c.Move(at.X, at.Y, at.Z, Atan2(way.X, way.Y))) c.Box(default, new(.2f, .22f, .43f), .05f, .03f);
            }
        }
        return _ditches[p.Id] = c.Mesh(_craft);
    }

    private void Loose(Mesh mesh, Matrix4x4 at, Vector4 color) => _loose.Add((mesh, new(at, color)));

    private void Flush(Scene scene)
    {
        foreach (var group in _loose.GroupBy(l => l.Mesh))
        {
            int count = group.Count();
            if (!_moving.TryGetValue((group.Key, count), out var instances)) _moving[(group.Key, count)] = instances = new(count);
            int i = 0;
            foreach (var (_, instance) in group) instances[i++] = instance;
            scene.Batches.Add(instances.Bind(group.Key));
        }
        _loose.Clear();
        if (_moving.Count > 600) _moving.Clear();
    }

    /// <summary>A piece drops in, long and thin, sits down flat, and springs back. Returns its height above the ground and its shape.</summary>
    private static (float Up, float Tall, float Wide) Drop(float age)
    {
        const float fall = 13;
        if (age < fall)
        {
            float t = age / fall;
            return (5.5f * (1 - t * t), 1.12f + .22f * t, .62f + .24f * t);
        }
        float s = age - fall, spring = Exp(-s * .15f) * Cos(s * .42f);
        return (0, 1 - .36f * spring, 1 + .2f * spring);
    }

    // Quick up, a little too far, and back.
    private static float Bounce(float t) => t <= 0 ? 0 : t >= 1 ? 1 : 1 - Exp(-6.5f * t) * Cos(11 * t);

    public Scene Draw(ProjectGame game, float blend, float aspect, double seconds)
    {
        var camera = game.View(blend);
        float time = (float)seconds, hour = game.Hour(blend), tick = game.Tick - 1 + blend;
        var sky = Sky.At(299 * 0 + hour, new SkyWeather(.08f, .2f));
        float night = Smooth((hour < 12 ? 6.9f - hour : hour - 17.15f) / 1.1f);
        var light = sky.Ambient * 1.05f + sky.SunLight * Max(.12f, sky.LightDirection.Y) * .55f;
        light *= Vector3.Lerp(new(.98f, 1, 1.05f), new(.16f, .2f, .32f), night);
        float exposure = Pow(2, .95f * night - .02f - sky.Exposure);
        var haze = Vector3.Clamp(Tone(light * .82f / exposure), Vector3.Zero, Vector3.One);
        var scene = new Scene
        {
            ViewProjection = camera.ViewProjection(aspect, game.Raid == null ? .5f : .07f, 1900),
            Lighting = new(Identity, new(camera.Eye, time), new(Vector3.UnitY, 1), default, new(haze, 0)),
            HazeAway = haze, HazeGlow = Vector3.Zero,
            SunShadows = new SunShadows { Distance = 130, Cascades = 3, Resolution = 2048, Softness = .06f, ContactLength = 0 },
            Wind = WindField.Steady(new(2.6f, .9f), .85f, seconds, seed: 3, gustSize: 13),
            Globals = _globals,
            Bloom = new Bloom(1.1f, .5f, .7f),
            AmbientOcclusion = new AmbientOcclusion(1.2f, 1.25f, 6) { HalfResolution = true },
            Temporal = new(.9f) { ShareDepth = true },
            Lens = new Lens(1, 0, .16f),
            Grading = new ColorGrading(.1f - .3f * night, 0, 1.1f, 1.08f) { Lift = new(0, .002f, .008f), Gain = new(1.02f, 1, .97f) },
            Atmosphere = new Atmosphere
            {
                Density = .0021f + .0012f * night, Height = 4, Falloff = .045f, Anisotropy = .6f, Distance = 190, HalfResolution = true, SunIntensity = 1.5f * (1 - .6f * night),
                Ambient = light * (.3f + .5f * night), LocalLights = .5f,
                Clouds = new CloudLayer { Coverage = .31f, Base = 150, Thickness = 40, FeatureSize = 70, Wind = new(3.2f, 1.2f), Density = .05f, Shadow = .62f * (1 - night) }
            },
        };
        sky.Apply(scene, .12f + .5f * Smooth((hour - 15) / 2) * (1 - night) - .32f * night);
        float open = game.Lands - 1 + Smooth((tick - game.LandTick) / 170);
        if (game.LandTick < 0) open = game.Lands;
        _globals["mood"] = new(night, time, Math.Clamp(open, 1, 3), exposure);
        _globals["vapor"] = new(light, 1);

        var key = (game.Pieces.Count, game.Pieces.Count == 0 ? -1 : game.Pieces[^1].Id, game.Pieces.Count == 0 ? 0 : (int)Min(game.Tick - game.Pieces[^1].Tick, Popping + 60) / Popping, Hurt(game));
        if (key != _built)
        {
            _built = key;
            Rebuild(game);
        }
        scene.Batches.AddRange(_land);
        foreach (var group in _near) group.AppendVisible(scene, camera.Eye);
        scene.Batches.AddRange(_village);
        foreach (var (which, batch) in _marks) if (game.Raid is not { } raid || Whole(raid, null, which)) scene.Batches.Add(batch);
        Pieces(game, scene, tick, time);
        People(game, blend, time);
        Birds(time, night);
        Hand(game, tick, time);
        Lamps(game, scene, tick, night, time);
        Dream(game, scene, camera, blend, tick, time, exposure);
        Flush(scene);
        Smoke(game, scene, time);
        Bursts(game, scene, tick, time);
        _brook.Draw(scene, camera.Eye, blend, time);
        scene.Batches.AddRange(_mist);
        scene.SortTransparent(camera.Eye);
        _interface.Draw(scene, game, aspect, tick, camera);
        return scene;
    }

    private static Vector3 Tone(Vector3 c) => new(Pow(c.X, 1 / 2.2f), Pow(c.Y, 1 / 2.2f), Pow(c.Z, 1 / 2.2f));

    private void Pieces(ProjectGame game, Scene scene, float tick, float time)
    {
        float year = game.Phase is Phase.Feast or Phase.Free ? 1 : game.Marigolds / (float)ProjectGame.Goal;
        foreach (var p in game.Pieces)
        {
            float age = tick - p.Tick;
            // Water runs out of a broken field, and what hung between two houses is gone.
            if (Share(game.Raid, p) < .85f) continue;
            if (game.Tick - p.Tick < Popping)
            {
                var (up, tall, wide) = Drop(age);
                var at = CreateScale(wide, tall, wide) * Stand(p) * CreateTranslation(0, up, 0);
                foreach (var mesh in Model(p.Kind, p.Id)) Loose(mesh, at, Vector4.One);
            }
            if (game.Tick - p.Tick < Popping + 60)
            {
                // The path is laid stone by stone, from the new door.
                int i = 0;
                foreach (var (mesh, at) in Steps(p))
                {
                    float up = Bounce((age - 14 - i++ * 1.6f) / 26);
                    if (up > .01f) Loose(mesh, CreateScale(up) * at, Vector4.One);
                }
            }
            Extra(p, age, time);
            if (p.Kind != Kind.Field) continue;
            bool wet = p.Ditch != null;
            float full = Smooth((age - 50) / 140), grown = Smooth((age - 90) / 700);
            if (wet && age > 24)
            {
                scene.Batches.Add(new(Ditch(p), Here) { StaticTransforms = true });
                if (full > .02f) Loose(_water, CreateScale(1, full, 1) * Stand(p), Vector4.One);
            }
            var color = Vector3.Lerp(new(.78f, 1.12f, .62f), new(1.75f, 1.18f, .42f), Smooth(year * 1.3f - .3f));
            if (!wet) color = Vector3.Lerp(color, new(1.5f, 1.05f, .6f), .6f);
            if (age > 30) Loose(_rice, CreateScale(1, (.16f + grown * (wet ? .84f : .5f)) * Min(1, (age - 30) / 40), 1) * Stand(p), new(color, 1));
        }
    }

    private (Mesh? Solid, Mesh? Cloth) Made(Piece p)
    {
        if (_finds.TryGetValue(p.Id, out var known) && _findFor[p.Id] == p) return known;
        var (solid, cloth) = Finds.Build(p);
        _findFor[p.Id] = p;
        return _finds[p.Id] = (solid.Triangles > 0 ? solid.Mesh(_craft) : null, cloth?.Mesh(_flag));
    }
    private readonly Dictionary<int, Piece> _findFor = [];

    /// <summary>What a piece and its neighbor made of each other appears a moment after the piece itself.</summary>
    private void Extra(Piece p, float age, float time)
    {
        if (p.Find is not { } find || age < 40) return;
        float up = Bounce((age - 40) / 34);
        if (find == Find.Swing && p.With != null)
        {
            var (house, tree) = p.Kind == Kind.House ? (p, p.With) : (p.With, p);
            // A branch points along the house, and the swing hangs from it.
            var way = Vector2.Normalize(house.At - tree.At);
            var side = new Vector2(-way.Y, way.X);
            var at = tree.At + side * 1.25f + way * .5f;
            float ground = Hill.Height(at);
            Loose(_swing, CreateScale(up) * CreateRotationX(.42f * Sin(time * 1.9f + p.Id)) * CreateRotationY(Atan2(side.Y, side.X)) * CreateTranslation(at.X, ground + 3.2f, at.Y), Vector4.One);
            return;
        }
        var (solid, cloth) = Made(p);
        var middle = CreateTranslation(0, 0, 0);
        if (up < .999f || age < 120)
        {
            var foot = new Vector3(p.At.X, p.Floor, p.At.Y);
            middle = CreateTranslation(-foot) * CreateScale(.6f + .4f * up, up, .6f + .4f * up) * CreateTranslation(foot);
        }
        if (solid != null) Loose(solid, middle, Vector4.One);
        if (cloth != null) Loose(cloth, middle, Vector4.One);
    }

    private static readonly ParticleEffect Dust = new()
    {
        Capacity = 60, Bursts = [new(0, 34)], Duration = .1f, Lifetime = new(.5f, 1.1f), Shape = ParticleShape.Disc, ShapeSize = new(1.9f), Spread = 1.35f, Speed = new(1.6f, 3.6f), Gravity = new(0, -.6f, 0), Drag = 2.6f,
        Size = new(.35f, .8f), SizeCurve = ParticleCurve.Line(.6f, 2), Opacity = new(.42f, .3f, .12f, 0), StartColor = new(.75f, .64f, .5f), EndColor = new(.8f, .74f, .65f), Look = ParticleLook.Lit
    };
    private static readonly ParticleEffect Gleam = new()
    {
        Capacity = 420, Rate = 130, Duration = 2.4f, Lifetime = new(1.2f, 2.6f), Shape = ParticleShape.Disc, ShapeSize = new(3.2f), Spread = .5f, Speed = new(1.2f, 4.4f), Gravity = new(0, .5f, 0), Drag = .8f,
        Size = new(.09f, .24f), Opacity = new(0, 1, .7f, 0), StartColor = new(1, .62f, .16f), EndColor = new(1, .36f, .05f), Look = ParticleLook.Glow
    };

    /// <summary>Dust where a piece lands, and gold in the mist where the hill opens.</summary>
    private void Bursts(ProjectGame game, Scene scene, float tick, float time)
    {
        int last = game.Pieces.Count > 0 ? game.Pieces[^1].Id : -1;
        if (last >= 0 && game.Pieces[^1] is var p && tick - p.Tick is >= 13 and < 80 && _dusty != p.Tick)
        {
            _dusty = p.Tick;
            _dust.Clear();
            _dust.Add(new(Dust, (uint)p.Id + 900, new(p.At.X, p.Floor + .2f, p.At.Y), (p.Tick + 13) / 60f));
        }
        float since = tick - game.LandTick;
        if (since is >= 0 and < 330 && _burstLand != game.LandTick)
        {
            _burstLand = game.LandTick;
            _burst.Clear();
            for (int i = 0; i < 420 && _burst.Count < 9; i++)
            {
                // Along the old edge, and inside the new one.
                float a = i * 2.4f, r = 8 + i * .1f;
                Vector2 at = Hill.Heart + new Vector2(Cos(a), Sin(a)) * r;
                if (Hill.Inside(game.Lands, at) < 2 || Abs(Hill.Inside(game.Lands - 1, at) + 2) > 1.6f || _burst.Any(b => Vector2.Distance(new(b.Position.X, b.Position.Z), at) < 5)) continue;
                _burst.Add(new(Gleam.Brighten(1.5f), (uint)(800 + i), Hill.On(at, .8f), game.LandTick / 60f));
            }
        }
        if (since is < 0 or > 330) _burst.Clear();
        foreach (var dust in _dust.Concat(_burst))
        {
            if (time < dust.Time) continue;
            float turn = time * 1.3f + dust.Seed;
            dust.Wind = dust.Effect.Look == ParticleLook.Glow ? new Vector3(Cos(turn), .7f, Sin(turn)) * 3.2f : default;
            dust.Advance(time);
            dust.Draw(scene);
        }
    }

    private static readonly uint[] Shirts = [0xc8372d, 0xe28a1f, 0x2f6fa8, 0x3d8a5a, 0xd9447a, 0xe9dfcb, 0x7a4a8c, 0x1f8a8a], Trousers = [0xe8dfd0, 0x4a4a55, 0x6b4a33, 0x8c2f2f, 0x39506b];

    private void People(ProjectGame game, float blend, float time)
    {
        foreach (var who in game.People)
        {
            if (who.At == default) continue;
            var at = Vector2.Lerp(who.Last, who.At, blend);
            float turn = who.LastFacing + IEEERemainder(who.Facing - who.LastFacing, Tau) * blend, stride = who.LastStride + (who.Stride - who.LastStride) * blend, pace = who.LastPace + (who.Pace - who.LastPace) * blend;
            int seed = who.Seed;
            float size = .92f + seed % 5 * .035f;
            if (seed % 11 == 4) size = .66f;
            float hop = Abs(Sin(stride)) * .035f * pace;
            bool dance = who.Dancing;
            if (dance) hop = Abs(Sin(stride)) * .13f;
            float up = float.Lerp(who.LastUp, who.Up, blend), spin = float.Lerp(who.LastSpin, who.Spin, blend);
            bool panic = who.Scared > 0 || up > 0;
            var root = CreateScale(size) * CreateRotationX(spin) * CreateRotationY(turn) * CreateTranslation(at.X, Roads.Foot(at) + .57f * size + hop + up, at.Y);
            float breath = Sin(time * 1.7f + seed) * .01f;
            Vector4 shirt = new(Craft.Hex(Shirts[seed % Shirts.Length]), 1), legs = new(Craft.Hex(Trousers[seed / 3 % Trousers.Length]), 1), sash = new(Craft.Hex(Shirts[(seed + 3) % Shirts.Length]), 1);
            var body = CreateTranslation(0, .02f + breath, 0) * CreateRotationX(.05f * pace) * CreateRotationZ(dance ? .1f * Sin(stride) : .03f * Sin(stride) * pace) * root;
            Loose(_body[0], body, seed % 2 == 0 ? shirt : legs with { W = 1 });
            Loose(_body[1], body, sash);
            var head = CreateRotationY(.25f * Sin(time * .6f + seed) * (1 - pace)) * CreateTranslation(0, .54f, 0) * body;
            Loose(_body[2], head, Vector4.One);
            if (seed % 3 != 1) Loose(_body[3], head, seed % 2 == 0 ? sash : shirt);
            bool carries = seed % 5 == 2 && !dance;
            if (who.Marching)
            {
                // Everybody in the procession carries a lamp in both hands.
                Loose(_diyo, CreateScale(1.25f) * CreateTranslation(0, .3f, .34f) * body, Vector4.One);
            }
            if (carries) Loose(_body[6], body, Vector4.One);
            foreach (int s in (ReadOnlySpan<int>)[-1, 1])
            {
                float swing = Sin(stride) * s;
                Loose(_body[4], CreateRotationX(swing * .55f * pace) * CreateTranslation(s * .085f, -.04f, 0) * root, legs);
                float raise = panic ? 2.5f + .5f * Sin(time * 17 + s * 2 + seed) : dance ? 2.3f + .4f * Sin(stride * 2 + s) : 0;
                Loose(_body[5], CreateRotationX(who.Marching ? -1.25f : -swing * .5f * pace * (dance || panic ? .3f : 1)) * CreateRotationZ(s * (who.Marching ? -.35f : .12f + raise)) * CreateTranslation(s * .2f, .4f, 0) * body, seed % 2 == 0 ? shirt : legs);
            }
        }
    }

    private void Birds(float time, float night)
    {
        if (night > .5f) return;
        for (int i = 0; i < 7; i++)
        {
            float a = time * .16f + i * .22f + (i % 2) * .08f, r = 21 + 2.4f * (i % 3);
            Vector3 at = new(3 + Cos(a) * r, 21.5f + Sin(time * .31f + i) * 1.4f, -9 + Sin(a) * r * .7f);
            float flap = Sin(time * 9 + i * 2) * Smooth(Sin(time * .7f + i) + .6f);
            Loose(_bird, CreateScale(1.15f - .25f * Abs(flap), 1, 1) * CreateRotationZ(.35f + .1f * flap) * CreateRotationY(-a + PI) * CreateTranslation(at), Vector4.One);
        }
    }

    // The piece in the hand floats where it would stand, with the path it would get.
    private void Hand(ProjectGame game, float tick, float time)
    {
        var want = Vector4.Zero;
        if (game.Held >= 0 && game.Held < game.Hand.Count && game.Spot is { } at)
        {
            var kind = game.Hand[game.Held].Kind;
            bool good = game.Refusal == null;
            float beat = 1.15f + .3f * Sin(time * 4.2f);
            var color = good ? new Vector4(beat, beat, beat, .8f) : new(1, .5f, .45f, .2f);
            float turn = _handTurn += IEEERemainder(game.HeldTurn * PI / 4 - _handTurn, Tau) * .28f;
            var place = CreateRotationY(turn) * CreateTranslation(at.X, Rules.Ground(at, Rules.Reach(kind)).High + .22f + .06f * Sin(time * 3), at.Y);
            foreach (var mesh in Model(kind, game.NextId)) Loose(mesh, place, color);
            if (kind == Kind.Field) Loose(_rice, CreateScale(1, .5f, 1) * place, color * new Vector4(.8f, 1.1f, .6f, 1));
            want = new(at.X, at.Y, Rules.Reach(kind) + .3f, good ? 1 : 0);
            if (good)
            {
                var now = (at, game.HeldTurn, game.Pieces.Count, kind);
                if (now != _previewed) (_preview, _previewed) = (Roads.Preview(kind, at, game.HeldTurn, game.Pieces), now);
                float passed = 0;
                for (int i = 1; i < _preview.Length; i++)
                {
                    float length = Vector2.Distance(_preview[i - 1], _preview[i]);
                    if ((int)((passed + length) / .8f) != (int)(passed / .8f))
                    {
                        // Light runs along the stones from the door.
                        float run = Pow(.5f + .5f * Sin(passed * .7f - time * 5), 3), glow = 1.3f + 1.6f * run;
                        var foot = new Vector3(_preview[i].X, Roads.Foot(_preview[i]) + .05f + .05f * run, _preview[i].Y);
                        Loose(_slabs[i % 4], CreateScale(.5f, .8f, .45f) * CreateRotationY(i) * CreateTranslation(foot), new(glow, glow, glow * .85f, .8f));
                    }
                    passed += length;
                }
            }
        }
        _spotShown = want;
        _globals["mark"] = _spotShown;
    }
    private float _handTurn;

    private void Lamps(ProjectGame game, Scene scene, float tick, float night, float time)
    {
        List<LocalLight> lights = [];
        var warm = new Vector3(1, .52f, .2f) * .62f;
        if (night > .05f)
            foreach (var p in game.Pieces)
            {
                if (p.Kind is Kind.Field or Kind.Tree || lights.Count >= 26 || Share(game.Raid, p) < .6f) continue;
                var door = p.At + p.Out * (Rules.Reach(p.Kind) - .5f);
                float flicker = .92f + .08f * Sin(time * 7 + p.Id * 3);
                lights.Add(LocalLight.Point(new(door.X, p.Floor + 1.7f, door.Y), warm * night * flicker * (p.Kind is Kind.Pagoda or Kind.Stupa ? 1.5f : .8f), 7.5f));
            }
        bool feast = game.Phase == Phase.Feast, after = game.Phase == Phase.Free && night > .3f;
        if (feast || after)
        {
            float since = feast ? game.Since : 5000;
            int i = 0;
            void Lamp(Vector3 at)
            {
                float up = Bounce((since - 330 - i++ * 1.15f) / 20);
                if (up > .02f) Loose(_diyo, CreateScale(up * 1.15f) * CreateTranslation(at), Vector4.One);
            }
            for (int ring = 0; ring < 2; ring++)
                for (int k = 0; k < 34 - ring * 10; k++)
                {
                    float a = Tau * k / (34 - ring * 10), r = ring == 0 ? 3.45f : 2.42f;
                    Lamp(Hill.On(Hill.Heart) + new Vector3(Sin(a) * r, ring == 0 ? .47f : 1, Cos(a) * r));
                }
            foreach (var p in game.Pieces)
            {
                float passed = 0;
                for (int k = 1; k < p.Road.Length; k++)
                {
                    float length = Vector2.Distance(p.Road[k - 1], p.Road[k]);
                    if ((int)((passed + length) / 1.25f) != (int)(passed / 1.25f))
                    {
                        var way = Vector2.Normalize(p.Road[k] - p.Road[k - 1]);
                        foreach (int s in (ReadOnlySpan<int>)[-1, 1])
                        {
                            var at = p.Road[k] + new Vector2(way.Y, -way.X) * .62f * s;
                            if (Abs(at.X - Roads.Deck.X) > 3.4f || Abs(at.Y - Roads.Deck.Z) > 1.5f) Lamp(Hill.On(at, .01f));
                        }
                    }
                    passed += length;
                }
            }
            float bright = Smooth((since - 340) / 120);
            if (bright > 0)
                for (int k = 0; k < 4; k++)
                {
                    float a = Tau * k / 4 + .5f;
                    lights.Add(LocalLight.Point(Hill.On(Hill.Heart) + new Vector3(Sin(a) * 4.2f, 1.7f, Cos(a) * 4.2f), warm * bright * 1.35f * (.93f + .07f * Sin(time * 8 + k * 2)), 11));
                }
            if (feast)
                for (int k = 0; k < game.People.Count && k < 30; k += 5)
                    if (game.People[k] is { Marching: true } who) lights.Add(LocalLight.Point(new(who.At.X, Roads.Foot(who.At) + 1.3f, who.At.Y), warm * .95f * (.9f + .1f * Sin(time * 9 + k)), 5));
            Fountains(game, scene, lights, since, time, feast);
        }
        else _sparks.Clear();
        scene.LocalLights = [.. lights, .. DreamLights(game, time)];
    }

    private static readonly ParticleEffect Fountain = new()
    {
        Capacity = 700, Rate = 210, Lifetime = new(.9f, 1.7f), Spread = .23f, Speed = new(5.2f, 8.4f), Size = new(.035f, .07f), Drag = .25f,
        Opacity = new(1, .95f, .7f, 0), StartColor = new(1, .83f, .45f), EndColor = new(1, .32f, .08f), Look = ParticleLook.Glow, Stretch = .03f
    };

    private void Fountains(ProjectGame game, Scene scene, List<LocalLight> lights, float since, float time, bool feast)
    {
        if (!feast || since < ProjectGame.MarchEnd - 40)
        {
            _sparks.Clear();
            return;
        }
        if (_sparks.Count == 0)
            for (int k = 0; k < 4; k++)
            {
                float a = Tau * k / 4 + .8f;
                _sparks.Add(new(Fountain.Brighten(3), (uint)(70 + k), Hill.On(Hill.Heart + new Vector2(Sin(a), Cos(a)) * 7.8f, .15f), time - (since - ProjectGame.MarchEnd + 40) / 60));
            }
        foreach (var spark in _sparks)
        {
            spark.Advance(time);
            spark.Draw(scene);
            lights.Add(LocalLight.Point(spark.Position + new Vector3(0, 1.8f, 0), new Vector3(1, .68f, .36f) * (1 + .3f * Sin(time * 23 + spark.Seed)), 9));
        }
    }

    private static readonly ParticleEffect Hearth = new()
    {
        Capacity = 60, Rate = 7, Lifetime = new(3.4f, 6), Shape = ParticleShape.Disc, ShapeSize = new(.12f), Spread = .15f, Speed = new(.5f, .8f), Gravity = new(0, .05f, 0), Drag = .3f,
        Size = new(.3f, .5f), SizeCurve = ParticleCurve.Line(.7f, 3.2f), Opacity = new(0, .16f, .09f, 0), StartColor = new(.72f, .71f, .7f), EndColor = new(.8f, .82f, .86f), Look = ParticleLook.Lit
    };

    private void Smoke(ProjectGame game, Scene scene, float time)
    {
        int count = 0;
        foreach (var p in game.Pieces)
        {
            if (p.Kind is not (Kind.House or Kind.Stall) || Share(game.Raid, p) < .8f || count++ >= 7) continue;
            var at = p.Kind == Kind.House ? new Vector3(p.At.X, p.Floor + 4.35f, p.At.Y) : new Vector3(p.At.X, p.Floor + 1.7f, p.At.Y);
            if (!_smoke.TryGetValue(p.Id, out var smoke) || smoke.Position != at || smoke.Time > time + .1f) _smoke[p.Id] = smoke = new(Hearth, (uint)p.Id + 11, at, Max(time, p.Tick / 60f + 2));
            smoke.Wind = new(.55f, 0, .15f);
            smoke.Advance(time);
            smoke.Draw(scene);
        }
    }
}
