using System.Numerics;
using System.Runtime.CompilerServices;

namespace Mantis.Rendering;

/// <summary>Local bind transform. A root has parent -1. Each parent must precede its children.</summary>
public readonly record struct Bone(string Name, int Parent, Vector3 Translation, Quaternion Rotation, Vector3 Scale)
{
    /// <summary>Blend one bone's local transforms, from 0 to 1. The rotation takes the shorter arc.</summary>
    public static Bone Lerp(Bone a, Bone b, float amount) => amount <= 0 ? a : amount >= 1 ? b : a with
    {
        Translation = Vector3.Lerp(a.Translation, b.Translation, amount),
        Rotation = Quaternion.Normalize(Quaternion.Slerp(a.Rotation, b.Rotation, amount)),
        Scale = Vector3.Lerp(a.Scale, b.Scale, amount)
    };
}

/// <summary>Four indices into the skin's joint palette and their corresponding weights.</summary>
public readonly record struct SkinWeights(int A, int B, int C, int D, Vector4 Weights);

/// <summary>Where a pose deforms its vertices. See docs/animation.md#gpu-skinning.</summary>
public enum SkinningMode
{
    /// <summary>
    /// Deform every vertex on the CPU into the pose's own vertex arrays. Bounds are exact. Hosts upload the
    /// changed vertices.
    /// </summary>
    Cpu,
    /// <summary>
    /// Compute only the joint palette and conservative bounds on the CPU. Hosts upload the palette and
    /// deform the shared bind vertices into a buffer of their own. The pose's meshes keep the bind vertices.
    /// </summary>
    Gpu
}

/// <summary>
/// One mesh of a rig with its own joint palette. A skinned glTF mesh node is one part. A rigid mesh
/// attached to a node is a part whose single joint is that node.
/// </summary>
public sealed class SkinPart
{
    internal readonly int[] Joints;
    internal readonly Matrix4x4[] InverseBind;
    internal readonly GeometryStore<SkinWeights> WeightStore;
    internal SkinWeights[] Weights => WeightStore.Dropped is { } gone ? gone.ReadWeights() : WeightStore.Load();
    // Bind-space bounds of the vertices each palette entry influences. Empty entries have Min > Max.
    internal Vector3[] JointMin { get; private init; }
    internal Vector3[] JointMax { get; private init; }
    internal readonly MorphSet? Shapes;
    private readonly bool _single;

    public string Name { get; private init; }
    /// <summary>Shared bind geometry. Keep it immutable.</summary>
    public Mesh Mesh { get; }
    /// <summary>Bone index of each palette entry.</summary>
    public IReadOnlyList<int> Palette { get; }
    /// <summary>
    /// The joints that move each vertex, as indices into <see cref="Palette"/>, with weights that sum to one. A surface's
    /// vertex function can skin a whole crowd from them and a texture of joint matrices.
    /// </summary>
    public IReadOnlyList<SkinWeights> Influences => Array.AsReadOnly(Weights);
    /// <summary>Names of the shapes this part can blend, in the order they were given.</summary>
    public IReadOnlyList<string> Morphs { get; }

    public SkinPart(string name, Mesh mesh, int[] joints, Matrix4x4[] inverseBind, SkinWeights[] weights, params MorphTarget[] morphs)
    {
        ArgumentNullException.ThrowIfNull(morphs);
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(mesh);
        ArgumentNullException.ThrowIfNull(joints);
        ArgumentNullException.ThrowIfNull(inverseBind);
        ArgumentNullException.ThrowIfNull(weights);
        var vertices = mesh.Vertices.AsSpan();
        bool valid = vertices.Length > 0 && mesh.Indices != null;
        foreach (uint index in mesh.Indices.AsSpan()) valid &= index < (uint)vertices.Length;
        if (!valid) throw new ArgumentException("Expected a nonempty vertex buffer with valid indices.", nameof(mesh));
        if (weights.Length != mesh.VertexCount)
            throw new ArgumentException("Expected one set of weights per vertex.", nameof(weights));
        if (joints.Length == 0 || joints.Length != inverseBind.Length)
            throw new ArgumentException("Expected at least one joint and one inverse bind matrix per joint.", nameof(joints));

        Name = name;
        Mesh = mesh;
        mesh.VertexStore.Bind();
        var used = new HashSet<int>();
        InverseBind = inverseBind.ToArray();
        for (int i = 0; i < joints.Length; i++)
        {
            if (joints[i] < 0 || !used.Add(joints[i]))
                throw new ArgumentException("Expected unique bone indices in the joint palette.", nameof(joints));
            ref var m = ref InverseBind[i];
            if (!SkinnedModel.Finite(m) || m.M14 != 0 || m.M24 != 0 || m.M34 != 0 || MathF.Abs(m.M44 - 1) > 1e-6f ||
                !Matrix4x4.Invert(m, out _))
                throw new ArgumentException("Expected finite invertible affine inverse bind matrices.", nameof(inverseBind));
            // A numerical inverse of an affine bind transform can round M44 slightly away from one.
            m.M44 = 1;
        }
        Joints = joints.ToArray();
        Palette = Array.AsReadOnly(Joints);
        var normalized = new SkinWeights[weights.Length];
        _single = true;
        for (int i = 0; i < weights.Length; i++)
        {
            ref readonly var v = ref vertices[i];
            if (!SkinnedModel.Finite(v.Position) || !SkinnedModel.Finite(v.Normal) || !Finite(v.Color) ||
                !float.IsFinite(v.UV.X) || !float.IsFinite(v.UV.Y))
                throw new ArgumentException("Expected finite vertex data.", nameof(mesh));
            ref readonly var w = ref weights[i];
            if ((uint)w.A >= joints.Length || (uint)w.B >= joints.Length ||
                (uint)w.C >= joints.Length || (uint)w.D >= joints.Length)
                throw new ArgumentException("Invalid joint palette index.", nameof(weights));
            float sum = Vector4.Sum(w.Weights);
            if (!float.IsFinite(sum) || Vector4.LessThanAny(w.Weights, Vector4.Zero) || MathF.Abs(sum - 1) > .01f)
                throw new ArgumentException("Expected nonnegative weights summing to one.", nameof(weights));
            var share = w.Weights / sum;
            _single &= share == Vector4.UnitX;
            normalized[i] = w with { Weights = share };
        }
        (JointMin, JointMax) = Boxes(mesh.Vertices, normalized, joints.Length);
        WeightStore = GeometryStore<SkinWeights>.Of(normalized);
        Shapes = morphs.Length == 0 ? null : new MorphSet(mesh, normalized, morphs);
        Morphs = Array.AsReadOnly(Shapes?.Names ?? []);
    }

