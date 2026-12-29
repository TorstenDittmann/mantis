using System.Numerics;
using System.Runtime.InteropServices;
using Mantis.Rendering;
using static Mantis.Gpu.Api;
using Vertex = Mantis.Rendering.Vertex;

namespace Mantis.Graphics;

// The depth atlas of point and spot lights. A tile keeps its depth until its light moves or a caster inside its
// projection changes, so a street of still lamps costs nothing after its first frame.
public partial class GpuHost
{
    // Everything besides the projection that decides the depth one caster leaves in a tile.
    private readonly record struct LocalCaster(GeometryStore Vertices, ulong VertexRevision, GeometryStore Indices, Instance[] Instances,
        ulong InstanceRevision, GpuSkin? Skin, ulong SkinRevision, SurfaceMaps? Maps, Vector2[]? Uv1, PbrMaterial? Material,
        bool Shaded, ulong ImageRevision, ShaderMaterial? VertexProgram, Vector4[]? Data, ulong DataRevision, Vector3? Eye,
        BatchBounds? Bounds, int Season);

    // A resident page also lists the runs of its instances inside the tile, so an edit elsewhere on the page or a
    // switch of detail outside the light's reach leaves the tile alone.
    private readonly record struct TileCaster(LocalCaster Caster, ResidentPage? Page, Vector3 Eye, (int First, int Count)[] Runs);

    private sealed class LocalTile
    {
        public Matrix4x4 Projection;
        public List<TileCaster> Casters = [];
        // Every caster in it holds still, so the depth is worth keeping once drawn.
        public bool Holds;
        // The atlas has that depth.
        public bool Kept;
        public int Idle;
    }

    // Most casters of a scene are out of every lamp's reach. Those get no key, which is what costs time to make.
    private readonly record struct SceneCaster(int Batch, BatchBounds Bounds);

    // Draws after which an unused tile forgets its casters, so it cannot keep an unloaded level in memory.
    private const int LocalTileIdle = 600;

    private readonly LocalTile[] _localTiles = new LocalTile[LocalLight.ShadowFaceLimit];
    private readonly List<SceneCaster> _localCasters = [], _localReach = [];
    private readonly List<(Vector3 Position, float Range)> _shadowLights = [];
    private readonly List<int> _localRedraws = [];
    private List<TileCaster> _localScratch = [];
    private readonly int[] _tileCastLayers = new int[LocalLight.ShadowFaceLimit];
    private int _localRows, _tileSize;

    /// <summary>Local shadow projections drawn in the last draw. The others kept their depth from an earlier one.</summary>
    public int LocalShadowRedraws => _localRedraws.Count;

    /// <summary>
    /// Keep the shadow maps of lights that stand still until a caster in their range changes. False draws every
    /// projection every frame, for comparison.
    /// </summary>
    public bool CacheLocalShadows { get; set; } = true;

    private long LocalAtlasBytes => _localAtlas != 0 ? 4L * _tileSize * _tileSize * LocalLightBuffer.Columns * _localRows : 0;

    private void ReleaseLocalAtlas()
    {
        ReleaseTarget(_localAtlas);
        _localAtlas = 0;
        Array.Clear(_localTiles);
        _localRedraws.Clear();
    }

    // Allocate the atlas and decide which tiles to draw. Runs before the upload, which prepares indirect lists for them.
    private void PrepareLocalShadows(Scene scene)
    {
        _localRedraws.Clear();
        int size = scene.LocalShadowSize != 0 ? scene.LocalShadowSize : ShadowSize / 8;
        if (LocalShadowFaces == 0 || _localRows != _localLights.ShadowRows || _tileSize != size) ReleaseLocalAtlas();
        if (LocalShadowFaces == 0) return;
        if (_localAtlas == 0)
        {
            (_localRows, _tileSize) = (_localLights.ShadowRows, size);
            _localAtlas = Target(_tileSize * LocalLightBuffer.Columns, _tileSize * _localRows,
                Depth, GPUTextureUsageFlags.DepthStencilTarget | GPUTextureUsageFlags.Sampler);
        }
        foreach (var tile in _localTiles)
            if (tile != null && ++tile.Idle > LocalTileIdle)
            {
                tile.Kept = false;
                tile.Casters.Clear();
            }

        var sun = scene.Lighting.GetValueOrDefault().EyeTime;
        var eye = new Vector3(sun.X, sun.Y, sun.Z);
        if (CacheLocalShadows) ListLocalCasters(scene);
        int light = -1;
        for (int i = 0; i < LocalShadowFaces; i++)
        {
            int index = _localLights.Tiles[i];
            var tile = _localTiles[index] ??= new();
            tile.Idle = 0;
            _tileCastLayers[index] = scene.LocalLights[_localLights.TileLight(i)].ShadowLayers;
            if (!CacheLocalShadows)
            {
                tile.Kept = tile.Holds = false;
                _localRedraws.Add(index);
                continue;
            }
            // The faces of a point light follow each other and share the casters in its range.
            if (_localLights.TileLight(i) != light)
            {
                light = _localLights.TileLight(i);
                ref readonly var source = ref scene.LocalLights[light];
                _localReach.Clear();
                foreach (ref readonly var caster in CollectionsMarshal.AsSpan(_localCasters))
                    if ((scene.Batches[caster.Batch].Layers & source.ShadowLayers) != 0 && Reaches(source.Position, source.Range, caster.Bounds))
                        _localReach.Add(caster);
            }
            var projection = _localLights.Matrix(index);
            bool same = tile.Kept && tile.Projection == projection;
            bool keep = ListTileCasters(scene, tile, same, projection, eye);
            same &= keep && SameCasters(tile.Casters, _localScratch);
            (tile.Casters, _localScratch) = (_localScratch, tile.Casters);
            if (!keep) tile.Casters.Clear();
            tile.Holds = keep;
            tile.Projection = projection;
            // DrawLocalShadows sets Kept again once the depth is there.
            if (!same)
            {
                tile.Kept = false;
                _localRedraws.Add(index);
            }
        }
        _localCasters.Clear();
        _localReach.Clear();
        _localScratch.Clear();
    }

