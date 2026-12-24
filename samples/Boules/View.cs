using System.Globalization;
using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

/// <summary>A gravel lane between old timbers, in the last sun of a summer day.</summary>
internal sealed class View
{
    private static readonly Vector3 Sun = Vector3.Normalize(new(.78f, .46f, .3f));
    private const float SunStops = .35f;
    private static readonly ColorGrading Grading = new(.34f, .02f, 1.06f, 1.08f);
    private static readonly Vector3 Factor = Grading.Balance * Pow(2, SunStops);

    /// <summary>What tells the players' boules apart: the metal and the number of grooves, as on real ones.</summary>
    private static readonly (string Name, Vector3 Metal, float Roughness, int Grooves, Vector4 Mark)[] Sets =
    [
        ("Steel", new(.77f, .77f, .77f), .24f, 1, new(.86f, .92f, 1, 1)), ("Brass", new(.8f, .64f, .39f), .3f, 2, new(1, .75f, .3f, 1)),
        ("Black", new(.075f, .08f, .09f), .34f, 3, new(.6f, .65f, .74f, 1)), ("Copper", new(.78f, .47f, .35f), .32f, 5, new(1, .48f, .3f, 1))
    ];

    private readonly Scene _scene = new();
    private readonly List<Batch> _fixed = [];
    private readonly Mesh[] _boules = [.. Sets.Select(set => Boule(set.Metal, set.Roughness, set.Grooves))];
    private readonly DynamicInstances[] _places = [.. Sets.Select(_ => new DynamicInstances(Round.Each))];
    private readonly DynamicInstances _jack = new(1), _rings = new(Round.MaxPlayers);
    private readonly Mesh _wood = Sphere(32, 20, new(new(.86f, .27f, .07f, 1), 0, .5f)), _ring = Ring();
    private readonly EnvironmentMap _sky;
    private readonly Hud _hud = new(640, 360);
    private readonly Typeface _face;

