using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

/// <summary>Draws the garage, its lamps and the car.</summary>
internal sealed class View
{
    // The car reflects the room and not itself.
    private const int Car = 2, Room = 1;
    private static readonly Vector3 Warm = new(1, .78f, .52f), Cool = new(.72f, .86f, 1), Night = new(.34f, .5f, 1), Halogen = new(1, .86f, .66f);
    private static readonly Finish Chrome = new(.62f, .63f, .65f, .12f, 1), Rubber = new(.012f, .012f, .013f, .82f), Iron = new(.07f, .068f, .066f, .5f, .9f, 4),
        Steel = new(.16f, .165f, .17f, .45f, .85f, 4), Concrete = new(.27f, .26f, .245f, .9f, 0, 3), Floor = new(.17f, .17f, .165f, .3f, 0, 1),
        Blocks = new(.4f, .39f, .36f, .8f, 0, 2), Black = new(.012f, .012f, .013f, .6f), Timber = new(.16f, .085f, .04f, .6f);

    private readonly Scene _scene = new() { ClearColor = new(0, 0, 0, 1) };
    private readonly Hud _hud = new(640, 360);
    private readonly Batch _room, _car, _wheels, _cabinet;
    private readonly Mesh _coated, _bare, _cabinetCoated, _cabinetBare;
    private readonly ShaderMaterial _roomLook;
    private readonly Mesh _tubes, _bulbs, _headlamps, _tailLamps;
    private readonly LampPattern _washer, _cage, _blinds, _beam;
    private readonly LiveReflection _around = new(new(0, 1.55f, .6f), new(1.6f, 1.6f, 3), .2f, 128) { Layers = Room };
    private readonly LiveReflection _floor = LiveReflection.Floor(default, new(6, .03f, 8));

