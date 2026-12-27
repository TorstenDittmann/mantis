using System.Collections.Concurrent;
using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject.Homes;

/// <summary>What has happened to a surface. All from 0 to 1.</summary>
internal readonly record struct Wear(float Dirt = .3f, float Edges = .3f, float Moss = 0, float Wet = 0)
{
    /// <summary>How much light and dark change over a few metres.</summary>
    public float Uneven { get; init; } = .5f;
    /// <summary>How strong the relief is. 1 is as deep as it was made.</summary>
    public float Relief { get; init; } = 1;
    /// <summary>A color to multiply, in linear light, and how much the picture keeps of its own color.</summary>
    public Vector4 Tint { get; init; } = Vector4.One;
    /// <summary>How much light from behind comes through, for paper and thin cloth.</summary>
    public Vector3 Thin { get; init; }
    /// <summary>How bright a lamp behind it makes it, times the vertex color and the tint. For paper windows and lanterns.</summary>
    public float Glow { get; init; }
    /// <summary>Drawn from both sides.</summary>
    public bool Both { get; init; }
}

/// <summary>
/// The surfaces that every piece shares. Art/foundry grows them from numbers: threads, rings, stalks and crystals, no photographs.
/// A surface is made and loaded as soon as some file of the game names it, so there is nothing else to declare.
/// Art/foundry/README.md has all names.
/// </summary>
internal static class Matter
{
    private static readonly Assets Files = Assets.Load(typeof(ProjectGame).Assembly);

    /// <summary>Name, metres of one tile along U and V, how much of it is metal, and whether shifted copies may hide that it repeats. Things with a grain or with threads may not.</summary>
    private static readonly Dictionary<string, (float Wide, float High, float Metal, bool Shift)> All = new()
    {
        ["cedar"] = (1.8f, .45f, 0, false), ["hinoki"] = (1.8f, .45f, 0, false), ["smoked"] = (1.8f, .45f, 0, false), ["floor"] = (1.8f, .45f, 0, false), ["bamboo"] = (.5f, .125f, 0, false),
        ["clay"] = (1.6f, 1.6f, 0, true), ["lime"] = (2, 2, 0, true), ["loam"] = (2, 2, 0, true), ["drywall"] = (2.6f, 1.3f, 0, false), ["granite"] = (1.2f, 1.2f, 0, true), ["fieldstone"] = (1.4f, 1.4f, 0, true), ["ash"] = (.6f, .6f, 0, true),
        ["thatch"] = (1.2f, 1.2f, 0, true), ["reedends"] = (.5f, .5f, 0, true), ["tatami"] = (.30f, .30f, 0, false), ["mat"] = (.40f, .40f, 0, false), ["washi"] = (.60f, .60f, 0, false), ["straw"] = (.24f, .12f, 0, false),
        ["tile"] = (.60f, .60f, 0, true), ["lacquer"] = (.50f, .50f, 0, true), ["castiron"] = (.30f, .30f, .7f, true), ["glaze"] = (.24f, .24f, 0, true), ["stoneware"] = (.30f, .30f, 0, true),
        ["canvas"] = (.16f, .16f, 0, false), ["gabardine"] = (.07f, .07f, 0, false), ["blanket"] = (.22f, .22f, 0, false), ["knit"] = (.20f, .20f, 0, false), ["rope"] = (.12f, .06f, 0, false),
        ["steel"] = (.20f, .20f, 1, true), ["brass"] = (.16f, .16f, 1, true), ["rust"] = (.80f, .80f, 0, true), ["paint"] = (.90f, .90f, 0, true),
        ["leather"] = (.18f, .18f, 0, true), ["skin"] = (.06f, .06f, 0, true), ["fur"] = (.10f, .10f, 0, false), ["paper"] = (.21f, .21f, 0, false),
    };
    /// <summary>Metres of one tile, how much of it is metal, and whether shifted copies hide that it repeats.</summary>
    public static (Vector2 Wide, float Metal, bool Shift) Tile(string name) { var of = All[name]; return (new(of.Wide, of.High), of.Metal, of.Shift); }
    private static readonly ConcurrentDictionary<string, (TextureMap, TextureMap)> Loaded = [];

    /// <summary>
    /// The two pictures of a surface for a function of your own. Color: RGB, and the height in alpha. Facts: the slope to the right and up in RG (0.5 is flat),
    /// roughness in B, and in alpha how much light reaches the place.
    /// </summary>
    public static (TextureMap Color, TextureMap Facts, Vector2 Tile) Pictures(string name)
    {
        var of = All[name];
        var (color, facts) = Loaded.GetOrAdd(name, _ =>
        {
            // They are not a group of their own: a browser cannot wait for one, but it loads what is always there before the game starts, small first and sharp later.
            SurfaceMaps maps;
            try { maps = Files.Scene("matter_" + name).Primitives[0].Mesh.Maps!; }
            catch (InvalidDataException) { throw new InvalidOperationException($"The surface '{name}' is not made. A file of the game must name it as \"{name}\", or NIGHT_SURFACES. Then run prepare.sh."); }
            return (maps.BaseColor! with { Anisotropy = 8 }, maps.MetallicRoughness! with { Anisotropy = 8 });
        });
        return (color, facts, new(of.Wide, of.High));
    }

