using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

/// <summary>Draws the street, the hotel and the live reflection between them.</summary>
internal sealed class View
{
    private static readonly DaySky Sky = new(new() { Latitude = 35.7f, DayOfYear = 84, MoonAge = 4, Adaptation = .8f, Ground = new(.12f, .115f, .11f) });
    /// <summary>Sunset was forty minutes ago. The lamps do most of the work, and the sky is still blue.</summary>
    private static readonly DaySky.Frame Evening = Sky.At(18.72);
    private const float Stops = .85f;
    private static readonly Vector3 Amber = new(.42f, .128f, .006f), White = new(.76f, .77f, .76f), Red = new(.36f, .02f, .02f), Silver = new(.42f, .44f, .46f);
    /// <summary>The model, the radius of its wheels and its paint, in the order of <see cref="Street.Cars"/>.</summary>
    private static readonly (string Name, float Wheel, Vector3 Paint)[] Makes =
        [("city-taxi", .32f, Amber), ("suv", .36f, White), ("hatchback", .32f, Red), ("estate-car", .33f, Silver), ("hatchback", .32f, White)];
    private static readonly (string Name, float Pace, float Height, float Seed, int Carries)[] Bodies = [("artist", .964f, 1, 47.8f, 2), ("salaryman", 1.013f, 1.03f, 2.1f, 2), ("office", .913f, .98f, 8.7f, 0)];

    private readonly Scene _scene = new();
    private readonly Hud _hud = new(640, 360);
    private readonly MaterialGlobals _globals;
    private readonly List<Batch> _fixed = [];
    private readonly Figure[] _figures;
    private readonly Vehicle[] _vehicles;
    private readonly Mesh _taxiTrim = TaxiTrim(wheel: false), _rim = TaxiTrim(wheel: true);
    private readonly List<LocalLight> _lights = [];
    private readonly float _shine;

    /// <summary>
    /// One mirror for the polished forecourt and one for the water in the road, which lies a step lower. The surfaces
    /// decide how much of it shows: joints and rough asphalt blur it.
    /// </summary>
    private readonly LiveReflection[] _live =
    [
        LiveReflection.Floor(new(0, Street.Step, (Street.Kerb + Street.Hotel) / 2), new(13, .03f, (Street.Hotel - Street.Kerb) / 2)),
        LiveReflection.Floor(new(0, 0, (Street.Across + Street.Kerb) / 2), new(40, .03f, (Street.Kerb - Street.Across) / 2)),
    ];

    public View()
    {
        var assets = Assets.Load(typeof(ProjectGame).Assembly);
        _globals = assets.CreateGlobals();
        _scene.Globals = _globals;
        var people = assets.Surface("people");
        _figures = [.. Bodies.Select((b, i) => new Figure(b.Name, b.Pace, i, people))];
        _globals.SetTexture("bones", Figure.Joints(_figures));
        var cars = assets.Surface("cars");
        var models = Makes.Select(m => m.Name).Distinct().ToDictionary(n => n, n => new Vehicle(n, cars));
        _vehicles = [.. Makes.Select(m => models[m.Name])];
        // The two stalks are part of the taxi's imported body. Keep their
        // feet on the fenders while bringing the mirror housings outboard.
        foreach (ref var v in _vehicles[0].Body[0].Vertices.AsSpan())
        {
            var p = v.Position;
            if (p.Z < 1.6f || p.Z > 1.8f || p.Y < .86f) continue;
            var foot = new Vector3(CopySign(.73f, p.X), .84f, 1.706f);
            var scale = new Vector3(1.55f, 1.35f, 1.75f);
            p = foot + (p - foot) * scale;
            p.X += CopySign(.54f * (p.Y - foot.Y), p.X);
            var normal = v.Normal / scale;
            normal.Y -= CopySign(.54f, p.X) * normal.X;
            v = v with { Position = p, Normal = Vector3.Normalize(normal), Color = new(p, v.Color.W) };
        }
        // The reduced models hold a few triangles without any area.
        foreach (var levels in _figures.Select(f => f.Levels).Concat(models.Values.SelectMany(v => new[] { v.Body, v.Wheel }))) levels[0] = Geometry.RemoveDegenerateTriangles(levels[0]);

        _shine = Pow(2, -Evening.Exposure - Stops);
        _globals["dusk"] = new(1, .9f, 0, _shine);
        Build(assets);

        _scene.SunShadows = new() { Cascades = 2, Distance = 40, Resolution = 1024, Softness = .06f, CasterReach = 40 };
        _scene.AmbientOcclusion = new(.7f, 1.15f) { HalfResolution = true };
        _scene.Reflections = new(1, 30, 32, .4f, .32f);
        _scene.Bloom = new(1.15f, .2f, .72f);
        _scene.Temporal = new(.9f) { ShareDepth = true };
        _scene.Grading = new(.0f, .01f, 1.1f, 1.02f);
    }

