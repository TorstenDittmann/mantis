using System.Numerics;
using Mantis.Core;

namespace Mantis.Rendering;

/// <summary>
/// One detail level of a plant. An instance uses the last level whose error in world units, at scale 1, stays below
/// <see cref="Scene.LodPixelError"/> pixels. The first level has error 0. All meshes of a level draw together, for
/// example a trunk and its crown.
/// </summary>
public sealed record FoliageLevel(float Error, params Mesh[] Meshes);

/// <summary>One kind of plant: where it grows, how it looks and how far it is drawn.</summary>
/// <param name="Scatter">Its places. Gameplay can read the same ones.</param>
/// <param name="Levels">One to four detail levels in order of growing error. Y points up and the root is at the origin.</param>
public sealed record FoliageLayer(TerrainScatter Scatter, params FoliageLevel[] Levels)
{
    /// <summary>Distance from the eye at which the last plants disappear.</summary>
    public float Reach { get; init; } = 100;
    /// <summary>
    /// Part of the reach that keeps every plant. Beyond it, more and more disappear. Each has its own distance, which
    /// a vertex function reads as i.instance.w and can use to shrink the plant before it goes.
    /// </summary>
    public float Dense { get; init; } = .5f;
    /// <summary>
    /// Dissolve plants from one level into the next and over the last fifth of their distance. False switches at once.
    /// Plants that dissolve draw both levels for a while.
    /// </summary>
    public bool Blend { get; init; } = true;
    /// <summary>How far plants lean with the ground, from 0 for upright trees to 1 for grass.</summary>
    public float Tilt { get; init; }
    /// <summary>Largest distance in world units that a vertex function moves a vertex out of the resting mesh.</summary>
    public float Sway { get; init; }
    /// <summary>
    /// Casts the shadow of every plant on tiles within <see cref="ShadowReach"/>. Null casts none. Use a coarse mesh
    /// without a vertex function, because the sun's shadow maps then only draw again when tiles come or go.
    /// </summary>
    public Mesh? Shadow { get; init; }
    public float ShadowReach { get; init; } = 60;
    /// <summary>
    /// Casts moving shadows into the nearest <see cref="SwayCascades"/> sun cascades in place of <see cref="Shadow"/>,
    /// which keeps the others. Lights other than the sun draw both. Use a coarse mesh whose vertex function bends it like the visible levels.
    /// </summary>
    public Mesh? SwayingShadow { get; init; }
    /// <summary>Sun cascades, nearest first, that <see cref="SwayingShadow"/> covers.</summary>
    public int SwayCascades { get; init; } = 1;
    /// <summary>Linear RGB for each plant, or null for white. Surface shaders read it as i.instance.rgb.</summary>
    public Func<ScatterPoint, Vector3>? Tint { get; init; }
}

/// <summary>
/// Draws plants on the resident tiles of a <see cref="Terrain"/>. Plants near the eye are placed once and stay on the
/// GPU, which picks the visible ones and their detail level each frame. Tiles follow loading, eviction and edits.
/// </summary>
public sealed class TerrainFoliage : IDisposable
{
    // Plants that share a buffer. A tile that comes or goes only rewrites its own group.
    private sealed class Group
    {
        public readonly ResidentScene Color = new() { RefineVertexBounds = true }, Shadow = new() { RefineVertexBounds = true };
        public int Tiles;
    }

    private sealed class Patch
    {
        public required Group Group;
        public readonly List<int> Color = [], Shadow = [];
        public Batch[] Casters = [];
        public Vector3 Min, Max;
        public int Plants;
        public long Bytes;
        public bool Stale;
    }

    private sealed class Kind(FoliageLayer layer, float tileSize)
    {
        public readonly FoliageLayer Layer = layer;
        public readonly BatchBounds Box = Bounds(layer);
        public readonly bool Fades = layer.Levels.All(l => l.Meshes.All(m => m.Shading != null || m.Impostor != null));
        // Few plants per tile share buffers over a larger area, so that far trees do not cost one draw per tile.
        public readonly int GroupShift = layer.Reach > 4 * tileSize ? 2 : 1;
        public readonly Dictionary<TerrainTile, Patch> Patches = [];
        public readonly Dictionary<TerrainTile, Group> Groups = [];

        private static BatchBounds Bounds(FoliageLayer layer)
        {
            Vector3 min = new(float.PositiveInfinity), max = new(float.NegativeInfinity);
            foreach (var mesh in layer.Levels.SelectMany(l => l.Meshes))
            {
                var (low, high) = InstanceBlocks.LocalBox(mesh);
                (min, max) = (Vector3.Min(min, low), Vector3.Max(max, high));
            }
            return new(min, max);
        }
    }