    /// <summary>A material for shapes whose UV is in metres. Make it once and keep it.</summary>
    /// <param name="scale">Makes the picture larger or smaller.</param>
    public static ShaderMaterial Of(string name, Wear wear, float scale = 1, PbrMaterial? factors = null) => Make(name, wear, scale, "matter", factors);
    /// <summary>A material for shapes without UV that never move, such as rock. The picture comes from three sides of the world.</summary>
    public static ShaderMaterial Round(string name, Wear wear, float scale = 1) => Make(name, wear, scale, "matter_round", null);

    private static ShaderMaterial Make(string name, Wear wear, float scale, string surface, PbrMaterial? factors)
    {
        var (color, facts, tile) = Pictures(name); var of = All[name];
        var own = factors ?? new PbrMaterial(Vector4.One, 0, 1) { Translucency = wear.Thin, TranslucencyDepth = wear.Thin == default ? 0 : .05f };
        return Files.Surface(surface).CreateMaterial(own, new MaterialState { Blend = MaterialBlend.Opaque, Cull = wear.Both ? MaterialCull.None : MaterialCull.Back }).With("picture", color).With("facts", facts)
            .With("weave", new Vector4(tile * scale, wear.Relief, of.Shift ? 1 : 0)).With("state", new Vector4(wear.Dirt, wear.Edges, wear.Moss, wear.Wet)).With("upon", new Vector4(name == "washi" ? 2 : name == "lime" ? -1 : wear.Thin == default ? 0 : 1, wear.Glow, of.Metal, wear.Uneven)).With("hue", wear.Tint);
    }

    /// <summary>Linear light of a color as one picks it, 0xrrggbb.</summary>
    public static Vector3 Hex(int c) { static float L(int v) { float s = v / 255f; return s <= .04045f ? s / 12.92f : MathF.Pow((s + .055f) / 1.055f, 2.4f); } return new(L(c >> 16 & 255), L(c >> 8 & 255), L(c & 255)); }

    /// <summary>Give a shape UV in metres: every triangle takes the picture from the side it looks at. <paramref name="turn"/> lays the grain along Y or Z instead of X, and
    /// <paramref name="seed"/> moves the picture, so that two boards from one shape differ.</summary>
    public static Mesh Dress(Mesh source, ShaderMaterial? material, int seed = 0, bool turn = false)
    {
        var points = new List<Vertex>(source.Vertices.Length); var known = new Dictionary<(uint, int), uint>(); var corners = new uint[source.Indices.Length]; var shift = new Vector2(seed * .7391f % 1, seed * .3177f % 1) * 3;
        for (int t = 0; t + 2 < corners.Length; t += 3)
        {
            Vector3 a = source.Vertices[source.Indices[t]].Position, n = Vector3.Cross(source.Vertices[source.Indices[t + 1]].Position - a, source.Vertices[source.Indices[t + 2]].Position - a), m = Vector3.Abs(n);
            int axis = m.X >= m.Y && m.X >= m.Z ? 0 : m.Y >= m.Z ? 1 : 2, side = (axis == 0 ? n.X : axis == 1 ? n.Y : n.Z) < 0 ? 1 : 0;
            for (int k = 0; k < 3; k++)
            {
                uint from = source.Indices[t + k];
                if (!known.TryGetValue((from, axis * 2 + side), out uint to))
                {
                    var v = source.Vertices[from]; var p = v.Position;
                    var uv = axis switch { 0 => new Vector2(p.Z, -p.Y), 1 => new Vector2(p.X, p.Z), _ => new Vector2(p.X, -p.Y) };
                    if (side == 1 && axis != 1) uv.X = -uv.X; if (turn) uv = new(uv.Y, uv.X);
                    known[(from, axis * 2 + side)] = to = (uint)points.Count; points.Add(v with { UV = uv + shift });
                }
                corners[t + k] = to;
            }
        }
        return new Mesh([.. points], corners) { Shading = material };
    }

    // A ball and a bevelled block of each on the turntable, show:cedar, in three states from left to right: clean, used, wet and mossy.
    internal static void Shown()
    {
        var farm = Farmhouse.Made; Show.Add("farmhouse", c => farm.Draw(c, Matrix4x4.Identity));
        Litter.Show(); Hounds.Sling.Show();
        foreach (string name in All.Keys)
        {
            List<(Mesh Ball, Mesh Block)>? made = null;
            Show.Add(name, canvas =>
            {
                made ??= [.. ((Wear[])[new(0, 0) { Uneven = 0 }, new(.5f, .7f), new(.3f, .3f, .7f, .8f)]).Select(w => Of(name, w)).Select(m => (Dress(Solid.Sphere(.4f).Mesh, m), Dress(Solid.RoundedBox(new(.8f), .04f).Mesh, m)))];
                for (int i = 0; i < made.Count; i++) { canvas.Scene.Add(made[i].Ball, Matrix4x4.CreateTranslation((i - 1) * 1.05f, 1.25f, 0), Vector4.One); canvas.Scene.Add(made[i].Block, Matrix4x4.CreateTranslation((i - 1) * 1.05f, .4f, 0), Vector4.One); }
            });
        }
    }
}