    public View()
    {
        var assets = Assets.Load(typeof(ProjectGame).Assembly);
        SurfaceShader paint = assets.Surface("paint"), room = assets.Surface("room");
        _roomLook = room.CreateMaterial(new PbrMaterial(Vector4.One, 0, .8f));

        var coated = paint.CreateMaterial(new PbrMaterial(Vector4.One, 0, .4f) { ClearCoat = 1 });
        var bare = paint.CreateMaterial(new PbrMaterial(Vector4.One, 0, .4f)).With("paint", new Vector4(.19f, .006f, .012f, 0));
        var body = Coupe.Paintwork();
        _coated = new(body.Vertices, body.Indices) { Shading = coated };
        _bare = new(body.Vertices, body.Indices) { Shading = bare };
        // A tool cabinet in the same lacquer without flakes: a plain material.
        var enamel = new PbrMaterial(new(.02f, .05f, .16f, 1), 0, .5f);
        var drawers = new Kit();
        Cabinet(drawers, paint: true);
        var cabinet = drawers.Finish(_roomLook);
        _cabinetCoated = new(cabinet.Vertices, cabinet.Indices) { Material = enamel with { ClearCoat = 1, ClearCoatRoughness = .12f } };
        _cabinetBare = new(cabinet.Vertices, cabinet.Indices) { Material = enamel };

        var walls = new Kit();
        Build(walls);
        Cabinet(walls, paint: false);
        _room = Still(walls.Finish(_roomLook), Room, "room");
        var trim = new Kit();
        Trim(trim);
        _car = Still(trim.Finish(_roomLook), Car, "trim");
        var wheel = new Kit();
        foreach (var (shape, finish, place) in Coupe.WheelParts())
            wheel.Add(shape, place, finish switch { "rubber" => Rubber, "chrome" => Chrome with { R = .5f, G = .5f, B = .51f, Roughness = .22f }, _ => Iron });
        Instance[] wheels = [.. from side in (int[])[1, -1] from z in (float[])[Coupe.Front, Coupe.Rear]
            select new Instance((side < 0 ? CreateRotationY(PI) : Identity) * CreateTranslation(side * .688f, Coupe.Wheel, z), Vector4.One)];
        _wheels = new(wheel.Finish(_roomLook), wheels) { Id = "wheels", Layers = Car, StaticTransforms = true };
        _cabinet = Still(_cabinetCoated, Room, "cabinet");

        Kit tubes = new(), bulbs = new(), headlamps = new(), tail = new();
        foreach (float x in Tubes) tubes.Add(Solid.RoundedBox(new(.05f, .05f, 2.4f), .02f), CreateTranslation(x, 3.02f, -.1f), new(Cool.X, Cool.Y, Cool.Z, .5f, 0, 5));
        foreach (var at in Pendants) bulbs.Add(Solid.Sphere(.045f, 24, 12), CreateTranslation(at), new(Warm.X, Warm.Y, Warm.Z, .5f, 0, 5));
        for (int side = -1; side <= 1; side += 2)
        {
            headlamps.Add(Solid.Sphere(.03f, 24, 12), CreateTranslation(Garage.Headlamp(side) - new Vector3(0, 0, .035f)), new(Halogen.X, Halogen.Y, Halogen.Z, .4f, 0, 5));
            for (int i = 0; i < 2; i++)
                tail.Add(Coupe.Lens, CreateScale(.105f, .09f, .105f) * CreateRotationX(-PI / 2) * CreateTranslation(side * (.36f + .15f * i), .625f, -2.165f), new(.7f, .012f, .01f, .12f, 0, 5));
        }
        (_tubes, _bulbs, _headlamps, _tailLamps) = (tubes.Finish(_roomLook), bulbs.Finish(_roomLook), headlamps.Finish(_roomLook), tail.Finish(_roomLook));

        // The lamps. A measured file, two pictures and a formula.
        using (var file = new StreamReader(Assets.Open(typeof(ProjectGame).Assembly, "wall-washer.ies")!)) _washer = LampPattern.FromIes(file.ReadToEnd(), "wall-washer");
        _cage = LampPattern.FromPicture(Picture((u, v) =>
        {
            // A wire basket: rings and spokes that leave a thin shadow.
            float x = 2 * u - 1, y = 2 * v - 1, far = Sqrt(x * x + y * y), turn = Atan2(y, x) / Tau * 12;
            float spoke = Abs(turn - Round(turn)) * Tau / 12 * far, ring = Abs(far * 2.7f - Round(far * 2.7f)) / 2.7f;
            return new(far < .1f ? 1 : Math.Clamp((Min(spoke, ring) - .008f) * 34, .04f, 1));
        }), name: "wire-basket");
        _blinds = LampPattern.FromPicture(Picture((u, v) =>
        {
            // A window with blinds and a cross bar.
            float slat = Abs(v * 15 % 1 - .5f);
            bool frame = Abs(u - .5f) < .018f || Min(u, 1 - u) < .04f || Min(v, 1 - v) < .04f || Abs(v - .5f) < .014f;
            return frame ? default : Vector3.One * Math.Clamp((.34f - slat) * 14, .02f, 1);
        }), .7f, "blinds");
        // A low beam: wide and flat, with its upper edge cut off and a step up to the side of the road.
        _beam = LampPattern.FromProfile(static (down, around) =>
        {
            float up = Cos(around) * down, aside = Sin(around) * down;
            float edge = aside > 0 ? Min(.15f * aside, .05f) : 0;
            float cut = Math.Clamp((edge + .012f - up) / .025f, 0, 1);
            // What the glass spreads is what the camera sees from above the edge.
            return cut * Exp(-aside * aside / .11f - up * up / .02f) + .16f * Exp(-down * down / .25f);
        }, "low-beam");

        _scene.Environment = new(EnvironmentMap.Bake(32, 16, [.. Enumerable.Range(0, 16 * 32).Select(i => i / 32 < 8 ? new Vector3(.010f, .012f, .017f) : new Vector3(.007f, .006f, .006f))], 32));
        _scene.LiveReflections.AddRange([_around, _floor]);
        _scene.AmbientOcclusion = new(.5f, 1.1f) { HalfResolution = true };
        _scene.Bloom = new(1.2f, .22f, .74f);
        _scene.Temporal = new(.9f);
        _scene.Grading = new(0, 0, 1.06f, 1.04f);
        _scene.HdrExposure = .45f;
        _scene.LocalShadowSize = 512;
        _scene.LensFlares = new() { Strength = 2.1f };
        _scene.Atmosphere = new()
        {
            Density = .018f, Falloff = .1f, Albedo = new(.9f, .92f, .95f), Anisotropy = .45f, Ambient = new(.0006f, .0008f, .0012f), Distance = 20
        };
    }

