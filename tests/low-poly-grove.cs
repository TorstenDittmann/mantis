using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

// Benchmark a fixed, lit view. At tick 60 the same placements use faceted meshes and coarser spheres.
public sealed class ProjectGame : Game
{
    public override string Title => "Fir Hollow";
    public override bool Cinematic => true;
    public override bool SupportsViewSwitch => false;
    public override Replay<GameInput> Replay { get; } = new([new(120, GameInput.None)]);
    public override bool IsComplete => Tick >= 120;
    protected override void OnReset() { }
    protected override void OnTick(GameInput input) { }
    public override JsonObject State => new() { ["faceted"] = Tick >= 60 };

    private Scene? _smooth, _faceted;

    public override Scene Draw(bool is3D, float aspect, float yaw, float blend)
    {
        Scene scene = Tick >= 60 ? _faceted ??= BuildScene(true) : _smooth ??= BuildScene(false);
        Vector3 focus = new(0, 1.4f, 0), eye = focus + new Vector3(6, 10, 18), sun = Vector3.Normalize(new(-.86f, 1.27f, .63f));
        scene.ViewProjection = CreateLookAt(eye, focus, Vector3.UnitY) * CreateOrthographic(11 * aspect, 11, .01f, 100);
        scene.Lighting = new(Lighting.DirectionalShadow(focus, sun, 32), new(eye, 0), new(sun, 1), default, new(.66f, .82f, .9f, 0));
        return scene;
    }

