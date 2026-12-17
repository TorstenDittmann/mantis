using System.Numerics;
using Mantis.Rendering;
using static System.MathF;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

internal sealed partial class Garden
{
    private void Arcade()
    {
        var column = Register(Lathe(16, (.269f, 0), (.267f, .193f), (.207f, .234f), (.219f, .304f),
            (.161f, .379f), (.132f, 1.739f), (.167f, 1.787f), (.168f, 1.841f), (.145f, 1.877f),
            (.225f, 1.963f), (.225f, 2.032f)), _limestone, RenderPass.Both);
        for (int i = -2; i < 2; i++)
        {
            var pos = new Vector3(2.5f * i + 1.25f, 0, -8.14f);
            Place(column, pos, Vector3.One, Ivory);
            Place(_ashlar, pos + 2.042f * Y, new(.512f, .144f, .529f), Honey);
            Place(_trim, pos + 2.13f * Y, new(.55f, .062f, .547f), Ivory);
            Place(_ashlar, pos + 2.895f * Y, new(.213f, 1.51f, .224f), Wood);
        }
        for (int i = -1; i <= 1; i++)
        {
            var p = new Vector3(i * 2.5f, 2.14f, -8.14f);
            Arc(_ashlar, p, X * 1.178f, Y * 1.211f, .201f, Honey, 32, PI, .289f);
            Arc(_trim, p + .134f * Z, X * 1.27f, Y * 1.299f, .061f, Ivory, 36, PI, .091f);
            Arc(_trim, p + .164f * Z, X * 1.128f, Y * 1.157f, .031f, Azure, 36, PI, .044f);
            Place(_ashlar, p + 1.234f * Y + .047f * Z, new(.234f, .314f, .382f), Ivory);
        }
        for (int i = 0; i < 4; i++)
            Place(_ashlar, new(0, 3.688f, -8.69f + .43f * i), new(8.4f, .168f, .128f), Wood);
        foreach (int s in Signs)
        {
            Place(_ashlar, new(s * 3.94f, 1.27f, -5), new(.256f, 2.54f, 11), 0xe5a26d);
            Place(_trim, new(s * 3.94f, 2.58f, -5), new(.43f, .117f, 11), Ivory);
            foreach (float z in new[] { -2.03f, -5, -7.92f })
            {
                Place(_ashlar, new(s * 3.737f, 1.43f, z), new(.385f, 2.86f, .387f), Ivory);
                Place(_trim, new(s * 3.737f, 2.86f, z), new(.535f, .135f, .533f), Honey);
            }
            Place(_ashlar, new(s * 2.46f, .134f, -4.28f), new(.18f, .272f, 7.61f), Stone);
        }
        // A stepped roofline seen between the archways.
        for (int i = -3; i <= 3; i++)
        {
            float x = 3.46f * i, h = i == 0 ? 1.12f : Range(3.31f, 6.39f), z = Range(-16, -13);
            Place(_trim, new(x, h * .5f, z), new(3.59f, h, 2), i % 2 == 0 ? 0xfab47d : Honey);
            Place(_trim, new(x, h, z), new(3.81f, .27f, 2.4f), Red);
            if (i != 0) Window(new(x, h - 2.25f, z + 1), .967f);
        }
        var trees = Register(Cypress(), new(Vector4.One, 0, .96f, new(.013f, .023f, .035f)));
        for (int i = -8; i <= 8; i++)
        {
            if (i == 0) continue;
            var p = new Vector3(.921f * i + Range(-.093f, .093f), 0, Range(-12.5f, -9.75f));
            float h = Range(3, 5.55f), w = Range(.92f, 1.28f);
            Place(trees, p, new(w, h, w), i % 3 == 0 ? 0x497139 : 0x2c5e44, i * 2, Range(.69f, 1.08f));
        }
        for (int i = 0; i < 3; i++) _scene.Batches.Add(new(Ridge(i), Unit) { Passes = RenderPass.Color });
    }

    // The ridges get cooler and hazier as they recede. Lighten the foothills
    // where the valley collects mist, keeping the crest visible above it.
    private Mesh Ridge(int layer)
    {
        List<Vertex> vertices = [];
        List<uint> indices = [];
        float z = -21 - layer * 4;
        for (int j = -78; j <= 78; j++)
        {
            float x = j * .271f;
            float y = 3.64f + layer * 1.91f + 1.14f * Cos(x * .419f + layer * 4) +
                .52f * Sin(x + layer * 3.55f) + Range(-.135f, .135f);
            uint k = (uint)vertices.Count;
            vertices.Add(new(new(x, 0, z), Z, Pigment(0x9cb9bd), default));
            vertices.Add(new(new(x, y, z), Z, Pigment(0x4c8583, .51f + .29f * Cos(.78f * x)), default));
            if (j > -78) indices.AddRange([k - 2, k, k + 1, k - 2, k + 1, k - 1]);
        }
        var mist = new Vector3(.077f, .133f, .178f) * (1 + .89f * layer);
        return new(vertices.ToArray(), indices.ToArray()) { Material = new(Vector4.One, 0, 1, mist) };
    }

