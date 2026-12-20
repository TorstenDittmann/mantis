using System.Numerics;
using System.Runtime.InteropServices;

namespace Mantis.Rendering;

/// <summary>
/// Retained, opaque placements. Register immutable batches once. Each frame, after clearing Scene.Batches,
/// call AppendTo. Batches sharing a mesh, pass mask, winding, ID and data layout share an upload and draw.
/// Keep order-sensitive draws and moving instances on the ordinary batch path.
/// </summary>
public sealed class ResidentScene
{
    // Cap the cost of replacing one cell and keep the compute dispatch and storage bindings small.
    public const int PageCapacity = 65536;
    private const int MaxBlocks = 4096;

    /// <summary>Draw these pages in the early depth pass as occluders. Use for large opaque walls
    /// and roofs. Keep smaller details in a separate, ordinary ResidentScene.</summary>
    public bool Occluder { get; init; }

    private readonly record struct Key(Mesh Mesh, RenderPass Passes, int Cascades, int Winding, bool Data, bool Bounded, string? Id);
    private sealed record Cell(Batch Batch, float From, float Until, BatchBounds DistanceBox, int Blocks);
    private sealed class Page(Key key)
    {
        public readonly Key Key = key;
        public readonly SortedDictionary<int, Cell> Cells = [];
        public int Count, Blocks;
        public Batch? Packed;
        public bool Fits(Cell cell) => Count + cell.Batch.Instances.Length <= PageCapacity && Blocks + cell.Blocks <= MaxBlocks;
    }
    private readonly Dictionary<Key, List<Page>> _pages = [];
    private readonly Dictionary<int, Page> _locations = [];
    private int _next;

    /// <summary>Number of active registrations.</summary>
    public int Count => _locations.Count;

    /// <summary>
    /// Return a stable handle. A cell holds 1 to PageCapacity instances. Optional visibility interval
    /// [from, until) uses distance from Lighting.EyeTime.xyz to the nearest point of distanceBox, by
    /// default the whole cell's bounds. Give adjacent LODs the same box. Use Batch.Bounds for a shader
    /// that displaces geometry beyond its mesh bounds.
    /// </summary>
    public int Add(Batch batch, float from = 0, float until = float.PositiveInfinity, BatchBounds? distanceBox = null)
    {
        int handle = checked(++_next);
        Insert(handle, batch, from, until, distanceBox);
        return handle;
    }

    /// <summary>Replace one registration. Only affected pages are rebuilt on the next AppendTo.</summary>
    public void Replace(int handle, Batch batch, float from = 0, float until = float.PositiveInfinity, BatchBounds? distanceBox = null)
    {
        if (!_locations.ContainsKey(handle)) throw new ArgumentOutOfRangeException(nameof(handle));
        Insert(handle, batch, from, until, distanceBox);
    }

    public bool Remove(int handle)
    {
        if (!_locations.Remove(handle, out var page)) return false;
        var cell = page.Cells[handle];
        page.Count -= cell.Batch.Instances.Length;
        page.Blocks -= cell.Blocks;
        page.Cells.Remove(handle);
        page.Packed = null;
        if (page.Count == 0)
        {
            var pages = _pages[page.Key];
            pages.Remove(page);
            if (pages.Count == 0) _pages.Remove(page.Key);
        }
        return true;
    }