    private static Scene BuildScene(bool faceted)
    {
        var scene = new Scene
        {
            ClearColor = new(.66f, .82f, .9f, 1),
            SunLight = new(1.24f, 1.02f, .83f),
            HdrExposure = -.48f,
            Grading = new(Contrast: 1.01f, Saturation: 1.11f) { Lift = new(.008f, .016f, .034f), DarkHue = .75f },
            AmbientOcclusion = new(.52f, 1.5f),
            Environment = new(EnvironmentMap.Bake(1, 2, [new(.28f, .36f, .48f), new(.21f, .18f, .22f)], size: 8, samples: 32)) { Reflections = .18f },
        };
        var matte = new PbrMaterial(Vector4.One, 0, .95f);

        // An optional "pine" mesh replaces four procedural firs.
        Mesh? LoadPine()
        {
            var assets = Assets.Load(typeof(ProjectGame).Assembly);
            if (!assets.Metadata.Any(item => item.Kind == "mesh" && item.Id == "pine")) return null;
            var imported = assets.Mesh("pine");
            var shaped = faceted ? Geometry.FlatShaded(Geometry.RemoveDegenerateTriangles(imported)) : imported;
            // Assets.Mesh converts glTF vertex RGB to display values. PBR expects these back in linear light.
            static float Decode(float x) => x <= .04045f ? x / 12.92f : Pow((x + .055f) / 1.055f, 2.4f);
            var linear = shaped.Vertices.Select(v => v with { Color = new(Decode(v.Color.X), Decode(v.Color.Y), Decode(v.Color.Z), v.Color.W) }).ToArray();
            return new Mesh(linear, shaped.Indices) { Material = matte };
        }

        var pine = LoadPine();
        var cube = Solid.Box(Vector3.One).With(matte);
        var ball = faceted ? Solid.Icosphere(1).With(matte) : Solid.Sphere(1).With(matte);
        var crown = faceted ? Solid.Icosphere(1, 1).With(matte) : ball;
        var cone = Solid.Cone(1, 1, sides: 7);
        var stem = Solid.Cylinder(1, 1, sides: 6);
        var fir = (faceted ? cone.Faceted() : cone).With(matte);
        var tube = (faceted ? stem.Faceted() : stem).With(matte);
        var light = Solid.Box(Vector3.One).With(new(new(.5f, .35f, .07f, 1), 0, .8f, new(1.5f, .72f, .13f)));
        var gable = Solid.Extrude(Outline.Polygon([new(-1.55f, 0), new(1.55f, 0), new(0, 1.6f)]), 2.6f).With(matte);

        // Both scenes consume the same random sequence regardless of the meshes in use.
        var rng = new Random(19824);
        float R(float a, float b) => a + (b - a) * rng.NextSingle();
        Vector4 Paint(int color, float brightness = 1)
        {
            float C(int bits) => brightness * Pow((bits & 255) / 255f, 2.2f);
            return new(C(color >> 16), C(color >> 8), C(color), 1);
        }
        var groups = new InstanceBatcher();
        void Add(Mesh mesh, float x, float y, float z, float w, float h, float d, int color, float yaw = 0, float roll = 0, float factor = 1)
        {
            var m = CreateScale(w, h, d) * CreateRotationZ(roll) * CreateRotationY(yaw);
            m.Translation = new(x, y, z);
            groups.Add(mesh, m, Paint(color, factor));
        }
        void Box(float x, float y, float z, float w, float h, float d, int color, float yaw = 0, float roll = 0) => Add(cube, x, y, z, w, h, d, color, yaw, roll);

        // Each riverbank is one strip with a slight change of color from triangle to triangle.
        float River(float z) => 2.8f + 1.53f * Sin(z * .52f - .45f);
        float Width(float z) => 1.32f + .15f * Cos(z * .85f);
        const float land = .42f;
        var vertices = new List<Vertex>();
        var indices = new List<uint>();
        void Tri(Vector3 a, Vector3 b, Vector3 c, int color, float factor)
        {
            Vector3 n = Vector3.Normalize(Vector3.Cross(b - a, c - a));
            var tint = Paint(color, factor);
            uint start = (uint)vertices.Count;
            indices.AddRange([start, start + 1, start + 2]);
            vertices.Add(new(a, n, tint, default));
            vertices.Add(new(b, n, tint, default));
            vertices.Add(new(c, n, tint, default));
        }
        int[] colors = [0xc59c69, 0xb37c54, 0xb7ad5a, 0x9eb649, 0x92b34d, 0x92b34d, 0x87a54f, 0x7c984a];
        for (int side = -1; side <= 1; side += 2)
        {
            Vector3[] prev = [];
            for (int i = -27; i <= 27; i++)
            {
                float z = i * .65f, x = River(z) + side * Width(z);
                Vector3[] line =
                [
                    new(x - side * .19f, -.22f, z), new(x, .045f, z), new(x + side * .18f, .33f, z),
                    new(x + side * .29f, land, z), new(x + side * R(.78f, 1.05f), land, z),
                    new(x + side * R(2.2f, 3.2f), land, z), new(x + side * 6, land, z),
                    new(x + side * 10, land + R(0, .42f), z), new(x + side * 23, land + R(.2f, 2), z)
                ];
                for (int j = 1; j < prev.Length; j++)
                {
                    var (a, b) = side > 0 ? (prev, line) : (line, prev);
                    Tri(a[j - 1], b[j - 1], a[j], colors[j - 1], R(.92f, 1.08f));
                    Tri(b[j - 1], b[j], a[j], colors[j - 1], R(.91f, 1.1f));
                }
                prev = line;
            }
        }
        groups.Add(new Mesh([.. vertices], [.. indices]) { Material = matte }, Identity, Vector4.One);
        Box(0, -.05f, 0, 45, .1f, 38, 0x219dbc);
        for (int i = 0; i < 115; i++)
        {
            float z = R(-13, 12), x = River(z) + R(-.86f, .86f);
            Box(x, .004f, z, R(.13f, .62f), .005f, R(.018f, .052f), i % 4 == 0 ? 0xbdf8f3 : 0x62c7cf, -.32f);
        }
        int[] slates = [0x858798, 0x63667a, 0x9892a0, 0x7c818a, 0xa49998];
        void Rock(float x, float y, float z, float size) =>
            Add(ball, x, y, z, size * R(.65f, 1.1f), size * R(.51f, 1), size * R(.7f, 1.3f), slates[rng.Next(slates.Length)], R(0, Tau), R(-1, 1));
        for (int i = 0; i < 65; i++)
        {
            float z = R(-12, 11), x = River(z) + (i % 2 == 0 ? 1 : -1) * (Width(z) + R(-.46f, .36f));
            if (Abs(z - 3.5f) > .8f) Rock(x, .14f, z, R(.19f, .69f));
        }
        for (int i = 0; i < 10; i++)
        {
            float x = R(-11, 10), z = R(-9, -6);
            if (Abs(x - River(z)) > 3) Rock(x, .11f, z, R(1.1f, 3));
        }

        const int dark = 0x603f38, trim = 0x804634, wood = 0xcf8050, ochre = 0xefad68;
        void Pine(float x, float z, float h, float? yaw = null)
        {
            // Four fixed placements can use the optional model without changing the other trees.
            if (yaw is float angle && pine != null)
            {
                Add(pine, x, land, z, h / 11, h / 10.7f, h / 11, 0xffffff, angle);
                return;
            }
            float brightness = yaw.HasValue ? 1 : R(.76f, 1.08f);
            Add(tube, x, land + h * .21f, z, h * .034f, h * .47f, h * .034f, trim);
            for (int j = 0; j < 3; j++)
            {
                float s = h * (.26f - j * .042f);
                int color = j == 0 ? 0x167465 : j == 1 ? 0x238b68 : 0x4da367;
                Add(fir, x, land + h * (.39f + .186f * j), z, s, h * .49f, s, color, yaw ?? R(0, Tau), 0, brightness);
            }
        }
        void Alder(float x, float z, float h, int color)
        {
            Add(tube, x, land + h * .32f, z, h * .048f, h * .68f, h * .048f, trim);
            for (int i = 0; i < 4; i++)
            {
                float k = i * Tau / 3;
                float s = h * (i == 3 ? .33f : .26f);
                Add(crown, x + (i == 3 ? 0 : h * .2f * Cos(k)), land + h * (i == 3 ? .8f : R(.52f, .63f)), z + (i == 3 ? 0 : h * .2f * Sin(k)),
                    s, s * R(.98f, 1.17f), s, color, R(0, Tau), R(-.4f, .4f), R(.82f, 1.16f));
            }
        }
        for (int i = 0; i < 95; i++)
        {
            float x = R(-14, 10), z = R(-13, -4.8f);
            if (Abs(x - River(z)) > 2.2f) Pine(x, z, R(2, 6));
        }
        Pine(-5.1f, -2, 4.6f); Pine(-6.6f, -.9f, 5.55f, .91f); Pine(-4.8f, .85f, 3.1f);
        Pine(-2.7f, -3.7f, 4.8f); Pine(-.7f, -3.9f, 3.9f);
        Pine(5.1f, -2.4f, 5.4f, 2.05f); Pine(7.1f, -3.9f, 4.1f); Pine(5.9f, -.3f, 3.7f);
        Pine(8.5f, 1.7f, 4.7f); Pine(9.5f, 3, 3.1f); Pine(10.4f, .55f, 5.1f);
        Pine(-5.4f, 6.45f, 4.8f, .12f); Pine(-3.28f, 8.35f, 3.35f); Pine(-5.25f, 4.8f, 2.8f);
        Pine(10.54f, 6.34f, 4.85f, 1.7f); Pine(8.18f, 8.38f, 3.65f); Pine(9.29f, 9.57f, 4.87f);
        Alder(-7, 2, 3.4f, 0xd86a3b); Alder(-6.6f, -4.7f, 3.8f, 0xef9f32);
        Alder(3.82f, -3.75f, 3.4f, 0xf6af34); Alder(8.1f, -.7f, 3.2f, 0xe57e32);
        Alder(-1.55f, 7.5f, 2.55f, 0xffab2f); Alder(7.8f, 6.5f, 2.85f, 0xda603b);
        for (int i = 0; i < 40; i++)
        {
            float x = R(-11, 12), z = R(-4.6f, 9);
            if (Abs(x - River(z)) < 2.2f || (Abs(z - 3.5f) < 1.3f && x > -3) || (x > -4.3f && x < .4f && z < 3)) continue;
            for (int j = 0; j < 4; j++)
            {
                float a = x + R(-.57f, .57f), b = z + R(-.5f, .5f), s = R(.21f, .69f);
                if (i % 3 == 0) Rock(a, land, b, s);
                else Add(ball, a, land + s * .27f, b, s, s * .81f, s, i % 2 == 0 ? 0x599234 : 0x7baf35, R(0, Tau));
            }
        }

        // Cabin and porch
        const float cx = -1.95f, cz = -.6f;
        void Cabin(float x, float y, float z, float w, float h, float d, int color, float roll = 0) => Box(cx + x, land + y, cz + z, w, h, d, color, 0, roll);
        Cabin(0, .17f, 0, 3.25f, .38f, 2.74f, 0x73626a);
        Cabin(0, 1.15f, 0, 3.1f, 1.66f, 2.6f, wood);
        for (int i = 0; i < 8; i++) Cabin(0, .42f + i * .205f, 0, 3.14f, .18f, 2.63f, i % 2 == 0 ? 0xdd9057 : 0xc87b4b);
        Add(gable, cx, land + 1.95f, cz, 1, 1, 1, ochre);
        for (int k = -1; k <= 1; k += 2)
        {
            Cabin(1.51f * k, 1.14f, 1.3f, .14f, 1.85f, .17f, dark);
            Cabin(1.51f * k, 1.14f, -1.3f, .14f, 1.85f, .17f, dark);
            Cabin(.93f * k, 2.64f, 0, 2.76f, .22f, 3.4f, 0x8c372b, -k * .8f);
            for (int i = 0; i < 6; i++) Cabin((.13f + i * .32f) * k, 3.63f - i * .33f, 0, .552f, .12f, 3.43f, i % 2 == 0 ? 0xd73e22 : 0xca3a25, -k * .8f);
            Cabin(.95f * k, 2.64f, 1.75f, 2.85f, .23f, .15f, 0xffda88, -k * .8f);
            Cabin(1.89f * k, 1.72f, 0, .18f, .24f, 3.72f, dark);
            Cabin(.93f * k, 1.12f, 1.34f, .8f, .86f, .09f, dark);
            Add(light, cx + .93f * k, land + 1.12f, cz + 1.4f, .63f, .69f, .055f, 0xffffff);
            Cabin(.93f * k, 1.12f, 1.45f, .06f, .7f, .052f, dark);
            Cabin(.93f * k, 1.12f, 1.45f, .65f, .06f, .052f, dark);
            Cabin(.93f * k, .69f, 1.41f, .97f, .09f, .24f, ochre);
            Cabin(1.58f, 1.1f, .59f * k, .08f, .72f, .72f, dark);
            Add(light, cx + 1.64f, land + 1.1f, cz + .59f * k, .078f, .57f, .57f, 0xffffff);
            Cabin(1.7f, 1.1f, .59f * k, .052f, .57f, .06f, dark);
            Cabin(1.7f, 1.1f, .59f * k, .052f, .06f, .57f, dark);
        }
        Cabin(0, 3.67f, 0, .23f, .22f, 3.74f, 0x9a2e22);
        Cabin(0, 1.91f, 1.37f, 3.36f, .16f, .13f, dark);
        Cabin(0, 2.52f, 1.35f, .53f, .53f, .13f, dark, PI / 4);
        Add(light, cx, land + 2.52f, cz + 1.45f, .34f, .34f, .09f, 0xffffff, 0, PI / 4);
        Cabin(0, 1.01f, 1.36f, .89f, 1.62f, .11f, dark);
        Cabin(0, 1.01f, 1.45f, .72f, 1.41f, .09f, 0x257773);
        Cabin(.21f, .98f, 1.535f, .087f, .087f, .083f, 0xffbf23);
        Cabin(0, .23f, 1.64f, 3.47f, .18f, .66f, trim);
        for (int i = 0; i < 3; i++) Cabin(0, .08f + .1f * i, 2.35f - .23f * i, 1.31f, .14f, .25f, wood);
        Cabin(.91f, 3.14f, -.56f, .43f, 1.64f, .48f, 0x775f5a);
        Cabin(.91f, 3.98f, -.56f, .57f, .15f, .62f, 0x554951);
        for (int i = 0; i < 5; i++)
        {
            float s = .17f + i * .047f;
            Add(ball, cx + .93f + .145f * i + .03f * i * i, land + 4.37f + .26f * i, cz - .56f - .086f * i, s, s, s, 0xe7ddd4, R(0, Tau));
        }

        // Footbridge
        float bridge = River(3.5f);
        for (int i = 0; i <= 14; i++) Box(bridge - 2.1f + i * .30f, .57f + .13f * Sin(PI * i / 14), 3.5f, .285f, .15f, R(1.16f, 1.42f), i % 2 == 0 ? 0xc8874f : 0xe2a662);
        for (int side = -1; side <= 1; side += 2)
        {
            Box(bridge, .48f, 3.5f + side * .44f, 4.3f, .19f, .17f, dark);
            Box(bridge, 1.15f, 3.5f + side * .64f, 4.33f, .095f, .095f, trim);
            for (int i = -1; i <= 1; i++)
            {
                Add(tube, bridge + 1.97f * i, .62f, 3.5f + side * .64f, .11f, 1.39f, .11f, trim);
                Add(tube, bridge + 1.97f * i, 1.33f, 3.5f + side * .64f, .114f, .042f, .114f, ochre);
            }
        }
        for (int i = 0; i < 21; i++)
        {
            float t = i / 20f, x = i <= 10 ? -2 + 4.03f * t * 2 : 6.36f + (t - .5f) * 12, z = i <= 10 ? 3.5f - 1.48f * Pow(1 - t * 2, 3) : 3.5f - .68f * Sin(t * Tau);
            Add(tube, x, land + .002f + i * .00062f, z, R(.57f, .74f), .021f, R(.46f, .65f), 0xe0b66d, R(0, Tau));
        }
        for (int i = 0; i < 76; i++)
        {
            float x = R(-11, 12), z = R(-5, 9);
            if (Abs(x - River(z)) < 1.92f || (Abs(z - 3.5f) < 1.05f && x > -3) || (x > -4f && x < .4f && z < 2.6f)) continue;
            for (int j = 0; j < 5; j++)
            {
                float xx = x + R(-.48f, .48f), zz = z + R(-.44f, .44f), h = R(.1f, .28f);
                Add(fir, xx, land + h * .46f, zz, .048f, h, .057f, 0x6c9d36, 0, R(-.4f, .4f));
                if (i % 3 == 1) Add(ball, xx, land + h, zz, .07f, .068f, .07f, j % 2 == 0 ? 0xffe353 : 0xfff2d6);
            }
        }
        for (int i = 0; i < 14; i++)
        {
            float x = R(-6.3f, -3f), z = R(6.5f, 9.15f);
            if (i % 3 == 0) Rock(x, .5f, z, R(.4f, 1));
            else Add(ball, x, .63f, z, .6f, .56f, .6f, 0x5d9233, R(0, Tau));
        }
        for (int i = 0; i < 5; i++)
        {
            float x = -5.48f + .86f * i;
            Box(x, .79f, 3.83f, .12f, .78f, .12f, trim);
            if (i < 4) for (int j = 0; j < 2; j++) Box(x + .43f, .69f + .29f * j, 3.84f, .9f, .1f, .08f, wood);
        }
        scene.Batches.AddRange(groups.Build());
        return scene;
    }
}
