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

    // Sculta models that get a lit PBR material and a seeded 4K finish when the build baked them
    // (see Art/finishes.json). Display colors become linear pigment, as in Clerestory.
    private static readonly Dictionary<string, (string Finish, float Tile, float Metal, float Roughness)> Dressing = new()
    {
        ["airscrew"] = ("grain", .4f, 0, .55f), ["awning"] = ("plaster", .8f, 0, .85f), ["barricade"] = ("grain", .6f, 0, .8f),
        ["basin"] = ("stone", 1.2f, 0, .8f), ["boot"] = ("leather", .25f, 0, .7f), ["case-straps"] = ("leather", .3f, 0, .7f),
        ["cooperage"] = ("grain", .6f, 0, .75f), ["corner-irons"] = ("cast", .3f, .7f, .45f), ["courier"] = ("leather", .3f, 0, .7f),
        ["dial"] = ("cast", .8f, .5f, .4f), ["fanlight"] = ("cast", .6f, .5f, .45f), ["forearm"] = ("cloth", .2f, 0, .85f),
        ["gaiter"] = ("cloth", .2f, 0, .85f), ["glove"] = ("leather", .15f, 0, .65f), ["jacket"] = ("cloth", .25f, 0, .85f),
        ["kestrel"] = ("brushed", .6f, .6f, .4f), ["lampstand"] = ("cast", .5f, .6f, .45f), ["lantern"] = ("cast", .3f, .6f, .4f),
        ["rucksack"] = ("cloth", .3f, 0, .85f), ["scarf"] = ("cloth", .2f, 0, .9f), ["sleeve"] = ("cloth", .2f, 0, .85f),
        ["sling"] = ("leather", .25f, 0, .7f), ["steeple"] = ("stone", 1.5f, 0, .8f), ["thigh"] = ("cloth", .25f, 0, .85f),
        ["transport"] = ("brushed", .8f, .5f, .5f), ["tuning"] = ("cast", .3f, .6f, .45f), ["webbing"] = ("cloth", .2f, 0, .85f)
    };

    private static Dictionary<Mesh, Mesh>? _dressed;

    private static Mesh Dress(Mesh mesh)
    {
        if (_dressed == null)
        {
            var assembly = typeof(ProjectGame).Assembly;
            var assets = Mantis.Game.Assets.Load(assembly);
            _dressed = new(ReferenceEqualityComparer.Instance);
            foreach (var (id, d) in Dressing)
            {
                var maps = Mantis.Game.Finishes.Find(assembly, d.Finish);
                if (maps == null) continue;
                var source = assets.Mesh(id);
                var lit = new Mesh(source.Vertices.Select(v => v with { Color = v.Color * v.Color }).ToArray(), source.Indices)
                    { Material = new PbrMaterial(Vector4.One, d.Metal, d.Roughness) };
                _dressed[source] = Mantis.Game.Finishes.Apply(lit, maps, d.Tile);
            }
        }
        return _dressed.GetValueOrDefault(mesh, mesh);
    }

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
            var dressed = surface == Surface.Standard ? Dress(mesh) : mesh;
            group = new Group(!ReferenceEquals(dressed, mesh) ? dressed : mesh.Surface == surface ? mesh :
                new Mesh(mesh.Vertices, mesh.Indices) { Surface = surface });
            _groups.Add(key, group);
        }
        Vector4 color = new((rgb >> 16 & 255) / 255f, (rgb >> 8 & 255) / 255f, (rgb & 255) / 255f, alpha);
        if (group.Mesh.Material != null) color = new(color.X * color.X, color.Y * color.Y, color.Z * color.Z, alpha);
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
