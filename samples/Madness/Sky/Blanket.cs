using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Mantis.Core;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// The land as one sees it: with the snow on it. The land of a <see cref="Level"/> is the firm ground under the boots, and the snow stands a hand higher, near and far.
/// Around the eye the net of <see cref="Cover"/> is this snow. There the painted land goes back down to the firm ground, unseen, so that a track has room.
/// </summary>
internal sealed class Blanket
{
    /// <summary>How deep loose snow lies, in metres.</summary>
    public const float Deep = .085f;
    /// <summary>The painted land is down on the firm ground until <see cref="Down"/> metres from the eye, and up at the height of the snow from <see cref="Up"/>. The net reaches further than that.</summary>
    private const float Down = 7.6f, Up = 8.8f, Step = .25f;
    private Level _level; private Terrain _land; private readonly Terrain _snow; private readonly TerrainGeometry _drawn; private Func<Vector3, Vector3, Vector4> _colour; private (Vector2 Low, Vector2 High, float Deep)[] _roofs;
    private readonly ConditionalWeakTable<Instance[], Instance[]> _lower = []; private readonly HashSet<TerrainTile> _pinned = []; private readonly bool _lies;

    /// <param name="colour">The vertex color for a point of the land and its normal, as <see cref="Snow.Ground"/> wants it.</param>
    public Blanket(Level level, Terrain land, Func<Vector3, Vector3, Vector4> colour, ShaderMaterial shading)
    {
        (_level, _land, _colour) = (level, land, colour); _lies = land.CellSize <= 4; _roofs = Roofs(level);
        _snow = land; if (_lies) _snow = new((x, z) => _next is { } next ? next[(int)MathF.Round(z / land.CellSize) - _corner.Z * TerrainTile.Size + 1, (int)MathF.Round(x / land.CellSize) - _corner.X * TerrainTile.Size + 1] : land.Height(x, z), land.CellSize, land.Capacity, maxSlope: land.MaxSlope);
        _drawn = new(_snow, (at, normal) => _colour(at, normal)) { Shading = shading };
    }
    private static (Vector2, Vector2, float)[] Roofs(Level level) => [.. level.Zones.Where(z => z.Shelter > .1f && Beneath(z.Shelter) < 1).Select(z => (new Vector2(z.Low.X, z.Low.Z), new Vector2(z.High.X, z.High.Z), Beneath(z.Shelter)))];

    /// <summary>
    /// The land was laid again, as after a fall or for the next beat. Only the tiles that have become different are painted again, which takes a moment instead of up to two seconds.
    /// False if it is another land.
    /// </summary>
    public bool Again(Level level, Terrain land, Func<Vector3, Vector3, Vector4> colour)
    {
        if (!_lies || land.CellSize != _land.CellSize || land.MaxSlope != _land.MaxSlope || !_known.Keys.ToHashSet().SetEquals(land.Tiles)) return false;
        (_level, _land, _colour, _roofs, _laid) = (level, land, colour, Roofs(level), false); return true;
    }
    // What the snow of a tile was painted from, without its heights.
    private readonly Dictionary<TerrainTile, int> _known = [];

    // The tile that is just being laid.
    private float[,]? _next; private TerrainTile _corner; private bool _laid;
    /// <summary>Lay the snow on every tile of the land. Whoever draws it earlier waits for the rest.</summary>
    public IEnumerable<float> Load()
    {
        if (_laid || !_lies) yield break; TerrainTile[] tiles = [.. _land.Tiles]; var snow = new (float[,] Heights, int Kind)[tiles.Length]; foreach (float done in Work.Steps(tiles, Heights, snow)) yield return done * .9f; if (_laid) yield break;
        for (int i = 0; i < tiles.Length; i++) { (_next, _corner) = (snow[i].Heights, tiles[i]); if (_known.TryGetValue(tiles[i], out int kind) && kind == snow[i].Kind && _snow.Samples(tiles[i]).SequenceEqual(MemoryMarshal.CreateReadOnlySpan(ref _next[0, 0], _next.Length))) continue; _known[tiles[i]] = snow[i].Kind; _snow.Load(tiles[i]); } _next = null; _laid = true;
        // The first look over a land asks for all of its tiles at once, which takes more than a second on a wide one.
        var far = LodProjection.Create(Matrix4x4.CreateLookAt(new(0, 30000, 0), Vector3.Zero, Vector3.UnitZ) * Matrix4x4.CreatePerspectiveFieldOfView(1, 1, .1f, 60000), 64, 64, 1);
        for (int i = 0; i < tiles.Length; i++) { _drawn.Get(tiles[i], far); if (i % 4 == 3) yield return .9f + .1f * i / tiles.Length; } yield return 1;
    }

    private (float[,] Heights, int Kind) Heights(TerrainTile tile)
    {
        const int n = TerrainTile.Stride; int kinds = 17; var land = _land.Samples(tile); var all = new float[n, n]; float cell = _land.CellSize;
        for (int j = 0; j < n; j++) for (int i = 0; i < n; i++)
        {
            int left = Math.Max(0, i - 1), right = Math.Min(n - 1, i + 1), back = Math.Max(0, j - 1), front = Math.Min(n - 1, j + 1); float dx = (land[j * n + right] - land[j * n + left]) / ((right - left) * cell), dz = (land[front * n + i] - land[back * n + i]) / ((front - back) * cell);
            float x = (tile.X * TerrainTile.Size + i - 1) * cell, z = (tile.Z * TerrainTile.Size + j - 1) * cell, bare = _level.Bare(x, z); var kind = _level.Lies(new(x, 0, z)); kinds = HashCode.Combine(kinds, kind, bare);
            all[j, i] = land[j * n + i] + Rise(x, z, kind, bare, 1 / MathF.Sqrt(1 + dx * dx + dz * dz));
        }
        return (all, kinds);
    }