    private SkinPart(SkinPart part, Mesh mesh)
    {
        _single = part._single;
        (Name, Mesh, Joints, InverseBind, Palette) = (part.Name, mesh, part.Joints, part.InverseBind, part.Palette);
        (JointMin, JointMax, WeightStore, Shapes, Morphs) = (part.JointMin, part.JointMax, part.WeightStore, part.Shapes, part.Morphs);
    }

    /// <summary>
    /// The same part with another surface shader, for two figures that wear the same clothes in other colors. Both share the
    /// vertices, the weights and the shapes, in memory and on the GPU. It works after <see cref="SkinnedModel.DropCpuCopy"/> too.
    /// </summary>
    public SkinPart With(ShaderMaterial shading)
    {
        ArgumentNullException.ThrowIfNull(shading);
        return new(this, new Mesh(Mesh.VertexStore, Mesh.IndexStore)
        {
            Surface = Mesh.Surface, Material = Mesh.Material, Shading = shading, Maps = Mesh.Maps, Uv1 = Mesh.Uv1
        });
    }

    /// <summary>
    /// The same part with another mesh, which has one vertex for each of this part's. Joints, weights and shapes stay
    /// shared in memory and on the GPU, so many characters can wear one robe in their own materials. Wrap this part's
    /// vertices and indices in the new mesh to share those as well.
    /// </summary>
    public SkinPart With(Mesh mesh, string? name = null)
    {
        ArgumentNullException.ThrowIfNull(mesh);
        if (mesh.VertexCount != Mesh.VertexCount)
            throw new ArgumentException($"Expected {Mesh.VertexCount} vertices, as in '{Name}'.", nameof(mesh));
        if (!ReferenceEquals(mesh.IndexStore, Mesh.IndexStore) && mesh.Indices.Any(i => i >= mesh.VertexCount))
            throw new ArgumentException("Expected valid indices.", nameof(mesh));
        if (ReferenceEquals(mesh.VertexStore, Mesh.VertexStore)) return new(this, mesh) { Name = name ?? Name };
        foreach (ref readonly var v in mesh.Vertices.AsSpan())
            if (!SkinnedModel.Finite(v.Position) || !SkinnedModel.Finite(v.Normal) || !Finite(v.Color) || !float.IsFinite(v.UV.X) || !float.IsFinite(v.UV.Y))
                throw new ArgumentException("Expected finite vertex data.", nameof(mesh));
        mesh.VertexStore.Bind();
        var (min, max) = Boxes(mesh.Vertices, Weights, Joints.Length);
        return new(this, mesh) { Name = name ?? Name, JointMin = min, JointMax = max };
    }

    // The box in bind space of the vertices that each joint influences.
    private static (Vector3[] Min, Vector3[] Max) Boxes(Vertex[] vertices, SkinWeights[] weights, int joints)
    {
        var (min, max) = (new Vector3[joints], new Vector3[joints]);
        Array.Fill(min, new Vector3(float.PositiveInfinity));
        Array.Fill(max, new Vector3(float.NegativeInfinity));
        for (int i = 0; i < vertices.Length; i++)
        {
            var p = vertices[i].Position;
            ref readonly var w = ref weights[i];
            // Deform always reads the first influence, even at zero weight.
            Include(w.A, 1);
            Include(w.B, w.Weights.Y);
            Include(w.C, w.Weights.Z);
            Include(w.D, w.Weights.W);
            void Include(int joint, float weight)
            {
                if (weight == 0) return;
                min[joint] = Vector3.Min(min[joint], p);
                max[joint] = Vector3.Max(max[joint], p);
            }
        }
        return (min, max);
    }

    internal void DropCpuCopy()
    {
        Mesh.DropCpuCopy();
        WeightStore.Dropped ??= new(Mesh.VertexCount, 0, Name);
        if (Shapes != null) Shapes.Store.Dropped ??= new(Mesh.VertexCount, 0, Name);
    }