    // ---- The room

    private static readonly float[] Tubes = [-1.35f, 1.35f];
    private static readonly Vector3[] Pendants = [new(-3.7f, 2.45f, 2.7f), new(3.6f, 2.45f, -1.2f)];
    private static readonly Vector3[] Washers = [.. new[] { -3.9f, -1.6f, .7f, 3, 5.3f }.Select(z => new Vector3(Garage.Left + .55f, 3.2f, z)),
        .. new[] { -3.6f, -1.2f, 1.2f, 3.6f }.Select(x => new Vector3(x, 3.2f, Garage.Back + .55f))];

    private static void Build(Kit kit)
    {
        const float l = Garage.Left, r = Garage.Right, b = Garage.Back, f = Garage.Front, h = Garage.Height;
        kit.Box(new(l, -.3f, b), new(r, 0, f), Floor);
        kit.Box(new(l, h, b), new(r, h + .2f, f), Concrete with { R = .12f, G = .12f, B = .125f });
        kit.Box(new(l - .2f, 0, b), new(l, h, f), Blocks);
        kit.Box(new(l, 0, b - .2f), new(r, h, b), Blocks);
        kit.Box(new(l, 0, f), new(r, h, f + .2f), Blocks);
        // The window is a hole in the right wall.
        kit.Box(new(r, 0, b), new(r + .2f, h, WindowFrom), Blocks);
        kit.Box(new(r, 0, WindowTo), new(r + .2f, h, f), Blocks);
        kit.Box(new(r, 0, WindowFrom), new(r + .2f, 1.5f, WindowTo), Blocks);
        kit.Box(new(r, 2.9f, WindowFrom), new(r + .2f, h, WindowTo), Blocks);
        for (int i = 0; i < 15; i++) kit.Box(new(r + .04f, 1.53f + i * .092f, WindowFrom), new(r + .1f, 1.54f + i * .092f, WindowTo), new(.2f, .22f, .26f, .5f));
        // Beams, a duct, conduits and the post.
        for (int i = 0; i < 4; i++)
        {
            float z = -3.2f + 2.55f * i + (i == 3 ? -.1f : 0);
            kit.Box(new(l, h - .06f, z - .1f), new(r, h, z + .1f), Steel);
            kit.Box(new(l, h - .3f, z - .012f), new(r, h - .06f, z + .012f), Steel);
            kit.Box(new(l, h - .33f, z - .1f), new(r, h - .3f, z + .1f), Steel);
        }
        float half = Garage.PostWidth / 2;
        kit.Add(Solid.RoundedBox(new(Garage.PostWidth, h, Garage.PostWidth), .012f, 3), CreateTranslation(Garage.Post.X, h / 2, Garage.Post.Y), Steel with { R = .22f, G = .13f, B = .03f, Metal = .1f });
        kit.Box(new(Garage.Post.X - half - .07f, 0, Garage.Post.Y - half - .07f), new(Garage.Post.X + half + .07f, .018f, Garage.Post.Y + half + .07f), Steel);
        kit.Add(Solid.Cylinder(.16f, f - b, 32), CreateRotationX(PI / 2) * CreateTranslation(4.6f, 3, (f + b) / 2), Steel with { R = .3f, G = .31f, B = .32f, Roughness = .35f });
        // A shutter closes the gate in the back wall.
        for (int i = 0; i < 26; i++)
            kit.Box(new(-1.6f, .1f * i, b), new(1.6f, .1f * i + .082f, b + .05f), new(.2f, .21f, .22f, .5f, .6f, 4));
        foreach (int s in (int[])[-1, 1]) kit.Box(new(s * 1.66f - .07f, 0, b), new(s * 1.66f + .07f, 2.7f, b + .12f), Iron);
        kit.Box(new(-1.75f, 2.6f, b), new(1.75f, 2.95f, b + .34f), Iron);
        // Shades over the pendants and housings for tubes and wall washers.
        var shade = Solid.Turned([new(.24f, 0), new(.25f, 0), new(.235f, .05f), new(.13f, .17f), new(.05f, .2f), new(.05f, .25f), new(.002f, .25f), new(.002f, .24f), new(.04f, .19f), new(.12f, .16f), new(.225f, .05f)], 40, 30, ring: true);
        foreach (var at in Pendants)
        {
            kit.Add(shade, CreateTranslation(at + new Vector3(0, -.03f, 0)), new(.03f, .05f, .045f, .3f));
            kit.Box(at + new Vector3(-.006f, .2f, -.006f), new(at.X + .006f, h, at.Z + .006f), Black);
        }
        foreach (float x in Tubes)
        {
            kit.Box(new(x - .07f, 3.05f, -1.4f), new(x + .07f, 3.12f, 1.2f), new(.4f, .4f, .4f, .5f));
            foreach (float z in (float[])[-1.1f, .9f]) kit.Box(new(x - .005f, 3.1f, z), new(x + .005f, h, z + .01f), Steel);
        }
        foreach (var at in Washers) kit.Add(Solid.Cylinder(.07f, .2f, 32), CreateTranslation(at + new Vector3(0, .13f, 0)), Black);

        // A bench along the left wall with a vise, and shelves above it.
        kit.Box(new(l, .86f, -2.6f), new(l + .72f, .93f, 1.4f), Timber);
        for (int i = 0; i < 3; i++) kit.Box(new(l + .05f, 0, -2.5f + 1.9f * i), new(l + .65f, .86f, -2.42f + 1.9f * i), Iron);
        kit.Box(new(l, .2f, -2.5f), new(l + .6f, .23f, 1.3f), Timber);
        kit.Box(new(l, 1.72f, -2.5f), new(l + .3f, 1.75f, 1.2f), Timber);
        kit.Box(new(l + .45f, .93f, .55f), new(l + .7f, 1.1f, .75f), Steel with { R = .05f, G = .08f, B = .14f });
        kit.Add(Solid.Cylinder(.016f, .3f, 16), CreateRotationX(PI / 2) * CreateTranslation(l + .78f, 1, .65f), Chrome);
        // Cans on the shelves and the bench.
        var can = Solid.Turned([new(0, 0), new(.055f, 0), new(.055f, .15f), new(.05f, .155f), new(.05f, .15f), new(0, .15f)], 32, 30);
        var random = new Random(5);
        for (int i = 0; i < 22; i++)
        {
            Vector3 tint = (i * 7 % 5) switch { 0 => new(.3f, .02f, .015f), 1 => new(.3f, .2f, .02f), 2 => new(.03f, .08f, .2f), 3 => new(.3f, .3f, .3f), _ => new(.03f, .12f, .06f) };
            float size = .8f + .6f * random.NextSingle();
            kit.Add(can, CreateScale(size, size * (.8f + .5f * random.NextSingle()), size) * CreateTranslation(l + .14f + .06f * random.NextSingle(), i < 17 ? 1.75f : .93f, -2.35f + (i < 17 ? i * .205f : (i - 17) * .17f)),
                new(tint.X, tint.Y, tint.Z, .35f));
        }
        // Spare wheels in two stacks and one that leans on the wall.
        foreach (var (x, z, count) in ((float, float, int)[])[(4.9f, -4.1f, 4), (4.15f, -4.35f, 2), (l + .5f, 4.1f, 3)])
            for (int i = 0; i < count; i++)
                kit.Add(Coupe.Tire, CreateRotationY(i * 1.3f) * CreateTranslation(x + .02f * Sin(i * 9), .11f + .218f * i, z + .02f * Cos(i * 7)), Rubber);
        // A jack, a drum of oil and a broom.
        kit.Add(Solid.Turned([new(0, 0), new(.29f, 0), new(.29f, .28f), new(.3f, .29f), new(.29f, .3f), new(.29f, .57f), new(.3f, .58f), new(.29f, .59f), new(.29f, .87f), new(.27f, .87f), new(.27f, .85f), new(0, .85f)], 48, 30),
            CreateTranslation(-4.2f, 0, -4.3f), new(.02f, .09f, .2f, .4f, 0, 4));
        kit.Add(Solid.Cylinder(.012f, 1.5f, 12), CreateRotationX(-.16f) * CreateTranslation(-3.3f, .85f, -4.78f), Timber);
        kit.Box(new(-3.5f, 0, -4.72f), new(-3.1f, .14f, -4.62f), Timber);
    }