    public View()
    {
        var files = Assets.Load(typeof(ProjectGame).Assembly);
        _face = new(files.Font("ui"));
        var terrain = files.Scene("terrain");
        SurfaceMaps Photo(string name)
        {
            var maps = terrain.Primitives.Single(p => p.MaterialName == name).Mesh.Maps!;
            static TextureMap? Fine(TextureMap? map) => map == null ? null : map with { Anisotropy = 8 };
            return maps with { BaseColor = Fine(maps.BaseColor), Normal = Fine(maps.Normal), MetallicRoughness = Fine(maps.MetallicRoughness), Occlusion = Fine(maps.Occlusion) };
        }

        _fixed.Add(One(Dome(), "sky", RenderPass.Color));
        var gravel = new Mason();
        gravel.Field(new(-9, 0, -4), new(18, 0, 0), new(0, 0, 16.2f), Vector3.UnitY, 90, 81, (x, z) =>
        {
            (x, z) = (x - 9, z - 4);
            bool lane = Abs(x) < Rules.HalfWidth && z > Rules.Near && z < Rules.Far;
            float patch = Mason.Noise(x * .8f + 40, z * .8f) * .5f + Mason.Noise(x * 2.7f, z * 2.7f + 9) * .5f;
            // Raked and dry in the lane, darker and damp under the plants.
            float light = (lane ? .92f : .7f) + (patch - .5f) * .22f - .25f * Math.Clamp((z - 10.6f) / 1.2f, 0, 1);
            return (0, new Vector3(1, .97f, .92f) * light);
        });
        _fixed.Add(One(gravel.Finish(new(Vector4.One, 0, 1), Photo("gravel"), 1.5f), "gravel", RenderPass.Color));

        var timber = new Mason();
        const float thick = .14f, tall = .17f;
        void Sleeper(Vector3 at, bool along, float length, int k) => timber.Block(
            CreateRotationY((along ? 0 : PI / 2) + (Mason.Noise(k * 1.7f, 3) - .5f) * .012f) * CreateTranslation(at + new Vector3(0, tall / 2 - .025f + .012f * Mason.Noise(k, 8), 0)),
            new(thick, tall, length - .012f), new Vector3(1, .94f, .86f) * (1.15f + .4f * Mason.Noise(k * 2.3f, 1)), .008f);
        int count = 0;
        float middle = (Rules.Near + Rules.Far) / 2, half = (Rules.Far - Rules.Near) / 2;
        for (int i = 0; i < 4; i++)
            foreach (int side in (ReadOnlySpan<int>)[-1, 1])
                Sleeper(new(side * (Rules.HalfWidth + thick / 2), 0, middle - half + (i + .5f) * half / 2), true, half / 2, count++);
        foreach (float z in (ReadOnlySpan<float>)[Rules.Near - thick / 2, Rules.Far + thick / 2]) Sleeper(new(0, 0, z), false, 2 * Rules.HalfWidth + 2 * thick, count++);
        _fixed.Add(One(timber.Finish(new(Vector4.One, 0, .9f), Photo("timber"), .5f), "timber"));

        var wall = new Mason();
        const float top = 2.15f;
        Vector3 Stone(float x, float y) => new Vector3(1, .95f, .86f) * (.8f + .25f * (Mason.Noise(x * .7f, y * .9f + 5) - .5f) - .28f * Math.Clamp(1 - y / .5f, 0, 1));
        wall.Field(new(9, 0, 12.2f), new(-18, 0, 0), new(0, top, 0), -Vector3.UnitZ, 60, 9, (x, y) => (0, Stone(x, y)));
        wall.Field(new(-6.2f, 0, 12.2f), new(0, 0, -17), new(0, top, 0), Vector3.UnitX, 60, 9, (x, y) => (0, Stone(x + 30, y)));
        for (int i = 0; i < 25; i++)
            wall.Block(CreateRotationZ((Mason.Noise(i * 3.1f, 2) - .5f) * .03f) * CreateTranslation(9 - (i + .5f) * .72f, top + .05f, 12.3f), new(.7f, .13f, .46f), Stone(i * 3, 1.2f) * 1.05f, .02f);
        for (int i = 0; i < 23; i++)
            wall.Block(CreateTranslation(-6.3f, top + .05f, 12 - (i + .5f) * .72f), new(.46f, .13f, .7f), Stone(i * 3 + 90, 1.2f) * 1.05f, .02f);
        _fixed.Add(One(wall.Finish(new(Vector4.One, 0, .95f), Photo("wall"), 1.9f), "wall"));

        var places = new List<(string Name, Vector3 At, float Turn, float Scale)>
        {
            ("olive", new(3.2f, -.05f, 10.3f), 2.1f, 1.12f), ("olive", new(-4.3f, -.05f, 11), .4f, .95f), ("olive", new(5.8f, -.05f, 4.2f), 4.4f, 1.2f),
            ("chest", new(.55f, 0, 11.45f), 1.72f, .95f), ("barrel", new(-.62f, 0, 11.7f), 1.3f, .95f), ("jug", new(-1.2f, 0, 11.5f), 2.4f, .95f),
            ("geranium", new(1.75f, 0, 11.55f), .6f, .9f), ("geranium", new(-2.05f, 0, 11.6f), 2.7f, .8f), ("arum", new(-2.75f, 0, 11.3f), 1.1f, .95f),
            ("arum", new(2.45f, 0, 11.4f), 3, .85f), ("can", new(1.25f, 0, 10.85f), .9f, 1), ("barrel", new(-3.6f, 0, 11.6f), .4f, 1)
        };
        for (int i = 0; i < 9; i++)
            places.Add(("fern", new(4.4f - i * 1.13f + Mason.Noise(i * 1.9f, 4) * .5f, 0, 11.95f - .18f * Mason.Noise(i * 2.7f, 6)), i * 2.1f, .55f + .35f * Mason.Noise(i * 3.3f, 1)));
        foreach (var part in files.Scene("garden").Primitives)
        {
            var list = places.Where(p => p.Name == part.MeshName).Select(p => new Instance(CreateScale(p.Scale) * CreateRotationY(p.Turn) * CreateTranslation(p.At), Vector4.One)).ToArray();
            if (list.Length > 0) _fixed.Add(new(part.Mesh, list) { Id = part.MeshName });
        }
        Pebbles();
        _sky = Bake();
    }

