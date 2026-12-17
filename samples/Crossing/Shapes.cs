using System.Numerics;
using Mantis.Rendering;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

/// <summary>Groups procedural shapes by shared geometry and surface into instanced draw lists.</summary>
internal sealed class Shapes
{
    private readonly Dictionary<(Mesh Mesh, Surface Surface), Group> _groups = [];
    private sealed class Group(Mesh mesh)
    {
        public readonly Mesh Mesh = mesh;
        public readonly List<Instance> Items = [];
    }

    public Matrix4x4 Transform { get; set; } = Identity;

    public void Box(float x, float y, float z, float width, float height, float depth, int rgb,
        float yaw = 0, float pitch = 0, float roll = 0, int material = 0, float alpha = 1)
    {
        var model = CreateScale(width, height, depth);
        if (yaw != 0 || pitch != 0 || roll != 0)
            model *= CreateFromYawPitchRoll(yaw, pitch, roll);
        model.Translation = new(x, y, z);
        Box(model, rgb, material, alpha);
    }

    public void Box(Matrix4x4 model, int rgb, int material = 0, float alpha = 1) =>
        Add(Geometry.Cube, model, rgb, material, alpha);

    public void Beam(Vector3 a, Vector3 b, float width, float depth, int rgb, int material = 0)
    {
        var d = b - a;
        float length = d.Length();
        if (length <= 1e-6f) return;
        var up = d / length;
        var right = Vector3.Normalize(Vector3.Cross(up, MathF.Abs(up.Z) > .999f ? Vector3.UnitX : Vector3.UnitZ));
        var forward = Vector3.Cross(right, up);
        var model = new Matrix4x4(right.X * width, right.Y * width, right.Z * width, 0,
            d.X, d.Y, d.Z, 0, forward.X * depth, forward.Y * depth, forward.Z * depth, 0,
            0, 0, 0, 1) { Translation = (a + b) * .5f };
        Box(model, rgb, material);
    }

    public void Add(Mesh mesh, Matrix4x4 model, int rgb = 0xffffff, int material = 0, float alpha = 1)
    {
        var surface = (Surface)material;
        var key = (mesh, surface);
        if (!_groups.TryGetValue(key, out var group))
        {
            group = new Group(mesh.Surface == surface ? mesh :
                new Mesh(mesh.Vertices, mesh.Indices) { Surface = surface });
            _groups.Add(key, group);
        }
        Vector4 color = new((rgb >> 16 & 255) / 255f, (rgb >> 8 & 255) / 255f, (rgb & 255) / 255f, alpha);
        group.Items.Add(new(model * Transform, color));
    }

    // The glass stays on the emissive surface while the metalwork takes the sun shadow.
    public void Lantern(Mesh frame, float x, float y, float z)
    {
        Box(x, y, z, .231f, .355f, .231f, 0xffbf63, material: (int)Surface.Emissive);
        Add(frame, CreateTranslation(x, y, z));
    }

    public void Clear()
    {
        foreach (var group in _groups.Values) group.Items.Clear();
        Transform = Identity;
    }

    public void Submit(Scene scene)
    {
        foreach (var group in _groups.Values)
            if (group.Items.Count > 0)
                scene.Add(group.Mesh, group.Items.ToArray());
    }
}