    // Mirrors the shadow filter in DrawBatches.
    private void ListLocalCasters(Scene scene)
    {
        _localCasters.Clear();
        _shadowLights.Clear();
        int light = -1;
        for (int i = 0; i < LocalShadowFaces; i++)
        {
            if (_localLights.TileLight(i) == light) continue;
            light = _localLights.TileLight(i);
            _shadowLights.Add((scene.LocalLights[light].Position, scene.LocalLights[light].Range));
        }
        var lights = CollectionsMarshal.AsSpan(_shadowLights);
        var batches = CollectionsMarshal.AsSpan(scene.Batches);
        for (int i = 0; i < batches.Length; i++)
        {
            ref readonly var batch = ref batches[i];
            var mesh = batch.Mesh;
            if ((batch.Passes & RenderPass.Shadow) == 0 || batch.Instances.Length == 0 || mesh.IndexCount == 0 ||
                mesh.Ui != null || mesh.Surface is Surface.Water or Surface.Smoke or Surface.Sky) continue;
            var bounds = BatchBox(batch);
            foreach (ref readonly var source in lights)
                if (Reaches(source.Position, source.Range, bounds))
                {
                    _localCasters.Add(new(i, bounds));
                    break;
                }
        }
    }

    private static bool Reaches(Vector3 position, float range, in BatchBounds bounds) =>
        Vector3.DistanceSquared(Vector3.Clamp(position, bounds.Min, bounds.Max), position) <= range * range;

    private static LocalCaster KeyOf(Scene scene, in Batch batch, Vector3 eye)
    {
        var mesh = batch.Mesh;
        var program = mesh.Shading?.Shader.Vertex == null ? null : mesh.Shading;
        bool mapped = mesh.Maps != null, resident = batch.Resident != null;
        // The page itself stands for a resident batch's instances. See SameCasters.
        var data = program == null ? null : batch.Data;
        return new(mesh.VertexStore, mesh.VertexRevision, mesh.IndexStore, resident ? [] : batch.Instances,
            resident ? 0 : batch.InstanceRevision, mesh.Skin, mesh.Skin?.Revision ?? 0, mesh.Maps, mapped ? mesh.Uv1 : null,
            mapped ? mesh.Material : null, mapped && mesh.Shading != null, mesh.Maps?.BaseColor?.Image.Revision ?? 0,
            program, data, data == null ? 0 : InstanceData.RevisionOf(data),
            program != null && batch.ShadowMotion == ShadowVertexMotion.Eye ? eye : null, resident ? null : batch.Bounds,
            CasterSeason(scene, program));
    }

    // False when time or a live image can change the silhouette while every array stays the same.
    internal static bool HoldsStill(in Batch batch)
    {
        var mesh = batch.Mesh;
        // Other clusters may be there with the next frame.
        if (mesh.Maps?.BaseColor?.Image.Feed != null || batch.Clusters != null) return false;
        if (mesh.Shading?.Shader.Vertex != null) return batch.ShadowMotion is ShadowVertexMotion.Fixed or ShadowVertexMotion.Eye;
        return mesh.Surface != Surface.Foliage || mesh.Maps != null || mesh.Shading != null || mesh.Material != null;
    }