    private static Mesh Cypress()
    {
        var rng = new Random(631);
        List<Vertex> vertices = [];
        List<uint> indices = [];
        const int sides = 19, levels = 30;
        for (int j = 0; j <= levels; j++)
        for (int i = 0; i < sides; i++)
        {
            float a = Tau * i / sides, t = (float)j / levels;
            float shape = .22f + .196f * Cos(t * PI) + .136f * Sin(t * PI);
            float r = shape * (.76f + .34f * rng.NextSingle() + .118f * Sin(a * 7 + 3 * t));
            var dir = Around(a);
            var n = Vector3.Normalize(dir + (.21f + rng.NextSingle() * .82f) * Y);
            var pos = r * dir + (t + .04f * rng.NextSingle()) * Y + .079f * Sin(t * 8) * X;
            float shade = (.36f + .76f * t) * (.52f + rng.NextSingle());
            uint k = (uint)vertices.Count, next = (uint)(j * sides + (i + 1) % sides);
            vertices.Add(new(pos, n, new(shade, shade, shade, 1), default));
            if (j != 0) indices.AddRange([k - sides, next - sides, next, k - sides, next, k]);
        }
        return new(vertices.ToArray(), indices.ToArray());
    }

    private const int Sectors = 80, Rings = 22, Spouts = 8;
    private Mesh _pool = null!, _bead = null!, _mote = null!;
    private const int PollenCount = 84;
    private readonly Vector3[] _pollen = new Vector3[PollenCount];
    private readonly DynamicInstances _drops = new(Spouts * 12), _flecks = new(PollenCount);
    private float _lastPhase = float.NaN;

    // Positions on the fountain floor, angular directions and distance to each jet stay fixed.
    private readonly record struct Wave(Vector3 Ground, Vector3 Radial, Vector3 Tangent, float Distance,
        float Decay, float RadialPhase, float Offset, float CrossPhase, float LateralPhase);
    private readonly Wave[] _waves = new Wave[(Rings + 1) * Sectors];
    private static Vector3 Jet(float a, float t) =>
        Well + Around(a) * (.451f + .419f * t) + Y * (1.203f + .34f * t - 1.176f * t * t);

