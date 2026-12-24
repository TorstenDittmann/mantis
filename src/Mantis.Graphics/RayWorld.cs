using System.Numerics;
using System.Runtime.InteropServices;
using Mantis.Gpu;
using Mantis.Rendering;
using static Mantis.Gpu.Api;
using RayInstance = Mantis.Gpu.Native.Wgpu.RayInstance;

namespace Mantis.Graphics;

/// <summary>The acceleration structures over a <see cref="LightScene"/>: one per mesh and one over the placed objects.</summary>
internal sealed class RayWorld(nint device)
{
    private readonly Dictionary<LightScene.Part, nint> _meshes = [];
    // Deformed meshes: their vertices change in a buffer on the GPU, so their structures follow by an update.
    private readonly Dictionary<Mesh, (nint Blas, nint Indices)> _skins = [];
    private RayInstance[] _instances = [];
    private int _revision = -1, _capacity, _skinCount;

    /// <summary>A mesh whose current vertices are in a buffer.</summary>
    public readonly record struct Skin(Mesh Mesh, Matrix4x4 Model, nint Vertices, bool Moved);

    /// <summary>Hits on deformed meshes have this place instead of a triangle.</summary>
    private const uint NoTriangle = 0xffffff;

    public nint Scene { get; private set; }
    /// <summary>Triangles of the meshes that the last update built.</summary>
    public int Built { get; private set; }
    /// <summary>Triangles of the deformed meshes that the last update moved.</summary>
    public int Refitted { get; private set; }

    /// <summary>Record the builds that the scene needs. Call it outside of passes.</summary>
    public void Update(nint commands, LightScene scene, ReadOnlySpan<Skin> skins = default, bool rebuild = false, bool replace = false)
    {
        Built = Refitted = 0;
        bool moved = rebuild || replace || skins.Length != _skinCount;
        foreach (ref readonly var skin in skins) moved |= skin.Moved || !_skins.ContainsKey(skin.Mesh);
        if (Scene != 0 && _revision == scene.Revision && !moved) return;
        _skinCount = skins.Length;
        _revision = scene.Revision;
        int count = scene.ObjectCount, all = count + skins.Length;
        if (Scene == 0 || all > _capacity)
        {
            ReleaseGPUTlas(Scene);
            _capacity = Math.Max(256, 2 * all);
            Scene = CreateGPUTlas(device, (uint)_capacity, RayFastTrace);
        }
        if (rebuild)
        {
            foreach (nint mesh in _meshes.Values) ReleaseGPUBlas(mesh);
            _meshes.Clear();
        }
        var used = new HashSet<LightScene.Part>();
        var fresh = new List<LightScene.Part>();
        int triangles = 0;
        for (int i = 0; i < count; i++)
        {
            var part = scene.ObjectParts[i];
            if (!used.Add(part) || _meshes.ContainsKey(part)) continue;
            fresh.Add(part);
            triangles += part.Triangles;
        }
        foreach (var part in _meshes.Keys.Where(p => !used.Contains(p)).ToArray())
        {
            ReleaseGPUBlas(_meshes[part]);
            _meshes.Remove(part);
        }
        var builds = new GPURayMesh[fresh.Count];
        var deformed = Deform(commands, skins);
        nint vertices = 0;
        if (triangles > 0)
        {
            var info = new GPUBufferCreateInfo { Size = (uint)triangles * 36, Usage = GPUBufferUsageFlags.RayMesh };
            vertices = CreateGPUBuffer(device, info);
            if (vertices == 0) throw new InvalidOperationException(GetError());
            nint copy = BeginGPUCopyPass(commands);
            var target = MemoryMarshal.Cast<byte, Vector3>(StageGPUBuffer(copy, new GPUBufferRegion { Buffer = vertices, Size = info.Size }));
            int at = 0;
            for (int i = 0; i < builds.Length; i++)
            {
                var part = fresh[i];
                nint mesh = _meshes[part] = CreateGPUBlas(device, (uint)part.Triangles * 3, 0, RayFastTrace);
                builds[i] = new(mesh, vertices, 12, (uint)at);
                foreach (ref readonly var t in scene.Triangles.AsSpan(part.FirstTriangle, part.Triangles))
                {
                    target[at++] = t.A;
                    target[at++] = t.A + t.E1;
                    target[at++] = t.A + t.E2;
                }
            }
            EndGPUCopyPass(copy);
            Built = triangles;
        }
        if (_instances.Length < all) _instances = new RayInstance[_capacity];
        for (int i = 0; i < count; i++)
        {
            var part = scene.ObjectParts[i];
            ref readonly var m = ref scene.Models[i];
            _instances[i] = new()
            {
                Blas = _meshes[part], Mask = 0xff,
                // Hits find their triangle from here, and the object by its place in the list.
                Custom = (uint)part.FirstTriangle,
                X = new(m.M11, m.M21, m.M31, m.M41), Y = new(m.M12, m.M22, m.M32, m.M42), Z = new(m.M13, m.M23, m.M33, m.M43)
            };
        }
        for (int i = 0; i < skins.Length; i++)
        {
            var m = skins[i].Model;
            _instances[count + i] = new()
            {
                Blas = _skins[skins[i].Mesh].Blas, Mask = 0xff, Custom = NoTriangle,
                X = new(m.M11, m.M21, m.M31, m.M41), Y = new(m.M12, m.M22, m.M32, m.M42), Z = new(m.M13, m.M23, m.M33, m.M43)
            };
        }
        BuildGPURays(commands, [.. builds, .. deformed], Scene, _instances.AsSpan(0, all));
        // The recorded commands keep the buffer.
        if (vertices != 0) ReleaseGPUBuffer(device, vertices);
    }

