using System.Runtime.InteropServices;
using System.Runtime.InteropServices.JavaScript;
using Mantis.Rendering;

namespace Mantis.Web;

/// <summary>
/// Mesh, instance and texture data are immutable. Send them to WebGL only when
/// changed. All pointers are pinned for one synchronous call, never kept by JS.
/// </summary>
internal sealed partial class WebRenderer
{
    private readonly Slots<Mesh> _meshes = new();
    private readonly Slots<Instance[]> _instances = new();
    private int[] _draws = [];
    private Atlas? _texture;

    public unsafe void Render(Scene scene)
    {
        if (_texture != scene.Texture)
        {
            var atlas = scene.Texture;
            fixed (byte* pixels = atlas.Pixels)
                SetTexture((int)pixels, atlas.Width, atlas.Height);
            _texture = atlas;
        }

        int count = 0;
        int capacity = scene.Batches.Count * 4;
        if (_draws.Length < capacity)
            _draws = new int[capacity];

        // Reserve all survivors before recycling slots. A new batch early in the draw
        // order must never overwrite data still needed by a later draw.
        foreach (var (mesh, instances) in scene.Batches)
        {
            if (instances.Length == 0 || mesh.Indices.Length == 0) continue;
            _meshes.Keep(mesh);
            _instances.Keep(instances);
        }
        _meshes.Recycle();
        _instances.Recycle();

        foreach (var batch in scene.Batches)
        {
            var (mesh, instances) = batch;
            if (instances.Length == 0 || mesh.Indices.Length == 0)
                continue;

            if (_meshes.NeedsUpload(mesh, out int meshId))
            {
                fixed (Vertex* vertices = mesh.Vertices)
                fixed (uint* indices = mesh.Indices)
                    SetMesh(meshId, (int)vertices, mesh.Vertices.Length * sizeof(Vertex), (int)indices, mesh.Indices.Length);
            }

            if (_instances.NeedsUpload(instances, out int instanceId))
            {
                fixed (Instance* data = instances)
                    SetInstances(instanceId, (int)data, instances.Length);
            }
            _draws[count++] = meshId;
            _draws[count++] = instanceId;
            _draws[count++] = (int)mesh.Surface;
            _draws[count++] = (int)batch.Passes;
        }

        var meshes = _meshes.Retired;
        var groups = _instances.Retired;
        if (!meshes.IsEmpty || !groups.IsEmpty)
        {
            fixed (int* meshIds = meshes)
            fixed (int* groupIds = groups)
                Retire((int)meshIds, meshes.Length, (int)groupIds, groups.Length);
        }

        var vp = scene.ViewProjection;
        var clear = scene.ClearColor;
        var lighting = scene.Lighting.GetValueOrDefault();
        fixed (int* draws = _draws)
            Submit((int)&vp, (int)&clear, (int)draws, count, scene.Lighting.HasValue ? (int)&lighting : 0);

        _meshes.EndFrame();
        _instances.EndFrame();
    }

    // Reuse newly vacated slots first. Retire the GPU resources of any unused
    // slots immediately, preserving only their integer IDs for future frames.
    private sealed class Slots<T> where T : class
    {
        private Dictionary<T, int> _previous = new(ReferenceEqualityComparer.Instance);
        private Dictionary<T, int> _current = new(ReferenceEqualityComparer.Instance);
        private readonly List<int> _available = [];
        private int _free;
        private int _next;

        public void Keep(T data)
        {
            if (_previous.Remove(data, out int id)) _current.Add(data, id);
        }

        public void Recycle()
        {
            _free = _available.Count;
            _available.AddRange(_previous.Values);
            _previous.Clear();
        }

        public ReadOnlySpan<int> Retired => _free >= _available.Count
            ? [] : CollectionsMarshal.AsSpan(_available)[_free..];

        public bool NeedsUpload(T data, out int id)
        {
            if (_current.TryGetValue(data, out id))
                return false;
            if (_available.Count == 0)
                id = _next++;
            else
            {
                id = _available[^1];
                _available.RemoveAt(_available.Count - 1);
            }
            _current.Add(data, id);
            return true;
        }

        public void EndFrame()
        {
            (_current, _previous) = (_previous, _current);
        }
    }

    [JSImport("setTexture", "renderer")]
    private static partial void SetTexture(int pixels, int width, int height);

    [JSImport("setMesh", "renderer")]
    private static partial void SetMesh(int id, int vertices, int bytes, int indices, int count);

    [JSImport("setInstances", "renderer")]
    private static partial void SetInstances(int id, int data, int count);

    [JSImport("retire", "renderer")]
    private static partial void Retire(int meshIds, int meshCount, int groupIds, int groupCount);

    [JSImport("submit", "renderer")]
    private static partial void Submit(int viewProjection, int clear, int draws, int count, int lighting);
}