    // List the casters inside one projection, reusing the runs the tile already knows. False when one of them moves on
    // its own, so the tile has to be drawn every frame.
    private bool ListTileCasters(Scene scene, LocalTile tile, bool same, in Matrix4x4 projection, Vector3 eye)
    {
        _localScratch.Clear();
        var clip = new Geometry.ClipVolume(projection);
        var batches = CollectionsMarshal.AsSpan(scene.Batches);
        foreach (ref readonly var caster in CollectionsMarshal.AsSpan(_localReach))
        {
            if (!clip.Visible(caster.Bounds.Min, caster.Bounds.Max)) continue;
            ref readonly var batch = ref batches[caster.Batch];
            if (batch.Resident is not { } page)
            {
                if (VisibleRuns(batch, projection, clip, scene, true) == 0) continue;
                if (!HoldsStill(batch)) return false;
                _localScratch.Add(new(KeyOf(scene, batch, eye), null, default, []));
                continue;
            }
            (int First, int Count)[]? runs = null;
            if (same)
                foreach (ref readonly var known in CollectionsMarshal.AsSpan(tile.Casters))
                    if (ReferenceEquals(known.Page, page) && (!page.UsesDistance || known.Eye == eye))
                    {
                        runs = known.Runs;
                        break;
                    }
            if (runs == null)
            {
                if (_runs.Length < page.MaxRuns) _runs = new (int, int)[page.MaxRuns];
                runs = _runs.AsSpan(0, page.Visible(projection, eye, true, _runs)).ToArray();
            }
            if (runs.Length != 0 && !HoldsStill(batch)) return false;
            // Pages without a run stay listed, so the next frame need not test their blocks again.
            _localScratch.Add(new(KeyOf(scene, batch, eye), page, eye, runs));
        }
        return true;
    }

    private static bool SameCasters(List<TileCaster> known, List<TileCaster> listed)
    {
        ReadOnlySpan<TileCaster> before = CollectionsMarshal.AsSpan(known), now = CollectionsMarshal.AsSpan(listed);
        int i = 0, j = 0;
        while (true)
        {
            while (i < before.Length && Empty(before[i])) i++;
            while (j < now.Length && Empty(now[j])) j++;
            if (i == before.Length || j == now.Length) return i == before.Length && j == now.Length;
            ref readonly var a = ref before[i++];
            ref readonly var b = ref now[j++];
            if (a.Caster != b.Caster || (a.Page == null) != (b.Page == null)) return false;
            if (a.Page != null && !SameRuns(a, b)) return false;
        }

        static bool Empty(in TileCaster caster) => caster.Page != null && caster.Runs.Length == 0;
    }

    // Compare the placements themselves, because an edit repacks the page and moves the others along.
    private static bool SameRuns(in TileCaster a, in TileCaster b)
    {
        if (ReferenceEquals(a.Page, b.Page) && (ReferenceEquals(a.Runs, b.Runs) || a.Runs.AsSpan().SequenceEqual(b.Runs)))
            return true;
        ReadOnlySpan<Instance> before = a.Page!.Instances, now = b.Page!.Instances;
        int i = 0, j = 0, usedA = 0, usedB = 0;
        while (i < a.Runs.Length && j < b.Runs.Length)
        {
            int count = Math.Min(a.Runs[i].Count - usedA, b.Runs[j].Count - usedB);
            if (!before.Slice(a.Runs[i].First + usedA, count).SequenceEqual(now.Slice(b.Runs[j].First + usedB, count)))
                return false;
            if ((usedA += count) == a.Runs[i].Count) (i, usedA) = (i + 1, 0);
            if ((usedB += count) == b.Runs[j].Count) (j, usedB) = (j + 1, 0);
        }
        return i == a.Runs.Length && j == b.Runs.Length;
    }

    private void DrawLocalShadows(nint commands, Scene scene)
    {
        if (_localRedraws.Count == 0) return;
        // Clear the whole atlas when no tile in it is worth keeping. Otherwise reset each tile to the far plane.
        bool all = !Array.Exists(_localTiles, static tile => tile is { Kept: true });
        if ((!all || _preparing) && _fillPipeline == 0) _fillPipeline = CreateFillPipeline();
        var pass = Require(BeginGPURenderPass(commands, nint.Zero, 0,
            DepthTarget(_localAtlas, all ? GPULoadOp.Clear : GPULoadOp.Load)));
        try
        {
            foreach (int tile in _localRedraws)
            {
                SetGPUViewport(pass, new GPUViewport
                {
                    X = tile % LocalLightBuffer.Columns * _tileSize,
                    Y = tile / LocalLightBuffer.Columns * _tileSize,
                    W = _tileSize, H = _tileSize, MinDepth = 0, MaxDepth = 1
                });
                // As for the cascades, a later frame may reset single tiles.
                if (!all || _preparing)
                {
                    BindGPUGraphicsPipeline(pass, _fillPipeline);
                    DrawGPUPrimitives(pass, 3, 1, 0, 0);
                }
                // A previous face may have ended with a mapped cutout.
                BindGPUGraphicsPipeline(pass, _shadowPipeline);
                DrawBatches(commands, pass, scene, RenderPass.Shadow, _shadowPipeline, _localLights.Matrix(tile), localTile: tile,
                    castLayers: _tileCastLayers[tile]);
            }
        }
        finally { EndGPURenderPass(pass); }
        foreach (int tile in _localRedraws) _localTiles[tile].Kept = _localTiles[tile].Holds;
    }
}