    private void Fountain()
    {
        void Carve(int color, params (float, float)[] profile) =>
            Place(Register(Lathe(48, profile), _limestone, RenderPass.Both), Well, Vector3.One, color);

        Place(_contact, Well + .01f * Y, new(1.255f), 0);
        Carve(0xe3ba91, (1.255f, 0), (1.25f, .084f), (1.18f, .117f), (1.155f, .197f),
            (1.154f, .366f), (1.213f, .389f), (1.218f, .46f), (1.182f, .493f),
            (1.069f, .493f), (1.034f, .459f), (1.03f, .131f));
        Carve(Azure, (1.16f, .176f), (1.16f, .354f));
        Carve(Honey, (.396f, .319f), (.38f, .492f), (.239f, .569f), (.166f, .643f),
            (.19f, .735f), (.147f, .77f), (.101f, .902f), (.171f, .997f),
            (.396f, 1.056f), (.489f, 1.159f), (.491f, 1.211f), (.426f, 1.227f), (0, 1.199f));
        Carve(Azure, (.162f, 1.18f), (.116f, 1.283f), (.081f, 1.456f),
            (.132f, 1.507f), (.137f, 1.546f), (0, 1.529f));
        var bronze = Register(Lathe(24, (.043f, 1.49f), (.053f, 1.58f), (.127f, 1.672f),
            (.119f, 1.731f), (0, 1.925f)), new(Vector4.One, .72f, .247f));
        Place(bronze, Well, Vector3.One, Copper);
        for (int k = 0; k < 14; k++)
        {
            float a = k * Tau / 14;
            var d = Around(a);
            Bar(_brass, Well + .118f * d + 1.691f * Y, Well + 1.914f * Y, .013f, 0xf9bf53);
            Bar(_trim, Well + .348f * d + 1.035f * Y, Well + .479f * d + 1.155f * Y, .041f, Azure);
            Place(_brass, Well + .176f * d + .699f * Y, new(.032f, .074f, .032f), Copper, a);
        }
        for (int k = 0; k < 56; k++)
        {
            float a = k * Tau / 56;
            var p = Well + Around(a) * 1.162f + .263f * Y;
            var model = CreateScale(.103f, .103f, .023f) * CreateRotationZ(PI / 4) *
                CreateRotationY(a) * CreateTranslation(p);
            _trim.Items.Add(new(model, Pigment(k % 2 == 0 ? Ivory : 0x36bbbe)));
            Place(_brass, p + .014f * Around(a), new(.047f, .047f, .014f), Copper, a);
        }
        foreach (var (r, h) in new[] { (1.16f, .169f), (1.16f, .361f), (.493f, 1.186f), (.186f, .733f), (.368f, .495f), (.166f, .988f), (.138f, 1.511f), (.126f, 1.68f) })
            Arc(_brass, Well + h * Y, X * r, Z * r, .023f, Copper, 56);

        var water = new PbrMaterial(Vector4.One, .48f, .119f, new(.004f, .029f, .041f));
        var spill = Register(Geometry.Cube, water);
        for (int i = 0; i < Spouts; i++)
        {
            float a = (i + .5f) * Tau / Spouts;
            for (int j = 0; j < 13; j++)
                Bar(spill, Jet(a, j / 13f), Jet(a, (j + 1) / 13f), .03f - .001f * j, 0x79e4ef);
        }
        List<uint> indices = [];
        for (uint k = 0; k < Rings * Sectors; k++)
        {
            uint j = (k + 1) % Sectors == 0 ? k + 1 - Sectors : k + 1;
            indices.AddRange([k, k + Sectors, j, j, k + Sectors, j + Sectors]);
        }
        for (int i = 0; i < _waves.Length; i++)
        {
            float a = Tau * (i % Sectors) / Sectors;
            float r = .298f + .744f * (i / Sectors) / Rings;
            float arc = (a % (Tau / Spouts) - PI / Spouts) * r;
            float distance = Sqrt(arc * arc + (r - .87f) * (r - .87f));
            var radial = Around(a);
            _waves[i] = new(Well + r * radial, .317f * radial, .193f * Around(a + PI / 2),
                distance * 65, Exp(-8 * distance), r * 61, Sin(a * Spouts), r * 23 + 17 * a, r * 22);
        }
        _pool = new(new Vertex[_waves.Length], indices.ToArray()) { Material = water };
        _scene.Batches.Add(new(_pool, Unit) { Passes = RenderPass.Color });
        var sphere = Lathe(6, (0, -1), (.883f, -.427f), (1, .197f), (.697f, .822f), (0, 1));
        _bead = new(sphere.Vertices, sphere.Indices) { Material = new(Vector4.One, .32f, .16f, new(.58f, .95f, 1)) };
        _mote = new(sphere.Vertices, sphere.Indices) { Material = new(Vector4.One, 0, 1, new(3.7f, 2.19f, .44f)) };
        for (int i = 0; i < _pollen.Length; i++) _pollen[i] = new(Range(-2.7f, 2.7f), Range(.18f, 3.44f), Range(-8, .85f));
    }

    private void Spray(float phase)
    {
        if (_lastPhase != phase)
        {
            UpdateWater(phase);
            _lastPhase = phase;
        }
        _scene.Batches.Add(_drops.Bind(_bead, RenderPass.Color));
        _scene.Batches.Add(_flecks.Bind(_mote, RenderPass.Color));
    }

    private void UpdateWater(float phase)
    {
        for (int i = 0; i < _pool.Vertices.Length; i++)
        {
            ref readonly var wave = ref _waves[i];
            float ring = Sin(wave.Distance - 34 * phase) * wave.Decay;
            float ripple = ring * 2 + .53f * Cos(wave.RadialPhase - phase * 23 + wave.Offset) +
                .48f * Sin(wave.CrossPhase + phase * 9);
            float a = Tau * (i % Sectors) / Sectors;
            float lateral = Sin(wave.LateralPhase - phase * 14 - a * 12);
            var n = Vector3.Normalize(Y + wave.Radial * ripple + wave.Tangent * lateral);
            var p = wave.Ground + (.414f + .009f * ripple) * Y;
            _pool.Vertices[i] = new(p, n, Pigment(0x138690, Max(.24f, 1 + .34f * ripple + 1.8f * ring)), default);
        }
        _pool.MarkVerticesChanged();
        for (int i = 0; i < _drops.Count; i++)
        {
            float a = (i / 12 + .5f) * Tau / Spouts;
            float t = phase * 23 / Tau + i * .617f;
            t -= Floor(t);
            var point = i % 12 < 5 ? Jet(a, t) : Jet(a, 1) + Around(i * 7) * .156f * t + Y * t * (1 - t) * .56f;
            float r = .001f + .011f * Sin(t * PI);
            _drops[i] = new(CreateScale(r, 1.61f * r, r) * CreateTranslation(point), Vector4.One);
        }
        for (int i = 0; i < _flecks.Count; i++)
        {
            float t = phase + i * 7.23f;
            var p = _pollen[i] + .226f * Around(t) + .142f * Y * Sin(2 * t + i);
            _flecks[i] = new(CreateScale(.0036f + .0023f * Sin(t * 7)) * CreateTranslation(p), Vector4.One);
        }
    }
}