    /// <summary>A mesh that follows one bone rigidly, such as a helmet or a sword in its socket.</summary>
    public static SkinPart Rigid(string name, Mesh mesh, int bone, params MorphTarget[] morphs)
    {
        ArgumentNullException.ThrowIfNull(mesh);
        var weights = new SkinWeights[mesh.Vertices?.Length ?? 0];
        Array.Fill(weights, new SkinWeights(0, 0, 0, 0, Vector4.UnitX));
        return new SkinPart(name, mesh, [bone], [Matrix4x4.Identity], weights, morphs);
    }

    private static bool Finite(Vector4 v) => Vector4.AllWhereAllBitsSet(Vector4.IsFinite(v));

    /// <summary>The CPU reference deformation. Writes every vertex and returns exact rig-space bounds.</summary>
    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    internal (Vector3 Min, Vector3 Max) Deform(ReadOnlySpan<Matrix4x4> palette, ReadOnlySpan<float> morphs, Span<Vertex> output)
    {
        var min = new Vector3(float.PositiveInfinity);
        var max = new Vector3(float.NegativeInfinity);
        var vertices = Mesh.Vertices;
        var weights = Weights;
        var table = Shapes?.Table;
        if (_single && table == null)
        {
            // Rigid attachments and runs of vertices following one joint share the same normal transform.
            int previous = -1;
            NormalTransform transform = default;
            for (int i = 0; i < vertices.Length; i++)
            {
                ref readonly var v = ref vertices[i];
                int joint = weights[i].A;
                ref readonly var m = ref palette[joint];
                if (joint != previous)
                {
                    transform = new(m);
                    previous = joint;
                }
                var p = Vector3.Transform(v.Position, m);
                if (!SkinnedModel.Finite(p)) throw new InvalidDataException("Nonfinite skinned vertex.");
                min = Vector3.Min(min, p);
                max = Vector3.Max(max, p);
                output[i] = v with { Position = p, Normal = v.Normal == Vector3.Zero ? v.Normal : transform.Apply(v.Normal) };
            }
            return (min, max);
        }
        for (int i = 0; i < vertices.Length; i++)
        {
            ref readonly var v = ref vertices[i];
            var (position, normal) = (v.Position, v.Normal);
            if (table != null && table[i] != table[i + 1])
                (position, normal) = Shapes!.Apply(table, i, morphs, position, normal);
            ref readonly var w = ref weights[i];
            var m = palette[w.A] * w.Weights.X;
            if (w.Weights.Y != 0) m += palette[w.B] * w.Weights.Y;
            if (w.Weights.Z != 0) m += palette[w.C] * w.Weights.Z;
            if (w.Weights.W != 0) m += palette[w.D] * w.Weights.W;
            var p = Vector3.Transform(position, m);
            if (!SkinnedModel.Finite(p)) throw new InvalidDataException("Nonfinite skinned vertex.");
            min = Vector3.Min(min, p);
            max = Vector3.Max(max, p);
            output[i] = v with { Position = p, Normal = normal == Vector3.Zero ? normal : new NormalTransform(m).Apply(normal) };
        }
        return (min, max);
    }

    /// <summary>
    /// Bounds that contain every deformed vertex without visiting them. A skinned vertex is a weighted
    /// average of its joints' transforms of the same point, so it lies inside the union of each joint's
    /// transformed bind box. Shapes grow the bind boxes first.
    /// </summary>
    internal (Vector3 Min, Vector3 Max) Bounds(ReadOnlySpan<Matrix4x4> palette, ReadOnlySpan<float> morphs)
    {
        ReadOnlySpan<Vector3> jointMin = JointMin, jointMax = JointMax;
        if (Shapes != null)
        {
            // A palette has at most a few hundred joints.
            Span<Vector3> grownMin = palette.Length <= 256 ? stackalloc Vector3[palette.Length] : new Vector3[palette.Length];
            Span<Vector3> grownMax = palette.Length <= 256 ? stackalloc Vector3[palette.Length] : new Vector3[palette.Length];
            jointMin.CopyTo(grownMin);
            jointMax.CopyTo(grownMax);
            Shapes.Expand(morphs, grownMin, grownMax);
            return Union(palette, grownMin, grownMax);
        }
        return Union(palette, jointMin, jointMax);
    }

    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    private static (Vector3 Min, Vector3 Max) Union(ReadOnlySpan<Matrix4x4> palette, ReadOnlySpan<Vector3> jointMin,
        ReadOnlySpan<Vector3> jointMax)
    {
        var min = new Vector3(float.PositiveInfinity);
        var max = new Vector3(float.NegativeInfinity);
        for (int j = 0; j < palette.Length; j++)
        {
            var low = jointMin[j];
            var high = jointMax[j];
            if (low.X > high.X) continue;
            ref readonly var m = ref palette[j];
            var center = Vector3.Transform((low + high) * .5f, m);
            var e = (high - low) * .5f;
            var extent = Vector3.Abs(new Vector3(m.M11, m.M12, m.M13)) * e.X
                + Vector3.Abs(new Vector3(m.M21, m.M22, m.M23)) * e.Y
                + Vector3.Abs(new Vector3(m.M31, m.M32, m.M33)) * e.Z;
            min = Vector3.Min(min, center - extent);
            max = Vector3.Max(max, center + extent);
        }
        return (min, max);
    }