    private const float WindowFrom = .2f, WindowTo = 2.4f;

    private static void Cabinet(Kit kit, bool paint)
    {
        // A chest of drawers on castors at the right wall.
        var place = CreateRotationY(-PI / 2 - .2f) * CreateTranslation(5.1f, 0, 3.7f);
        if (paint)
        {
            kit.Add(Solid.RoundedBox(new(.92f, .8f, .46f), .012f, 3), CreateTranslation(0, .55f, 0) * place, Black);
            for (int i = 0; i < 5; i++) kit.Add(Solid.RoundedBox(new(.84f, .128f, .03f), .008f, 3), CreateTranslation(0, .23f + .145f * i, .235f) * place, Black);
            return;
        }
        for (int i = 0; i < 5; i++) kit.Add(Solid.RoundedBox(new(.8f, .016f, .022f), .006f, 2), CreateTranslation(0, .275f + .145f * i, .262f) * place, Chrome);
        kit.Add(Solid.RoundedBox(new(.9f, .02f, .44f), .008f, 2), CreateTranslation(0, .96f, 0) * place, Rubber);
        foreach (float x in (float[])[-.38f, .38f])
            foreach (float z in (float[])[-.17f, .17f]) kit.Add(Solid.Torus(.05f, .022f, 24, 10), CreateRotationZ(PI / 2) * CreateTranslation(x, .072f, z) * place, Rubber);
    }

