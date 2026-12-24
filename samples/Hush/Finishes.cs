using System.Collections.Concurrent;
using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>How a room is dressed.</summary>
/// <param name="Paper">The picture of the wallpaper, its ground and its ink as sRGB, and its repeat in meters. Null for bare plaster.</param>
/// <param name="Ruin">How much paper is gone, and how dirty the rest is.</param>
/// <param name="Panels">How high the wood on the walls goes.</param>
internal sealed record Style(string? Paper, int Ground, int Ink, float Repeat, Vector2 Ruin, Stuff Floor, float Panels, int Wood, int Drape)
{
    public static readonly Style[] All =
    [
        new("damask", 0x2f4a40, 0x9a8a52, 1.05f, new(.03f, .55f), Stuff.Tiles, .98f, 0x7c5a40, 0x7a1c22), new("quatrefoil", 0x5c2a24, 0x86543a, .8f, new(.02f, .5f), Stuff.Parquet, 1.2f, 0x6a4a34, 0x3c4a34),
        new("damask", 0x38485c, 0x98a0a0, .95f, new(.05f, .6f), Stuff.Parquet, 1.0f, 0x745038, 0x2c3c58), new(null, 0xc8c0a8, 0, 1, new(0, .8f), Stuff.Slab, 0, 0x8c7a62, 0x6a6258),
        new("damask", 0x6c2a30, 0xc09a5c, 1.15f, new(.02f, .5f), Stuff.Parquet, .9f, 0x80583e, 0x8a2428), new("damask", 0x74605c, 0xc4a896, .9f, new(.09f, .7f), Stuff.Boards, .3f, 0x907058, 0x6e3640),
        new("quatrefoil", 0x8c8258, 0x5a6a5c, .7f, new(.14f, .9f), Stuff.Boards, .3f, 0xa89878, 0x5c6c74), new("damask", 0x4c1e1c, 0x927040, 1.1f, new(.05f, .6f), Stuff.Boards, 1.1f, 0x5e4030, 0x4c1a1c),
        new("quatrefoil", 0x26443a, 0x8a9468, .85f, new(.03f, .5f), Stuff.Parquet, 1.2f, 0x6a4a34, 0x244434), new(null, 0x6c6860, 0, 1, new(0, 1), Stuff.Soil, 0, 0x7c6a58, 0x444444),
    ];
    public static Style Of(Zone zone) => All[(int)zone];
}

/// <summary>
/// The surface functions of Art/ with their photographed pictures. Each surface has two: color with the height in alpha,
/// and the normal, roughness and occlusion.
/// </summary>
internal static class Finishes
{
    private static readonly Lazy<Dictionary<string, (TextureMap Color, TextureMap Data)>> Pictures = new(() =>
        Assets.Load(typeof(ProjectGame).Assembly).Scene("surfaces").Primitives.ToDictionary(p => p.MaterialName, p => (p.Mesh.Maps!.BaseColor! with { Anisotropy = 8 }, p.Mesh.Maps!.MetallicRoughness! with { Anisotropy = 8 })));
    private static readonly ConcurrentDictionary<(Stuff, Zone), ShaderMaterial?> Made = new();

    /// <summary>The finish of a material in a room, or null for the few plain ones.</summary>
    public static ShaderMaterial? Of(Stuff stuff, Zone zone) => Made.GetOrAdd((stuff, stuff is Stuff.Paper or Stuff.Plaster ? zone : Zone.Hall), static key => Make(key.Item1, key.Item2));

    private static ShaderMaterial One(string surface, string picture, string name, float metallic = 0, float roughness = 1, MaterialState? state = null) =>
        Assets.Load(typeof(ProjectGame).Assembly).Surface(surface).CreateMaterial(new PbrMaterial(Vector4.One, metallic, roughness), state ?? new MaterialState { Blend = MaterialBlend.Opaque })
            .With(name, Pictures.Value[picture].Color).With(name + "data", Pictures.Value[picture].Data);

    private static ShaderMaterial? Make(Stuff stuff, Zone zone)
    {
        var style = Style.Of(zone);
        switch (stuff)
        {
            case Stuff.Paper or Stuff.Plaster:
                bool bare = stuff == Stuff.Plaster || style.Paper == null;
                string rough = zone is Zone.Kitchen or Zone.Outside && stuff == Stuff.Paper ? "plaster" : "ceiling";
                return One("wall", style.Paper ?? "damask", "paper").With("plaster", Pictures.Value[rough].Color).With("plasterdata", Pictures.Value[rough].Data)
                    .With("ink", new Vector4(Joiner.Tone(style.Ink), style.Repeat)).With("ruin", new Vector4(style.Ruin.X, style.Ruin.Y, bare ? 1 : 0, (int)zone + 1))
                    .With("heights", new Vector4(zone == Zone.Hall ? 8.4f : stuff == Stuff.Plaster ? 99 : 3.9f, style.Paper == "quatrefoil" ? 1 : 0, 0, 0));
            case Stuff.Walnut: return One("wood", "walnut", "grain").With("look", new Vector4(.02f, .24f, .7f, .55f));
            case Stuff.Oak: return One("wood", "oak", "grain").With("look", new Vector4(.3f, .5f, .8f, 1));
            case Stuff.Parquet: return One("floor", "parquet", "laid").With("look", new Vector4(2.2f, .3f, .55f, .8f)).With("marble", new Vector4(0, .75f, 0, 0));
            case Stuff.Boards: return One("floor", "boards", "laid").With("look", new Vector4(2.6f, .36f, .6f, .9f)).With("marble", new Vector4(0, .45f, 0, 0));
            case Stuff.Tiles: return One("floor", "tiles", "laid").With("look", new Vector4(2.2f, .2f, .4f, .8f)).With("marble", new Vector4(1, .8f, 0, 0));
            case Stuff.Slab: return One("floor", "marble", "laid").With("look", new Vector4(2.4f, .42f, .7f, 1)).With("marble", new Vector4(0, .8f, 0, 0));
            case Stuff.Marble: return One("floor", "ceiling", "laid").With("look", new Vector4(1.3f, .3f, .3f, .2f)).With("marble", new Vector4(0, .8f, 0, 0));
            case Stuff.Soil: return One("floor", "soil", "laid").With("look", new Vector4(2.5f, .7f, 0, 1)).With("marble", new Vector4(0, .8f, 0, 0));
            case Stuff.Bark: return One("wood", "oak", "grain").With("look", new Vector4(.9f, .9f, 0, 1.5f));
            case Stuff.Velvet: return One("drape", "velvet", "pile");
            case Stuff.Iron: return One("metal", "rust", "rust", .8f, .5f).With("chips", new Vector4(.05f, 0, 0, 0));
            case Stuff.Brass: return One("metal", "rust", "rust", .95f, .28f).With("chips", new Vector4(-.12f, 0, 0, 0));
            case Stuff.Pane:
                return Assets.Load(typeof(ProjectGame).Assembly).Surface("pane").CreateMaterial(new PbrMaterial(new(.03f, .035f, .04f, .2f), 0, .05f), new MaterialState { Blend = MaterialBlend.Mix });
            default: return null;
        }
    }

    /// <summary>The knots of one carpet: half its width and length, and the color of its figures.</summary>
    public static ShaderMaterial Carpet(Vector2 half, bool runner, int figures) =>
        One("carpet", "carpet", "pile").With("halves", new Vector4(half.X, half.Y, runner ? 1 : 0, 0)).With("figures", new Vector4(Joiner.Tone(figures), 0));
}