    private readonly Terrain _terrain;
    private readonly Kind[] _kinds;
    private readonly List<ScatterPoint> _points = [];
    private readonly List<(float Distance, Kind Kind, TerrainTile Tile)> _missing = [];
    private readonly List<TerrainTile> _remove = [];
    private bool _disposed;

    public TerrainFoliage(Terrain terrain, params ReadOnlySpan<FoliageLayer> layers)
    {
        ArgumentNullException.ThrowIfNull(terrain);
        foreach (var layer in layers)
        {
            ArgumentNullException.ThrowIfNull(layer);
            var levels = layer.Levels;
            if (levels.Length is < 1 or > 4 || levels[0].Error != 0 || levels.Any(l => l.Meshes.Length == 0))
                throw new ArgumentException("Expected one to four levels with meshes, the first with error 0.", nameof(layers));
            for (int i = 1; i < levels.Length; i++)
                if (!(levels[i].Error > levels[i - 1].Error && float.IsFinite(levels[i].Error)))
                    throw new ArgumentException("Expected levels in order of growing error.", nameof(layers));
            if (layer.SwayingShadow != null && (layer.Shadow == null || layer.SwayCascades is < 1 or > SunShadows.MaxCascades))
                throw new ArgumentException("A swaying shadow needs a still one for the other cascades, and one to four cascades.", nameof(layers));
            if (!(layer.Reach > 0 && float.IsFinite(layer.Reach) && layer.Dense is >= 0 and <= 1 && layer.Tilt is >= 0 and <= 1 &&
                layer.Sway >= 0 && float.IsFinite(layer.Sway) && layer.ShadowReach >= 0))
                throw new ArgumentException("Expected finite foliage distances and shares from 0 to 1.", nameof(layers));
        }
        _terrain = terrain;
        _kinds = new Kind[layers.Length];
        for (int i = 0; i < layers.Length; i++) _kinds[i] = new(layers[i], terrain.TileSize);
        terrain.Changed += Invalidate;
    }

    /// <summary>Plants that are placed now, over all layers.</summary>
    public int Plants => _kinds.Sum(k => k.Patches.Values.Sum(p => p.Plants));
    /// <summary>
    /// Bytes of plant transforms for all detail levels and shadows. The CPU keeps them twice and the GPU once, plus
    /// room for the visible ones.
    /// </summary>
    public long InstanceBytes => _kinds.Sum(k => k.Patches.Values.Sum(p => p.Bytes));

    /// <summary>Place everything again, for example after changing what a density returns.</summary>
    public void Clear()
    {
        foreach (var kind in _kinds)
        {
            kind.Patches.Clear();
            kind.Groups.Clear();
        }
    }

    public void Dispose()
    {
        _disposed = true;
        _terrain.Changed -= Invalidate;
        Clear();
    }

    private void Invalidate(TerrainArea area)
    {
        if (!area.Edit)
        {
            var tile = TerrainTile.FromQuad(area.X0, area.Z0);
            foreach (var kind in _kinds) Remove(kind, tile);
            return;
        }
        for (int z = (area.Z0 - 1) >> 5; z <= area.Z1 >> 5; z++)
            for (int x = (area.X0 - 1) >> 5; x <= area.X1 >> 5; x++)
                foreach (var kind in _kinds)
                    if (kind.Patches.TryGetValue(new(x, z), out var patch)) patch.Stale = true;
    }