    private static Batch One(Mesh mesh, string id, RenderPass passes = RenderPass.Both) => new(mesh, [new(Identity, Vector4.One)]) { Id = id, Passes = passes };

    // Loose stones stand out of the photograph. Most lie half buried and small.
    private void Pebbles()
    {
        var random = new Random(538);
        var stones = new List<Instance>[3];
        for (int k = 0; k < stones.Length; k++) stones[k] = [];
        for (int i = 0; i < 5200; i++)
        {
            bool lane = i % 4 != 0;
            float x = lane ? (random.NextSingle() * 2 - 1) * (Rules.HalfWidth - .01f) : (random.NextSingle() * 2 - 1) * 4.5f;
            float z = lane ? 2.2f + random.NextSingle() * (Rules.Far - 2.22f) : 3 + random.NextSingle() * 8.5f;
            if (!lane && Abs(x) < Rules.HalfWidth + .16f && z < Rules.Far + .16f) continue;
            float size = (lane ? .0025f : .004f) + .0075f * Pow(random.NextSingle(), 4);
            float shade = .3f + .4f * random.NextSingle();
            var tint = Vector3.Lerp(new Vector3(1, .82f, .6f), new Vector3(.95f, .84f, .7f), random.NextSingle()) * shade;
            stones[i % 3].Add(new(CreateScale(size, size * .7f, size * (.75f + .5f * random.NextSingle())) *
                CreateFromYawPitchRoll(random.NextSingle() * Tau, .4f * random.NextSingle(), .4f * random.NextSingle()) * CreateTranslation(x, size * .22f, z), new(tint, 1)));
        }
        for (int k = 0; k < stones.Length; k++)
        {
            var round = Sphere(9, 6, new(Vector4.One, 0, 1));
            var vertices = Array.ConvertAll(round.Vertices, v =>
            {
                var n = v.Normal;
                float bump = .78f + .44f * Mason.Noise(n.X * 1.6f + k * 7 + 20, n.Y * 1.6f + n.Z * 1.1f + 20);
                return v with { Position = n * bump };
            });
            _fixed.Add(new(new(vertices, round.Indices) { Material = round.Material }, [.. stones[k]]) { Id = "pebbles" });
        }
    }

    private static Mesh Sphere(int sides, int rings, PbrMaterial material)
    {
        var profile = new Vector2[rings + 1];
        for (int i = 0; i <= rings; i++) profile[i] = new(MathF.Max(1e-4f, Sin(i * PI / rings)), -Cos(i * PI / rings));
        return Mason.Turn(sides, profile, material);
    }

    // Two turned half shells with grooves around the middle.
    private static Mesh Boule(Vector3 metal, float roughness, int grooves)
    {
        var profile = new List<Vector2>();
        const int rings = 180;
        for (int i = 0; i <= rings; i++)
        {
            float angle = i * PI / rings - PI / 2, radius = 1;
            for (int g = 0; g < grooves; g++)
            {
                float at = (g - (grooves - 1) * .5f) * .17f;
                radius -= .022f * Exp(-Pow((angle - at) / .016f, 4));
            }
            profile.Add(new(MathF.Max(1e-4f, Cos(angle) * radius), Sin(angle) * radius));
        }
        return Mason.Turn(72, [.. profile], new(new(metal, 1), 1, roughness));
    }

    private static Mesh Ring()
    {
        var vertices = new List<Vertex>();
        var indices = new List<uint>();
        for (int i = 0; i <= 48; i++)
        {
            var way = new Vector3(Sin(i * Tau / 48), 0, Cos(i * Tau / 48));
            for (int k = 0; k < 4; k++) vertices.Add(new(way * (.72f + .0933f * k), Vector3.UnitY, new(1, 1, 1, k is 1 or 2 ? 1 : 0), default));
            if (i == 0) continue;
            for (uint k = 0; k < 3; k++)
            {
                uint a = (uint)(i * 4) + k;
                indices.AddRange([a - 4, a + 1, a, a - 4, a - 3, a + 1]);
            }
        }
        return new([.. vertices], [.. indices]) { Material = new(Vector4.One, 0, 1, new(.25f)) };
    }