    // ---- The street

    private void Build(Assets assets)
    {
        SurfaceShader wall = assets.Surface("wall"), plain = assets.Surface("plain"), city = assets.Surface("city");
        var materials = new Dictionary<string, ShaderMaterial>
        {
            ["glass"] = assets.Surface("glass").CreateMaterial(new PbrMaterial(Vector4.One, 0, .3f)).With("rooms", Files.Jpeg("rooms", 1)),
            ["signs"] = assets.Surface("signs").CreateMaterial(new PbrMaterial(Vector4.One, 0, .4f)).With("sheet", Files.Jpeg("signs")),
            ["ground"] = assets.Surface("ground").CreateMaterial(new PbrMaterial(Vector4.One, 0, .9f)).With("asphalt", Files.Jpeg("asphalt", 16)).With("asphaltdetail", Files.Jpeg("asphalt-detail", 16))
                .With("paving", Files.Jpeg("paving")).With("pavingdetail", Files.Jpeg("paving-detail")),
            ["stone"] = assets.Surface("stone").CreateMaterial(new PbrMaterial(Vector4.One, 0, .1f)).With("granite", Files.Jpeg("granite", 16)),
        };
        // Repeats in a meter, relief, metal and dirt, as in The Metropolis.
        foreach (var (name, sheet) in new (string, Vector4)[]
        {
            ("tile-white", new(.787f, 1, 0, .75f)), ("tile-dark", new(.5f, 1, 0, .6f)), ("tile-red", new(.5f, 1.1f, 0, .7f)), ("granite", new(.556f, .8f, 0, .7f)), ("concrete", new(.5f, 1, 0, 1)),
            ("plaster", new(.5f, 1, 0, 1)), ("panel", new(.478f, 1, 0, .8f)), ("shutter", new(.5f, 1.2f, .3f, .9f)), ("corrugated", new(.37f, 1.2f, .5f, .8f)), ("bitumen", new(.05f, .8f, 0, .4f)),
        }) materials[name] = wall.CreateMaterial(new PbrMaterial(Vector4.One, 0, .8f)).With("picture", Files.Jpeg(name)).With("relief", Files.Jpeg(name + "-detail")).With("measure", sheet);
        // Metal, roughness, dirt and light.
        foreach (var (name, look) in new (string, Vector4)[]
        {
            ("steel", new(.35f, .42f, .7f, 0)), ("duct", new(.9f, .4f, .6f, 0)), ("cloth", new(0, .9f, .5f, 0)), ("coated", new(.2f, .34f, .3f, 0)), ("lamp", new(0, .5f, .1f, 1.2f)), ("strip", new(0, .5f, .1f, 5)),
            ("wood", new(0, .5f, .1f, 0)), ("bronze", new(.8f, .34f, .2f, 0))
        }) materials[name] = plain.CreateMaterial(new PbrMaterial(Vector4.One, 0, .8f)).With("plain", look);

        var kit = new Kit(true);
        Ground(kit);
        Canopy(kit);
        // Shops across the street, and the hotel behind the camera.
        var random = new Random(11);
        float x = -48;
        foreach (var (style, width, floors) in ((int, float, int)[])[(Houses.Office, 14, 6), (Houses.Brick, 9, 4), (Houses.Tenants, 8.4f, 5), (Houses.Flats, 10.6f, 5), (Houses.Tenants, 8.6f, 4), (Houses.Old, 7, 3),
                     (Houses.Brick, 9.4f, 4), (Houses.Glass, 14, 7), (Houses.Tenants, 9, 5)])
        {
            Houses.Build(kit, new(random.Next(1 << 28), style, width, 12, floors, false, false), CreateTranslation(x, Street.Step, Street.Shops));
            x += width;
        }
        x = 48;
        foreach (var (style, width, floors) in ((int, float, int)[])[(Houses.Flats, 14, 5), (Houses.Tenants, 9, 5), (Houses.Office, 12, 6), (Houses.Store, 26, 5), (Houses.Brick, 10, 4), (Houses.Office, 14, 6), (Houses.Tenants, 9, 4)])
        {
            Houses.Build(kit, new(random.Next(1 << 28), style, width, 12, floors, false, false), CreateRotationY(PI) * CreateTranslation(x, Street.Step, Street.Hotel));
            x -= width;
        }
        Instance[] here = [new(Identity, Vector4.One)];
        foreach (var (material, vertices, indices) in kit.Meshes()) _fixed.Add(new(new Mesh(vertices, indices) { Shading = materials[material] }, here) { Id = material, StaticTransforms = true });
        foreach (var lamp in kit.Lamps) _lights.Add(LocalLight.Point(lamp.At, lamp.Color * _shine, lamp.Reach) with { Specular = .35f });
        foreach (var group in kit.Pieces.Where(p => p.Name is "potted_plant_01" or "exterior_aircon_unit").GroupBy(p => p.Name))
            _fixed.AddRange(new Prop(group.Key, city, new(.7f, 0, 0, 0)).At([.. group.Select(p => new Instance(p.At, new(1, 1, 1, .3f)))]));

        var post = new Prop("city-street-lamp.1", city, new(.7f, 0, 3, 0));
        List<Instance> posts = [];
        foreach (float at in (float[])[-31, -11.5f, 10.5f, 30])
        {
            posts.Add(new(CreateTranslation(at, Street.Step, Street.Across - .45f), Vector4.One));
            _lights.Add(LocalLight.Spot(new(at, 8.8f, Street.Across + 2.4f), new Vector3(1, .74f, .46f) * 420 * _shine, 17, -Vector3.UnitY, .75f, 1.25f) with { Specular = .5f });
        }
        _fixed.AddRange(post.At([.. posts]));
        for (int i = 0; i < _fixed.Count; i++) _fixed[i] = _fixed[i] with { Mesh = Geometry.RemoveDegenerateTriangles(_fixed[i].Mesh) };
        Vector3 middle = new(0, 0, 5.3f);
        // The nearest first, because a scene has room for a limited number.
        _lights.Sort((a, b) => Vector3.DistanceSquared(a.Position, middle).CompareTo(Vector3.DistanceSquared(b.Position, middle)));
        if (_lights.Count > 56) _lights.RemoveRange(56, _lights.Count - 56);
    }