    private readonly struct NormalTransform
    {
        private readonly Vector3 _yz, _zx, _xy;
        private readonly bool _mirrored;

        // The cofactor matrix is the inverse transpose times the determinant.
        // Only the determinant's sign matters after normalization, including mirrored scale.
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public NormalTransform(in Matrix4x4 m)
        {
            var x = m.GetRow(0).AsVector3();
            var y = m.GetRow(1).AsVector3();
            var z = m.GetRow(2).AsVector3();
            _yz = Vector3.Cross(y, z);
            _zx = Vector3.Cross(z, x);
            _xy = Vector3.Cross(x, y);
            _mirrored = Vector3.Dot(x, _yz) < 0;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector3 Apply(Vector3 n)
        {
            var result = n.X * _yz + n.Y * _zx + n.Z * _xy;
            if (_mirrored) result = -result;
            float lengthSquared = result.LengthSquared();
            if (lengthSquared > 0 && float.IsFinite(lengthSquared)) return result / MathF.Sqrt(lengthSquared);
            // A collapsed surface has no unique normal. Preserve its authored direction.
            var abs = Vector3.Abs(n);
            return Vector3.Normalize(n / MathF.Max(abs.X, MathF.Max(abs.Y, abs.Z)));
        }
    }
}

/// <summary>Shared bind geometry, skeleton and animations. Keep the source meshes immutable.</summary>
public sealed class SkinnedModel
{
    private readonly Dictionary<string, MotionClip> _byName = new(StringComparer.Ordinal);
    private readonly Bone[] _bones;
    private readonly SkinPart[] _parts;
    private readonly string[] _morphs;
    private readonly float[] _morphDefaults;
    // The rig's shape index of each part's shapes.
    internal readonly int[][] MorphMaps;

    /// <summary>The first part's bind geometry. A multi-mesh rig has more in <see cref="Parts"/>.</summary>
    public Mesh Mesh => _parts.Length > 0 ? _parts[0].Mesh : throw new InvalidOperationException("This rig has bones and no mesh.");
    public IReadOnlyList<SkinPart> Parts { get; }
    public IReadOnlyList<Bone> Bones { get; }
    public IReadOnlyList<MotionClip> Clips { get; }
    /// <summary>
    /// Names of the shapes the rig's parts can blend, such as the expressions of a face. A set of weights has one
    /// entry per name, in this order. Parts that name the same shape share its weight.
    /// </summary>
    public IReadOnlyList<string> Morphs { get; }
    /// <summary>The weight of each of the <see cref="Morphs"/> in the bind pose.</summary>
    public IReadOnlyList<float> MorphDefaults { get; }
    /// <summary>What a loader left out of this rig, such as a texture it cannot read. Empty for a complete import.</summary>
    public IReadOnlyList<string> Diagnostics { get; init; } = [];
    /// <summary>Vertices of all parts.</summary>
    public int VertexCount { get; }
    /// <summary>Triangles of all parts.</summary>
    public int TriangleCount { get; }

    /// <summary>A rig with one skinned mesh.</summary>
    public SkinnedModel(Mesh mesh, Bone[] bones, int[] joints, Matrix4x4[] inverseBind,
        SkinWeights[] weights, MotionClip[] clips)
        : this([new SkinPart("mesh", mesh, joints, inverseBind, weights)], bones, clips) { }

    /// <summary>A rig whose meshes share one skeleton. Each part has its own joint palette.</summary>
    public SkinnedModel(SkinPart[] parts, Bone[] bones, MotionClip[] clips)
        : this(parts is { Length: 0 } ? throw new ArgumentException("Expected at least one part.", nameof(parts)) : parts, bones, clips, true) { }

    /// <summary>
    /// A rig without a mesh, for a figure that the game draws itself, such as rigid pieces on its joints. Clips, an
    /// <see cref="Animator"/>, <see cref="BodyIk"/> and a <see cref="Ragdoll"/> move its bones as they do any other's. Read
    /// where they are from <see cref="SkinPose.BoneWorld"/>.
    /// </summary>
    public SkinnedModel(Bone[] bones, MotionClip[]? clips = null) : this([], bones, clips ?? [], false) { }

