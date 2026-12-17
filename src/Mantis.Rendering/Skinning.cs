using System.Numerics;

namespace Mantis.Rendering;

/// <summary>Local bind transform. A root has parent -1. Each parent must precede its children.</summary>
public readonly record struct Bone(string Name, int Parent, Vector3 Translation, Quaternion Rotation, Vector3 Scale);

/// <summary>Four indices into the skin's joint palette and their corresponding weights.</summary>
public readonly record struct SkinWeights(int A, int B, int C, int D, Vector4 Weights);

/// <summary>Shared bind geometry, skeleton and animations. Keep the source mesh immutable.</summary>
public sealed class SkinnedModel
{
    private readonly Dictionary<string, MotionClip> _byName = new(StringComparer.Ordinal);
    private readonly Bone[] _bones;
    internal readonly int[] Joints;
    internal readonly Matrix4x4[] InverseBind;
    internal readonly SkinWeights[] Weights;

    public Mesh Mesh { get; }
    public IReadOnlyList<Bone> Bones { get; }
    public IReadOnlyList<MotionClip> Clips { get; }

    public SkinnedModel(Mesh mesh, Bone[] bones, int[] joints, Matrix4x4[] inverseBind,
        SkinWeights[] weights, MotionClip[] clips)
    {
        ArgumentNullException.ThrowIfNull(mesh);
        ArgumentNullException.ThrowIfNull(bones);
        ArgumentNullException.ThrowIfNull(joints);
        ArgumentNullException.ThrowIfNull(inverseBind);
        ArgumentNullException.ThrowIfNull(weights);
        ArgumentNullException.ThrowIfNull(clips);
        if (mesh.Vertices is not { Length: > 0 } || mesh.Indices == null ||
            mesh.Indices.Any(i => i >= mesh.Vertices.Length))
            throw new ArgumentException("Expected a nonempty vertex buffer with valid indices.", nameof(mesh));
        if (weights.Length != mesh.Vertices.Length)
            throw new ArgumentException("Expected one set of weights per vertex.", nameof(weights));
        if (joints.Length == 0 || joints.Length != inverseBind.Length)
            throw new ArgumentException("Expected at least one joint and one inverse bind matrix per joint.", nameof(joints));

        Mesh = mesh;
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

        var used = new HashSet<int>();
        InverseBind = inverseBind.ToArray();
        for (int i = 0; i < joints.Length; i++)
        {
            if ((uint)joints[i] >= bones.Length || !used.Add(joints[i]))
                throw new ArgumentException("Expected unique bone indices in the joint palette.", nameof(joints));
            ref var m = ref InverseBind[i];
            if (!Finite(m) || m.M14 != 0 || m.M24 != 0 || m.M34 != 0 || MathF.Abs(m.M44 - 1) > 1e-6f ||
                !Matrix4x4.Invert(m, out _))
                throw new ArgumentException("Expected finite invertible affine inverse bind matrices.", nameof(inverseBind));
            // A numerical inverse of an affine bind transform can round M44 slightly away from one.
            m.M44 = 1;
        }
        Joints = joints.ToArray();
        Weights = new SkinWeights[weights.Length];
        for (int i = 0; i < weights.Length; i++)
        {
            var v = mesh.Vertices[i];
            if (!Finite(v.Position) || !Finite(v.Normal) || !Finite(v.Color) ||
                !float.IsFinite(v.UV.X) || !float.IsFinite(v.UV.Y))
                throw new ArgumentException("Expected finite vertex data.", nameof(mesh));
            var w = weights[i];
            if ((uint)w.A >= joints.Length || (uint)w.B >= joints.Length ||
                (uint)w.C >= joints.Length || (uint)w.D >= joints.Length)
                throw new ArgumentException("Invalid joint palette index.", nameof(weights));
            float sum = Vector4.Sum(w.Weights);
            if (!float.IsFinite(sum) || Vector4.LessThanAny(w.Weights, Vector4.Zero) || MathF.Abs(sum - 1) > .01f)
                throw new ArgumentException("Expected nonnegative weights summing to one.", nameof(weights));
            Weights[i] = w with { Weights = w.Weights / sum };
        }

        foreach (var clip in clips)
            if (clip == null || clip.LastBone >= bones.Length || !_byName.TryAdd(clip.Name, clip))
                throw new ArgumentException("Expected uniquely named clips targeting valid bones.", nameof(clips));
        Clips = Array.AsReadOnly(clips.ToArray());
    }

    internal static bool Finite(Vector3 v) => Vector3.AllWhereAllBitsSet(Vector3.IsFinite(v));
    private static bool Finite(Vector4 v) => Vector4.AllWhereAllBitsSet(Vector4.IsFinite(v));
    internal static bool Finite(in Matrix4x4 m) =>
        Finite(m.GetRow(0)) && Finite(m.GetRow(1)) && Finite(m.GetRow(2)) && Finite(m.GetRow(3));

    internal void Reset(Bone[] pose) => _bones.CopyTo(pose, 0);