    // color.x is the kind of ground and color.y the water on it. Strips along the street, wettest in the gutter.
    private static void Ground(Kit kit)
    {
        const float end = 60;
        void Strip(float kind, float wet, float z0, float z1, float y, string without = "bulr", float from = -end, float to = end) => kit.Box("ground", from, y - .3f, z0, to, y, z1, new(kind, wet, 0, 1), without);
        const string top = "bfulr";
        Strip(0, .12f, Street.Across + .5f, -4.4f, 0, top);
        Strip(0, .3f, -4.4f, Street.Kerb, 0, top);
        Strip(0, .5f, Street.Across, Street.Across + .5f, 0, top);
        for (float x = -end; x < end; x += 5) Strip(3, .1f, -3.62f, -3.5f, .003f, top, x, x + 2.4f);
        // Kerb stones face the road.
        Strip(2, .1f, Street.Across - .18f, Street.Across, Street.Step);
        Strip(1, .2f, Street.Shops - .6f, Street.Across - .18f, Street.Step, top);
        Strip(2, .1f, Street.Kerb, Street.Kerb + .2f, Street.Step, "fulr");
        kit.Box("stone", -13, Street.Step - .3f, Street.Kerb + .2f, 13, Street.Step, Street.Hotel + .6f, Vector4.One, top);
        foreach (int s in (int[])[-1, 1]) Strip(1, .2f, Street.Kerb + .2f, Street.Hotel + .6f, Street.Step, top, s < 0 ? -end : 13, s < 0 ? -13 : end);
    }