    private static Vector3 Sky(Vector3 n)
    {
        float low = Pow(1 - Math.Clamp(n.Y, 0, 1), 3), toward = MathF.Max(0, Vector3.Dot(n, Sun));
        var light = Vector3.Lerp(new(.13f, .22f, .42f), new(.62f, .52f, .42f), low) + new Vector3(1.6f, .85f, .36f) * (.5f * Pow(toward, 20) + .2f * Pow(toward, 4));
        float stretch = 1 / (MathF.Max(0, n.Y) + .2f), x = n.X * stretch, z = n.Z * stretch;
        float cloud = 0, weight = .5f;
        for (int i = 0; i < 5; i++, weight *= .5f) cloud += weight * Mason.Noise(x * (1.3f * (1 << i)) + 20 + i * 7, z * (2.1f * (1 << i)) + 30);
        cloud = Math.Clamp((cloud - .5f) * 2.4f, 0, 1) * .6f * Math.Clamp(n.Y * 6, 0, 1);
        return Vector3.Lerp(light, new Vector3(.86f, .68f, .52f) + new Vector3(.5f, .28f, .1f) * Pow(toward, 3), cloud);
    }

    // The garden seen from the lane: sky above the walls and dark leaves toward the sun. Steel mirrors this.
    private static EnvironmentMap Bake()
    {
        const int width = 256, height = 128;
        var pixels = new Vector3[width * height];
        for (int v = 0; v < height; v++)
        for (int u = 0; u < width; u++)
        {
            var n = Toward((u + .5f) / width, (v + .5f) / height);
            float up = n.Y / MathF.Max(.05f, new Vector2(n.X, n.Z).Length()), angle = Atan2(n.X, n.Z);
            float trees = .3f + .5f * Mason.Noise(angle * 2.2f + 11, 3) * (n.X > -.2f ? 1.25f : .5f) + .1f * Mason.Noise(angle * 14 + 60, up * 14 + 40);
            var light = Sky(n);
            if (n.Y < 0) light = new Vector3(.33f, .27f, .2f) * (.55f + .45f * Math.Clamp(-n.Y * 2, 0, 1));
            else if (up < trees)
            {
                float leaf = Mason.Noise(angle * 22 + 90, up * 26 + 50);
                light = up < .2f ? new Vector3(.4f, .31f, .2f) * (n.Z < 0 ? .5f : .9f) : new Vector3(.05f, .062f, .028f) * (.5f + leaf) + light * (leaf > .72f ? .5f : 0);
            }
            pixels[v * width + u] = light / Factor;
        }
        return EnvironmentMap.Bake(width, height, pixels, size: 64, samples: 64);
    }

    private static Vector3 Toward(float u, float v)
    {
        float a = (u - .5f) * Tau, b = (.5f - v) * PI;
        return new(Cos(b) * Cos(a), Sin(b), Cos(b) * Sin(a));
    }

    private static Mesh Dome()
    {
        const int width = 512, height = 256;
        const float peak = 3;
        var pixels = new byte[width * height * 4];
        for (int v = 0; v < height; v++)
        for (int u = 0; u < width; u++)
        {
            var light = Sky(Toward((u + .5f) / width, (v + .5f) / height)) / peak;
            for (int i = 0; i < 3; i++) pixels[(v * width + u) * 4 + i] = (byte)(255 * MathF.Min(1, light[i] <= .0031308f ? 12.92f * light[i] : 1.055f * Pow(light[i], 1 / 2.4f) - .055f) + .5f);
            pixels[(v * width + u) * 4 + 3] = 255;
        }
        var vertices = new List<Vertex>();
        var indices = new List<uint>();
        for (int j = 0; j <= 16; j++)
        for (int i = 0; i <= 48; i++)
        {
            var n = Toward(i / 48f, j / 16f * .54f);
            vertices.Add(new(n * 150, -n, Vector4.One, new(i / 48f, j / 16f * .54f)));
            if (i == 0 || j == 0) continue;
            uint k = (uint)(j * 49 + i);
            indices.AddRange([k - 50, k - 1, k, k - 50, k, k - 49]);
        }
        return new([.. vertices], [.. indices])
        {
            Uv1 = [.. vertices.Select(v => v.UV)], Material = new(new(0, 0, 0, 1), 0, 1, new Vector3(peak) / Factor),
            Maps = new(Emissive: new(new Atlas(width, height, pixels), MinFilter: 9729), DoubleSided: true)
        };
    }

