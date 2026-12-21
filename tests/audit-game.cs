using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

// Signal Box. The flat enamel mountain tile needs only four corners.
// The neighboring knobs have real rounded profiles and share one indexed mesh.
public sealed class ProjectGame : Game
{
    private const int Divisions = 128;
    private readonly Scene _scene = new() { ClearColor = new(.054f, .096f, .138f, 1) };
    private readonly Batch[] _needles = new Batch[61];
    private int _channel;

    public override string Title => "Signal Box";
    public override bool Cinematic => true;
    public override bool SupportsViewSwitch => false;
    public override bool IsComplete => Tick == 120;
    public override Replay<GameInput> Replay { get; } = new(Enumerable.Range(1, 120)
        .Select(t => new ScheduledInput<GameInput>(t, t <= 60 ? GameInput.East : GameInput.West)).ToArray());
    public override JsonObject State => new() { ["receiver"] = new JsonObject { ["channel"] = _channel } };
    protected override void OnReset() => _channel = 0;
    protected override void OnTick(GameInput input)
    {
        _channel += input == GameInput.East ? 1 : input == GameInput.West ? -1 : 0;
        _channel = Math.Clamp(_channel, 0, 60);
        if (_channel == 60) Emit(new("tuned", "receiver"));
    }

    public ProjectGame()
    {
        Vector3 eye = new(0, 0, 500), sun = Vector3.Normalize(new(-1, 2, 0));
        _scene.Lighting = new(Lighting.DirectionalShadow(Vector3.Zero, sun, 600), new(eye, 0), new(sun, 1),
            default, default);

        var gold = Plate(new(.78f, .41f, .105f));
        var ink = Plate(new(.008f, .016f, .02f));
        var enamel = Plate(new(.022f, .11f, .116f));
        void Panel(Mesh mesh, float x, float y, float z, float w, float h) =>
            _scene.Batches.Add(new(mesh, [At(x, y, z, w, h)]) { Passes = RenderPass.Color });
        Panel(ink, 4, -7, -3, 440, 212);
        Panel(gold, 0, 0, -2, 440, 212);
        Panel(enamel, 0, 0, -1, 434, 206);
        Panel(gold, -100, 0, 0, 172, 140);
        Panel(ink, -100, 0, 1, 168, 136);
        Panel(Tile(), -100, 0, 2, 160, 128);
        Panel(gold, 5, 0, 1, 2, 164);

        Vector2[] centers = [new(60, 42), new(153, 42), new(60, -42), new(153, -42)];
        var knobs = centers.Select(p => At(p.X, p.Y, 2, 1, 1)).ToArray();
        _scene.Batches.Add(new(Knob(), knobs) { Passes = RenderPass.Color });
        for (int step = 0; step < _needles.Length; step++)
        {
            var hands = new Instance[centers.Length];
            for (int i = 0; i < hands.Length; i++)
            {
                float angle = .9f * i + (step - 30) * (i % 2 == 0 ? .065f : -.05f);
                hands[i] = new(CreateScale(4, 16, 1) * CreateTranslation(0, 9, 0) *
                    CreateRotationZ(angle) * CreateTranslation(centers[i].X, centers[i].Y, 14), Vector4.One);
            }
            _needles[step] = new(gold, hands) { Passes = RenderPass.Color };
        }
        _scene.Batches.Add(_needles[0]);
    }

    public override Scene Draw(bool is3D, float aspect, float yaw, float blend)
    {
        _scene.ViewProjection = CreateLookAt(new(0, 0, 500), Vector3.Zero, Vector3.UnitY) *
            CreateOrthographic(360 * aspect, 360, 1, 1000);
        _scene.Batches[^1] = _needles[_channel];
        return _scene;
    }

    private static Instance At(float x, float y, float z, float w, float h) =>
        new(CreateScale(w, h, 1) * CreateTranslation(x, y, z), Vector4.One);