    private void Insert(int handle, Batch batch, float from, float until, BatchBounds? distanceBox)
    {
        var (mesh, instances) = batch;
        if (batch.Resident != null || mesh == null || mesh.Vertices.Length == 0 || mesh.Indices.Length == 0 ||
            instances is not { Length: > 0 and <= PageCapacity } || batch.Data != null && batch.Data.Length != instances.Length)
            throw new ArgumentException("Expected a nonempty source batch fitting one page, with matching instance data.");
        if (batch.Passes is not (RenderPass.Color or RenderPass.Both) || batch.SoftDistance != 0 ||
            mesh.Surface is Surface.Sky or Surface.Smoke or Surface.Water || mesh.Ui != null || mesh.Maps is { Translucent: true } ||
            mesh.Shading is { State: var state } && (!state.DepthTest || !state.WritesDepth(RenderPass.Color)
                || state.Blend is not (MaterialBlend.Pass or MaterialBlend.Opaque)))
            throw new ArgumentException("Only opaque world geometry can be resident.");
        if (mesh.Skin != null || batch.InstanceRevision != 0 || mesh.VertexRevision != 0 ||
            batch.Data != null && InstanceData.RevisionOf(batch.Data) != 0)
            throw new ArgumentException("Resident geometry must be immutable. Replace a registration to change it.");
        if (!(from >= 0 && from < until)) throw new ArgumentException("Expected 0 <= from < until.");
        foreach (ref readonly var item in instances.AsSpan())
        {
            var m = item.Model;
            if (m.M14 != 0 || m.M24 != 0 || m.M34 != 0 || m.M44 != 1 ||
                !float.IsFinite(m.M11) || !float.IsFinite(m.M12) || !float.IsFinite(m.M13) ||
                !float.IsFinite(m.M21) || !float.IsFinite(m.M22) || !float.IsFinite(m.M23) ||
                !float.IsFinite(m.M31) || !float.IsFinite(m.M32) || !float.IsFinite(m.M33) ||
                !float.IsFinite(m.M41) || !float.IsFinite(m.M42) || !float.IsFinite(m.M43))
                throw new ArgumentException("Expected finite affine instance transforms.");
        }
        var blocks = InstanceBlocks.Of(batch);
        var min = new Vector3(float.PositiveInfinity);
        var max = new Vector3(float.NegativeInfinity);
        for (int i = 0; i < blocks.Count; i++)
        {
            min = Vector3.Min(min, blocks.Min(i));
            max = Vector3.Max(max, blocks.Max(i));
        }
        var box = batch.Bounds ?? new BatchBounds(min, max);
        if (!Valid(box) || !Valid(distanceBox ?? box)) throw new ArgumentException("Expected finite ordered bounds.");
        var key = new Key(mesh, batch.Passes, batch.ShadowCascades, blocks.Orientation, batch.Data != null, batch.Bounds != null, batch.Id);
        var cell = new Cell(batch, from, Math.Min(until, float.MaxValue), distanceBox ?? box, blocks.Count);
        // Validate first. An invalid replacement must leave the old registration intact.
        if (_locations.TryGetValue(handle, out var current) && current.Key == key)
        {
            var old = current.Cells[handle];
            int count = current.Count - old.Batch.Instances.Length + instances.Length;
            int size = current.Blocks - old.Blocks + cell.Blocks;
            if (count <= PageCapacity && size <= MaxBlocks)
            {
                current.Cells[handle] = cell;
                current.Count = count;
                current.Blocks = size;
                current.Packed = null;
                return;
            }
        }
        Remove(handle);
        if (!_pages.TryGetValue(key, out var pages)) _pages[key] = pages = [];
        var page = pages.Find(p => p.Fits(cell));
        if (page == null) pages.Add(page = new Page(key));
        page.Cells.Add(handle, cell);
        page.Count += instances.Length;
        page.Blocks += blocks.Count;
        page.Packed = null;
        _locations.Add(handle, page);

        static bool Valid(BatchBounds box) => Vector3.AllWhereAllBitsSet(Vector3.IsFinite(box.Min))
            && Vector3.AllWhereAllBitsSet(Vector3.IsFinite(box.Max)) && Vector3.Min(box.Min, box.Max) == box.Min;
    }

    /// <summary>Append pages, including offscreen ones, so the renderer retains their buffers.</summary>
    public void AppendTo(Scene scene)
    {
        ArgumentNullException.ThrowIfNull(scene);
        foreach (var pages in _pages.Values)
        foreach (var page in pages)
        {
            if (page.Key.Mesh.VertexRevision != 0)
                throw new InvalidOperationException("A resident mesh changed. Replace it with immutable geometry.");
            var batch = page.Packed ??= Pack(page);
            if (batch.Resident!.Ranged && scene.Lighting == null)
                throw new InvalidOperationException("Resident distance ranges require lighting with a camera position.");
            scene.Batches.Add(batch);
        }
    }