    private SkinnedModel(SkinPart[] parts, Bone[] bones, MotionClip[] clips, bool drawn)
    {
        ArgumentNullException.ThrowIfNull(parts);
        ArgumentNullException.ThrowIfNull(bones);
        ArgumentNullException.ThrowIfNull(clips);
        if (drawn ? parts.Any(p => p == null) : bones.Length == 0)
            throw new ArgumentException(drawn ? "Expected parts without gaps." : "Expected at least one bone.", drawn ? nameof(parts) : nameof(bones));

        _bones = bones.ToArray();
        for (int i = 0; i < bones.Length; i++)
        {
            var b = bones[i];
            if (b.Name == null || b.Parent < -1 || b.Parent >= i)
                throw new ArgumentException("Each bone needs a name and a parent of -1 or an earlier index.", nameof(bones));
            if (!Finite(b.Translation) || !Finite(b.Scale) || !float.IsFinite(b.Rotation.LengthSquared())
                || b.Rotation.LengthSquared() == 0)
                throw new ArgumentException("Expected finite bind transforms with nonzero quaternions.", nameof(bones));
            _bones[i] = b with { Rotation = Quaternion.Normalize(b.Rotation) };
        }
        Bones = Array.AsReadOnly(_bones);
        foreach (var part in parts)
            if (part.Joints.Any(j => j >= bones.Length))
                throw new ArgumentException("Expected unique bone indices in the joint palette.", "joints");
        _parts = parts.ToArray();
        Parts = Array.AsReadOnly(_parts);
        VertexCount = _parts.Sum(p => p.Mesh.VertexCount);
        TriangleCount = _parts.Sum(p => p.Mesh.IndexCount / 3);

        var shapes = new Dictionary<string, int>(StringComparer.Ordinal);
        var defaults = new List<float>();
        MorphMaps = new int[_parts.Length][];
        for (int p = 0; p < _parts.Length; p++)
        {
            var set = _parts[p].Shapes;
            var map = MorphMaps[p] = new int[set?.Names.Length ?? 0];
            for (int i = 0; i < map.Length; i++)
            {
                if (shapes.TryGetValue(set!.Names[i], out map[i])) continue;
                shapes.Add(set.Names[i], map[i] = shapes.Count);
                defaults.Add(set.Defaults[i]);
            }
        }
        _morphs = [.. shapes.Keys];
        _morphDefaults = [.. defaults];
        Morphs = Array.AsReadOnly(_morphs);
        MorphDefaults = Array.AsReadOnly(_morphDefaults);

        foreach (var clip in clips)
            if (clip == null || clip.LastBone >= bones.Length || clip.LastMorph >= _morphs.Length || !_byName.TryAdd(clip.Name, clip))
                throw new ArgumentException("Expected uniquely named clips targeting valid bones and shapes.", nameof(clips));
        Clips = Array.AsReadOnly(clips.ToArray());
    }

    internal static bool Finite(Vector3 v) => Vector3.AllWhereAllBitsSet(Vector3.IsFinite(v));
    private static bool Finite(Vector4 v) => Vector4.AllWhereAllBitsSet(Vector4.IsFinite(v));
    internal static bool Finite(in Matrix4x4 m) =>
        Finite(m.GetRow(0)) && Finite(m.GetRow(1)) && Finite(m.GetRow(2)) && Finite(m.GetRow(3));

    internal void Reset(Bone[] pose) => _bones.CopyTo(pose, 0);

    internal void Reset(float[] morphs) => _morphDefaults.CopyTo(morphs, 0);

    internal void Sample(Bone[] pose, float[] morphs, string name, float seconds, bool loop)
    {
        if (!_byName.TryGetValue(name, out var clip))
            throw new ArgumentException($"Unknown motion clip '{name}'.", nameof(name));
        Reset(pose);
        Reset(morphs);
        clip.Sample(pose, morphs, seconds, loop);
    }

    /// <summary>The index of a shape in <see cref="Morphs"/> and in every set of weights.</summary>
    public int FindMorph(string name)
    {
        int index = Array.IndexOf(_morphs, name);
        return index >= 0 ? index : throw new KeyNotFoundException($"Unknown shape '{name}'.");
    }

    /// <summary>Resolve a unique pose node by name, including sockets outside the joint palette.</summary>
    public int FindBone(string name)
    {
        int found = -1;
        for (int i = 0; i < _bones.Length; i++)
        {
            if (_bones[i].Name != name) continue;
            if (found != -1) throw new ArgumentException($"Ambiguous bone '{name}'. Use a bone index.", nameof(name));
            found = i;
        }
        return found >= 0 ? found : throw new KeyNotFoundException($"Unknown bone '{name}'.");
    }

    /// <summary>Whether a bone is below another in the hierarchy.</summary>
    internal bool Descends(int bone, int ancestor)
    {
        // Parents precede their children.
        while (bone > ancestor) bone = _bones[bone].Parent;
        return bone == ancestor;
    }

    public SkinPose CreatePose(SkinningMode mode = SkinningMode.Cpu) => new(this, mode);

    /// <summary>
    /// Give up the vertices, the indices, the weights and the shapes of every part, as <see cref="Rendering.Mesh.DropCpuCopy"/>
    /// does for a static mesh. The renderer lets go of them once they are on the GPU, which is all that poses in
    /// <see cref="SkinningMode.Gpu"/> need. From this call on, on every host, poses in <see cref="SkinningMode.Cpu"/>,
    /// <see cref="GpuSkin.Deformed"/>, <see cref="SkinPart.Influences"/> and everything else that reads the geometry throw
    /// an exception that names the part. The buffers stay on the GPU for as long as the model lives, and a second renderer
    /// cannot draw it. Models that share parts or arrays share this as well.
    /// </summary>
    public void DropCpuCopy()
    {
        foreach (var part in _parts) part.DropCpuCopy();
    }
}

/// <summary>
/// The GPU deformation of one rig part for one pose. Hosts upload <see cref="Palette"/> when
/// <see cref="Revision"/> changes and deform the bind vertices of the mesh that carries it with
/// <see cref="Weights"/> into a vertex buffer of their own. Treat every array as read-only.
/// <see cref="HairRibbons"/> use the same buffers for guide points and ribbons, in a layout of their own.
/// </summary>
public sealed class GpuSkin
{
    private readonly SkinPart? _part;
    private Vertex[]? _deformed;
    private ulong _deformedRevision = ulong.MaxValue;