    // ---- The car without its paint

    private static void Trim(Kit kit)
    {
        // The floor of the car hides what the arches open.
        kit.Box(new(-.5f, .2f, -1.9f), new(.5f, .3f, 1.85f), Black);
        kit.Add(Solid.RoundedBox(new(1.3f, .46f, 3), .1f, 3), CreateTranslation(0, .45f, .05f), Black);
        for (int i = 0; i < 5; i++) kit.Box(new(-.43f, .305f + i * .034f, 1.985f), new(.43f, .313f + i * .034f, 1.997f), Chrome);
        for (int side = -1; side <= 1; side += 2)
        {
            var lamp = Garage.Headlamp(side);
            kit.Add(Coupe.Bezel, CreateScale(.184f) * CreateRotationX(PI / 2) * CreateTranslation(lamp + new Vector3(0, 0, .012f)), Chrome);
            // The reflector behind the bulb.
            kit.Add(Solid.Turned([new(0, 0), new(.05f, .012f), new(.088f, .07f), new(.088f, .066f), new(.05f, .006f), new(0, -.006f)], 40, 30), CreateRotationX(PI / 2) * CreateTranslation(lamp - new Vector3(0, 0, .078f)), Chrome);
            for (int i = 0; i < 2; i++)
                kit.Add(Coupe.Bezel, CreateScale(.114f) * CreateRotationX(PI / 2) * CreateTranslation(side * (.36f + .15f * i), .625f, -2.17f), Chrome);
            kit.Add(Coupe.Pipe, CreateRotationX(-PI / 2) * CreateTranslation(side * .2f, .225f, -2.08f), Chrome);
            kit.Add(Coupe.Pipe, CreateRotationX(-PI / 2) * CreateTranslation(side * .29f, .225f, -2.08f), Chrome);
            foreach (float z in (float[])[Coupe.Front, Coupe.Rear]) kit.Add(Coupe.ArchTrim(side, z), Identity, Chrome);
            // A mirror on a stalk and a door handle.
            kit.Add(Coupe.Mirror, CreateScale(.085f, .055f, .05f) * CreateTranslation(side * .83f, .985f, .36f), Chrome);
            kit.Add(Solid.Cylinder(.011f, .14f, 16), CreateRotationZ(side * .75f) * CreateTranslation(side * .765f, .93f, .36f), Chrome);
            kit.Add(Solid.RoundedBox(new(.014f, .016f, .13f), .006f, 2), CreateTranslation(side * .777f, .79f, -.6f), Chrome);
        }
    }

    private static Batch Still(Mesh mesh, int layer, string id) => new(mesh, [new(Identity, Vector4.One)]) { Id = id, Layers = layer, StaticTransforms = true };