    private Batch Pack(Page page)
    {
        var instances = new Instance[page.Count];
        var data = page.Key.Data ? new Vector4[page.Count] : null;
        var records = new ResidentBlock[page.Blocks];
        bool ranged = false;
        int first = 0, index = 0;
        foreach (var cell in page.Cells.Values)
        {
            var batch = cell.Batch;
            batch.Instances.CopyTo(instances, first);
            batch.Data?.CopyTo(data!, first);
            var blocks = InstanceBlocks.Of(batch);
            ranged |= cell.From != 0 || cell.Until != float.MaxValue;
            for (int i = 0; i < blocks.Count; i++)
            {
                var bounds = batch.Bounds ?? new BatchBounds(blocks.Min(i), blocks.Max(i));
                int offset = i * InstanceBlocks.Size;
                int count = Math.Min(InstanceBlocks.Size, batch.Instances.Length - offset);
                records[index++] = new(bounds.Min, first + offset, bounds.Max, count,
                    cell.DistanceBox.Min, cell.From, cell.DistanceBox.Max, cell.Until);
            }
            first += batch.Instances.Length;
        }
        var key = page.Key;
        var packed = new Batch(key.Mesh, instances)
        {
            Data = data, Passes = key.Passes, ShadowCascades = key.Cascades, Id = key.Id, StaticTransforms = true
        };
        return packed with
        {
            Resident = new ResidentPage(packed, records, Occluder, ranged, !key.Bounded && key.Mesh.Surface != Surface.Foliage
                && key.Mesh.Shading?.Shader.Vertex == null)
        };
    }
}

// Four 16-byte rows, shared with resident.comp.wgsl. Keep cell boundaries even across partial blocks.
[StructLayout(LayoutKind.Sequential)]
internal readonly record struct ResidentBlock(Vector3 Min, int First, Vector3 Max, int Count,
    Vector3 Low, float From, Vector3 High, float Until)
{
    internal bool InRange(Vector3 eye)
    {
        float distance = Vector3.Distance(eye, Vector3.Clamp(eye, Low, High));
        return distance >= From && distance < Until;
    }
}

internal sealed class ResidentPage(Batch packed, ResidentBlock[] blocks, bool occluder, bool ranged, bool refine)
{
    internal readonly ResidentBlock[] Blocks = blocks;
    internal readonly bool Occluder = occluder;
    internal readonly bool Ranged = ranged;
    internal readonly bool Refine = refine;

    // A record copy with different buffers would reuse stale culling bounds and GPU bindings.
    internal void Validate(in Batch batch, Scene scene)
    {
        if ((batch with { Resident = null }) != packed || packed.Mesh.VertexRevision != 0 ||
            packed.InstanceRevision != 0 || packed.Data != null && InstanceData.RevisionOf(packed.Data) != 0)
            throw new InvalidOperationException("Change resident batches through ResidentScene.Replace.");
        if (Ranged && scene.Lighting == null)
            throw new InvalidOperationException("Resident distance ranges require lighting with a camera position.");
    }

    // Direct reference path, also used for secondary cameras and shadow maps. A hidden caster can
    // still reach the camera. Always test the pass's own projection.
    internal int Visible(in Matrix4x4 volume, Vector3 eye, bool cull, Span<(int First, int Count)> runs)
    {
        int n = 0;
        foreach (ref readonly var block in Blocks.AsSpan())
        {
            if (Ranged && !block.InRange(eye)) continue;
            if (cull && !Geometry.Visible(block.Min, block.Max, volume)) continue;
            if (n != 0 && runs[n - 1].First + runs[n - 1].Count == block.First)
                runs[n - 1].Count += block.Count;
            else
                runs[n++] = (block.First, block.Count);
        }
        return n;
    }
}