    private List<GPURayMesh> Deform(nint commands, ReadOnlySpan<Skin> skins)
    {
        var builds = new List<GPURayMesh>();
        var used = new HashSet<Mesh>();
        foreach (ref readonly var skin in skins)
        {
            if (!used.Add(skin.Mesh)) continue;
            bool known = _skins.TryGetValue(skin.Mesh, out var entry);
            if (!known)
            {
                var indices = skin.Mesh.Indices;
                uint size = (uint)indices.Length * 4;
                entry.Indices = CreateGPUBuffer(device, new GPUBufferCreateInfo { Size = size, Usage = GPUBufferUsageFlags.RayMesh });
                nint copy = BeginGPUCopyPass(commands);
                var target = MemoryMarshal.Cast<byte, uint>(StageGPUBuffer(copy, new GPUBufferRegion { Buffer = entry.Indices, Size = size }));
                for (int i = 0; i < indices.Length; i++) target[i] = (uint)indices[i];
                EndGPUCopyPass(copy);
                entry.Blas = CreateGPUBlas(device, (uint)skin.Mesh.Vertices.Length, (uint)indices.Length, RayUpdate | RayFastBuild);
                _skins[skin.Mesh] = entry;
            }
            else if (!skin.Moved) continue;
            builds.Add(new(entry.Blas, skin.Vertices, 48, 0, entry.Indices));
            Refitted += skin.Mesh.IndexCount / 3;
        }
        foreach (var gone in _skins.Keys.Where(mesh => !used.Contains(mesh)).ToArray())
        {
            ReleaseGPUBlas(_skins[gone].Blas);
            ReleaseGPUBuffer(device, _skins[gone].Indices);
            _skins.Remove(gone);
        }
        return builds;
    }

    public void Release()
    {
        foreach (var (blas, indices) in _skins.Values)
        {
            ReleaseGPUBlas(blas);
            ReleaseGPUBuffer(device, indices);
        }
        _skins.Clear();
        foreach (nint mesh in _meshes.Values) ReleaseGPUBlas(mesh);
        _meshes.Clear();
        ReleaseGPUTlas(Scene);
        Scene = 0;
        _revision = -1;
    }
}