    private static Atlas Picture(Func<float, float, Vector3> light)
    {
        const int side = 256;
        var pixels = new byte[4 * side * side];
        for (int y = 0; y < side; y++)
            for (int x = 0; x < side; x++)
            {
                var c = light((x + .5f) / side, (y + .5f) / side);
                int at = 4 * (y * side + x);
                for (int i = 0; i < 3; i++) pixels[at + i] = (byte)Round(255 * Pow(c[i], 1 / 2.2f));
                pixels[at + 3] = 255;
            }
        return new(side, side, pixels);
    }

    // ---- Every picture

    public Scene Draw(double tick, CameraPose camera, float aspect, bool coated, float ink)
    {
        float lamps = Garage.Lamps(tick), beams = Garage.Headlamps(tick);
        // A tall picture needs a wider view to keep the car in it.
        if (aspect < 1.3f) camera = camera with { FieldOfView = 2 * Atan(Tan(camera.FieldOfView / 2) * 1.3f / Max(.6f, aspect)) };
        _scene.ViewProjection = camera.ViewProjection(aspect, .1f, 60);
        _scene.Lighting = new(Lighting.DirectionalShadow(Vector3.Zero, Vector3.UnitY, 20), new(camera.Eye, (float)(tick / 60)), new(0, 0, 0, 1), default, default);

        var lights = new List<LocalLight>();
        // The night outside throws the window onto the floor and the car.
        lights.Add(LocalLight.Spot(new(9.4f, 4.3f, 1.3f), Night * 150, 16, new(-9.2f, -4, -.1f), .2f, .29f, shadows: true) with { Pattern = _blinds, Near = 3.3f, Scatter = 2.2f });
        foreach (float x in Tubes)
            lights.Add(LocalLight.Area(new(x, 3.0f, -.1f), Cool * (11 * lamps), 11, -Vector3.UnitY, .08f, 2.4f, Vector3.UnitZ) with { Scatter = .5f });
        foreach (var at in Pendants)
            lights.Add(LocalLight.Spot(at, Warm * (26 * lamps), 8, -Vector3.UnitY, .95f, 1.02f, shadows: true) with { Pattern = _cage, Up = Vector3.UnitX, Scatter = 1.3f });
        for (int i = 0; i < Washers.Length; i++)
            lights.Add(LocalLight.Spot(Washers[i], Warm * (13 * lamps), 6, -Vector3.UnitY, 1.3f, 1.4f) with { Pattern = _washer, Up = i < 5 ? -Vector3.UnitX : -Vector3.UnitZ });
        for (int side = -1; side <= 1; side += 2)
            lights.Add(LocalLight.Spot(Garage.Headlamp(side) + new Vector3(0, 0, .03f), Halogen * (110 * beams), 14, new(0, -.03f, 1), 1.1f, 1.3f, shadows: side > 0)
                with { Pattern = _beam, Flare = 1, FlareRadius = .07f, Specular = .6f, Scatter = .3f });
        _scene.LocalLights = [.. lights];

        _scene.Batches.Clear();
        _scene.Batches.Add(_room);
        _scene.Batches.Add(_cabinet with { Mesh = coated ? _cabinetCoated : _cabinetBare });
        _scene.Batches.Add(Still(coated ? _coated : _bare, Car, "body"));
        _scene.Batches.Add(_car);
        _scene.Batches.Add(_wheels);
        // The area lights already reflect the tubes in the lacquer, so the room's picture leaves them out.
        Glow(_tubes, Car, 5.5f * lamps);
        Glow(_bulbs, Room, 14 * lamps);
        Glow(_headlamps, Car, 30 * beams);
        Glow(_tailLamps, Car, .9f * beams);

        if (ink > 0)
        {
            _hud.Begin(aspect);
            _hud.Text(18, _hud.Height - 26, (coated ? "LACQUER ON" : "LACQUER OFF").AsSpan(), new Vector4(1, .95f, .86f, .9f * ink));
            _hud.AppendTo(_scene);
        }
        return _scene;
    }

    private void Glow(Mesh mesh, int layer, float strength) =>
        _scene.Batches.Add(new(mesh.WithShading(_roomLook.With("glow", new Vector4(0, 0, 0, strength))), [new(Identity, Vector4.One)]) { Layers = layer, Passes = RenderPass.Color });
}