    public Scene Draw(ProjectGame game, float aspect, float blend)
    {
        var round = game.World;
        float seconds = (float)game.Moment(blend) / 60;
        var jack = Vector3.Lerp(game.Last[0], game.Shown[0], blend);
        // From behind the lane for the throws, then down to the gravel for the result.
        float close = round.Ended == 0 ? 0 : 1;
        var from = game.Start(game.Seed).Ball[0].At;
        var wide = new CameraPose(new(from.X * .5f - .1f, 1.35f, from.Z - 4.9f), new(from.X * .8f, -.05f, from.Z - .1f), .6f);
        var near = new CameraPose(new(jack.X - .35f, .5f, jack.Z - 1.5f), new(jack.X, .05f, jack.Z), .5f);
        var camera = CameraPose.Lerp(wide, near, close);

        _scene.Batches.Clear();
        _scene.Batches.AddRange(_fixed);
        for (int p = 0; p < round.Players; p++)
        {
            for (int k = 0; k < Round.Each; k++)
            {
                int i = 1 + p * Round.Each + k;
                _places[p][k] = !round.Ball[i].Thrown ? new(CreateScale(.01f) * CreateTranslation(0, -2, 0), Vector4.One) :
                    new(CreateScale(Rules.Radius) * CreateFromQuaternion(Quaternion.Slerp(game.LastSpin[i], game.Spin[i], blend) * Tilt(i)) *
                        CreateTranslation(Vector3.Lerp(game.Last[i], game.Shown[i], blend)), Vector4.One);
            }
            _scene.Batches.Add(_places[p].Bind(_boules[p]) with { Id = $"player-{p + 1}" });
        }
        _jack[0] = new(CreateScale(Rules.JackRadius) * CreateTranslation(jack), Vector4.One);
        _scene.Batches.Add(_jack.Bind(_wood) with { Id = "jack" });
        Aims(game);

        _scene.ViewProjection = camera.ViewProjection(aspect, .05f, 400);
        _scene.CameraShot = round.Ended == 0 ? 0 : 1;
        _scene.Lighting = new(Lighting.DirectionalShadow(new(0, 0, 7), Sun, 14), new(camera.Eye, seconds), new(Sun, 1), default, default);
        _scene.SunShadows = new() { Cascades = 3, Distance = 18, Resolution = 2048, Softness = .035f, ContactLength = .12f, CasterReach = 20 };
        _scene.Environment ??= new(_sky);
        _scene.HdrExposure = SunStops;
        _scene.Grading = Grading;
        _scene.AmbientOcclusion = new(.35f, 1.1f, 6);
        _scene.Bloom = new(1.8f, .3f, .6f);
        _scene.Temporal = new(.9f);
        _scene.DepthOfField = new(Vector3.Distance(camera.Eye, round.Ended == 0 ? camera.Target : jack), round.Ended == 0 ? 2.8f : .25f, round.Ended == 0 ? .005f : .009f);
        _scene.ClearColor = new(new Vector3(.62f, .52f, .42f) / Factor, 1);
        Words(game, aspect);
        return _scene;
    }

    // Every boule lies with its grooves another way.
    private static Quaternion Tilt(int i) => Quaternion.CreateFromYawPitchRoll(i * 2.4f, .5f + i * 1.1f, i * .7f);