    internal GpuSkin(SkinPart part)
    {
        _part = part;
        (BindStore, WeightStore) = (part.Mesh.VertexStore, part.WeightStore);
        Palette = new Matrix4x4[part.Joints.Length];
        MorphWeights = part.Shapes == null ? MorphSet.EmptyWeights : new float[part.Shapes.Names.Length];
    }

    internal GpuSkin(HairRibbons ribbons, GeometryStore<Vertex> bind, GeometryStore<SkinWeights> follow, int rows)
    {
        bind.Bind();
        (Ribbons, BindStore, WeightStore) = (ribbons, bind, follow);
        Palette = new Matrix4x4[rows];
        MorphWeights = MorphSet.EmptyWeights;
    }

    /// <summary>Set if the vertices are ribbons around guides instead of a skinned rig.</summary>
    internal HairRibbons? Ribbons { get; }

    /// <summary>The bind vertices the host deforms, shared by every pose of the rig.</summary>
    public Vertex[] Bind => _part?.Mesh.Vertices ?? BindStore.Load();
    internal GeometryStore<Vertex> BindStore { get; }
    /// <summary>Number of bind vertices, also without a CPU copy.</summary>
    public int VertexCount => BindStore.Length;
    /// <summary>Normalized influences, one per bind vertex, shared by every pose of the rig.</summary>
    public SkinWeights[] Weights => WeightStore.Dropped is { } gone ? gone.ReadWeights() : WeightStore.Load();
    internal GeometryStore<SkinWeights> WeightStore { get; }
    /// <summary>Rig-space joint transforms of this pose in row-vector order: inverse bind times joint world.</summary>
    public Matrix4x4[] Palette { get; }
    /// <summary>
    /// The part's shapes, shared by every pose of the rig: the first entry of each bind vertex and a final end, then
    /// seven words per entry with the shape's index, its position offset and its normal offset. One zero without shapes.
    /// </summary>
    public uint[] MorphTable => _part?.Shapes?.Table ?? MorphSet.EmptyTable;
    internal GeometryStore<uint> MorphStore => _part?.Shapes?.Store ?? MorphSet.EmptyStore;
    /// <summary>Whether the part has shapes to blend.</summary>
    public bool Morphs => _part?.Shapes != null;
    /// <summary>This pose's weight of each of the part's shapes. One zero without shapes.</summary>
    public float[] MorphWeights { get; }
    /// <summary>Changes whenever the palette or the shape weights do. Starts at one.</summary>
    public ulong Revision { get; internal set; }
    /// <summary>Conservative rig-space bounds of the deformed vertices.</summary>
    public Vector3 Min { get; internal set; }
    public Vector3 Max { get; internal set; }

    /// <summary>
    /// The current pose deformed on the CPU, computed on first use after each change. Picking and audits
    /// read it. A host never needs it.
    /// </summary>
    public Vertex[] Deformed()
    {
        if (WeightStore.Dropped is { } gone) gone.ReadWeights();
        if (BindStore.Dropped is { CanReload: false } missing) missing.Read("Deformation needs");
        if (_deformedRevision == Revision && _deformed != null) return _deformed;
        _deformed ??= new Vertex[VertexCount];
        if (Ribbons != null) Ribbons.Deform(Palette, _deformed);
        else _part!.Deform(Palette, MorphWeights, _deformed);
        _deformedRevision = Revision;
        return _deformed;
    }
}

/// <summary>A single animated instance. All transforms and bounds are in rig space before instance placement.</summary>
public sealed class SkinPose
{
    private readonly SkinnedModel _model;
    private readonly Bone[] _local, _other;
    private readonly Matrix4x4[] _world;
    private readonly Matrix4x4[][] _palettes;
    private readonly float[] _morphs, _otherMorphs;
    private readonly float[][] _partMorphs;
    private Mesh[]? _cpu, _gpu;
    private Mesh[] _meshes;
    private SkinningMode _mode;

    /// <summary>The first part's mesh. A multi-mesh rig has more in <see cref="Meshes"/>.</summary>
    public Mesh Mesh => _meshes.Length > 0 ? _meshes[0] : throw new InvalidOperationException("This rig has bones and no mesh.");
    /// <summary>One mesh per rig part, in <see cref="SkinnedModel.Parts"/> order. Changing the mode replaces them.</summary>
    public IReadOnlyList<Mesh> Meshes => _meshes;
    /// <summary>Rig-space bounds of all parts: exact on the CPU, conservative on the GPU. Of the joints in a rig without a mesh.</summary>
    public Vector3 Min { get; private set; }
    public Vector3 Max { get; private set; }

    internal SkinPose(SkinnedModel model, SkinningMode mode)
    {
        _model = model;
        _local = new Bone[model.Bones.Count];
        _other = new Bone[_local.Length];
        _world = new Matrix4x4[_local.Length];
        _palettes = model.Parts.Select(p => new Matrix4x4[p.Joints.Length]).ToArray();
        _morphs = new float[model.Morphs.Count];
        _otherMorphs = new float[_morphs.Length];
        _partMorphs = model.MorphMaps.Select(m => new float[m.Length]).ToArray();
        _mode = mode;
        _meshes = Create(mode);
        _model.Reset(_local);
        _model.Reset(_morphs);
        Deform();
    }