    /// <summary>
    /// Append the plants around the eye of <see cref="Scene.Lighting"/>, including those outside the view, because the
    /// GPU selects them. Places new tiles, nearest first, up to a number per call that spreads the cost over frames.
    /// Tiles with edited ground are always placed again at once.
    /// </summary>
    public void Append(Scene scene, int maxTiles = int.MaxValue)
    {
        ArgumentNullException.ThrowIfNull(scene);
        ArgumentOutOfRangeException.ThrowIfNegative(maxTiles);
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (scene.Lighting is not { } lighting) throw new InvalidOperationException("Foliage needs lighting with a camera position.");
        var eye = lighting.EyeTime.AsVector3();
        float size = _terrain.TileSize;
        _missing.Clear();
        foreach (var kind in _kinds)
        {
            // Keep a tile a little longer than needed, so that small movements do not place it over and over.
            _remove.Clear();
            foreach (var (tile, patch) in kind.Patches)
                if (Distance(tile) > kind.Layer.Reach + size / 2) _remove.Add(tile);
                else if (patch.Stale) _missing.Add((-1, kind, tile));
            foreach (var tile in _remove) Remove(kind, tile);
            foreach (var tile in _terrain.Tiles)
                if (Distance(tile) is var distance && distance < kind.Layer.Reach && !kind.Patches.ContainsKey(tile))
                    _missing.Add((distance, kind, tile));
        }
        _missing.Sort(static (a, b) => (a.Distance, a.Tile.Z, a.Tile.X).CompareTo((b.Distance, b.Tile.Z, b.Tile.X)));
        foreach (var (distance, kind, tile) in _missing)
        {
            if (distance >= 0 && maxTiles-- <= 0) break;
            Remove(kind, tile);
            Place(kind, tile);
        }
        foreach (var kind in _kinds)
        {
            if (kind.Layer.Shadow != null)
                foreach (var patch in kind.Patches.Values) Cast(patch, eye, kind.Layer.ShadowReach);
            foreach (var group in kind.Groups.Values)
            {
                group.Color.AppendTo(scene);
                group.Shadow.AppendTo(scene);
            }
        }

        float Distance(TerrainTile tile)
        {
            var (low, high) = _terrain.Range(tile);
            var min = new Vector3((float)((double)tile.X * size), low, (float)((double)tile.Z * size));
            return Vector3.Distance(eye, Vector3.Clamp(eye, min, new(min.X + size, high, min.Z + size)));
        }
    }

    // The CPU selects casting tiles, because a distance test on the GPU would redraw the sun's maps every frame.
    private static void Cast(Patch patch, Vector3 eye, float reach)
    {
        if (patch.Casters.Length == 0) return;
        float distance = Vector3.Distance(eye, Vector3.Clamp(eye, patch.Min, patch.Max));
        if (patch.Shadow.Count == 0 && distance < reach)
            foreach (var batch in patch.Casters) patch.Shadow.Add(patch.Group.Shadow.Add(batch));
        else if (patch.Shadow.Count > 0 && distance > reach * 1.1f)
        {
            foreach (int handle in patch.Shadow) patch.Group.Shadow.Remove(handle);
            patch.Shadow.Clear();
        }
    }

    private static TerrainTile GroupOf(Kind kind, TerrainTile tile) => new(tile.X >> kind.GroupShift, tile.Z >> kind.GroupShift);

    private static void Remove(Kind kind, TerrainTile tile)
    {
        if (!kind.Patches.Remove(tile, out var patch)) return;
        foreach (int handle in patch.Color) patch.Group.Color.Remove(handle);
        foreach (int handle in patch.Shadow) patch.Group.Shadow.Remove(handle);
        if (--patch.Group.Tiles == 0) kind.Groups.Remove(GroupOf(kind, tile));
    }

