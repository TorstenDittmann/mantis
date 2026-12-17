using System.Numerics;
using Mantis.Benchmarks;
using Mantis.Rendering;

namespace Mantis.Desktop;

/// <summary>Both views use the benchmark's exact actor positions, headings and obstacle grid.</summary>
internal sealed class TileView
{
    private const int Side = TileWorld.ChunkSize;
    private const int Across = TileWorld.Size / Side;
    private readonly record struct Chunk(Vector3 Min, Vector3 Max, Instance[] Obstacles);

    private static readonly Mesh Floor = Quad(textured: true);
    private static readonly Mesh Tile = Quad(textured: false);
    private static readonly Mesh Marker = Arrow();
    private readonly Scene _scene = new() { Texture = Grid() };
    private readonly TileWorld _world;
    private readonly Instance[] _floor = new Instance[Across * Across];
    private readonly Chunk[] _chunks = new Chunk[Across * Across];
    private Instance[]? _markers;

    public int VisibleChunks { get; private set; }
    public int VisibleObstacles { get; private set; }

    public TileView(int actors)
    {
        _world = new TileWorld(actors);
        _scene.Batches.EnsureCapacity(_chunks.Length + 2);
        for (int i = 0; i < _chunks.Length; i++)
        {
            int left = i % Across * Side, top = i / Across * Side;
            var ground = Matrix4x4.CreateScale(Side, 1, Side);
            ground.Translation = new Vector3(left + Side / 2, 0, top + Side / 2);
            _floor[i] = new Instance(ground, Vector4.One);

            var obstacles = new List<Instance>();
            for (int y = top; y < top + Side; y++)
                for (int x = left; x < left + Side; x++)
                {
                    if (!_world.IsSolid(x, y))
                        continue;
                    float wave = .5f + .5f * MathF.Sin(x * .12f + MathF.Cos(y * .11f) * 2 + y * .08f);
                    float height = .45f + 1.28f * wave;
                    var model = Matrix4x4.CreateScale(.91f, height, .91f);
                    model.Translation = new Vector3(x + .5f, height / 2, y + .5f);
                    var color = Vector4.Lerp(new Vector4(.26f, .32f, .65f, 1), new Vector4(.17f, .88f, .8f, 1), wave);
                    obstacles.Add(new Instance(model, color));
                }
            _chunks[i] = new Chunk(new Vector3(left, 0, top), new Vector3(left + Side, 2, top + Side),
                obstacles.ToArray());
        }
    }

    public void Step()
    {
        _world.Step();
        _markers = null;
    }

    public Scene Draw(bool is3D, float aspect, float yaw)
    {
        Vector3 center = new(TileWorld.Size / 2, 0, TileWorld.Size / 2);
        var rotation = Matrix4x4.CreateRotationY(yaw + (is3D ? -.56f : 0));
        var eye = center + Vector3.Transform(is3D ? new Vector3(0, 200, 174) : new Vector3(0, 200, 0), rotation);
        var up = is3D ? Vector3.UnitY : Vector3.Transform(-Vector3.UnitZ, rotation);
        float height = is3D ? 69 : 95;
        _scene.ViewProjection = Matrix4x4.CreateLookAt(eye, center, up)
            * Matrix4x4.CreateOrthographic(height * aspect, height, 1, 512);

        VisibleChunks = VisibleObstacles = 0;
        _scene.Batches.Clear();
        _scene.Add(Floor, _floor);
        foreach (var chunk in _chunks)
        {
            if (!Geometry.Visible(chunk.Min, chunk.Max, _scene.ViewProjection))
                continue;
            _scene.Add(is3D ? Geometry.Cube : Tile, chunk.Obstacles);
            VisibleChunks++;
            VisibleObstacles += chunk.Obstacles.Length;
        }

        _scene.Add(Marker, _markers ??= Markers());
        return _scene;
    }

    private Instance[] Markers()
    {
        var actors = _world.Actors;
        var markers = new Instance[actors.Length];
        for (int i = 0; i < actors.Length; i++)
        {
            var (x, y, heading) = actors[i];
            var model = Matrix4x4.CreateRotationY(-heading * MathF.PI / 2);
            model.Translation = new Vector3(x + .5f, .92f, y + .5f);
            markers[i] = new Instance(model, Vector4.One);
        }
        return markers;
    }

    // A single 16 × 16 tile texture covers each chunk. Texel zero tints all solid meshes white.
    private static Atlas Grid()
    {
        const int size = Side * 8;
        byte[] pixels = new byte[size * size * 4];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                int offset = (y * size + x) * 4;
                int light = x == 0 || y == 0 ? 21 : x % 8 == 0 || y % 8 == 0 ? 8 : 0;
                pixels[offset] = (byte)(11 + light);
                pixels[offset + 1] = (byte)(18 + light);
                pixels[offset + 2] = (byte)(36 + light);
                pixels[offset + 3] = 255;
            }
        pixels.AsSpan(0, 4).Fill(255);
        return new Atlas(size, size, pixels);
    }

    private static Mesh Quad(bool textured)
    {
        Vertex Point(float x, float z) => new(new Vector3(x - .5f, 0, z - .5f), Vector3.Zero, Vector4.One,
            textured ? new Vector2(x, z) : Vector2.Zero);
        return new Mesh([Point(0, 0), Point(0, 1), Point(1, 1), Point(1, 0)], [0, 1, 2, 0, 2, 3]);
    }

    private static Mesh Arrow()
    {
        var vertices = new List<Vertex>();
        var indices = new List<uint>();
        void Layer(float size, float y, Vector4 color)
        {
            uint n = (uint)vertices.Count;
            void Point(float x, float z) => vertices.Add(new Vertex(
                new Vector3(x * size, y, z * size), Vector3.Zero, color, Vector2.Zero));
            Point(1, 0);
            Point(-.77f, -.75f);
            Point(-.39f, 0);
            Point(-.77f, .75f);
            indices.AddRange([n, n + 1, n + 2, n, n + 2, n + 3]);
        }
        Layer(1, 0, new Vector4(1, .3f, .13f, 1));
        Layer(.69f, .015f, new Vector4(1, .94f, .48f, 1));
        return new Mesh(vertices.ToArray(), indices.ToArray());
    }
}