    /// <summary>How much of the snow finds its way under a roof.</summary>
    public static float Beneath(float shelter) => Math.Clamp(1.4f - shelter * 2.4f, 0, 1);
    /// <summary>How deep the snow of a kind of ground is, where 1 is <see cref="Deep"/>.</summary>
    public static float Thick(Stuff kind) => kind switch { Stuff.Snow => 1, Stuff.Packed => .62f, _ => 0 };
    /// <summary>What a storm has left where it swept.</summary>
    public static float Left(float swept) => Math.Clamp(1.15f - swept * 1.6f, 0, 1);

    // How far the snow stands over a point of the land's own grid. None lies in a room or next to it, because the grid is too coarse for walls.
    // up: how far the land looks up there. Where it is too steep the rock looks through.
    private float Rise(float x, float z, Stuff kind, float bare, float up)
    {
        float deep = Thick(kind); if (deep == 0) return 0; float cell = _land.CellSize; foreach (var (low, high, under) in _roofs) if (under < deep && x > low.X - cell && x < high.X + cell && z > low.Y - cell && z < high.Y + cell) deep = MathF.Min(deep, under);
        return Deep * deep * Left(bare) * Range.Smooth(.72f, .80f, up);
    }

    /// <summary>How far the snow stands over the firm ground at a point.</summary>
    public float Over(float x, float z) => _lies ? _snow.Height(x, z) - _land.Height(x, z) : 0;
    /// <summary>The vertex color of the land at a point of its grid.</summary>
    public Vector4 Colour(float x, float z)
    {
        float cell = _land.CellSize; var normal = Vector3.Normalize(new(_snow.Height(x - cell, z) - _snow.Height(x + cell, z), 2 * cell, _snow.Height(x, z - cell) - _snow.Height(x, z + cell))); return _colour(new(x, _snow.Height(x, z), z), normal);
    }

    public void Draw(Scene scene, World world, Vector3 eye)
    {
        if (!_laid) foreach (float _ in Load()) { }
        bool net = _lies && Cover.Lies(world, eye); float size = _snow.TileSize, wide = _snow.CellSize * 3 + Up;
        if (net)
        {
            // The tiles around the eye keep all their points.
            for (int z = (int)MathF.Floor((eye.Z - wide) / size); z <= (int)MathF.Floor((eye.Z + wide) / size); z++) for (int x = (int)MathF.Floor((eye.X - wide) / size); x <= (int)MathF.Floor((eye.X + wide) / size); x++) if (_snow.Contains(new(x, z)) && _pinned.Add(new(x, z))) _drawn.Pin(new(x, z));
            _pinned.RemoveWhere(t => { bool far = Away(t) > wide + 2; if (far) _drawn.Pin(t, false); return far; });
        }
        int first = scene.Batches.Count; _drawn.AppendVisible(scene, 1920, 1080); if (!_lies) return;
        for (int i = first; i < scene.Batches.Count; i++)
        {
            var batch = scene.Batches[i]; var corner = batch.Instances[0].Model.Translation;
            // What casts the shadow is the firm ground, or every track would lie in the shadow of the snow around it.
            if (batch.Passes == RenderPass.Shadow) scene.Batches[i] = batch with { Instances = _lower.GetValue(batch.Instances, static all => [new(all[0].Model * Matrix4x4.CreateTranslation(0, -Deep, 0), all[0].Color)]) };
            else if (net && Away(new((int)MathF.Round(corner.X / size), (int)MathF.Round(corner.Z / size))) < Up) scene.Batches[i] = batch with { Mesh = Sunk(batch.Mesh, corner, eye, this) };
        }
        float Away(TerrainTile t) { float x = MathF.Max(0, MathF.Max(t.X * size - eye.X, eye.X - (t.X + 1) * size)), z = MathF.Max(0, MathF.Max(t.Z * size - eye.Z, eye.Z - (t.Z + 1) * size)); return MathF.Sqrt(x * x + z * z); }
    }

    private sealed class Low { public Mesh? Mesh; public (float, float, ulong) At; }
    private static readonly ConditionalWeakTable<Vertex[], Low> s_low = [];
    /// <summary>The same mesh with its points around the eye down on the firm ground.</summary>
    public static Mesh Sunk(Mesh mesh, Vector3 corner, Vector3 eye, Blanket blanket)
    {
        // It follows the eye in steps. The net above hides them.
        var at = (MathF.Round(eye.X / Step) * Step, MathF.Round(eye.Z / Step) * Step, mesh.VertexRevision); var low = s_low.GetValue(mesh.Vertices, static _ => new()); if (low.Mesh?.Indices != mesh.Indices) low.Mesh = null; if (low.Mesh != null && low.At == at) return low.Mesh;
        var from = mesh.Vertices; low.At = at; low.Mesh ??= new Mesh([.. from], mesh.Indices) { Shading = mesh.Shading }; var to = low.Mesh.Vertices;
        for (int i = 0; i < from.Length; i++)
        {
            var p = from[i].Position + corner; float x = p.X - at.Item1, z = p.Z - at.Item2, far = x * x + z * z; to[i] = far >= Up * Up ? from[i] : from[i] with { Position = from[i].Position - new Vector3(0, blanket.Over(p.X, p.Z) * (1 - Range.Smooth(Down, Up, MathF.Sqrt(far))), 0) };
        }
        low.Mesh.MarkVerticesChanged(); return low.Mesh;
    }
}