    private void Place(Kind kind, TerrainTile tile)
    {
        var layer = kind.Layer;
        _points.Clear();
        layer.Scatter.Collect(_terrain, tile, _points);
        var key = GroupOf(kind, tile);
        if (!kind.Groups.TryGetValue(key, out var group)) kind.Groups.Add(key, group = new());
        group.Tiles++;
        var patch = new Patch { Group = group, Plants = _points.Count, Min = new(float.PositiveInfinity), Max = new(float.NegativeInfinity) };
        kind.Patches.Add(tile, patch);
        if (_points.Count == 0) return;

        // The GPU rejects blocks of 64 plants before it looks at single ones. Dense plants are therefore split into
        // quarters of the tile, and each quarter by the distance at which its plants disappear, so that whole blocks do.
        int quarters = _points.Count > 4 * InstanceBlocks.Size ? 2 : 1;
        int tiers = layer.Dense < 1 ? Math.Clamp(_points.Count / (quarters * quarters * InstanceBlocks.Size), 1, 4) : 1;
        float half = _terrain.TileSize / quarters;
        var buckets = new List<(Instance Plant, float Vanish)>[quarters * quarters * tiers];
        for (int i = 0; i < buckets.Length; i++) buckets[i] = [];
        foreach (var point in _points)
        {
            int x = Math.Clamp((int)((point.Position.X - tile.X * _terrain.TileSize) / half), 0, quarters - 1);
            int z = Math.Clamp((int)((point.Position.Z - tile.Z * _terrain.TileSize) / half), 0, quarters - 1);
            int tier = Math.Min((int)(point.Rank * tiers), tiers - 1);
            var tint = layer.Tint?.Invoke(point) ?? Vector3.One;
            float vanish = layer.Reach * (layer.Dense + (1 - layer.Dense) * point.Rank);
            buckets[(z * quarters + x) * tiers + tier].Add((new(Transform(point, layer.Tilt), new(tint, kind.Fades ? vanish : 1)), vanish));
        }

        var casters = new List<Batch>();
        for (int bucket = 0; bucket < buckets.Length; bucket++)
        {
            if (buckets[bucket].Count == 0) continue;
            // Few objects fill a tile this far, but a page holds a limited number.
            foreach (var part in buckets[bucket].Chunk(ResidentScene.PageCapacity))
            {
                Instance[] chunk = [.. part.Select(static p => p.Plant)];
                // Cards that dissolve at the end of their distance do not shrink as well.
                var cards = kind.Fades && layer.Blend && layer.Levels.Any(static l => l.Meshes.Any(static m => m.Impostor != null))
                    ? Array.ConvertAll(chunk, static p => p with { Color = p.Color with { W = 1 } }) : chunk;
                float[] reaches = [.. part.Select(static p => p.Vanish)];
                var box = Bounds(chunk, kind.Box, layer.Sway);
                patch.Min = Vector3.Min(patch.Min, box.Min);
                patch.Max = Vector3.Max(patch.Max, box.Max);
                for (int level = 0; level < layer.Levels.Length; level++)
                {
                    ReadOnlySpan<ResidentRange> ranges = [ResidentRange.Detail(kind.Box, layer.Levels[level].Error,
                        level + 1 < layer.Levels.Length ? layer.Levels[level + 1].Error : float.PositiveInfinity, perInstance: true)
                        with { Blend = layer.Blend }];
                    if (layer.Levels.Length == 1) ranges = [];
                    foreach (var mesh in layer.Levels[level].Meshes)
                    {
                        // A box replaces the test of single plants, so only plants that leave their mesh bounds take one.
                        patch.Color.Add(group.Color.Add(new Batch(mesh, mesh.Impostor != null ? cards : chunk)
                        {
                            Passes = RenderPass.Color, StaticTransforms = true, Bounds = layer.Sway > 0 ? box : null,
                        }, ranges, reaches, layer.Blend));
                        patch.Bytes += chunk.Length * 84L;
                    }
                }
                if (layer.Shadow is not { } shadow) continue;
                int near = layer.SwayingShadow == null ? 0 : (1 << layer.SwayCascades) - 1;
                casters.Add(new Batch(shadow, chunk) { Passes = RenderPass.Shadow, StaticTransforms = true, ShadowCascades = Batch.AllCascades & ~near });
                patch.Bytes += chunk.Length * 80L;
                if (layer.SwayingShadow is not { } swaying) continue;
                casters.Add(new Batch(swaying, chunk)
                {
                    Passes = RenderPass.Shadow, StaticTransforms = true, ShadowCascades = near, Bounds = layer.Sway > 0 ? box : null,
                });
                patch.Bytes += chunk.Length * 80L;
            }
        }
        patch.Casters = [.. casters];
    }

    private static Matrix4x4 Transform(in ScatterPoint point, float tilt)
    {
        var up = tilt == 0 ? Vector3.UnitY : Vector3.Normalize(Vector3.Lerp(Vector3.UnitY, point.Normal, tilt));
        var (sin, cos) = MathF.SinCos(point.Turn * MathF.Tau);
        var x = new Vector3(cos, 0, -sin);
        x = Vector3.Normalize(x - up * Vector3.Dot(x, up));
        var z = Vector3.Cross(x, up);
        var (a, b, c, p) = (x * point.Scale, up * point.Scale, z * point.Scale, point.Position);
        return new(a.X, a.Y, a.Z, 0, b.X, b.Y, b.Z, 0, c.X, c.Y, c.Z, 0, p.X, p.Y, p.Z, 1);
    }

    private static BatchBounds Bounds(Instance[] instances, BatchBounds mesh, float pad)
    {
        Vector3 min = new(float.PositiveInfinity), max = new(float.NegativeInfinity);
        Vector3 center = (mesh.Min + mesh.Max) / 2, radius = (mesh.Max - mesh.Min) / 2;
        foreach (ref readonly var instance in instances.AsSpan())
        {
            var m = instance.Model;
            var c = Vector3.Transform(center, m);
            var r = Vector3.Abs(new(m.M11, m.M12, m.M13)) * radius.X + Vector3.Abs(new(m.M21, m.M22, m.M23)) * radius.Y +
                Vector3.Abs(new(m.M31, m.M32, m.M33)) * radius.Z;
            (min, max) = (Vector3.Min(min, c - r), Vector3.Max(max, c + r));
        }
        return new(min - new Vector3(pad), max + new Vector3(pad));
    }
}
