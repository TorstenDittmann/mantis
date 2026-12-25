using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>What has happened to a surface. All from 0 to 1.</summary>
internal readonly record struct Wear(float Dirt = .3f, float Edges = .3f, float Frost = 0, float Wet = 0)
{
    /// <summary>Snow that lies on whatever looks up. More than 0 takes the snow of the sky, with its tracks and its light.</summary>
    public float Snow { get; init; }
    /// <summary>0 is fresh snow, 1 is packed by the wind.</summary>
    public float Hard { get; init; }
    /// <summary>How much light and dark change over a few metres.</summary>
    public float Uneven { get; init; } = .5f;
    /// <summary>How strong the relief is. 1 is as deep as it was made.</summary>
    public float Relief { get; init; } = 1;
    /// <summary>A colour to multiply, in linear light, and how much the picture keeps of its own colour.</summary>
    public Vector4 Tint { get; init; } = Vector4.One;
}

/// <summary>
/// The surfaces that everybody shares. Art/foundry grows them from numbers: threads, rings, beds and cracks, no photographs. Each lies in a group of its own,
/// so a chapter names what it uses: <c>Packs => [.., Matter.Pack("slate")]</c>. See Art/foundry/README.md for all names and pictures.
/// </summary>
internal static class Matter
{
    /// <summary>Name, metres of one tile along U and V, how much of it is metal, and whether shifted copies may hide that it repeats. Things with a direction or threads may not.</summary>
    private static readonly Dictionary<string, (float Wide, float High, float Metal, bool Shift)> All = new()
    {
        ["canvas"] = (.16f, .16f, 0, false), ["gabardine"] = (.07f, .07f, 0, false), ["blanket"] = (.22f, .22f, 0, false), ["knit"] = (.20f, .20f, 0, false), ["rope"] = (.12f, .06f, 0, false),
        ["pine"] = (1.1f, .275f, 0, false), ["walnut"] = (.36f, .09f, 0, false), ["slate"] = (2.4f, 2.4f, 0, true), ["sandstone"] = (1.8f, 1.8f, 0, true), ["polished"] = (3.2f, 3.2f, 0, true),
        ["gunsteel"] = (.20f, .20f, 1, true), ["tin"] = (.60f, .60f, 1, true), ["brass"] = (.16f, .16f, 1, true), ["rust"] = (.80f, .80f, 0, true), ["paint"] = (.90f, .90f, 0, true),
        ["leather"] = (.18f, .18f, 0, true), ["skin"] = (.06f, .06f, 0, true), ["fur"] = (.10f, .10f, 0, false), ["paper"] = (.21f, .21f, 0, false), ["glacier"] = (2.5f, 2.5f, 0, true), ["clearice"] = (2f, 2f, 0, true), ["rubble"] = (2f, 2f, 0, true),
    };
    public static IEnumerable<string> Names => All.Keys;

    /// <summary>The group that holds a surface, for <see cref="Chapter.Packs"/>.</summary>
    public static string Pack(string name) => All.ContainsKey(name) ? "matter-" + name : throw new ArgumentException($"There is no surface '{name}'.");

    /// <summary>
    /// The two pictures of a surface for a function of your own. Color: RGB, and the height in alpha. Facts: the slope to the right and up in RG (0.5 is flat),
    /// roughness in B, and in alpha how much light reaches the place.
    /// </summary>
    public static (TextureMap Color, TextureMap Facts, Vector2 Tile) Pictures(string name)
    {
        if (!Stock.Core.Groups.Contains(Pack(name))) throw new InvalidOperationException($"The surface '{name}' is not packed. Name it in the Packs of a chapter with Matter.Pack, or in MAD_SURFACES, then run Art/recipes.cs and `mantis prepare`.");
        var maps = Stock.Of(Pack(name)).Scene("matter_" + name).Primitives[0].Mesh.Maps!; var of = All[name]; return (maps.BaseColor! with { Anisotropy = 8 }, maps.MetallicRoughness! with { Anisotropy = 8 }, new(of.Wide, of.High));
    }

    /// <summary>How many metres one picture of a surface covers.</summary>
    public static Vector2 Tile(string name) => new(All[name].Wide, All[name].High);

    /// <summary>A material for shapes whose UV is in metres. Make it once and keep it while its group is in memory.</summary>
    /// <param name="scale">Makes the picture larger or smaller.</param>
    public static ShaderMaterial Of(string name, Wear wear, float scale = 1, PbrMaterial? factors = null) => Make(name, wear, scale, false, factors);
    /// <summary>A material for shapes without UV that never move, such as rock. The picture comes from three sides of the world.</summary>
    public static ShaderMaterial Round(string name, Wear wear, float scale = 1) => Make(name, wear, scale, true, null);