    private static Vertex Corner(float u, float v) =>
        new(new(u - .5f, .5f - v, 0), Vector3.UnitZ, Vector4.One, new(u, v));

    private static Mesh Plate(Vector3 color) =>
        new([Corner(0, 0), Corner(0, 1), Corner(1, 1), Corner(1, 0)], [0, 1, 2, 0, 2, 3])
            { Material = new PbrMaterial(new(0, 0, 0, 1), 0, 1, color) };

    private static Mesh Tile()
    {
        const int stride = Divisions + 1;
        var vertices = new Vertex[stride * stride];
        var indices = new uint[6 * Divisions * Divisions];
        int next = 0;
        for (int y = 0; y < stride; y++)
        for (int x = 0; x < stride; x++)
        {
            uint a = (uint)(y * stride + x);
            vertices[a] = Corner((float)x / Divisions, (float)y / Divisions);
            if (x == Divisions || y == Divisions) continue;
            indices[next++] = a;
            indices[next++] = a + stride;
            indices[next++] = a + stride + 1;
            indices[next++] = a;
            indices[next++] = a + stride + 1;
            indices[next++] = a + 1;
        }
        var map = new TextureMap(Landscape(), MinFilter: 9728, MagFilter: 9728);
        return new Mesh(vertices, indices)
        {
            Uv1 = new Vector2[vertices.Length], Maps = new SurfaceMaps(Emissive: map),
            Material = new PbrMaterial(new(0, 0, 0, 1), 0, 1, Vector3.One)
        };
    }

    private static Atlas Landscape()
    {
        var pixels = new byte[40 * 32 * 4];
        int offset = 0;
        for (int y = 0; y < 32; y++)
        for (int x = 0; x < 40; x++)
        {
            int peak = 7 + Math.Abs(13 - x);
            int color = y < 6 ? 0x233258 : y < 12 ? 0x50588a : 0xbb7190;
            if ((x - 28) * (x - 28) + (y - 10) * (y - 10) <= 36) color = 0xffcd73;
            if (y >= peak) color = y < 13 ? 0xffe6c0 : x < 13 ? 0x348080 : 0x245370;
            if (y >= 14 + Math.Abs(34 - x) / 2 || y > 22 - Math.Abs(8 - x) / 2) color = 0x172e49;
            if (y >= 23) color = y % 3 == 0 && Math.Abs(26 - x) < 5 ? 0xf99465 :
                (x + y * 3) % 13 < 4 ? 0x3996a2 : 0x196079;
            pixels[offset++] = (byte)(color >> 16);
            pixels[offset++] = (byte)(color >> 8);
            pixels[offset++] = (byte)color;
            pixels[offset++] = 255;
        }
        return new Atlas(40, 32, pixels);
    }

    private static Mesh Knob()
    {
        const int slices = 36;
        var vertices = new List<Vertex> { new(new(0, 0, 10), Vector3.UnitZ, Vector4.One, default) };
        var indices = new List<uint>();
        foreach (var (radius, height, slope) in new[] { (19, 10, 0), (24, 9, .6f), (28, 5, 1f), (33, 0, 2f) })
        {
            uint first = (uint)vertices.Count;
            for (uint i = 0; i < slices; i++)
            {
                float angle = MathF.Tau * i / slices;
                Vector3 radial = new(MathF.Cos(angle), MathF.Sin(angle), 0);
                vertices.Add(new(radial * radius + Vector3.UnitZ * height,
                    Vector3.Normalize(Vector3.UnitZ + radial * slope), Vector4.One, default));
                uint a = first + i, b = first + (i + 1) % slices;
                if (first == 1) indices.AddRange([0, a, b]);
                else indices.AddRange([a - slices, a, b, a - slices, b, b - slices]);
            }
        }
        return new Mesh(vertices.ToArray(), indices.ToArray())
        {
            Material = new PbrMaterial(new(.94f, .54f, .16f, 1), .61f, .45f, new(.03f, .034f, .039f))
        };
    }
}
