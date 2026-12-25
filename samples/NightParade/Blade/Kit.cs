using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject.Blade;

using Bone = Mantis.Rendering.Bone;

/// <summary>The models and materials of the hunter's arms and steel, made once.</summary>
internal static class Kit
{
    private static readonly Assets Stuff = Assets.Load(typeof(ProjectGame).Assembly);
    private static readonly Dictionary<string, SurfaceMaps> Skins = Stuff.Scene("blade_skins").Primitives.ToDictionary(p => p.MaterialName, p => p.Mesh.Maps!);
    private static ShaderMaterial Surface(string name, PbrMaterial start, string? skin = null)
    {
        var made = Stuff.Surface(name).CreateMaterial(start, new MaterialState { Blend = MaterialBlend.Opaque });
        return skin == null ? made : made.With("weave", Skins[skin].BaseColor!).With("relief", Skins[skin].MetallicRoughness!);
    }
    private static readonly PbrMaterial Plain = new(Vector4.One, 0, .8f), Metal = new(Vector4.One, 1, .3f);
    private static SkinnedModel? _arm;
    public static Bone[] Rest { get; } = [.. Stuff.Rig("blade_arm").Bones];

    /// <summary>Skin, hemp, cords, and then the iron of the left arm and the beads of the right one.</summary>
    public static SkinnedModel Arm => _arm ??= Build();
    private static SkinnedModel Build()
    {
        var source = Stuff.Rig("blade_arm");
        return new([.. source.Parts.Select(part =>
        {
            string name = part.Name.Split('.')[0]; var joints = part.Palette.ToArray();
            var inverse = joints.Select(j => { var at = Vector3.Zero; for (int b = j; b >= 0; b = Rest[b].Parent) at += Rest[b].Translation; return Matrix4x4.CreateTranslation(-at); }).ToArray();
            var shading = name switch
            {
                "skin" => Surface("blade_skin", Plain with { Scatter = new(.06f, .045f, .04f), ScatterDepth = .0015f, Translucency = new(.01f) }, "skin"), "cloth" => Surface("blade_cloth", Plain, "hemp"),
                "cord" => Surface("blade_cord", Plain), "beads" => Surface("blade_beads", Plain), _ => Surface("blade_iron", Metal)
            };
            return new SkinPart(name, new Mesh(part.Mesh.Vertices, part.Mesh.Indices) { Shading = shading }, joints, inverse, [.. part.Influences]);
        })], Rest, []);
    }

    /// <summary>Cloth for a sleeve that hangs. Its vertices keep where they were cut, like those of the arm.</summary>
    public static ShaderMaterial Hemp { get; } = Surface("blade_cloth", Plain, "hemp");

    public static (string Name, Mesh Mesh)[] Katana { get; } = Things("blade_katana");
    public static (string Name, Mesh Mesh)[] Scabbard { get; } = Things("blade_scabbard");
    private static readonly Dictionary<int, (string Name, Mesh Mesh)[]> Ends = [];
    /// <summary>The katana as it is in something: what lies further from the hand than this is not there. In steps of two centimetres.</summary>
    public static (string Name, Mesh Mesh)[] Sunk(float seen)
    {
        int step = Math.Clamp((int)MathF.Round(seen * 50), 6, 43); if (Ends.TryGetValue(step, out var known)) return known; float end = step / 50f;
        return Ends[step] = [.. Katana.Select(k => k.Name != "steel" ? k : (k.Name, new Mesh([.. k.Mesh.Vertices.Select(v => v.Position.Y <= end ? v : v with { Position = v.Position with { Y = end } })], k.Mesh.Indices) { Shading = k.Mesh.Shading }))];
    }
    private static (string, Mesh)[] Things(string rig) =>
        [.. Stuff.Rig(rig).Parts.Select(p => { string name = p.Name.Split('.')[0]; return (name, new Mesh(p.Mesh.Vertices, p.Mesh.Indices) { Shading = Surface(name == "cord" ? "blade_cord" : "blade_" + (name == "iron" ? "tsuba" : name), name is "steel" or "brass" or "iron" ? Metal : Plain) }); })];
}