    // Where each player's throw would land with the strength it has now.
    private void Aims(ProjectGame game)
    {
        var round = game.World;
        for (int p = 0; p < Round.MaxPlayers; p++)
        {
            ref readonly var hand = ref round.Hand[p];
            bool own = p == game.Slot;
            if (round.Ended != 0 || hand.Left == 0 || !own && hand.Charge == 0)
            {
                _rings[p] = new(CreateScale(.01f) * CreateTranslation(0, -2, 0), Vector4.Zero);
                continue;
            }
            var place = Rules.Place(p, round.Players);
            var at = Rules.Landing(place, Rules.Launch(hand, hand.Charge == 0 ? .4f : Rules.Power(hand.Charge)));
            _rings[p] = new(CreateScale(own ? .1f : .07f) * CreateTranslation(at.X, .008f, at.Z), Sets[p].Mark with { W = own ? hand.Charge > 0 ? .95f : .5f : .6f });
        }
        _scene.Batches.Add(_rings.Bind(_ring, RenderPass.Transparent) with { Id = "aim" });
    }

    private void Words(ProjectGame game, float aspect)
    {
        var round = game.World;
        var cream = new Vector4(.98f, .95f, .89f, 1);
        _hud.Begin(aspect);
        var (leader, points) = Rules.Score(round);
        float x = 16, y = 15;
        _hud.Panel(new(x - 6, y - 5, 142, 19 * round.Players + 8), new(new(.05f, .045f, .04f, .55f), Radius: 7));
        for (int p = 0; p < round.Players; p++, y += 19)
        {
            var set = Sets[p];
            bool own = p == game.Slot;
            for (int k = 0; k < Round.Each; k++)
                _hud.Panel(new(x + k * 9, y + 4, 7, 7), k < round.Hand[p].Left ? new(set.Mark, Radius: 3.5f) : new(default, set.Mark with { W = .45f }, 1, 3.5f));
            _hud.Text(x + 32, y, own ? "You" : $"{set.Name}", new TextStyle(_face, 9.5f) { Color = own ? cream : cream with { W = .75f }, Weight = own ? 700 : 400 });
            float best = float.PositiveInfinity;
            for (int k = 0; k < Round.Each; k++) best = MathF.Min(best, Rules.Distance(round, 1 + p * Round.Each + k));
            if (float.IsFinite(best))
                _hud.Text(x + 88, y, string.Create(CultureInfo.InvariantCulture, $"{best:0.00} m"), new TextStyle(_face, 9.5f) { Color = p == leader ? new(1, .8f, .42f, 1) : cream with { W = .75f } });
        }

        ref readonly var hand = ref round.Hand[game.Slot];
        string? title = game.Room is { Status: not RoomStatus.Playing and not RoomStatus.Left } room ? room.Status switch
        {
            RoomStatus.Connecting => "Joining the room",
            RoomStatus.Reconnecting => "Connection lost. Joining again",
            _ => room.Problem
        } : round.Ended != 0 ? leader < 0 ? "Nobody threw" : $"{(leader == game.Slot ? "You win" : $"{Sets[leader].Name} wins")} with {points} {(points == 1 ? "point" : "points")}" : null;
        if (title != null)
            Middle(26, title, new(_face, 17) { Color = cream, Weight = 700 });
        else if (hand.Charge > 0)
            _hud.Meter(new(_hud.Width / 2 - 60, _hud.Height - 26, 120, 4), Rules.Power(hand.Charge), new(.05f, .045f, .04f, .6f), Sets[game.Slot].Mark);
        else if (hand.Left == Round.Each)
            Middle(_hud.Height - 34, "Aim with WASD. Hold Space and let go to throw", new(_face, 9.5f) { Color = cream });
        _hud.AppendTo(_scene);
    }

    private void Middle(float y, string text, TextStyle style)
    {
        var words = TextLayout.Create(text, style);
        float x = (_hud.Width - words.Width) / 2;
        _hud.Panel(new(x - 8, y - 4, words.Width + 16, words.Height + 8), new(new(.05f, .045f, .04f, .5f), Radius: 7));
        _hud.Text(words, x, y);
    }
}