    private static ShaderMaterial Make(string name, Wear wear, float scale, bool round, PbrMaterial? factors)
    {
        var (color, facts, tile) = Pictures(name); var of = All[name]; bool snow = wear.Snow > 0; string surface = (round, snow) switch { (false, false) => "matter", (true, false) => "matter_round", (false, true) => "matter_snow", _ => "matter_round_snow" };
        var own = factors ?? (snow ? new PbrMaterial(Vector4.One, 0, 1) { Scatter = new(.10f, .13f, .17f), ScatterDepth = .012f } : new PbrMaterial(Vector4.One, 0, 1));
        return Stock.Core.Surface(surface).CreateMaterial(own, new MaterialState { Blend = MaterialBlend.Opaque, Cull = MaterialCull.Back }).With("picture", color).With("facts", facts).With("weave", new Vector4(tile * scale, wear.Relief, of.Shift ? 1 : 0))
            .With("state", new Vector4(wear.Dirt, wear.Edges, wear.Frost, wear.Wet)).With("upon", new Vector4(wear.Snow, wear.Hard, of.Metal, wear.Uneven)).With("hue", wear.Tint);
    }

    /// <summary>Give a shape UV in metres: every triangle takes the picture from the side it looks at. <paramref name="turn"/> lays the grain along Y or Z instead of X, and
    /// <paramref name="seed"/> moves the picture, so that two boards from one shape differ.</summary>
    public static Mesh Dress(Mesh source, ShaderMaterial material, int seed = 0, bool turn = false)
    {
        var points = new List<Vertex>(source.Vertices.Length); var known = new Dictionary<(uint, int), uint>(); var corners = new uint[source.Indices.Length]; var shift = new Vector2(seed * .7391f % 1, seed * .3177f % 1) * 3;
        for (int t = 0; t + 2 < corners.Length; t += 3)
        {
            Vector3 a = source.Vertices[source.Indices[t]].Position, n = Vector3.Cross(source.Vertices[source.Indices[t + 1]].Position - a, source.Vertices[source.Indices[t + 2]].Position - a), m = Vector3.Abs(n); int axis = m.X >= m.Y && m.X >= m.Z ? 0 : m.Y >= m.Z ? 1 : 2, side = (axis == 0 ? n.X : axis == 1 ? n.Y : n.Z) < 0 ? 1 : 0;
            for (int k = 0; k < 3; k++)
            {
                uint from = source.Indices[t + k]; if (!known.TryGetValue((from, axis * 2 + side), out uint to))
                {
                    var v = source.Vertices[from]; var p = v.Position; var uv = axis switch { 0 => new Vector2(p.Z, -p.Y), 1 => new Vector2(p.X, p.Z), _ => new Vector2(p.X, -p.Y) }; if (side == 1 && axis != 1) uv.X = -uv.X; if (turn) uv = new(uv.Y, uv.X);
                    known[(from, axis * 2 + side)] = to = (uint)points.Count; points.Add(v with { UV = uv + shift });
                }
                corners[t + k] = to;
            }
        }
        return new Mesh([.. points], corners) { Shading = material };
    }

    // A ball, a bevelled block and a wall of each: MAD_STAGE=show:slate, and four states from left to right: clean, used, frozen, wet.
    [ModuleInitializer]
    internal static void Shown()
    {
        foreach (var (name, of) in All)
        {
            float d = Math.Clamp(MathF.Max(of.Wide, of.High) * .5f, .06f, 1.2f); List<(Mesh Ball, Mesh Block)>? made = null;
            Show.Add(name, (scene, _) =>
            {
                made ??= [.. ((Wear[])[new(0, 0) { Uneven = 0 }, new(.5f, .8f), new(.2f, .3f, .6f) { Snow = .8f }, new(.4f, .3f, 0, 1)]).Select(w => Of(name, w)).Select(m => (Dress(Solid.Sphere(d * .5f).Mesh, m), Dress(Solid.RoundedBox(new(d, d, d), d * .05f).Mesh, m)))];
                for (int i = 0; i < made.Count; i++) { float x = (i - 1.5f) * d * 1.25f; scene.Add(made[i].Ball, [new Instance(Matrix4x4.CreateTranslation(x, d * .5f, -d * .7f), Vector4.One)]); scene.Add(made[i].Block, [new Instance(Matrix4x4.CreateTranslation(x, d * .5f, d * .6f), Vector4.One)]); }
            }, d * 3.9f);
        }
    }
}