    // A flat roof over the forecourt on two bronze posts, with strips of light in a wooden ceiling.
    private void Canopy(Kit kit)
    {
        const float half = 8.5f, front = 2.6f, y = 4.3f;
        Vector4 wood = new(.24f, .12f, .055f, 1), bronze = new(.2f, .15f, .1f, 1), dark = new(.05f, .045f, .04f, 1);
        kit.Box("bronze", -half, y, front, half, y + .42f, front + .08f, bronze, "");
        foreach (int s in (int[])[-1, 1]) kit.Box("bronze", s * half, y, front, s * (half - .08f), y + .42f, Street.Hotel, bronze, "");
        kit.Box("steel", -half, y + .36f, front, half, y + .42f, Street.Hotel, dark, "u");
        for (float x = -half + .1f; x < half - .1f; x += .2f) kit.Box("wood", x, y + .06f, front + .08f, x + .185f, y + .1f, Street.Hotel, wood * (.85f + .3f * (Abs(x * 7.13f) % 1)), "t");
        for (int i = -2; i <= 2; i++)
        {
            float x = i * 3.1f;
            kit.Box("strip", x - .05f, y + .045f, front + .7f, x + .05f, y + .07f, Street.Hotel - .8f, new(1, .84f, .62f, 1), "t");
            _lights.Add(LocalLight.Spot(new(x, y, front + 3), new Vector3(1, .9f, .76f) * 60 * _shine, 9, new(0, -1, -.55f), .6f, 1.1f) with { Specular = 0 });
            // Those in front shine out to the cars.
            if (i % 2 == 0) _lights.Add(LocalLight.Spot(new(x, y, front), new Vector3(1, .88f, .72f) * 22 * _shine, 11, new(0, -1, -1.05f), .35f, .75f) with { Specular = .5f });
        }
        foreach (int s in (int[])[-1, 1]) kit.Pipe("bronze", new(s * 6.2f, Street.Step, front + .5f), new(s * 6.2f, y + .1f, front + .5f), .11f, bronze, 24);
    }