    /// <summary>
    /// Where this pose deforms its vertices. Switching keeps the current pose. GPU poses never allocate
    /// per-vertex storage on the CPU.
    /// </summary>
    public SkinningMode Mode
    {
        get => _mode;
        set
        {
            if (value == _mode) return;
            if (value is not (SkinningMode.Cpu or SkinningMode.Gpu)) throw new ArgumentOutOfRangeException(nameof(value));
            var meshes = Create(value);
            Deform(meshes);
            _meshes = meshes;
            _mode = value;
        }
    }

    private Mesh[] Create(SkinningMode mode)
    {
        if (mode is not (SkinningMode.Cpu or SkinningMode.Gpu)) throw new ArgumentOutOfRangeException(nameof(mode));
        var parts = _model.Parts;
        if (mode == SkinningMode.Cpu)
            return _cpu ??= [.. parts.Select(p => new Mesh(new Vertex[p.Mesh.VertexCount], p.Mesh.Indices)
                {
                Surface = p.Mesh.Surface, Material = p.Mesh.Material, Shading = p.Mesh.Shading,
                Maps = p.Mesh.Maps, Uv1 = p.Mesh.Uv1
            }.KeepsIndices())];
        return _gpu ??= [.. parts.Select(p => new Mesh(p.Mesh.VertexStore, p.Mesh.IndexStore)
            {
                Surface = p.Mesh.Surface, Material = p.Mesh.Material, Shading = p.Mesh.Shading,
                Maps = p.Mesh.Maps, Uv1 = p.Mesh.Uv1, Skin = new GpuSkin(p)
        })];
    }

    internal SkinnedModel Model => _model;

    /// <summary>
    /// Replace the local transforms and deform, for a pose from an <see cref="Animator"/> or from a game's own blending.
    /// Pass one entry per bone in <see cref="SkinnedModel.Bones"/> order, with the rig's parents and unit rotations.
    /// </summary>
    public void SetLocal(ReadOnlySpan<Bone> local)
    {
        Copy(local);
        Deform();
    }

    /// <summary>Replace the local transforms and the shape weights, and deform once.</summary>
    public void SetLocal(ReadOnlySpan<Bone> local, ReadOnlySpan<float> morphs)
    {
        Check(morphs);
        Copy(local);
        morphs.CopyTo(_morphs);
        Deform();
    }

    /// <summary>The current weight of each of the rig's <see cref="SkinnedModel.Morphs"/>.</summary>
    public ReadOnlySpan<float> Morphs => _morphs;

    /// <summary>
    /// Replace the shape weights and deform, keeping the bones. Weights usually range from 0 to 1. Others extrapolate.
    /// Set both at once with <see cref="SetLocal(ReadOnlySpan{Bone}, ReadOnlySpan{float})"/> when the bones change too.
    /// </summary>
    public void SetMorphs(ReadOnlySpan<float> morphs)
    {
        Check(morphs);
        morphs.CopyTo(_morphs);
        Deform();
    }

    private void Check(ReadOnlySpan<float> morphs)
    {
        if (morphs.Length != _morphs.Length) throw new ArgumentException("Expected one weight per shape of the rig.", nameof(morphs));
        foreach (float weight in morphs)
            if (!float.IsFinite(weight)) throw new ArgumentException("Expected finite weights.", nameof(morphs));
    }

    private void Copy(ReadOnlySpan<Bone> local)
    {
        if (local.Length != _local.Length) throw new ArgumentException("Expected one transform per bone.", nameof(local));
        for (int i = 0; i < local.Length; i++)
            if (local[i].Parent != _local[i].Parent)
                throw new ArgumentException($"Bone {i} has another parent than in the rig. Change copies of SkinnedModel.Bones.", nameof(local));
        local.CopyTo(_local);
    }

    public Matrix4x4 BoneWorld(int index) => (uint)index < _world.Length
        ? _world[index] : throw new ArgumentOutOfRangeException(nameof(index));

    public void Bind()
    {
        _model.Reset(_local);
        _model.Reset(_morphs);
        Deform();
    }

    /// <summary>Sample at an absolute time. Looping wraps negative times too. Otherwise endpoints clamp.</summary>
    public void Sample(string clip, float seconds, bool loop = true)
    {
        _model.Sample(_local, _morphs, clip, seconds, loop);
        Deform();
    }

    /// <summary>Blend local transforms from first (0) to second (1). Missing channels use the bind pose.</summary>
    public void Blend(string first, float firstSeconds, string second, float secondSeconds, float weight, bool loop = true)
    {
        if (!(weight >= 0 && weight <= 1)) throw new ArgumentOutOfRangeException(nameof(weight));
        _model.Sample(_local, _morphs, first, firstSeconds, loop);
        _model.Sample(_other, _otherMorphs, second, secondSeconds, loop);
        for (int i = 0; i < _local.Length; i++) _local[i] = Bone.Lerp(_local[i], _other[i], weight);
        for (int i = 0; i < _morphs.Length; i++) _morphs[i] = float.Lerp(_morphs[i], _otherMorphs[i], weight);
        Deform();
    }

