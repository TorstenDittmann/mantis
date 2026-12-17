using System.Numerics;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.JavaScript;
using Mantis.Rendering;

namespace Mantis.Web;

/// <summary>
/// Array identity controls residency and vertex revisions control in-place updates.
/// Pointers are pinned for one synchronous call, never kept by JS.
/// </summary>
internal sealed partial class WebRenderer
{
    private const int DrawStride = 5;
    private readonly Slots<Vertex[]> _vertices = new();
    private readonly List<ulong> _vertexRevisions = [];
    private readonly Slots<uint[]> _indices = new();
    private readonly Slots<Instance[]> _instances = new();
    private readonly LocalLightBuffer _localLights = new();
    private int[] _draws = [];
    private PbrUniforms[] _pbr = [];
    private Atlas? _texture;
    private EnvironmentMap? _environment;
    private static bool _profiling;

    // Both web hosts build the scene before entering Render. Mark the boundary
    // on the same performance clock as the simulation and WebGL passes.
    [JSExport]
    public static void EnableProfiling() => _profiling = true;

    [JSImport("beginSubmission", "renderer")]
    private static partial void BeginSubmission();

    public unsafe void Render(Scene scene)
    {
        if (_profiling) BeginSubmission();
        var plan = RenderGraph.ForScene(scene);
        _localLights.Update(scene);
        if (_texture != scene.Texture)
        {
            var atlas = scene.Texture;
            fixed (byte* pixels = atlas.Pixels)
                SetTexture((int)pixels, atlas.Width, atlas.Height);
            _texture = atlas;
        }
        // The map is immutable. Rotation and intensity only change the lighting header.
        var environment = scene.Environment?.Map;
        if (!ReferenceEquals(environment, _environment))
        {
            if (environment is null) SetEnvironment(0, 0, 0);
            else
            {
                fixed (Half* pixels = environment.Pixels)
                    SetEnvironment((int)pixels, environment.Width, environment.Height);
            }
            _environment = environment;
        }

        int count = 0;
        int capacity = scene.Batches.Count * DrawStride;
        PbrUniforms[]? materials = null;
        if (_draws.Length < capacity)
            _draws = new int[capacity];

        // Reserve all survivors before recycling slots. A new batch early in the draw
        // order must never overwrite data still needed by a later draw.
        foreach (var (mesh, instances) in scene.Batches)
        {
            if (instances.Length == 0 || mesh.Indices.Length == 0) continue;
            _vertices.Keep(mesh.Vertices);
            _indices.Keep(mesh.Indices);
            _instances.Keep(instances);
        }
        _vertices.Recycle();
        _indices.Recycle();
        _instances.Recycle();

        foreach (var batch in scene.Batches)
        {
            var (mesh, instances) = batch;
            if (instances.Length == 0 || mesh.Indices.Length == 0)
                continue;

            // Poses can share one index buffer while independently changing their vertices.
            if (_vertices.NeedsUpload(mesh.Vertices, out int vertexId) ||
                _vertexRevisions[vertexId] != mesh.VertexRevision)
            {
                if (vertexId == _vertexRevisions.Count) _vertexRevisions.Add(mesh.VertexRevision);
                else _vertexRevisions[vertexId] = mesh.VertexRevision;
                fixed (Vertex* vertices = mesh.Vertices)
                    SetVertices(vertexId, (int)vertices, mesh.Vertices.Length * sizeof(Vertex), mesh.VertexRevision != 0);
            }
            if (_indices.NeedsUpload(mesh.Indices, out int indexId))
            {
                fixed (uint* indices = mesh.Indices)
                    SetIndices(indexId, (int)indices, mesh.Indices.Length);
            }

            if (_instances.NeedsUpload(instances, out int instanceId))
            {
                fixed (Instance* data = instances)
                    SetInstances(instanceId, (int)data, instances.Length);
            }
            int surface = (int)mesh.Surface;
            if (mesh.Material is { } material)
            {
                // Keep the five-int draw format. Empty batches have already
                // been skipped, so align uniforms to the packed draw index.
                if (_pbr.Length < scene.Batches.Count) _pbr = new PbrUniforms[scene.Batches.Count];
                materials = _pbr;
                materials[count / DrawStride] = material.Uniforms;
                surface = PbrMaterial.ShaderId;
            }
            _draws[count++] = vertexId;
            _draws[count++] = indexId;
            _draws[count++] = instanceId;
            _draws[count++] = surface;
            _draws[count++] = (int)batch.Passes;
        }

        var verticesToRetire = _vertices.Retired;
        var indicesToRetire = _indices.Retired;
        var groups = _instances.Retired;
        if (!verticesToRetire.IsEmpty || !indicesToRetire.IsEmpty || !groups.IsEmpty)
        {
            fixed (int* vertexIds = verticesToRetire)
            fixed (int* indexIds = indicesToRetire)
            fixed (int* groupIds = groups)
                Retire((int)vertexIds, verticesToRetire.Length, (int)indexIds, indicesToRetire.Length,
                    (int)groupIds, groups.Length);
        }

        var vp = scene.ViewProjection;
        var clear = scene.ClearColor;
        var lighting = scene.Lighting.GetValueOrDefault();
        var tint = scene.PostTint ?? Vector3.One;
        float exposure = scene.HdrExposure is { } stops ? MathF.Pow(2, stops) : 0;
        fixed (int* draws = _draws)
        fixed (PbrUniforms* pbr = materials)
        fixed (float* local = _localLights.Data)
        fixed (int* tiles = _localLights.Tiles)
            Submit((int)&vp, (int)&clear, (int)draws, count, scene.Lighting.HasValue ? (int)&lighting : 0,
                plan.PackedStages, plan.Has(FrameStage.PostProcess) ? (int)&tint : 0, (int)pbr, exposure,
                scene.LocalLights.Length == 0 && environment is null ? 0 : (int)local,
                (int)tiles, _localLights.ShadowFaces);

        _vertices.EndFrame();
        _indices.EndFrame();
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

    [JSImport("setEnvironment", "renderer")]
    private static partial void SetEnvironment(int pixels, int width, int height);

    [JSImport("setVertices", "renderer")]
    private static partial void SetVertices(int id, int data, int bytes, bool dynamicVertices);

    [JSImport("setIndices", "renderer")]
    private static partial void SetIndices(int id, int data, int count);

    [JSImport("setInstances", "renderer")]
    private static partial void SetInstances(int id, int data, int count);

    [JSImport("retire", "renderer")]
    private static partial void Retire(int vertexIds, int vertexCount, int indexIds, int indexCount,
        int groupIds, int groupCount);

    [JSImport("submit", "renderer")]
    private static partial void Submit(int viewProjection, int clear, int draws, int count,
        int lighting, int stages, int tint, int materials, float exposure, int local, int tiles, int localShadowFaces);
}