    // The taxi stops broadside to the camera. Fit the enamel checks and
    // recessed handles to its doors and the vents to its plain steel rims.
    // Merge each set once so the reflected view adds only two draws.
    private static Mesh TaxiTrim(bool wheel)
    {
        List<Vertex> vertices = [];
        List<uint> indices = [];
        var dark = new Vector4(.007f, .009f, .012f, 1);
        var chrome = new Vector4(.42f, .45f, .48f, 1);
        void Part(Vector3 size, Vector4 tint, Matrix4x4 frame)
        {
            uint start = (uint)vertices.Count;
            foreach (var v in Geometry.Cube.Vertices)
                vertices.Add(v with
                {
                    Position = Vector3.Transform(v.Position * size, frame),
                    Normal = Vector3.TransformNormal(v.Normal, frame),
                    Color = tint
                });
            foreach (uint i in Geometry.Cube.Indices) indices.Add(start + i);
        }
        void Plate(Vector3 center, Vector3 size, Vector4 tint, float angle = 0) =>
            Part(size, tint, CreateTranslation(center) * CreateRotationX(angle));
        void Seal(Vector3 a, Vector3 b, float width, Vector4 tint) =>
            Part(new(width, .018f, Vector3.Distance(a, b)), tint,
                CreateWorld((a + b) * .5f, Vector3.Normalize(b - a), Vector3.UnitX));
        if (wheel)
        {
            for (int i = 0; i < 10; i++)
            {
                float a = i * Tau / 10;
                Plate(new(.094f, .127f, 0), new(.006f, .049f, .036f), dark, a);
                if (i % 2 == 0)
                    Plate(new(.097f, .065f, 0), new(.014f, .018f, .018f), chrome, a);
            }
        }
        else
        {
            foreach (int side in new[] { -1, 1 })
            {
                // Black weatherstrips follow the sloped pillars and meet a
                // chrome rain channel across the base of the two windows.
                Vector3 Point(float x, float y, float z) => new(x * side, y, z);
                Seal(Point(.851f, 1.005f, .433f), Point(.725f, 1.386f, .047f), .026f, dark);
                Seal(Point(.725f, 1.386f, .047f), Point(.725f, 1.386f, -1.028f), .02f, dark);
                Seal(Point(.725f, 1.386f, -1.028f), Point(.851f, 1.005f, -1.198f), .025f, dark);
                Seal(Point(.851f, 1.005f, -.493f), Point(.725f, 1.386f, -.493f), .052f, dark);
                Plate(Point(.85f, .992f, -.382f), new(.016f, .015f, 1.68f), chrome);
                // Wrap the front and rear light clusters over the corners.
                Plate(Point(.837f, .717f, -2.215f), new(.035f, .138f, .174f), dark);
                Plate(Point(.857f, .699f, -2.215f), new(.012f, .078f, .166f), new(.95f, .008f, .006f, 1));
                Plate(Point(.857f, .759f, -2.215f), new(.012f, .031f, .166f), new(1, .2f, .005f, 1));
                Plate(Point(.835f, .683f, 2.204f), new(.038f, .078f, .134f), chrome);
                Plate(Point(.857f, .683f, 2.204f), new(.01f, .046f, .124f), new(.94f, .2f, .005f, 1));
                Plate(new(.848f * side, .764f, 0), new(.006f, .136f, 3.64f), dark);
                for (int i = 0; i < 54; i++)
                    Plate(new(.852f * side, .734f + .06f * (i % 2), (i - 26.5f) * .066f),
                        new(.004f, .06f, .066f), new(.67f, .65f, .58f, 1));
                foreach (float z in new[] { -.99f, -.06f })
                {
                    Plate(new(.848f * side, .897f, z), new(.011f, .046f, .174f), dark);
                    Plate(new(.858f * side, .907f, z), new(.015f, .021f, .147f), chrome);
                }
            }
        }
        return new([.. vertices], [.. indices]) { Material = new(Vector4.One, .4f, .34f) };
    }

    // ---- Every picture