    /// <summary>
    /// Blend two sets of local transforms, such as the previous and the current tick's
    /// <see cref="Animator.Evaluate(Span{Bone})"/>, for an interpolated Draw. Both need one entry per bone of this rig.
    /// The shape weights stay.
    /// </summary>
    public void Blend(ReadOnlySpan<Bone> from, ReadOnlySpan<Bone> to, float amount)
    {
        Mix(from, to, amount);
        Deform();
    }

    /// <summary>Blend two ticks' local transforms and shape weights, and deform once.</summary>
    public void Blend(ReadOnlySpan<Bone> from, ReadOnlySpan<Bone> to, ReadOnlySpan<float> fromMorphs, ReadOnlySpan<float> toMorphs,
        float amount)
    {
        Check(fromMorphs);
        Check(toMorphs);
        Mix(from, to, amount);
        for (int i = 0; i < _morphs.Length; i++) _morphs[i] = float.Lerp(fromMorphs[i], toMorphs[i], amount);
        Deform();
    }

    private void Mix(ReadOnlySpan<Bone> from, ReadOnlySpan<Bone> to, float amount)
    {
        if (!(amount >= 0 && amount <= 1)) throw new ArgumentOutOfRangeException(nameof(amount));
        if (from.Length != _local.Length || to.Length != _local.Length)
            throw new ArgumentException("Expected one transform per bone.", from.Length != _local.Length ? nameof(from) : nameof(to));
        for (int i = 0; i < _local.Length; i++)
            if (from[i].Parent != _local[i].Parent || to[i].Parent != _local[i].Parent)
                throw new ArgumentException($"Bone {i} has another parent than in the rig.",
                    from[i].Parent != _local[i].Parent ? nameof(from) : nameof(to));
        for (int i = 0; i < _local.Length; i++) _local[i] = Bone.Lerp(from[i], to[i], amount);
    }

    /// <summary>
    /// Add every part at one placement. The parts share one instance array, so a host uploads the
    /// placement once. The layers choose local lights, see <see cref="Batch.Layers"/>.
    /// </summary>
    public void AddTo(Scene scene, Matrix4x4 placement, Vector4 color, RenderPass passes = RenderPass.Both, int layers = 1)
    {
        ArgumentNullException.ThrowIfNull(scene);
        Instance[] instances = [new(placement, color)];
        foreach (var mesh in _meshes)
        {
            // Blended and refractive materials draw in the transparent pass and cast no shadow.
            var pass = mesh.Maps is not { Translucent: true } ? passes
                : (passes & (RenderPass.Color | RenderPass.Transparent)) != 0 ? RenderPass.Transparent : RenderPass.None;
            scene.Batches.Add(new Batch(mesh, instances) { Passes = pass, Layers = layers });
        }
    }

    private void Deform() => Deform(_meshes);

    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    private void Deform(Mesh[] meshes)
    {
        for (int i = 0; i < _local.Length; i++)
        {
            var b = _local[i];
            var local = Matrix4x4.CreateFromQuaternion(b.Rotation);
            if (b.Scale != Vector3.One) local = Matrix4x4.CreateScale(b.Scale) * local;
            local.Translation = b.Translation;
            _world[i] = b.Parent < 0 ? local : local * _world[b.Parent];
            if (!SkinnedModel.Finite(_world[i])) throw new InvalidDataException("Nonfinite bone transform.");
        }

        var min = new Vector3(float.PositiveInfinity);
        var max = new Vector3(float.NegativeInfinity);
        var parts = _model.Parts;
        for (int p = 0; p < parts.Count; p++)
        {
            var part = parts[p];
            var mesh = meshes[p];
            var palette = mesh.Skin?.Palette ?? _palettes[p];
            bool changed = false;
            for (int i = 0; i < palette.Length; i++)
            {
                var joint = part.InverseBind[i] * _world[part.Joints[i]];
                if (!SkinnedModel.Finite(joint)) throw new InvalidDataException("Nonfinite joint transform.");
                changed |= joint != palette[i];
                palette[i] = joint;
            }
            var morphs = mesh.Skin?.MorphWeights ?? _partMorphs[p];
            var map = _model.MorphMaps[p];
            for (int i = 0; i < map.Length; i++)
            {
                changed |= morphs[i] != _morphs[map[i]];
                morphs[i] = _morphs[map[i]];
            }
            (Vector3 Min, Vector3 Max) bounds;
            if (mesh.Skin is { } skin)
            {
                // A part whose joints and shapes did not move keeps its revision, so hosts neither upload nor deform it again.
                if (changed || skin.Revision == 0)
                {
                    bounds = part.Bounds(palette, morphs);
                    (skin.Min, skin.Max) = bounds;
                    skin.Revision++;
                }
                else bounds = (skin.Min, skin.Max);
            }
            else
            {
                bounds = part.Deform(palette, morphs, mesh.Vertices);
                mesh.MarkVerticesChanged();
            }
            min = Vector3.Min(min, bounds.Min);
            max = Vector3.Max(max, bounds.Max);
        }
        if (parts.Count == 0)
            foreach (ref readonly var bone in _world.AsSpan())
                (min, max) = (Vector3.Min(min, bone.Translation), Vector3.Max(max, bone.Translation));
        Min = min;
        Max = max;
    }
}
