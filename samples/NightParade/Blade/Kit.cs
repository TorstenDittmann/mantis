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
    // Two surfaces for everything, with a number for what it is, as in arm.glsl and katana.glsl.
    private static ShaderMaterial Worn(int kind, PbrMaterial start, string? skin = null)
    {
        var made = Stuff.Surface("blade_arm_look").CreateMaterial(start, new MaterialState { Blend = MaterialBlend.Opaque }).With("stuff", kind);
        return skin == null ? made : made.With("weave", Skins[skin].BaseColor!).With("relief", Skins[skin].MetallicRoughness!);
    }
    private static ShaderMaterial Forged(int kind, PbrMaterial start) => Stuff.Surface("blade_katana_look").CreateMaterial(start, new MaterialState { Blend = MaterialBlend.Opaque }).With("stuff", kind);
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
                "skin" => Worn(0, Plain with { Scatter = new(.06f, .045f, .04f), ScatterDepth = .0015f, Translucency = new(.01f) }, "skin"), "cloth" => Worn(1, Plain, "hemp"),
                "cord" => Worn(3, Plain), "beads" => Worn(4, Plain), _ => Worn(5, Metal)
            };
            return new SkinPart(name, new Mesh(part.Mesh.Vertices, part.Mesh.Indices) { Shading = shading }, joints, inverse, [.. part.Influences]);
        })], Rest, []);
    }

    /// <summary>The coat over the arms, a coarser and older cloth than the quilted one. Its vertices keep where they were cut, like those of the arm.</summary>
    public static ShaderMaterial Coat { get; } = Worn(2, Plain with { Translucency = new(.02f) }, "hemp");

    public static (string Name, Mesh Mesh)[] Katana { get; } = Things("blade_katana");
    public static (string Name, Mesh Mesh)[] Scabbard { get; } = Things("blade_scabbard");
    /// <summary>The first and the last of the steps in which a blade is shortened, two centimetres each.</summary>
    public const int Least = 6, Most = 43;
    private static readonly Dictionary<int, (string Name, Mesh Mesh)[]> Ends = [];
    /// <summary>The katana as it is in something: what lies further from the hand than this is not there. In steps of two centimetres.</summary>
    public static (string Name, Mesh Mesh)[] Sunk(float seen)
    {
        int step = Math.Clamp((int)MathF.Round(seen * 50), Least, Most); if (Ends.TryGetValue(step, out var known)) return known; float end = step / 50f;
        return Ends[step] = [.. Katana.Select(k => k.Name != "steel" ? k : (k.Name, new Mesh([.. k.Mesh.Vertices.Select(v => v.Position.Y <= end ? v : v with { Position = v.Position with { Y = end } })], k.Mesh.Indices) { Shading = k.Mesh.Shading }))];
    }
    /// <summary>The line of the edge from the guard to the point, taken from the steel as it is drawn.</summary>
    public static Vector3[] Rim => _rim ??= Rims();
    private static Vector3[]? _rim;
    private static Vector3[] Rims()
    {
        var all = Katana.First(k => k.Name == "steel").Mesh.Vertices.Select(v => v.Position).ToList(); float low = all.Min(p => p.Y), high = all.Max(p => p.Y); const int Many = 26; var rim = new List<Vector3>();
        for (int i = 0; i <= Many; i++) { float y = low + (high - low) * (.12f + .87f * i / Many), wide = (high - low) / Many * .75f; var near = all.Where(p => MathF.Abs(p.Y - y) < wide).ToList(); if (near.Count > 0) { var e = near.MaxBy(p => p.Z); rim.Add(new(e.X, y, e.Z + .0004f)); } }
        return [.. rim];
    }

    /// <summary>The wound around a blade that is seen as far as this: wet lips drawn up along both sides of it, and blood on the steel. It begins inside the body, so it closes with the skin wherever that lies.</summary>
    public static Mesh Gash(float seen)
    {
        int step = Math.Clamp((int)MathF.Round(seen * 50), Least, Most); if (Gashes.TryGetValue(step, out var known)) return known; float end = step / 50f;
        var at = Katana.First(k => k.Name == "steel").Mesh.Vertices.Select(v => v.Position).Where(p => MathF.Abs(p.Y - end) < .03f).ToList(); float back = at.Min(p => p.Z), edge = at.Max(p => p.Z), mid = (back + edge) / 2, half = (edge - back) / 2;
        var v = new List<Vertex>(); var n = new List<uint>(); float Any(int i) { float x = MathF.Sin(i * 127.1f + 9.1f) * 43758.547f; return x - MathF.Floor(x); }
        const int Round = 28; (float Y, float X, float Z)[] rows = [(-.012f, .0085f, .0060f), (-.034f, .0072f, .0050f), (-.047f, .0056f, .0034f), (-.056f, .0044f, .0022f), (-.066f, .0036f, .0014f), (-.105f, .0032f, .0008f)];
        for (int r = 0; r < rows.Length; r++) for (int i = 0; i <= Round; i++)
            {
                var (sin, cos) = MathF.SinCos(i % Round * MathF.Tau / Round); float rough = 1 + (r < 4 ? .40f : .06f) * (Any(i % Round + r * 40) - .5f), run = r > 3 ? .045f * (Any(i % Round) - .6f) : .008f * (Any(i % Round + 300) - .5f);
                v.Add(new(new(cos * rows[r].X * rough, end + rows[r].Y + run, mid + sin * (half + rows[r].Z) * rough), Vector3.Normalize(new(cos, -.35f, sin * .5f)), Vector4.Lerp(new(.024f, .002f, .002f, 1), new(.090f, .005f, .003f, 1), r / 5f), default));
            }
        for (uint r = 0; r < rows.Length - 1; r++) for (uint i = 0; i < Round; i++) { uint a = r * (Round + 1) + i, b = a + Round + 1; n.AddRange([a, b, a + 1, a + 1, b, b + 1, a, a + 1, b, a + 1, b + 1, b]); }
        return Gashes[step] = new([.. v], [.. n]) { Material = new PbrMaterial(Vector4.One, 0, .30f) };
    }
    private static readonly Dictionary<int, Mesh> Gashes = [];
    private static (string, Mesh)[] Things(string rig) =>
        [.. Stuff.Rig(rig).Parts.Select(p => { string name = p.Name.Split('.')[0]; return (name, new Mesh(p.Mesh.Vertices, p.Mesh.Indices) { Shading = name switch { "steel" => Forged(0, Metal), "brass" => Forged(1, Metal), "iron" => Forged(2, Metal), "wrap" => Forged(3, Plain), "lacquer" => Forged(4, Plain), "cord" => Worn(3, Plain), "horn" => Forged(5, Plain), _ => throw new InvalidOperationException($"What is '{name}' made of?") } }); })];
}