    public Scene Draw(double tick, CameraPose camera, float aspect, bool live, float ink)
    {
        float seconds = (float)(tick / 60);
        _scene.Batches.Clear();
        if (aspect < 1.2f)
        {
            // Widen around the top edge of the shot as the camera dips.
            // Otherwise the real taxi reappears above its reflection.
            float fov = 2 * Atan(Tan(camera.FieldOfView / 2) * 1.2f / Max(.7f, aspect));
            float dip = Math.Clamp((Street.Pitch(tick) - .05f) / .278f, 0, 1);
            var forward = Vector3.Normalize(camera.Target - camera.Eye);
            var right = Vector3.Normalize(Vector3.Cross(forward, Vector3.UnitY));
            float tilt = Min(.5f * dip * (fov - camera.FieldOfView), Asin(forward.Y) + 1.42f);
            var aim = Vector3.TransformNormal(forward, CreateFromAxisAngle(right, -tilt));
            camera = camera with { Target = camera.Eye + aim, FieldOfView = fov };
        }
        _scene.ViewProjection = camera.ViewProjection(aspect, .1f, 400);
        _scene.Lighting = new(Lighting.DirectionalShadow(camera.Eye, Evening.LightDirection, 40), new(camera.Eye, seconds), new(Evening.LightDirection, 1), default, default);
        // Eyes and cameras adapt to the dark stone.
        Evening.Apply(_scene, Stops + 2.6f * (Street.Pitch(tick) - .05f));
        _scene.LiveReflections.Clear();
        if (live) _scene.LiveReflections.AddRange(_live);
        _scene.Batches.AddRange(_fixed);

        var cars = Street.Cars(tick);
        List<LocalLight> lights = [.. _lights];
        for (int i = 0; i < cars.Length; i++)
        {
            var car = cars[i];
            var (_, radius, paint) = Makes[i];
            var place = CreateRotationY(car.Way * PI / 2) * CreateTranslation(car.X, 0, car.Z);
            Vector4 color = new(paint, car.Lamps);
            _scene.Batches.Add(new(_vehicles[i].Body[0], [new(place, color)]) { Id = "traffic" });
            float turn = car.Rolled / radius % Tau;
            var wheels = _vehicles[i].Wheels;
            Matrix4x4 Roll(Matrix4x4 w) => CreateRotationX(w.M11 < 0 ? -turn : turn) * w * place;
            _scene.Batches.Add(new(_vehicles[i].Wheel[0], [.. wheels.Select(w => new Instance(Roll(w), color))]) { Id = "traffic" });
            if (i == 0)
            {
                _scene.Batches.Add(new(_taxiTrim, [new(place, Vector4.One)]) { Id = "traffic" });
                _scene.Batches.Add(new(_rim, [.. wheels.Select(w => new Instance(Roll(w), Vector4.One))]) { Id = "traffic" });
            }
            if (Abs(car.X) > 30) continue;
            Vector3 ahead = new(car.Way, 0, 0);
            // Split the taxi lights across the body so the wet pavement
            // catches two pools. Match the indicators in cars.glsl.
            int pairs = i == 0 ? 2 : 1;
            for (int j = 0; j < pairs; j++)
            {
                float side = pairs == 1 ? 0 : j == 0 ? 1 : -1;
                var at = new Vector3(car.X, .68f, car.Z + .69f * side);
                var rear = new Vector3(1, .05f, .02f) * ((car.Lamps & 1) != 0 ? 5 : 1);
                if ((car.Lamps & (j == 0 ? 2 : 4)) != 0 && seconds * 1.4f % 1 >= .5f)
                    rear += new Vector3(5, 1.65f, .1f);
                lights.Add(LocalLight.Spot(at + ahead * 2.35f, new Vector3(1, .93f, .8f) * (60 * _shine / pairs),
                    18, ahead + new Vector3(0, -.12f, 0), .25f, .6f) with { Specular = .5f });
                lights.Add(LocalLight.Point(at - ahead * 2.7f, rear * (_shine / pairs), 4) with { Specular = .5f });
            }
        }
        _scene.LocalLights = [.. lights];

        var people = Street.People(tick);
        for (int i = 0; i < people.Length; i++)
        {
            var (_, _, height, seed, carries) = Bodies[i];
            var clip = _figures[i].Clips["walk"];
            var place = CreateScale(height) * CreateRotationY(people[i].Way * PI / 2) * CreateTranslation(people[i].X, people[i].Y, people[i].Z);
            _scene.Batches.Add(new(_figures[i].Levels[0], [new(place, new(clip.Row(people[i].Walked / (_figures[i].Stride * height)), 0, seed, carries))]) { Id = "people" });
        }
        if (ink > 0)
        {
            _hud.Begin(aspect);
            _hud.Text(18, _hud.Height - 26, (live ? "LIVE REFLECTION ON" : "LIVE REFLECTION OFF").AsSpan(), new Vector4(1, .95f, .86f, .9f * ink));
            _hud.AppendTo(_scene);
        }
        return _scene;
    }
}