    internal void Sample(Bone[] pose, string name, float seconds, bool loop)
    {
        if (!_byName.TryGetValue(name, out var clip))
            throw new ArgumentException($"Unknown motion clip '{name}'.", nameof(name));
        Reset(pose);
        clip.Apply(pose, seconds, loop);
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

    public SkinPose CreatePose() => new(this);
}

/// <summary>A single animated instance. All transforms and bounds are in rig space before instance placement.</summary>
public sealed class SkinPose
{
    private readonly SkinnedModel _model;
    private readonly Bone[] _local, _other;
    private readonly Matrix4x4[] _world, _palette;
    public Mesh Mesh { get; }
    public Vector3 Min { get; private set; }
    public Vector3 Max { get; private set; }

    internal SkinPose(SkinnedModel model)
    {
        _model = model;
        _local = new Bone[model.Bones.Count];
        _other = new Bone[_local.Length];
        _world = new Matrix4x4[_local.Length];
        _palette = new Matrix4x4[model.Joints.Length];
        Mesh = new Mesh(new Vertex[model.Mesh.Vertices.Length], model.Mesh.Indices)
            { Surface = model.Mesh.Surface, Material = model.Mesh.Material, Shading = model.Mesh.Shading };
        Bind();
    }

    public Matrix4x4 BoneWorld(int index) => (uint)index < _world.Length
        ? _world[index] : throw new ArgumentOutOfRangeException(nameof(index));

    public void Bind()
    {
        _model.Reset(_local);
        Deform();
    }

    /// <summary>Sample at an absolute time. Looping wraps negative times too. Otherwise endpoints clamp.</summary>
    public void Sample(string clip, float seconds, bool loop = true)
    {
        _model.Sample(_local, clip, seconds, loop);
        Deform();
    }

    /// <summary>Blend local transforms from first (0) to second (1). Missing channels use the bind pose.</summary>
    public void Blend(string first, float firstSeconds, string second, float secondSeconds, float weight, bool loop = true)
    {
        if (!(weight >= 0 && weight <= 1)) throw new ArgumentOutOfRangeException(nameof(weight));
        _model.Sample(_local, first, firstSeconds, loop);
        _model.Sample(_other, second, secondSeconds, loop);
        for (int i = 0; i < _local.Length; i++)
        {
            var a = _local[i];
            var b = _other[i];
            _local[i] = weight == 0 ? a : weight == 1 ? b : a with
            {
                Translation = Vector3.Lerp(a.Translation, b.Translation, weight),
                Rotation = Quaternion.Normalize(Quaternion.Slerp(a.Rotation, b.Rotation, weight)),
                Scale = Vector3.Lerp(a.Scale, b.Scale, weight)
            };
        }
        Deform();
    }

    private void Deform()
    {
        for (int i = 0; i < _local.Length; i++)
        {
            var b = _local[i];
            var local = Matrix4x4.CreateScale(b.Scale) * Matrix4x4.CreateFromQuaternion(b.Rotation);
            local.Translation = b.Translation;
            _world[i] = b.Parent < 0 ? local : local * _world[b.Parent];
            if (!SkinnedModel.Finite(_world[i])) throw new InvalidDataException("Nonfinite bone transform.");
        }
        for (int i = 0; i < _palette.Length; i++)
        {
            _palette[i] = _model.InverseBind[i] * _world[_model.Joints[i]];
            if (!SkinnedModel.Finite(_palette[i])) throw new InvalidDataException("Nonfinite joint transform.");
        }

        var min = new Vector3(float.PositiveInfinity);
        var max = new Vector3(float.NegativeInfinity);
        var vertices = _model.Mesh.Vertices;
        for (int i = 0; i < vertices.Length; i++)
        {
            ref readonly var v = ref vertices[i];
            ref readonly var w = ref _model.Weights[i];
            var m = _palette[w.A] * w.Weights.X;
            if (w.Weights.Y != 0) m += _palette[w.B] * w.Weights.Y;
            if (w.Weights.Z != 0) m += _palette[w.C] * w.Weights.Z;
            if (w.Weights.W != 0) m += _palette[w.D] * w.Weights.W;
            var p = Vector3.Transform(v.Position, m);
            if (!SkinnedModel.Finite(p)) throw new InvalidDataException("Nonfinite skinned vertex.");
            min = Vector3.Min(min, p);
            max = Vector3.Max(max, p);
            Mesh.Vertices[i] = v with { Position = p, Normal = Normal(v.Normal, m) };
        }
        Min = min;
        Max = max;
        Mesh.MarkVerticesChanged();
    }

    private static Vector3 Normal(Vector3 n, in Matrix4x4 m)
    {
        if (n == Vector3.Zero) return n; // Unlit vertex.
        // The cofactor matrix is the inverse transpose times the determinant.
        // Only the determinant's sign matters after normalization, including mirrored scale.
        var x = m.GetRow(0).AsVector3();
        var y = m.GetRow(1).AsVector3();
        var z = m.GetRow(2).AsVector3();
        var yz = Vector3.Cross(y, z);
        var result = n.X * yz + n.Y * Vector3.Cross(z, x) + n.Z * Vector3.Cross(x, y);
        if (Vector3.Dot(x, yz) < 0) result = -result;
        float lengthSquared = result.LengthSquared();
        if (lengthSquared > 0 && float.IsFinite(lengthSquared)) return result / MathF.Sqrt(lengthSquared);
        // A collapsed surface has no unique normal. Preserve its authored direction.
        var abs = Vector3.Abs(n);
        return Vector3.Normalize(n / MathF.Max(abs.X, MathF.Max(abs.Y, abs.Z)));
    }
}
